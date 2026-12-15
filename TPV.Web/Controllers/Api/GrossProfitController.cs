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
[Route("api/reports/gross-profit")]
[Authorize(Policy = Permissions.MenusReportsView)]
public sealed class GrossProfitController(ApplicationDbContext db, ICurrentTenantService currentTenant,
    IUserService users, IConfiguration configuration) : ControllerBase
{
    [HttpGet("options")]
    public async Task<ActionResult<GrossProfitOptions>> GetOptions(CancellationToken cancellationToken)
    {
        var scope = await WorkshopReportScope.ResolveAsync(db, currentTenant, users, User, null, cancellationToken);
        if (scope == null) return Forbid();

        var brands = await db.Brands.AsNoTracking().Where(brand => brand.TenantId == scope.TenantId)
            .OrderBy(brand => brand.Name).ThenBy(brand => brand.Id)
            .Select(brand => new TechnicianPerformanceOption(brand.Id, brand.Name)).ToListAsync(cancellationToken);
        var models = await db.VehicleModels.AsNoTracking().Where(model => model.TenantId == scope.TenantId && model.Brand.TenantId == scope.TenantId)
            .OrderBy(model => model.Name).ThenBy(model => model.Id)
            .Select(model => new GrossProfitModelOption(model.Id, model.Name, model.BrandId)).ToListAsync(cancellationToken);
        var orders = scope.Orders(db);
        var people = await db.Technicians.AsNoTracking()
            .Where(person => person.TenantId == scope.TenantId &&
                (scope.BranchId == null || person.BranchId == scope.BranchId ||
                    orders.Any(order => order.TechnicianId == person.Id)))
            .OrderBy(person => person.Name).ThenBy(person => person.Id)
            .Select(person => new TechnicianPerformanceOption(person.Id, person.Name)).ToListAsync(cancellationToken);
        var orderTypes = await orders.Select(order => order.OrderType).Distinct().ToListAsync(cancellationToken);

        return Ok(new GrossProfitOptions(scope.Points, brands, models, people, orderTypes
            .Select(TechnicianPerformanceReport.NormalizeOrderType).Distinct(StringComparer.Ordinal).Order().ToArray()));
    }

    [HttpGet]
    public async Task<ActionResult<GrossProfitReportDto>> Get([FromQuery] GrossProfitQuery filters,
        CancellationToken cancellationToken)
    {
        if (filters.Start == default || filters.Start > filters.End || filters.End == DateOnly.MaxValue ||
            filters.End.DayNumber - filters.Start.DayNumber >= TechnicianPerformanceReport.MaxPeriodDays)
            return BadRequest(new { message = $"Seleccione un período válido de máximo {TechnicianPerformanceReport.MaxPeriodDays} días." });
        if (filters.BranchId is <= 0 || filters.BrandId is <= 0 || filters.ModelId is <= 0 || filters.TechnicianId is <= 0 ||
            filters.OrderType?.Length > 60)
            return BadRequest(new { message = "Revise los filtros del informe." });

        var scope = await WorkshopReportScope.ResolveAsync(db, currentTenant, users, User, filters.BranchId, cancellationToken);
        if (scope == null) return Forbid();
        filters.OrderType = string.IsNullOrWhiteSpace(filters.OrderType)
            ? null : TechnicianPerformanceReport.NormalizeOrderType(filters.OrderType);

        var report = await GrossProfitProvider.LoadAsync(db, configuration, scope, filters, cancellationToken);
        if (filters.Export)
            return File(GrossProfitWorkbook.Create(report, filters), ReportWorkbook.ContentType,
                $"utilidad-bruta-{filters.Start:yyyyMMdd}-{filters.End:yyyyMMdd}.xlsx");
        return Ok(report with { Lines = report.Lines.Take(120).ToArray() });
    }
}
