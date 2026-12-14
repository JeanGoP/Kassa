using System;

namespace TPV.Application.DTOs
{
    public class BrandDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class SaveBrandDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public class VehicleModelDto
    {
        public int Id { get; set; }
        public int BrandId { get; set; }
        public string BrandCode { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int? ModelYear { get; set; }
        public decimal? DisplacementCc { get; set; }
        public string? FuelSystem { get; set; }
        public string? Alias { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class SaveVehicleModelDto
    {
        public int BrandId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public VehicleModelSpecificationsDto? Specifications { get; set; }
    }

    public sealed record VehicleModelSpecificationsDto(
        int? ModelYear,
        decimal? DisplacementCc,
        string? FuelSystem,
        string? Alias);
}
