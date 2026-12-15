using TPV.Application.DTOs;

namespace TPV.Application.Services;

public static class WorkshopCapacityReport
{
    public const int MaxDemandRows = 50;
    public const int MaxExpectedServices = 100_000;
    public const decimal MaxStandardHours = 1_000m;
    public const decimal DefaultUtilizationTargetPercent = 85m;
    public const decimal DefaultBaysPerTechnician = 1.5m;
    public const decimal MinimumParameter = 0.01m;
    public const decimal MaximumParameter = 100m;

    public static WorkshopCapacityReportDto Calculate(TechnicianPerformanceOption point, DateOnly start, DateOnly end,
        decimal utilizationTargetPercent, decimal baysPerTechnician, IReadOnlyList<WorkshopCapacityDemand> demand,
        IEnumerable<TechnicianPerformanceAvailability> availability, IReadOnlyList<WorkshopCapacityOrder> orders)
    {
        var demandRows = demand.Select(row => new WorkshopCapacityDemandRow(row.ServiceType.Trim(),
            row.ExpectedServices, row.StandardHours, row.ExpectedServices * row.StandardHours)).ToArray();
        var demandHours = demandRows.Sum(row => row.ExpectedHours);
        var scheduled = availability.Where(row => row.BranchId == point.Id && row.ScheduledMinutes > 0).ToArray();
        var scheduledHours = scheduled.Sum(row => (long)row.ScheduledMinutes) / 60m;
        var availableMinutes = scheduled.Sum(row => (long)row.AvailableMinutes);
        var availableHours = availableMinutes / 60m;
        var averageHours = scheduled.Length == 0 ? (decimal?)null : availableHours / scheduled.Length;
        var effectiveHours = averageHours * utilizationTargetPercent / 100m;
        // Divide in minutes so an exact whole headcount is not rounded up due to a repeating hour fraction.
        var requiredMinutes = demandHours * 60m * 100m * scheduled.Length;
        var availableAtTarget = availableMinutes * utilizationTargetPercent;
        var technicians = availableAtTarget > 0 ? requiredMinutes / availableAtTarget : (decimal?)null;
        var bays = availableAtTarget > 0 ? requiredMinutes * baysPerTechnician / availableAtTarget : (decimal?)null;
        var techniciansNeeded = technicians.HasValue ? decimal.Ceiling(technicians.Value) : (decimal?)null;
        var baysNeeded = bays.HasValue ? decimal.Ceiling(bays.Value) : (decimal?)null;

        var topTechnician = orders.Where(order => order.TechnicianId > 0).GroupBy(order => order.TechnicianId!.Value)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).FirstOrDefault();
        var topTechnicianOrders = topTechnician?.Count() ?? 0;
        var topTechnicianName = topTechnician == null ? null :
            topTechnician.OrderByDescending(order => order.IntakeDateTime).ThenByDescending(order => order.Id)
                .Select(order => order.TechnicianName).FirstOrDefault(name => !string.IsNullOrWhiteSpace(name))
                ?? $"Técnico #{topTechnician.Key}";
        decimal? concentration = topTechnician == null ? null : Round(topTechnicianOrders * 100m / orders.Count);
        var technicianRows = scheduled.OrderBy(row => row.TechnicianName).ThenBy(row => row.TechnicianId)
            .Select(row => new WorkshopCapacityTechnician(row.TechnicianId, row.TechnicianName,
                Round(row.ScheduledMinutes / 60m), Round(row.AvailableMinutes / 60m))).ToArray();

        return new WorkshopCapacityReportDto(point.Id, point.Name, start, end, utilizationTargetPercent,
            baysPerTechnician, demandHours, scheduled.Length, Round(scheduledHours), Round(availableHours),
            Round(averageHours), Round(effectiveHours), Round(technicians, 4), Round(bays, 4), techniciansNeeded,
            baysNeeded, concentration, orders.Count, topTechnicianName, topTechnicianOrders, demandRows, orders,
            technicianRows);
    }

    private static decimal Round(decimal value, int decimals = 2) =>
        decimal.Round(value, decimals, MidpointRounding.AwayFromZero);

    private static decimal? Round(decimal? value, int decimals = 2) =>
        value.HasValue ? Round(value.Value, decimals) : null;
}
