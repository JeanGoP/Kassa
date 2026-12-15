using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Application.Services;
using TPV.Infrastructure.Identity;
using TPV.Infrastructure.Persistence;
using TPV.Web.Reports;

namespace TPV.Web.Controllers.Api;

[ApiController]
[Route("api/reports/workshop-capacity")]
[Authorize(Policy = Permissions.MenusReportsView)]
public sealed class WorkshopCapacityController(ApplicationDbContext db, ICurrentTenantService currentTenant,
    IUserService users, IConfiguration configuration) : ControllerBase
{
    [HttpGet("options")]
    public async Task<ActionResult<WorkshopCapacityOptions>> GetOptions(CancellationToken cancellationToken)
    {
        var scope = await WorkshopReportScope.ResolveAsync(db, currentTenant, users, User, null, cancellationToken);
        if (scope == null) return Forbid();
        var (target, bays) = Settings(scope.TenantId);
        return Ok(new WorkshopCapacityOptions(scope.Points, target, bays));
    }

    [HttpPost]
    public async Task<ActionResult<WorkshopCapacityReportDto>> Calculate([FromBody] WorkshopCapacityRequest request,
        CancellationToken cancellationToken)
    {
        if (request.BranchId <= 0) return BadRequest(new { message = "Seleccione un punto de servicio." });
        var scope = await WorkshopReportScope.ResolveAsync(db, currentTenant, users, User, request.BranchId, cancellationToken);
        if (scope == null) return Forbid();

        if (request.Start == default || request.Start > request.End || request.End == DateOnly.MaxValue ||
            request.End.DayNumber - request.Start.DayNumber >= TechnicianPerformanceReport.MaxPeriodDays)
            return BadRequest(new { message = $"Seleccione un período válido de máximo {TechnicianPerformanceReport.MaxPeriodDays} días." });

        if (request.Demand == null || request.Demand.Count == 0 || request.Demand.Count > WorkshopCapacityReport.MaxDemandRows)
            return BadRequest(new { message = $"Registre entre 1 y {WorkshopCapacityReport.MaxDemandRows} líneas de demanda esperada." });
        if (request.Demand.Any(row => row == null || string.IsNullOrWhiteSpace(row.ServiceType) || row.ServiceType.Trim().Length > 100 ||
            row.ExpectedServices < 0 || row.ExpectedServices > WorkshopCapacityReport.MaxExpectedServices ||
            row.StandardHours <= 0 || row.StandardHours > WorkshopCapacityReport.MaxStandardHours))
            return BadRequest(new { message = "Revise el tipo de servicio, la cantidad esperada y las horas estándar de cada línea." });

        var (defaultTarget, defaultBays) = Settings(scope.TenantId);
        var target = request.UtilizationTargetPercent ?? defaultTarget;
        var bays = request.BaysPerTechnician ?? defaultBays;
        if (!ValidParameter(target) || !ValidParameter(bays))
            return BadRequest(new { message = "La utilización objetivo y las bahías por técnico deben estar entre 0,01 y 100." });

        var point = scope.Points.First(point => point.Id == request.BranchId);
        var availability = await scope.LoadAvailabilityAsync(db, null, request.Start, request.End, cancellationToken);
        var localFrom = request.Start.ToDateTime(TimeOnly.MinValue);
        var localUntil = request.End.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var orders = await scope.Orders(db)
            .Where(order => order.IntakeDateTime >= localFrom && order.IntakeDateTime < localUntil &&
                order.CancelledAt == null && order.Status != "CANCELADA" && order.Status != "ANULADA")
            .OrderByDescending(order => order.IntakeDateTime).ThenByDescending(order => order.Id)
            .Select(order => new WorkshopCapacityOrder(order.Id, order.OrderNumber, order.IntakeDateTime,
                order.Brand, order.Model, order.OrderType, order.TechnicianId, order.Technician))
            .ToListAsync(cancellationToken);
        var report = WorkshopCapacityReport.Calculate(point, request.Start, request.End, target, bays,
            request.Demand.Select(row => row!).ToArray(), availability, orders);

        if (!request.Export) return Ok(report);
        return File(WorkshopCapacityWorkbook.Create(report), WorkshopCapacityWorkbook.ContentType,
            $"capacidad-taller-{request.Start:yyyyMMdd}-{request.End:yyyyMMdd}.xlsx");
    }

    private (decimal Target, decimal Bays) Settings(int tenantId)
    {
        var section = configuration.GetSection($"Reports:WorkshopCapacity:{tenantId}");
        return (Parameter(section["UtilizationTargetPercent"], WorkshopCapacityReport.DefaultUtilizationTargetPercent),
            Parameter(section["BaysPerTechnician"], WorkshopCapacityReport.DefaultBaysPerTechnician));
    }

    private static decimal Parameter(string? value, decimal fallback) =>
        decimal.TryParse(value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
            CultureInfo.InvariantCulture, out var parsed) && ValidParameter(parsed) ? parsed : fallback;

    private static bool ValidParameter(decimal value) =>
        value is >= WorkshopCapacityReport.MinimumParameter and <= WorkshopCapacityReport.MaximumParameter;
}
