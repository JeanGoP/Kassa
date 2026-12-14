namespace TPV.Application.DTOs;

public sealed class TechnicianPerformanceQuery
{
    public DateOnly? Start { get; set; }
    public DateOnly? End { get; set; }
    public int? BranchId { get; set; }
    public int? TechnicianId { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? OrderType { get; set; }
    public bool Export { get; set; }
}

public sealed record TechnicianPerformanceOption(int Id, string Name);
public sealed record TechnicianPerformanceModelOption(string Brand, string Model);

public sealed record TechnicianPerformanceOptions(
    IReadOnlyList<TechnicianPerformanceOption> Points,
    IReadOnlyList<TechnicianPerformanceOption> Technicians,
    IReadOnlyList<string> Brands,
    IReadOnlyList<TechnicianPerformanceModelOption> Models,
    IReadOnlyList<string> OrderTypes,
    decimal UtilizationMinimumPercent,
    decimal UtilizationMaximumPercent);

public sealed record TechnicianPerformanceAvailability(int BranchId, string BranchName, int TechnicianId,
    string TechnicianName, int ScheduledMinutes, int AvailableMinutes);

public sealed record TechnicianPerformanceOrderInfo(int Id, string Number, string? Model, string? OrderType);

public sealed record TechnicianPerformanceWork(int Id, int BranchId, string BranchName, int? TechnicianId,
    string? TechnicianName, string? Brand, decimal? StandardHours, decimal? ManualHours, DateTimeOffset? CompletedAt,
    TechnicianPerformanceOrderInfo? Order = null);

public sealed record TechnicianPerformanceSession(int BranchId, string BranchName, int TechnicianId,
    string TechnicianName, string? Brand, DateTimeOffset StartedAt, DateTimeOffset? EndedAt,
    TechnicianPerformanceOrderInfo? Order = null);

public record TechnicianPerformanceMetrics(decimal ScheduledHours, decimal AvailableHours, decimal WorkedHours,
    decimal BilledHours, decimal? UtilizationPercent, decimal? EfficiencyPercent, decimal? ProductivityPercent,
    int CompletedWithoutStandard, decimal ManualWorkedHours);

public sealed record TechnicianPerformanceRow(int BranchId, string BranchName, int TechnicianId,
    string TechnicianName, string? Brand, TechnicianPerformanceMetrics Metrics) : TechnicianPerformanceMetrics(Metrics)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public TechnicianPerformanceMetrics Metrics { get; init; } = Metrics;
}

public sealed record TechnicianPerformanceOrderRow(int OrderId, string OrderNumber, int BranchId, string BranchName,
    int? TechnicianId, string TechnicianName, string Brand, string Model, string OrderType, decimal WorkedHours,
    decimal BilledHours, decimal ManualWorkedHours, int CompletedWithoutStandard, int CompletedWithoutDate,
    int CompletedWithoutTechnician);

public sealed record TechnicianPerformanceReportDto(DateOnly Start, DateOnly End, int? BranchId,
    int? TechnicianId, string? Brand, decimal UtilizationMinimumPercent, decimal UtilizationMaximumPercent,
    TechnicianPerformanceMetrics Totals, IReadOnlyList<TechnicianPerformanceRow> Rows,
    int CompletedWithoutDate, int CompletedWithoutTechnician)
{
    public string? BranchName { get; init; }
    public string? TechnicianName { get; init; }
    public string? Model { get; init; }
    public string? OrderType { get; init; }
    public IReadOnlyList<TechnicianPerformanceOrderRow> Orders { get; init; } = [];
}
