using TPV.Domain.Common;

namespace TPV.Domain.Entities;

public class TechnicianShift : BaseEntity, IMustHaveTenant
{
    public int TenantId { get; set; }
    public int BranchId { get; set; }
    public int TechnicianId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
}
