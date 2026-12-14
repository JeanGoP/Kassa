using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Domain.Entities;
using TPV.Domain.Interfaces;
using TPV.Infrastructure.Identity;

namespace TPV.Web.Controllers.Api
{
    [Route("api/service-order-payer-rules")]
    [ApiController]
    [Authorize(Policy = Permissions.MenusWorkshopView)]
    public class ServiceOrderPayerRulesController(
        IServiceOrderPayerRuleService rules,
        ICurrentTenantService currentTenant,
        IUserService users,
        IRepository<Branch> branches) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<ServiceOrderPayerRuleDto>>> Get()
        {
            var tenantId = await ResolveTenantAsync();
            return tenantId.HasValue ? Ok(await rules.GetAsync(tenantId.Value)) : Forbid();
        }

        [HttpPut("{serviceType}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ServiceOrderPayerRuleDto>> Save(string serviceType, SaveServiceOrderPayerRuleDto dto)
        {
            var tenantId = await ResolveTenantAsync();
            if (!tenantId.HasValue) return Forbid();

            try
            {
                return Ok(await rules.SaveAsync(tenantId.Value, serviceType, dto));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        private async Task<int?> ResolveTenantAsync()
        {
            if (currentTenant.TenantId is > 0) return currentTenant.TenantId;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return null;

            var branchId = await users.GetUserBranchIdAsync(userId);
            var branch = branchId.HasValue ? await branches.GetByIdAsync(branchId.Value) : null;
            return branch is { IsActive: true, TenantId: > 0 } ? branch.TenantId : null;
        }
    }
}
