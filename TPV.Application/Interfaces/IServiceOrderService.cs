using System.Collections.Generic;
using System.Threading.Tasks;
using TPV.Application.DTOs;

namespace TPV.Application.Interfaces
{
    public interface IServiceOrderService
    {
        Task<ServiceOrderDto> CreateAsync(CreateServiceOrderDto dto, string userId);
        Task<ServiceOrderDto?> GetByIdAsync(int id, string userId);
        Task<ServiceOrderWorkspaceDto?> GetWorkspaceAsync(int id, string userId);
        Task<IEnumerable<ServiceOrderDto>> GetAllAsync(string search, string userId);
        Task<ServiceOrderDto> SetDiagnosisAsync(int id, ServiceOrderDiagnosisDto dto, string userId);
        Task<IEnumerable<ServiceOrderWorkDto>?> GetWorksByOrderAsync(int serviceOrderId, string userId);
        Task<ServiceOrderWorkDto> AddWorkAsync(int serviceOrderId, CreateServiceOrderWorkDto dto, string userId);
        Task<ServiceOrderWorkDto> UpdateWorkAsync(int serviceOrderId, int workId, CreateServiceOrderWorkDto dto, string userId);
        Task<ServiceOrderWorkDto> UpdateWorkStatusAsync(int serviceOrderId, int workId, ServiceOrderWorkStatusDto dto, string userId);
        Task<IEnumerable<ServiceOrderPartDto>?> GetPartsByOrderAsync(int serviceOrderId, string userId);
        Task<ServiceOrderPartsResultDto> ConfirmPartsAsync(int serviceOrderId, ConfirmServiceOrderPartsDto dto, string userId);
        Task<ServiceOrderDto> CloseOrderAsync(int serviceOrderId, CloseServiceOrderDto dto, string userId);
        Task<ServiceOrderDto> CancelOrderAsync(int serviceOrderId, CancelServiceOrderDto dto, string userId);
        Task<SaleResultDto> GenerateInvoiceAsync(int serviceOrderId, GenerateInvoiceDto dto, string userId);
    }
}
