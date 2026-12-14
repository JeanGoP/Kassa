using TPV.Domain.Common;

namespace TPV.Domain.Entities;

public class ServiceOrderWorkSession : BaseEntity
{
    public int ServiceOrderWorkId { get; set; }
    public ServiceOrderWork Work { get; set; } = null!;
    public int TechnicianId { get; set; }
    public string TechnicianName { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string StartedByUserId { get; set; } = string.Empty;
    public string? EndedByUserId { get; set; }
    public string? EndReason { get; set; }
    public string? PauseReason { get; set; }
}
