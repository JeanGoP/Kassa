using TPV.Domain.Common;

namespace TPV.Domain.Entities
{
    public class ServiceOrderPayerRule : BaseEntity, IMustHaveTenant
    {
        public int TenantId { get; set; }
        public string ServiceType { get; set; } = string.Empty;
        public string WorkPayer { get; set; } = string.Empty;
        public bool WorkAddsToCustomerTotal { get; set; }
        public string PartPayer { get; set; } = string.Empty;
        public bool PartAddsToCustomerTotal { get; set; }
    }
}
