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

        var (classifications, tariffs, recognitions) = ReadSettings(scope.TenantId);
        var orders = GrossProfitQueries.FilteredOrders(db, scope, filters);
        var sales = await GrossProfitQueries.SalesAsync(db, scope, filters, orders, cancellationToken);
        var reviews = await GrossProfitQueries.FactoryReviewsAsync(db, filters, orders, recognitions, cancellationToken);
        var points = scope.Points.Where(point => !scope.BranchId.HasValue || point.Id == scope.BranchId).ToArray();
        var report = GrossProfitReport.Calculate(filters.Start, filters.End, points, sales, reviews,
            classifications, tariffs, recognitions, filters.BrandId);

        if (filters.Export)
            return File(GrossProfitWorkbook.Create(report, filters), ReportWorkbook.ContentType,
                $"utilidad-bruta-{filters.Start:yyyyMMdd}-{filters.End:yyyyMMdd}.xlsx");
        return Ok(report with { Lines = report.Lines.Take(120).ToArray() });
    }

    private (Dictionary<string, string>, GrossProfitReviewTariff[], GrossProfitReviewRecognition[]) ReadSettings(int tenantId)
    {
        var section = configuration.GetSection($"Reports:GrossProfit:{tenantId}");
        var classifications = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in section.GetSection("Classifications").GetChildren())
        {
            if (entry["Path"] is { Length: > 0 } path && entry["Stream"] is { Length: > 0 } stream)
                classifications.TryAdd(path, stream);
        }

        var tariffs = new List<GrossProfitReviewTariff>();
        foreach (var entry in section.GetSection("ReviewTariffs").GetChildren())
        {
            var brandId = PositiveInt(entry["BrandId"]);
            var modelId = PositiveInt(entry["ModelId"]);
            var stop = PositiveInt(entry["ReviewMileage"]);
            var from = ParseDay(entry["From"]);
            var until = ParseDay(entry["Until"]);
            if (!brandId.HasValue || !stop.HasValue || !from.HasValue ||
                (!string.IsNullOrWhiteSpace(entry["ModelId"]) && !modelId.HasValue) ||
                (!string.IsNullOrWhiteSpace(entry["Until"]) && !until.HasValue) || until < from ||
                !decimal.TryParse(entry["Amount"], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
                amount < 0m || amount > 999_999_999m)
                continue;
            tariffs.Add(new GrossProfitReviewTariff(brandId.Value, modelId, entry["FuelSystem"], stop.Value, from.Value, until, amount));
        }

        var recognitions = new List<GrossProfitReviewRecognition>();
        foreach (var entry in section.GetSection("ReviewRecognitions").GetChildren())
        {
            var orderId = PositiveInt(entry["OrderId"]);
            var stop = PositiveInt(entry["ReviewMileage"]);
            var date = ParseDay(entry["RecognizedOn"]);
            if (orderId.HasValue && stop.HasValue && date.HasValue)
                recognitions.Add(new GrossProfitReviewRecognition(orderId.Value, stop.Value, date.Value));
        }
        return (classifications, tariffs.ToArray(), recognitions.ToArray());
    }

    private static int? PositiveInt(string? value) => int.TryParse(value, CultureInfo.InvariantCulture, out var number) && number > 0
        ? number : null;

    private static DateOnly? ParseDay(string? value) => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
        DateTimeStyles.None, out var date) ? date : null;
}
