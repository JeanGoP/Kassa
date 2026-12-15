using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Application.Services;
using TPV.Infrastructure.Identity;
using TPV.Infrastructure.Persistence;
using TPV.Web.Reports;

namespace TPV.Web.Controllers.Api;

[ApiController]
[Route("api/reports/post-sales-absorption")]
[Authorize(Policy = Permissions.MenusReportsView, Roles = "Admin")]
public sealed class PostSalesAbsorptionController(ApplicationDbContext db, ICurrentTenantService currentTenant,
    IUserService users, IConfiguration configuration, TimeProvider clock) : ControllerBase
{
    [HttpGet("options")]
    public async Task<ActionResult> GetOptions(CancellationToken cancellationToken)
    {
        var scope = await WorkshopReportScope.ResolveAsync(db, currentTenant, users, User, null, cancellationToken);
        if (scope == null) return Forbid();
        var branches = await Branches(scope.TenantId, cancellationToken);
        var local = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), WorkshopOperationalReport.TimeZone);
        var month = new DateOnly(local.Year, local.Month, 1).AddMonths(-1);
        return Ok(new
        {
            defaultMonth = FormatMonth(month),
            points = branches.Select(branch => new AbsorptionPoint(branch.Id, branch.Name, branch.CostCenter))
        });
    }

    [HttpGet("template")]
    public async Task<IActionResult> Template(string? month, CancellationToken cancellationToken)
    {
        if (!PostSalesExpenseCsv.TryMonth(month, out var start))
            return BadRequest(new { message = "Seleccione un mes válido." });
        var scope = await WorkshopReportScope.ResolveAsync(db, currentTenant, users, User, null, cancellationToken);
        if (scope == null) return Forbid();
        var nit = await CompanyNit(scope.TenantId, cancellationToken);
        if (PostSalesExpenseCsv.Nit(nit).Length == 0)
            return BadRequest(new { message = "Registre el NIT de la empresa antes de preparar el archivo del ERP." });

        var branches = await Branches(scope.TenantId, cancellationToken);
        var uniquePoints = branches.Where(branch => PostSalesExpenseCsv.Center(branch.CostCenter) != null)
            .GroupBy(branch => PostSalesExpenseCsv.Center(branch.CostCenter))
            .Where(group => group.Count() == 1)
            .Select(group => group.Single())
            .Select(branch => new AbsorptionPoint(branch.Id, branch.Name, branch.CostCenter));
        var template = PostSalesExpenseCsv.Template(nit!, start, uniquePoints);
        return File(Encoding.UTF8.GetBytes(template), "text/csv; charset=utf-8", $"plantilla-absorcion-{FormatMonth(start)}.csv");
    }

    [HttpPost]
    [RequestSizeLimit(2_250_000)]
    public async Task<ActionResult<PostSalesAbsorptionReportDto>> Calculate([FromBody] PostSalesAbsorptionRequest request,
        CancellationToken cancellationToken)
    {
        if (!PostSalesExpenseCsv.TryMonth(request.Month, out var month) || request.BranchId is <= 0)
            return BadRequest(new { message = "Seleccione un mes y un punto válidos." });
        var scope = await WorkshopReportScope.ResolveAsync(db, currentTenant, users, User, request.BranchId, cancellationToken);
        if (scope == null) return Forbid();

        PostSalesExpenseSource? source = null;
        if (request.ExpenseCsv != null)
        {
            var nit = await CompanyNit(scope.TenantId, cancellationToken);
            if (PostSalesExpenseCsv.Nit(nit).Length == 0)
                return BadRequest(new { message = "Registre el NIT de la empresa antes de usar el archivo del ERP." });
            try { source = PostSalesExpenseCsv.Parse(request.ExpenseCsv, nit!, month); }
            catch (FormatException ex) { return BadRequest(new { message = ex.Message }); }
        }

        var filters = new GrossProfitQuery { Start = month, End = month.AddMonths(1).AddDays(-1), BranchId = request.BranchId };
        var branches = await Branches(scope.TenantId, cancellationToken);
        var profit = await GrossProfitProvider.LoadAsync(db, configuration, scope, filters, cancellationToken);
        var settings = configuration.GetSection($"Reports:PostSalesAbsorption:{scope.TenantId}");
        var excludedAccounts = Values(settings, "ExcludedAccounts").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var prefixes = Values(settings, "ExcludedAccountPrefixes");
        var result = PostSalesAbsorptionReport.Calculate(FormatMonth(month), request.BranchId, branches, profit, source,
            excludedAccounts, prefixes);

        if (!request.Export) return Ok(result.Report);
        var sourceHash = request.ExpenseCsv == null ? null
            : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.ExpenseCsv)));
        return File(PostSalesAbsorptionWorkbook.Create(result, sourceHash), ReportWorkbook.ContentType,
            $"absorcion-posventa-{FormatMonth(month)}.xlsx");
    }

    private async Task<List<AbsorptionBranch>> Branches(int tenantId, CancellationToken cancellationToken) =>
        await db.Branches.AsNoTracking().Where(branch => branch.TenantId == tenantId)
            .OrderBy(branch => branch.Name).ThenBy(branch => branch.Id)
            .Select(branch => new AbsorptionBranch(branch.Id, branch.Name, branch.CostCenter, branch.IsActive))
            .ToListAsync(cancellationToken);

    private async Task<string?> CompanyNit(int tenantId, CancellationToken cancellationToken) =>
        await db.Tenants.AsNoTracking().Where(tenant => tenant.Id == tenantId).Select(tenant => tenant.Nit)
            .SingleOrDefaultAsync(cancellationToken);

    private static string[] Values(IConfiguration section, string list) => section.GetSection(list).GetChildren()
        .Select(entry => entry.Value?.Trim()).Where(value => !string.IsNullOrEmpty(value)).Select(value => value!).ToArray();

    private static string FormatMonth(DateOnly month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
}
