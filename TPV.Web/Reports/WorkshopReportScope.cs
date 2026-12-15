using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Application.Services;
using TPV.Domain.Entities;
using TPV.Infrastructure.Persistence;

namespace TPV.Web.Reports;

internal sealed record WorkshopReportScope(int TenantId, int? BranchId, IReadOnlyList<TechnicianPerformanceOption> Points)
{
    public static async Task<WorkshopReportScope?> ResolveAsync(ApplicationDbContext db, ICurrentTenantService currentTenant,
        IUserService users, ClaimsPrincipal user, int? branchId, CancellationToken cancellationToken)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || currentTenant.TenantId is not int tenantId || tenantId <= 0)
            return null;

        int? assignedBranchId = null;
        if (!user.IsInRole("Admin"))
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

    public IQueryable<ServiceOrder> Orders(ApplicationDbContext db) => db.ServiceOrders.AsNoTracking()
        .Where(order => order.TenantId == TenantId && order.BranchId != null && order.Branch!.TenantId == TenantId &&
            (!BranchId.HasValue || order.BranchId == BranchId));

    public async Task<List<TechnicianPerformanceAvailability>> LoadAvailabilityAsync(ApplicationDbContext db,
        int? technicianId, DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        var localFrom = start.ToDateTime(TimeOnly.MinValue);
        var localUntil = end.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var points = Points.Where(point => !BranchId.HasValue || point.Id == BranchId)
            .ToDictionary(point => point.Id, point => point.Name);
        var pointIds = points.Keys.ToArray();
        var shifts = await (from shift in db.TechnicianShifts.AsNoTracking()
                            join person in db.Technicians.AsNoTracking() on shift.TechnicianId equals person.Id
                            where shift.TenantId == TenantId && person.TenantId == TenantId &&
                                shift.IsActive && pointIds.Contains(shift.BranchId) && (!technicianId.HasValue || shift.TechnicianId == technicianId) &&
                                shift.StartsAt < localUntil && shift.EndsAt > localFrom
                            select new { Shift = shift, person.Name }).ToListAsync(cancellationToken);
        var absences = await db.TechnicianAbsences.AsNoTracking()
            .Where(absence => absence.TenantId == TenantId && absence.IsActive && pointIds.Contains(absence.BranchId) &&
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
}
