namespace TPV.Application.DTOs;

public sealed class WorkshopOperationalReportQuery
{
    public DateOnly? Start { get; set; }
    public DateOnly? End { get; set; }
    public DateOnly? Cutoff { get; set; }
    public int? BranchId { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Technician { get; set; }
    public string? OrderType { get; set; }
    public bool Export { get; set; }
}

public sealed record WorkshopOrderFact(
    int Id,
    string OrderNumber,
    string? Branch,
    string Brand,
    string Model,
    string Technician,
    string OrderType,
    string Status,
    DateTime IntakeAt,
    DateTime? PromisedAt,
    DateTime? DeliveryAt,
    DateTime? CancelledAtUtc);

public sealed record WorkshopOperationalOrder(
    int Id,
    string OrderNumber,
    string? Branch,
    string Brand,
    string Model,
    string Technician,
    string OrderType,
    DateTime IntakeAt,
    DateTime? PromisedAt,
    DateTime? DeliveryAt,
    string StatusAtCutoff,
    int? AgeAtCutoffDays,
    bool IsOverdueAtCutoff,
    bool DeliveredInPeriod,
    decimal? StayHours,
    bool IncompleteDates);

public sealed record WorkshopDailyIntakes(DateOnly Day, string OrderType, int Count);

public sealed record WorkshopAgeBucket(int MinimumDays, int? MaximumDays, int Count);

public sealed record WorkshopOperationalReportDto(
    DateOnly Start,
    DateOnly End,
    DateOnly Cutoff,
    int Intakes,
    int OpenAtCutoff,
    int OverdueAtCutoff,
    int Delivered,
    int DeliveredWithoutPromise,
    decimal? OnTimePercent,
    decimal? AverageStayHours,
    decimal? MedianStayHours,
    int OrdersWithIncompleteDates,
    string TicketAvailabilityNote,
    IReadOnlyList<WorkshopDailyIntakes> DailyIntakes,
    IReadOnlyList<WorkshopAgeBucket> Aging,
    IReadOnlyList<WorkshopOperationalOrder> Orders);
