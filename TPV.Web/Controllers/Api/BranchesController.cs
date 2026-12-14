using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Infrastructure.Identity;

namespace TPV.Web.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BranchesController : ControllerBase
    {
        private readonly IBranchService _branchService;
        private readonly ICurrentTenantService _currentTenantService;

        public BranchesController(IBranchService branchService, ICurrentTenantService currentTenantService)
        {
            _branchService = branchService;
            _currentTenantService = currentTenantService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BranchDto>>> GetAll()
        {
            return Ok(await _branchService.GetAllAsync());
        }

        [HttpGet("management")]
        [Authorize(Policy = Permissions.MenusBranchesView)]
        public async Task<ActionResult<IEnumerable<BranchDto>>> GetManagement()
        {
            if (!CanManageBranches()) return Forbid();
            return Ok(await _branchService.GetAllAsync(includeManagementDetails: true));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BranchDto>> GetById(int id)
        {
            var branch = await _branchService.GetByIdAsync(id);
            if (branch == null) return NotFound();
            return Ok(branch);
        }

        [HttpGet("current")]
        public async Task<ActionResult<BranchDto>> GetCurrent()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var branch = await _branchService.GetCurrentForUserAsync(userId);
            if (branch == null) return NotFound();
            return Ok(branch);
        }

        [HttpPost]
        [Authorize(Policy = Permissions.MenusBranchesView)]
        public async Task<ActionResult<BranchDto>> Create(CreateBranchDto dto)
        {
            if (!CanManageBranches()) return Forbid();
            try
            {
                var created = await _branchService.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPut("{id}")]
        [Authorize(Policy = Permissions.MenusBranchesView)]
        public async Task<IActionResult> Update(int id, CreateBranchDto dto)
        {
            if (!CanManageBranches()) return Forbid();
            try
            {
                await _branchService.UpdateAsync(id, dto);
                return NoContent();
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = Permissions.MenusBranchesView)]
        public async Task<IActionResult> Delete(int id)
        {
            if (!CanManageBranches()) return Forbid();
            try
            {
                await _branchService.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
            {
                return Conflict(new { message = "La sucursal tiene registros asociados. Puede inactivarla para conservar su historial." });
            }
        }

        private bool CanManageBranches() => _currentTenantService.TenantId is > 0 ||
            User.HasClaim("permission", Permissions.HostTenantsManage);
    }
}
