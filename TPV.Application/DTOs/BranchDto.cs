using System.ComponentModel.DataAnnotations;

namespace TPV.Application.DTOs
{
    public class BranchDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string? TenantName { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? CostCenter { get; set; }
        public string? WorkshopType { get; set; }
        public bool IsActive { get; set; }
        public string? ManagerName { get; set; }
        public int? WorkshopManagerId { get; set; }
        public string? WorkshopManagerName { get; set; }
        public string? Department { get; set; }
        public string? City { get; set; }
        public int? MainBrandId { get; set; }
        public string? MainBrandName { get; set; }
        public List<InventoryLocationDto> Locations { get; set; } = new();
    }

    public class CreateBranchDto
    {
        public int? TenantId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        [StringLength(80)]
        public string? CostCenter { get; set; }
        [StringLength(20)]
        public string? WorkshopType { get; set; }
        public bool? IsActive { get; set; }
        public string? ManagerName { get; set; }
        public int? WorkshopManagerId { get; set; }
        public string? Department { get; set; }
        public string? City { get; set; }
        public int? MainBrandId { get; set; }
    }
}
