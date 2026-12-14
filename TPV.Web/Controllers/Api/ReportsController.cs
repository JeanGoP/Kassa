using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Application.Services;
using TPV.Infrastructure.Identity;
using TPV.Infrastructure.Persistence;
using TPV.Web.Reports;

namespace TPV.Web.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportsService _reportsService;

        public ReportsController(IReportsService reportsService)
        {
            _reportsService = reportsService;
        }

        [HttpGet("sales-by-branch")]
        public async Task<IActionResult> GetSalesByBranch(DateTime? start, DateTime? end)
        {
            var data = await _reportsService.GetSalesByBranchAsync(start ?? DateTime.MinValue, end ?? DateTime.MaxValue);
            return Ok(data);
        }

        [HttpGet("product-margins")]
        public async Task<IActionResult> GetProductMargins(DateTime? start, DateTime? end)
        {
            var data = await _reportsService.GetProductMarginsAsync(start ?? DateTime.MinValue, end ?? DateTime.MaxValue);
            return Ok(data);
        }

        [HttpGet("workshop-operational")]
        [Authorize(Policy = Permissions.MenusReportsView)]
        public async Task<ActionResult<WorkshopOperationalReportDto>> GetWorkshopOperational(
            [FromQuery] WorkshopOperationalReportQuery query,
            [FromServices] ApplicationDbContext dbContext,
            [FromServices] ICurrentTenantService currentTenant,
            [FromServices] IUserService users,
            [FromServices] IConfiguration configuration,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId) || currentTenant.TenantId is not int tenantId || tenantId <= 0)
                return Forbid();

            var branchId = query.BranchId;
            if (!User.IsInRole("Admin"))
            {
                var assignedBranchId = await users.GetUserBranchIdAsync(userId);
                if (!assignedBranchId.HasValue || (branchId.HasValue && branchId != assignedBranchId))
                    return Forbid();
                branchId = assignedBranchId;
            }

            var today = DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, WorkshopOperationalReport.TimeZone));
            var end = query.End ?? today;
            var start = query.Start ?? new DateOnly(end.Year, end.Month, 1);
            var cutoff = query.Cutoff ?? end;
            if (start > end || end == DateOnly.MaxValue || cutoff == DateOnly.MaxValue)
                return BadRequest(new { message = "Revise las fechas del periodo y del corte." });

            var from = start.ToDateTime(TimeOnly.MinValue);
            var through = end.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var cutoffAt = cutoff.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var cutoffUtc = TimeZoneInfo.ConvertTimeToUtc(cutoffAt, WorkshopOperationalReport.TimeZone);
            var orders = dbContext.ServiceOrders.AsNoTracking().Where(order => order.TenantId == tenantId &&
                ((order.IntakeDateTime >= from && order.IntakeDateTime < through) ||
                 (order.ExitDateTime >= from && order.ExitDateTime < through) ||
                 (order.IntakeDateTime < cutoffAt &&
                  (order.ExitDateTime == null || order.ExitDateTime >= cutoffAt || order.ExitDateTime < order.IntakeDateTime) &&
                  (order.CancelledAt == null || order.CancelledAt >= cutoffUtc))));

            if (branchId.HasValue)
                orders = orders.Where(order => order.BranchId == branchId);
            if (!string.IsNullOrWhiteSpace(query.Brand))
            {
                var brand = query.Brand.Trim();
                orders = orders.Where(order => order.Brand.Contains(brand));
            }
            if (!string.IsNullOrWhiteSpace(query.Model))
            {
                var model = query.Model.Trim();
                orders = orders.Where(order => order.Model.Contains(model));
            }
            if (!string.IsNullOrWhiteSpace(query.Technician))
            {
                var technician = query.Technician.Trim();
                orders = orders.Where(order => order.Technician.Contains(technician)
                    || dbContext.ServiceOrderWorks.Any(work => work.ServiceOrderId == order.Id
                        && work.Technician.Contains(technician)));
            }
            if (!string.IsNullOrWhiteSpace(query.OrderType))
            {
                var orderType = query.OrderType.Trim().ToUpperInvariant();
                orders = orders.Where(order => order.OrderType == orderType);
            }

            var facts = await orders.OrderByDescending(order => order.IntakeDateTime).ThenByDescending(order => order.Id)
                .Select(order => new WorkshopOrderFact(
                    order.Id, order.OrderNumber, order.Branch != null && order.Branch.TenantId == tenantId ? order.Branch.Name : null,
                    order.Brand, order.Model, order.Technician, order.OrderType, order.Status,
                    order.IntakeDateTime, order.PromisedDeliveryDateTime, order.ExitDateTime,
                    order.CancelledAt ?? order.StatusHistory
                        .Where(history => history.TenantId == tenantId && (history.Status == "CANCELADA" || history.Status == "ANULADA"))
                        .OrderBy(history => history.ChangedAt).Select(history => (DateTime?)history.ChangedAt).FirstOrDefault()))
                .ToListAsync(cancellationToken);

            var configuredLimits = configuration.GetSection($"Reports:WorkshopOperational:AgeLimits:{tenantId}").Get<int[]>();
            var ageLimits = configuredLimits is { Length: > 0 } && configuredLimits.Min() >= 0 &&
                configuredLimits.Max() < int.MaxValue && configuredLimits.SequenceEqual(configuredLimits.Distinct().OrderBy(value => value))
                ? configuredLimits : new[] { 3, 7, 15 };

            var report = WorkshopOperationalReport.Calculate(facts, start, end, cutoff, ageLimits);
            if (query.Export)
                return File(WorkshopOperationalWorkbook.Create(report), WorkshopOperationalWorkbook.ContentType,
                    $"taller-operativo-{start:yyyyMMdd}-{end:yyyyMMdd}.xlsx");

            return Ok(report);
        }
    }
}
