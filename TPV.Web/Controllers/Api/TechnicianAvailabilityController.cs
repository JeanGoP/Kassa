using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Infrastructure.Identity;

namespace TPV.Web.Controllers.Api;

[ApiController]
[Route("api/technician-availability")]
[Authorize(Policy = Permissions.MenusTechniciansView)]
public class TechnicianAvailabilityController(ITechnicianAvailabilityService service) : ControllerBase
{
    [HttpGet("points")]
    public Task<IActionResult> GetPoints() => InScopeAsync(async (userId, admin) =>
        Ok(await service.GetPointsAsync(userId, admin)));

    [HttpGet]
    public Task<IActionResult> Get([FromQuery] int branchId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to) =>
        InScopeAsync(async (userId, admin) =>
        {
            if (from == null || to == null) return BadRequest(new { message = "Indique la fecha inicial y la fecha final." });
            return Ok(await service.GetAsync(branchId, from.Value, to.Value, userId, admin));
        });

    [HttpPost("shifts")]
    public Task<IActionResult> CreateShift(TechnicianShiftRequest request) => InScopeAsync(async (userId, admin) =>
        StatusCode(StatusCodes.Status201Created, await service.CreateShiftAsync(request, userId, admin)));

    [HttpPut("shifts/{id:int}")]
    public Task<IActionResult> UpdateShift(int id, TechnicianShiftRequest request) => InScopeAsync(async (userId, admin) =>
    {
        await service.UpdateShiftAsync(id, request, userId, admin);
        return NoContent();
    });

    [HttpDelete("shifts/{id:int}")]
    public Task<IActionResult> DeleteShift(int id, [FromQuery] int branchId) => InScopeAsync(async (userId, admin) =>
    {
        await service.DeleteShiftAsync(id, branchId, userId, admin);
        return NoContent();
    });

    [HttpPost("absences")]
    public Task<IActionResult> CreateAbsence(TechnicianAbsenceRequest request) => InScopeAsync(async (userId, admin) =>
        StatusCode(StatusCodes.Status201Created, await service.CreateAbsenceAsync(request, userId, admin)));

    [HttpPut("absences/{id:int}")]
    public Task<IActionResult> UpdateAbsence(int id, TechnicianAbsenceRequest request) => InScopeAsync(async (userId, admin) =>
    {
        await service.UpdateAbsenceAsync(id, request, userId, admin);
        return NoContent();
    });

    [HttpDelete("absences/{id:int}")]
    public Task<IActionResult> DeleteAbsence(int id, [FromQuery] int branchId) => InScopeAsync(async (userId, admin) =>
    {
        await service.DeleteAbsenceAsync(id, branchId, userId, admin);
        return NoContent();
    });

    private async Task<IActionResult> InScopeAsync(Func<string, bool, Task<IActionResult>> action)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        try { return await action(userId, User.IsInRole("Admin")); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
