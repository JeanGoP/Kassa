namespace TPV.Application.DTOs;

public record TechnicianAvailabilityPointDto(int Id, string Name, bool IsActive = true);

public record TechnicianAvailabilityPersonDto(int Id, string Name, bool CanSchedule,
    int ScheduledMinutes, int AbsenceMinutes, int AvailableMinutes);

public record TechnicianShiftDto(int Id, int TechnicianId, DateTime StartsAt, DateTime EndsAt);

public record TechnicianAbsenceDto(int Id, int TechnicianId, DateTime StartsAt, DateTime EndsAt, string Category);

public record TechnicianAvailabilityResponseDto(int BranchId, DateOnly From, DateOnly To,
    IReadOnlyList<TechnicianAvailabilityPersonDto> Technicians, IReadOnlyList<TechnicianShiftDto> Shifts,
    IReadOnlyList<TechnicianAbsenceDto> Absences);

public class TechnicianShiftRequest
{
    public int BranchId { get; set; }
    public int TechnicianId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public DateOnly? RepeatUntil { get; set; }
    public int[]? DaysOfWeek { get; set; }
}

public class TechnicianAbsenceRequest
{
    public int BranchId { get; set; }
    public int TechnicianId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Category { get; set; } = string.Empty;
}
