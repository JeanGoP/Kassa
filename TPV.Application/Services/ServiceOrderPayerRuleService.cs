using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Domain.Entities;
using TPV.Domain.Interfaces;

namespace TPV.Application.Services
{
    public class ServiceOrderPayerRuleService(IRepository<ServiceOrderPayerRule> repository) : IServiceOrderPayerRuleService
    {
        public async Task<IReadOnlyList<ServiceOrderPayerRuleDto>> GetAsync(int tenantId)
        {
            var rules = await repository.GetAsync(rule => rule.TenantId == tenantId && rule.IsActive,
                orderBy: query => query.OrderBy(rule => rule.ServiceType));
            return rules.Select(Map).ToList();
        }

        public async Task<ServiceOrderPayerRuleDto> SaveAsync(int tenantId, string serviceType, SaveServiceOrderPayerRuleDto dto)
        {
            var type = ServiceOrderBilling.NormalizeServiceType(serviceType);
            var work = ServiceOrderBilling.Resolve(dto.WorkPayer, dto.WorkAddsToCustomerTotal);
            var parts = ServiceOrderBilling.Resolve(dto.PartPayer, dto.PartAddsToCustomerTotal);
            var rule = (await repository.GetAsync(rule => rule.TenantId == tenantId && rule.ServiceType == type)).SingleOrDefault();
            rule ??= new ServiceOrderPayerRule { TenantId = tenantId, ServiceType = type };
            rule.WorkPayer = work.Payer;
            rule.WorkAddsToCustomerTotal = work.AddsToCustomerTotal;
            rule.PartPayer = parts.Payer;
            rule.PartAddsToCustomerTotal = parts.AddsToCustomerTotal;
            rule.IsActive = true;

            if (rule.Id == 0) await repository.AddAsync(rule);
            else await repository.UpdateAsync(rule);

            return Map(rule);
        }

        private static ServiceOrderPayerRuleDto Map(ServiceOrderPayerRule rule) => new(
            rule.ServiceType, rule.WorkPayer, rule.WorkAddsToCustomerTotal, rule.PartPayer, rule.PartAddsToCustomerTotal);
    }
}
