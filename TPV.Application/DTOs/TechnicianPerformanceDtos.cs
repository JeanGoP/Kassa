namespace TPV.Application.DTOs;

public sealed class TechnicianPerformanceQuery
{
    public DateOnly? Start { get; set; }
    public DateOnly? End { get; set; }
    public int? BranchId { get; set; }
    public int? TechnicianId { get; set; }
    public string? Brand { get; set; }
}

public sealed record TechnicianPerformanceOption(int Id, string Name);

public sealed record TechnicianPerformanceOptions(
    IReadOnlyList<TechnicianPerformanceOption> Points,
    IReadOnlyList<TechnicianPerformanceOption> Technicians,
    IReadOnlyList<string> Brands,
    decimal UtilizationMinimumPercent,
    decimal UtilizationMaximumPercent);

public sealed record TechnicianPerformanceAvailability(int BranchId, string BranchName, int TechnicianId,
    string TechnicianName, int ScheduledMinutes, int AvailableMinutes);

public sealed record TechnicianPerformanceWork(int Id, int BranchId, string BranchName, int? TechnicianId,
    string? TechnicianName, string? Brand, decimal? StandardHours, decimal? ManualHours, DateTimeOffset? CompletedAt);

public sealed record TechnicianPerformanceSession(int BranchId, string BranchName, int TechnicianId,
    string TechnicianName, string? Brand, DateTimeOffset StartedAt, DateTimeOffset? EndedAt);

public record TechnicianPerformanceMetrics(decimal ScheduledHours, decimal AvailableHours, decimal WorkedHours,
    decimal BilledHours, decimal? UtilizationPercent, decimal? EfficiencyPercent, decimal? ProductivityPercent,
    int CompletedWithoutStandard, decimal ManualWorkedHours);

public sealed record TechnicianPerformanceRow(int BranchId, string BranchName, int TechnicianId,
    string TechnicianName, string? Brand, TechnicianPerformanceMetrics Metrics) : TechnicianPerformanceMetrics(Metrics)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public TechnicianPerformanceMetrics Metrics { get; init; } = Metrics;
}

public sealed record TechnicianPerformanceReportDto(DateOnly Start, DateOnly End, int? BranchId,
    int? TechnicianId, string? Brand, decimal UtilizationMinimumPercent, decimal UtilizationMaximumPercent,
    TechnicianPerformanceMetrics Totals, IReadOnlyList<TechnicianPerformanceRow> Rows,
    int CompletedWithoutDate, int CompletedWithoutTechnician);
