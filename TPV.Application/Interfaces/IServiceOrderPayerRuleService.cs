using TPV.Application.DTOs;

namespace TPV.Application.Interfaces
{
    public interface IServiceOrderPayerRuleService
    {
        Task<IReadOnlyList<ServiceOrderPayerRuleDto>> GetAsync(int tenantId);
        Task<ServiceOrderPayerRuleDto> SaveAsync(int tenantId, string serviceType, SaveServiceOrderPayerRuleDto dto);
    }
}
