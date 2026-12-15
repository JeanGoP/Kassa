namespace TPV.Application.DTOs;

public sealed class WorkshopCapacityRequest
{
    public int BranchId { get; set; }
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public decimal? UtilizationTargetPercent { get; set; }
    public decimal? BaysPerTechnician { get; set; }
    public List<WorkshopCapacityDemand?>? Demand { get; set; }
    public bool Export { get; set; }
}

public sealed record WorkshopCapacityOptions(IReadOnlyList<TechnicianPerformanceOption> Points,
    decimal UtilizationTargetPercent, decimal BaysPerTechnician);

public sealed record WorkshopCapacityDemand(string ServiceType, int ExpectedServices, decimal StandardHours);

public sealed record WorkshopCapacityDemandRow(string ServiceType, int ExpectedServices, decimal StandardHours,
    decimal ExpectedHours);

public sealed record WorkshopCapacityOrder(int Id, string OrderNumber, DateTime IntakeDateTime, string Brand,
    string Model, string OrderType, int? TechnicianId, string? TechnicianName);

public sealed record WorkshopCapacityTechnician(int TechnicianId, string TechnicianName,
    decimal ScheduledHours, decimal AvailableHours);

public sealed record WorkshopCapacityReportDto(int BranchId, string BranchName, DateOnly Start, DateOnly End,
    decimal UtilizationTargetPercent, decimal BaysPerTechnician, decimal DemandHours, int ScheduledTechnicians,
    decimal ScheduledHours, decimal AvailableHours, decimal? AverageAvailableHours, decimal? EffectiveHoursPerTechnician,
    decimal? TechniciansEquivalent, decimal? BaysEquivalent, decimal? TechniciansNeeded, decimal? BaysNeeded,
    decimal? ConcentrationPercent, int OrderCount, string? TopTechnicianName, int TopTechnicianOrders,
    IReadOnlyList<WorkshopCapacityDemandRow> Demand, IReadOnlyList<WorkshopCapacityOrder> Orders,
    IReadOnlyList<WorkshopCapacityTechnician> Availability);
