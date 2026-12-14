using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TPV.Application.DTOs
{
    public class ServiceOrderDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? CompanyNit { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int? BranchId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int? VehicleId { get; set; }
        public string ChassisNumber { get; set; }
        public string? EngineNumber { get; set; }
        public string Plate { get; set; }
        public int? BrandId { get; set; }
        public int? VehicleModelId { get; set; }
        public string Brand { get; set; }
        public string Model { get; set; }
        public int Year { get; set; }
        public decimal Mileage { get; set; }
        public int? MaintenanceReviewMileage { get; set; }
        public DateTime IntakeDateTime { get; set; }
        public DateTime? PromisedDeliveryDateTime { get; set; }
        public string OrderType { get; set; } = string.Empty;
        public string Origin { get; set; } = string.Empty;
        public string? ReceivedByUserId { get; set; }
        public string? ReceivedByName { get; set; }
        public string FuelLevel { get; set; }
        public string InitialObservations { get; set; }
        public string VisualCondition { get; set; }
        public List<string> VisualEvidenceImages { get; set; } = new List<string>();
        public string? IntakeCustomerSignatureDataUrl { get; set; }
        public string? ProblemDescription { get; set; }
        public string? TechnicalDiagnosis { get; set; }
        public bool? CustomerApprovedDiagnosis { get; set; }
        public DateTime? DiagnosisApprovalDate { get; set; }
        public DateTime? DiagnosedAt { get; set; }
        public string? DiagnosedByUserId { get; set; }
        public string? DiagnosedByName { get; set; }
        public string Technician { get; set; }
        public int? TechnicianId { get; set; }
        public string? WorkshopManager { get; set; }
        public string Status { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancellationReason { get; set; }
        public string? CancelledByUserId { get; set; }
        public string? CancelledByName { get; set; }
        public DateTime? ExitDateTime { get; set; }
        public string? DeliveryNotes { get; set; }
        public string? CloseType { get; set; }
        public string? CloseReason { get; set; }
        public string? CustomerSignatureName { get; set; }
        public List<ServiceOrderStatusHistoryDto> StatusHistory { get; set; } = new();
    }

    public class CreateServiceOrderDto
    {
        public int CustomerId { get; set; }
        public string ChassisNumber { get; set; }
        public string? EngineNumber { get; set; }
        public string? Plate { get; set; }
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? BrandId { get; set; }
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? VehicleModelId { get; set; }
        public string Brand { get; set; }
        public string Model { get; set; }
        public int Year { get; set; }
        [JsonRequired]
        public decimal Mileage { get; set; }
        public int? MaintenanceReviewMileage { get; set; }
        public DateTime IntakeDateTime { get; set; }
        public DateTime? PromisedDeliveryDateTime { get; set; }
        public string OrderType { get; set; } = "REPARACION";
        public string Origin { get; set; } = "TALLER";
        public string FuelLevel { get; set; }
        public string InitialObservations { get; set; }
        public string VisualCondition { get; set; }
        public List<string> VisualEvidenceImages { get; set; } = new List<string>();
        public string? IntakeCustomerSignatureDataUrl { get; set; }
        public string? WorkshopManager { get; set; }
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? TechnicianId { get; set; }
        public string Status { get; set; }
    }

    public class ServiceOrderDiagnosisDto
    {
        public string ProblemDescription { get; set; }
        public string TechnicalDiagnosis { get; set; }
        public bool? CustomerApproved { get; set; }
        public DateTime? ApprovalDate { get; set; }
    }

    public class ServiceOrderWorkDto
    {
        public int Id { get; set; }
        public int ServiceOrderId { get; set; }
        public int? ProductId { get; set; }
        public string Description { get; set; }
        public string Technician { get; set; }
        public int? TechnicianId { get; set; }
        public decimal? EstimatedTimeHours { get; set; }
        public decimal? ActualTimeHours { get; set; }
        public long? MeasuredSeconds { get; set; }
        public DateTimeOffset? RunningSince { get; set; }
        public List<ServiceOrderWorkSessionDto> Sessions { get; set; } = new();
        public decimal LaborCost { get; set; }
        public decimal TaxRate { get; set; }
        public string Payer { get; set; } = string.Empty;
        public bool AddsToCustomerTotal { get; set; }
        public string ServiceType { get; set; } = string.Empty;
        public int? MaintenanceReviewMileage { get; set; }
        public string Status { get; set; }
    }

    public record ServiceOrderWorkSessionDto(int Id, int TechnicianId, string TechnicianName,
        DateTimeOffset StartedAt, DateTimeOffset? EndedAt, string StartedByUserId, string? EndedByUserId,
        string? EndReason, string? PauseReason);

    public record ServiceOrderTechnicianOptionDto(int Id, string Name);

    public class CreateServiceOrderWorkDto
    {
        public int? ProductId { get; set; }
        public string Description { get; set; }
        public string? Technician { get; set; }
        public int? TechnicianId { get; set; }
        public decimal? EstimatedTimeHours { get; set; }
        public decimal? ActualTimeHours { get; set; }
        public decimal LaborCost { get; set; }
        public decimal TaxRate { get; set; }
        public string Payer { get; set; } = "CLIENTE";
        public bool AddsToCustomerTotal { get; set; } = true;
        public string ServiceType { get; set; } = "CORRECTIVO";
        public int? MaintenanceReviewMileage { get; set; }
        public string Status { get; set; }
    }

    public class ServiceOrderWorkStatusDto
    {
        public string Status { get; set; }
        public decimal? ActualTimeHours { get; set; }
        public string? ExpectedStatus { get; set; }
        public int? ExpectedLastSessionId { get; set; }
        public string? PauseReason { get; set; }
        public int? TechnicianId { get; set; }
    }

    public class CloseServiceOrderDto
    {
        public bool AllServicesCompleted { get; set; }
        public bool MaterialsProcessed { get; set; }
        public bool NoPendingTechnicalNotes { get; set; }
        public string? DeliveryNotes { get; set; }
        public DateTime? ExitDateTime { get; set; }
        public string? CloseType { get; set; }
        public string? CloseReason { get; set; }
        public string? CustomerSignatureName { get; set; }
        public string? SpecialCloseSupervisorName { get; set; }
    }

    public class ServiceOrderPartDto
    {
        public int Id { get; set; }
        public int ServiceOrderId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string SKU { get; set; }
        public decimal Quantity { get; set; }
        public int? UnitOfMeasureId { get; set; }
        public string UnitCode { get; set; } = "UND";
        public decimal QuantityBase { get; set; }
        public string LineType { get; set; } = string.Empty;
        public string Payer { get; set; } = string.Empty;
        public bool AddsToCustomerTotal { get; set; }
        public string ServiceType { get; set; } = string.Empty;
        public int? MaintenanceReviewMileage { get; set; }
        public string? Technician { get; set; }
        public decimal? EstimatedTimeHours { get; set; }
        public decimal? ActualTimeHours { get; set; }
        public decimal UnitPrice { get; set; }
        public string DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class CreateServiceOrderPartItemDto
    {
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public int? UnitOfMeasureId { get; set; }
        public string LineType { get; set; } = "REPUESTO";
        public string Payer { get; set; } = "CLIENTE";
        public bool AddsToCustomerTotal { get; set; } = true;
        public string ServiceType { get; set; } = "CORRECTIVO";
        public int? MaintenanceReviewMileage { get; set; }
        public string? Technician { get; set; }
        public decimal? EstimatedTimeHours { get; set; }
        public decimal? ActualTimeHours { get; set; }
        public string DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
    }

    public class ConfirmServiceOrderPartsDto
    {
        public List<CreateServiceOrderPartItemDto> Items { get; set; } = new List<CreateServiceOrderPartItemDto>();
    }

    public class ServiceOrderPartsResultDto
    {
        public int ServiceOrderId { get; set; }
        public int? SaleId { get; set; }
        public string? InvoiceNumber { get; set; }
        public string DocumentNumber { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public List<ServiceOrderPartDto> Parts { get; set; } = new List<ServiceOrderPartDto>();
    }

    public class ServiceOrderWorkspaceDto
    {
        public List<ServiceOrderTechnicianOptionDto> AvailableTechnicians { get; set; } = new();
        public IReadOnlyList<ServiceOrderPayerRuleDto> PayerRules { get; set; } = Array.Empty<ServiceOrderPayerRuleDto>();
        public ServiceOrderDto Order { get; set; } = new();
        public List<ServiceOrderWorkDto> Works { get; set; } = new();
        public List<ServiceOrderPartDto> Parts { get; set; } = new();
        public SaleResultDto? Invoice { get; set; }
        public decimal BillableLaborTotal { get; set; }
        public decimal BillableLaborTaxTotal { get; set; }
        public decimal BillablePartsTotal { get; set; }
        public decimal EstimatedCustomerTotal { get; set; }
        public bool HasDiagnosis { get; set; }
        public bool AllWorksCompleted { get; set; }
        public bool CanEdit { get; set; }
        public bool CanClose { get; set; }
        public bool CanInvoice { get; set; }
    }

    public class GenerateInvoiceDto
    {
        public decimal LaborCost { get; set; }
        public string PaymentMethod { get; set; }
    }

    public class CancelServiceOrderDto
    {
        public string Reason { get; set; } = string.Empty;
    }

    public class ServiceOrderStatusHistoryDto
    {
        public int Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; }
        public string? ChangedByUserId { get; set; }
        public string? ChangedByName { get; set; }
        public string? Notes { get; set; }
    }
}
