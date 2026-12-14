using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Application.Services;
using TPV.Domain.Entities;
using TPV.Infrastructure.Identity;
using TPV.Infrastructure.Persistence;
using TPV.Web.Reports;

namespace TPV.Web.Controllers.Api;

[ApiController]
[Route("api/reports/technician-performance")]
[Authorize(Policy = Permissions.MenusReportsView)]
public sealed class TechnicianPerformanceController(
    ApplicationDbContext db,
    ICurrentTenantService currentTenant,
    IUserService users,
    IConfiguration configuration,
    TimeProvider clock) : ControllerBase
{
    [HttpGet("options")]
    public async Task<ActionResult<TechnicianPerformanceOptions>> GetOptions(int? branchId, CancellationToken cancellationToken)
    {
        var scope = await GetScopeAsync(branchId, cancellationToken);
        if (scope == null) return Forbid();

        var orders = Orders(scope);
        var workTechnicians = from work in db.ServiceOrderWorks.AsNoTracking()
                              join order in orders on work.ServiceOrderId equals order.Id
                              where work.IsActive && work.TechnicianId.HasValue
                              select work.TechnicianId!.Value;
        var sessionTechnicians = from session in db.ServiceOrderWorkSessions.AsNoTracking()
                                 join order in orders on session.Work.ServiceOrderId equals order.Id
                                 where session.IsActive && session.Work.IsActive
                                 select session.TechnicianId;
        var shiftTechnicians = db.TechnicianShifts.AsNoTracking()
            .Where(shift => shift.TenantId == scope.TenantId && shift.IsActive &&
                (!scope.BranchId.HasValue || shift.BranchId == scope.BranchId))
            .Select(shift => shift.TechnicianId);
        var people = await db.Technicians.AsNoTracking().Where(person => person.TenantId == scope.TenantId &&
                ((person.IsActive && (!scope.BranchId.HasValue || person.BranchId == null || person.BranchId == scope.BranchId)) ||
                 workTechnicians.Contains(person.Id) || sessionTechnicians.Contains(person.Id) || shiftTechnicians.Contains(person.Id)))
            .OrderBy(person => person.Name).ThenBy(person => person.Id)
            .Select(person => new TechnicianPerformanceOption(person.Id, person.Name)).ToListAsync(cancellationToken);
        var catalog = await orders.Select(order => new { order.Brand, order.Model, order.OrderType })
            .Distinct().ToListAsync(cancellationToken);
        var brands = catalog.GroupBy(order => TechnicianPerformanceReport.NormalizeBrand(order.Brand), StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key).ToArray();
        var models = brands.SelectMany(group => group.Select(order => TechnicianPerformanceReport.NormalizeModel(order.Model))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(model => model)
            .Select(model => new TechnicianPerformanceModelOption(group.Key, model))).ToArray();
        var orderTypes = catalog.Select(order => TechnicianPerformanceReport.NormalizeOrderType(order.OrderType))
            .Distinct(StringComparer.Ordinal).OrderBy(type => type).ToArray();
        var (minimum, maximum) = UtilizationRange(scope.TenantId);
        return Ok(new TechnicianPerformanceOptions(scope.Points, people, brands.Select(group => group.Key).ToArray(),
            models, orderTypes, minimum, maximum));
    }

    [HttpGet]
    public async Task<ActionResult<TechnicianPerformanceReportDto>> Get(
        [FromQuery] TechnicianPerformanceQuery query, CancellationToken cancellationToken)
    {
        var scope = await GetScopeAsync(query.BranchId, cancellationToken);
        if (scope == null) return Forbid();

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), WorkshopOperationalReport.TimeZone).DateTime);
        var end = query.End ?? today;
        var start = query.Start ?? new DateOnly(end.Year, end.Month, 1);
        if (start > end || end == DateOnly.MaxValue || end.DayNumber - start.DayNumber >= TechnicianPerformanceReport.MaxPeriodDays)
            return BadRequest(new { message = $"Seleccione un período válido de máximo {TechnicianPerformanceReport.MaxPeriodDays} días." });
        var brand = string.IsNullOrWhiteSpace(query.Brand) ? null : query.Brand.Trim();
        var model = string.IsNullOrWhiteSpace(query.Model) ? null : query.Model.Trim();
        var orderType = string.IsNullOrWhiteSpace(query.OrderType) ? null : TechnicianPerformanceReport.NormalizeOrderType(query.OrderType);
        var (utcFrom, utcUntil) = TechnicianPerformanceReport.Period(start, end);
        var localFrom = start.ToDateTime(TimeOnly.MinValue);
        var localUntil = end.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var availability = await LoadAvailabilityAsync(scope, query.TechnicianId, start, end, localFrom, localUntil, cancellationToken);
        var orders = Orders(scope);
        var workSessions = db.ServiceOrderWorkSessions.AsNoTracking().Where(session => session.IsActive);
        var sessionQuery = from session in workSessions
                           join order in orders on session.Work.ServiceOrderId equals order.Id
                           where session.Work.IsActive && session.TechnicianId > 0 &&
                               (!query.TechnicianId.HasValue || session.TechnicianId == query.TechnicianId) &&
                               session.StartedAt < utcUntil && session.EndedAt > utcFrom
                           select new TechnicianPerformanceSession(order.BranchId!.Value, order.Branch!.Name,
                               session.TechnicianId, session.TechnicianName, order.Brand, session.StartedAt, session.EndedAt,
                               new TechnicianPerformanceOrderInfo(order.Id, order.OrderNumber, order.Model, order.OrderType));
        var sessions = await sessionQuery.ToListAsync(cancellationToken);

        var workQuery = from work in db.ServiceOrderWorks.AsNoTracking()
                        join order in orders on work.ServiceOrderId equals order.Id
                        where work.IsActive && work.Status == "REALIZADO" && work.Payer != "INTERNO" &&
                            order.Status != "CANCELADA" && order.Status != "ANULADA"
                        let technicianId = work.TechnicianId ?? (work.Technician == null || work.Technician == "" ||
                            work.Technician == order.Technician ? order.TechnicianId : null)
                        where !query.TechnicianId.HasValue || technicianId == query.TechnicianId
                        let completedAt = work.CompletedAt ?? workSessions.Where(session => session.ServiceOrderWorkId == work.Id)
                            .OrderByDescending(session => session.StartedAt)
                            .ThenByDescending(session => session.Id).Select(session => session.EndReason == "FINALIZACION" &&
                                session.EndedAt >= session.StartedAt ? session.EndedAt : null).FirstOrDefault()
                        where (completedAt >= utcFrom && completedAt < utcUntil) || (completedAt == null &&
                            ((order.ExitDateTime >= localFrom && order.ExitDateTime < localUntil) ||
                             workSessions.Any(session => session.ServiceOrderWorkId == work.Id &&
                                 session.StartedAt < utcUntil && session.EndedAt > utcFrom)))
                        select new TechnicianPerformanceWork(work.Id, order.BranchId!.Value, order.Branch!.Name,
                            technicianId, work.Technician == null || work.Technician == "" ? order.Technician : work.Technician,
                            order.Brand, work.EstimatedTimeHours,
                            workSessions.Any(session => session.ServiceOrderWorkId == work.Id) ? null : work.ActualTimeHours, completedAt,
                            new TechnicianPerformanceOrderInfo(order.Id, order.OrderNumber, order.Model, order.OrderType));
        var works = await workQuery.ToListAsync(cancellationToken);
        var (minimum, maximum) = UtilizationRange(scope.TenantId);
        var report = TechnicianPerformanceReport.Calculate(start, end, scope.BranchId, query.TechnicianId, brand,
            minimum, maximum, availability, works, sessions, model, orderType);
        if (!query.Export) return Ok(report);

        report = report with
        {
            BranchName = scope.Points.FirstOrDefault(point => point.Id == scope.BranchId)?.Name,
            TechnicianName = report.Rows.FirstOrDefault(row => row.TechnicianId == query.TechnicianId)?.TechnicianName,
        };
        return File(TechnicianPerformanceWorkbook.Create(report), TechnicianPerformanceWorkbook.ContentType,
            $"indicadores-tecnicos-{start:yyyyMMdd}-{end:yyyyMMdd}.xlsx");
    }

    private async Task<List<TechnicianPerformanceAvailability>> LoadAvailabilityAsync(ReportScope scope, int? technicianId,
        DateOnly start, DateOnly end, DateTime localFrom, DateTime localUntil, CancellationToken cancellationToken)
    {
        var points = scope.Points.Where(point => !scope.BranchId.HasValue || point.Id == scope.BranchId)
            .ToDictionary(point => point.Id, point => point.Name);
        var pointIds = points.Keys.ToArray();
        var shifts = await (from shift in db.TechnicianShifts.AsNoTracking()
                            join person in db.Technicians.AsNoTracking() on shift.TechnicianId equals person.Id
                            where shift.TenantId == scope.TenantId && person.TenantId == scope.TenantId &&
                                shift.IsActive && pointIds.Contains(shift.BranchId) && (!technicianId.HasValue || shift.TechnicianId == technicianId) &&
                                shift.StartsAt < localUntil && shift.EndsAt > localFrom
                            select new { Shift = shift, person.Name }).ToListAsync(cancellationToken);
        var absences = await db.TechnicianAbsences.AsNoTracking()
            .Where(absence => absence.TenantId == scope.TenantId && absence.IsActive && pointIds.Contains(absence.BranchId) &&
                (!technicianId.HasValue || absence.TechnicianId == technicianId) &&
                absence.StartsAt < localUntil && absence.EndsAt > localFrom).ToListAsync(cancellationToken);

        var absencesByPoint = absences.ToLookup(absence => absence.BranchId);
        var availability = new List<TechnicianPerformanceAvailability>();
        foreach (var group in shifts.GroupBy(row => row.Shift.BranchId))
        {
            var names = group.DistinctBy(row => row.Shift.TechnicianId)
                .ToDictionary(row => row.Shift.TechnicianId, row => row.Name);
            var totals = TechnicianAvailabilityCalculator.Calculate(start, end, group.Select(row => row.Shift), absencesByPoint[group.Key]);
            availability.AddRange(totals.Select(total => new TechnicianPerformanceAvailability(group.Key, points[group.Key],
                total.Key, names[total.Key], total.Value.ScheduledMinutes, total.Value.AvailableMinutes)));
        }
        return availability;
    }

    private IQueryable<ServiceOrder> Orders(ReportScope scope) => db.ServiceOrders.AsNoTracking()
        .Where(order => order.TenantId == scope.TenantId && order.BranchId != null && order.Branch!.TenantId == scope.TenantId &&
            (!scope.BranchId.HasValue || order.BranchId == scope.BranchId));

    private async Task<ReportScope?> GetScopeAsync(int? branchId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || currentTenant.TenantId is not int tenantId || tenantId <= 0)
            return null;

        int? assignedBranchId = null;
        if (!User.IsInRole("Admin"))
        {
            assignedBranchId = await users.GetUserBranchIdAsync(userId);
            if (!assignedBranchId.HasValue || (branchId.HasValue && branchId != assignedBranchId)) return null;
            branchId = assignedBranchId;
        }

        var points = await db.Branches.AsNoTracking().Where(point => point.TenantId == tenantId &&
                (!assignedBranchId.HasValue || point.Id == assignedBranchId))
            .OrderBy(point => point.Name).ThenBy(point => point.Id)
            .Select(point => new TechnicianPerformanceOption(point.Id, point.Name)).ToListAsync(cancellationToken);
        return branchId.HasValue && points.All(point => point.Id != branchId) ? null : new(tenantId, branchId, points);
    }

    private (decimal Minimum, decimal Maximum) UtilizationRange(int tenantId)
    {
        var settings = configuration.GetSection($"Reports:TechnicianPerformance:UtilizationRange:{tenantId}");
        return decimal.TryParse(settings["Minimum"], NumberStyles.Number, CultureInfo.InvariantCulture, out var minimum) &&
               decimal.TryParse(settings["Maximum"], NumberStyles.Number, CultureInfo.InvariantCulture, out var maximum) &&
               minimum >= 0 && minimum <= maximum && maximum <= 100 ? (minimum, maximum) : (85m, 95m);
    }

    private sealed record ReportScope(int TenantId, int? BranchId, IReadOnlyList<TechnicianPerformanceOption> Points);
}
