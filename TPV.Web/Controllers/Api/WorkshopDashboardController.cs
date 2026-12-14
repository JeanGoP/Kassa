using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Threading.Tasks;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;

namespace TPV.Web.Controllers.Api
{
    [Route("api/workshop-dashboard")]
    [ApiController]
    [Authorize]
    public class WorkshopDashboardController : ControllerBase
    {
        private readonly IWorkshopDashboardService _dashboardService;

        public WorkshopDashboardController(IWorkshopDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet]
        public async Task<ActionResult<WorkshopDashboardDto>> GetDashboardData()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            var data = await _dashboardService.GetDashboardDataAsync(userId);
            return Ok(data);
        }
    }
}
