using TPV.Application.DTOs;

namespace TPV.Application.Services;

public sealed record AbsorptionBranch(int Id, string Name, string? CostCenter, bool IsActive);

public sealed record AbsorptionExpenseDetail(PostSalesExpense Expense, int? BranchId, string? BranchName, string Disposition);

public sealed record PostSalesAbsorptionResult(PostSalesAbsorptionReportDto Report,
    IReadOnlyList<AbsorptionExpenseDetail> ExpenseDetails, IReadOnlyList<PostSalesExpenseClosing> Closings);

public static class PostSalesAbsorptionReport
{
    private const string Included = "Incluido";
    private static readonly AbsorptionExpenses Zero = new(0m, 0m, 0m, 0m);

    public static PostSalesAbsorptionResult Calculate(string month, int? branchId, IReadOnlyList<AbsorptionBranch> branches,
        GrossProfitReportDto grossProfit, PostSalesExpenseSource? source, IReadOnlySet<string> excludedAccounts,
        IReadOnlyList<string> excludedAccountPrefixes)
    {
        var globalIssues = new List<string>();
        if (source == null)
            globalIssues.Add("Falta el CSV del ERP con los gastos y cierres del mes.");

        var centers = branches.Where(branch => PostSalesExpenseCsv.Center(branch.CostCenter) != null)
            .ToLookup(branch => PostSalesExpenseCsv.Center(branch.CostCenter)!);
        var sourceRows = source?.Expenses ?? [];
        var closings = (source?.Closings ?? []).ToDictionary(closing => closing.CostCenter ?? "");
        var recordedCenters = sourceRows.Where(row => !row.IsError && !Excluded(row.Account, excludedAccounts, excludedAccountPrefixes))
            .Select(row => row.CostCenter)
            .Concat(closings.Values.Where(closing => closing.SalesComplete || closing.ServiceComplete ||
                closing.ExpensesComplete || closing.ControlTotal.HasValue).Select(closing => closing.CostCenter))
            .OfType<string>().ToHashSet(StringComparer.Ordinal);
        var mappingIssues = recordedCenters.Where(center => centers[center].Count() != 1).ToArray();
        if (!branchId.HasValue)
        {
            foreach (var center in mappingIssues)
                globalIssues.Add(centers[center].Any() ? $"El centro {center} corresponde a más de un punto."
                    : $"El centro {center} del CSV no corresponde a ningún punto de la empresa.");
        }

        var details = sourceRows.Select(row =>
        {
            var point = row.CostCenter == null || centers[row.CostCenter].Take(2).Count() != 1
                ? null : centers[row.CostCenter].First();
            var disposition = row.IsError ? "Documento marcado como error"
                : Excluded(row.Account, excludedAccounts, excludedAccountPrefixes) ? "Cuenta excluida"
                : point == null && row.CostCenter != null ? "Centro sin asignación única" : Included;
            return new AbsorptionExpenseDetail(row, point?.Id, point?.Name, disposition);
        }).ToArray();
        var byCenter = details.ToLookup(detail => detail.Expense.CostCenter ?? "");
        var grossByBranch = grossProfit.Points.ToDictionary(point => point.BranchId, point => point.Totals);
        var activity = grossProfit.Lines.Select(line => line.BranchId).ToHashSet();
        var results = new List<AbsorptionRow>();
        foreach (var branch in branches)
        {
            var center = PostSalesExpenseCsv.Center(branch.CostCenter);
            if (branchId.HasValue ? branch.Id != branchId
                : !(branch.IsActive || activity.Contains(branch.Id) || center != null && recordedCenters.Contains(center)))
                continue;

            var issues = new List<string>();
            var actualGrossProfit = grossByBranch.GetValueOrDefault(branch.Id)?.GrossProfit;
            var closing = center == null ? null : closings.GetValueOrDefault(center);
            var mapped = center != null && centers[center].Count() == 1;
            if (center == null) issues.Add("El punto no tiene centro de costo registrado.");
            else if (!mapped) issues.Add("El centro de costo está asignado a más de un punto.");
            else if (closing != null && closing.BranchId != branch.Id)
            {
                issues.Add("El ID del punto en el cierre no coincide con el centro de costo.");
                closing = null;
            }

            var salesComplete = mapped && closing?.SalesComplete == true;
            var serviceComplete = mapped && closing?.ServiceComplete == true;
            if (!salesComplete) issues.Add("Ventas sin cierre confirmado.");
            if (!serviceComplete) issues.Add("Servicio sin cierre confirmado.");
            if (!actualGrossProfit.HasValue) issues.Add("La utilidad bruta tiene documentos pendientes en el informe 6.4.");
            var centerRows = mapped ? byCenter[center!] : Enumerable.Empty<AbsorptionExpenseDetail>();
            var expensesComplete = mapped && VerifyClosing(closing, centerRows);
            if (mapped && !expensesComplete) issues.Add(ClosingIssue(closing));
            var expenses = mapped && (closing != null || centerRows.Any()) ? SumExpenses(centerRows) : null;
            results.Add(CreateRow(branch.Id, branch.Name, branch.CostCenter, actualGrossProfit, expenses,
                salesComplete, serviceComplete, expensesComplete, issues));
        }

        var centralRows = byCenter[""];
        var centralClosing = closings.GetValueOrDefault("");
        var centralExpenses = !branchId.HasValue && (centralClosing != null || centralRows.Any())
            ? SumExpenses(centralRows) : null;
        AbsorptionRow? consolidated = null;
        if (!branchId.HasValue)
        {
            var centralComplete = VerifyClosing(centralClosing, centralRows);
            if (!centralComplete)
                globalIssues.Add("Gastos sin centro. " + ClosingIssue(centralClosing));
            if (results.Count == 0) globalIssues.Add("El período no tiene puntos con cobertura o actividad registrada.");
            var hasPoints = results.Count > 0;
            var salesComplete = hasPoints && results.All(row => row.SalesComplete);
            var serviceComplete = hasPoints && results.All(row => row.ServiceComplete);
            var expensesComplete = hasPoints && centralComplete && mappingIssues.Length == 0 &&
                results.All(row => row.ExpensesComplete);
            var consolidatedExpenses = results.Any(row => row.Expenses != null) || centralExpenses != null
                ? SumExpenses(results.Select(row => row.Expenses ?? Zero).Append(centralExpenses ?? Zero)) : null;
            var consolidatedIssues = globalIssues.ToList();
            if (results.Any(row => row.Issues.Count > 0))
                consolidatedIssues.Add("Revise las incidencias de los puntos para completar el consolidado.");
            consolidated = CreateRow(null, "Consolidado", null, hasPoints ? grossProfit.Totals.GrossProfit : null,
                consolidatedExpenses, salesComplete, serviceComplete, expensesComplete, consolidatedIssues);
        }

        var scopedDetails = branchId.HasValue ? details.Where(line => line.BranchId == branchId).ToArray() : details;
        var scopedClosings = source?.Closings.Where(closing => !branchId.HasValue || closing.BranchId == branchId).ToArray() ?? [];
        var report = new PostSalesAbsorptionReportDto(month, consolidated, results, centralExpenses,
            globalIssues.Count + results.Sum(row => row.Issues.Count), globalIssues, scopedDetails.Length,
            scopedDetails.Count(line => line.Disposition is "Documento marcado como error" or "Cuenta excluida"));
        return new PostSalesAbsorptionResult(report, scopedDetails, scopedClosings);
    }

    private static bool VerifyClosing(PostSalesExpenseClosing? closing, IEnumerable<AbsorptionExpenseDetail> rows) =>
        closing?.ExpensesComplete == true && closing.ControlTotal.HasValue &&
        rows.Where(row => !row.Expense.IsError).Sum(row => row.Expense.Amount) == closing.ControlTotal.Value;

    private static string ClosingIssue(PostSalesExpenseClosing? closing) => closing?.ExpensesComplete == true
        ? "El total de las filas aplicadas no coincide con el total de control del ERP." : "Gastos sin cierre confirmado.";

    private static bool Excluded(string account, IReadOnlySet<string> excludedAccounts, IReadOnlyList<string> prefixes) =>
        excludedAccounts.Contains(account) || prefixes.Any(prefix => account.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    private static AbsorptionExpenses SumExpenses(IEnumerable<AbsorptionExpenseDetail> details)
    {
        var byArea = details.Where(detail => detail.Disposition == Included).ToLookup(detail => detail.Expense.Area);
        return new AbsorptionExpenses(byArea[AbsorptionExpenseArea.AfterSales].Sum(row => row.Expense.Amount),
            byArea[AbsorptionExpenseArea.Sales].Sum(row => row.Expense.Amount),
            byArea[AbsorptionExpenseArea.Administration].Sum(row => row.Expense.Amount),
            byArea[AbsorptionExpenseArea.Collections].Sum(row => row.Expense.Amount));
    }

    private static AbsorptionExpenses SumExpenses(IEnumerable<AbsorptionExpenses> expenses)
    {
        var values = expenses.ToArray();
        return new AbsorptionExpenses(values.Sum(row => row.AfterSales), values.Sum(row => row.Sales),
            values.Sum(row => row.Administration), values.Sum(row => row.Collections));
    }

    private static AbsorptionRow CreateRow(int? branchId, string name, string? center, decimal? grossProfit,
        AbsorptionExpenses? expenses, bool salesComplete, bool serviceComplete, bool expensesComplete, IReadOnlyList<string> issues)
    {
        var eligible = salesComplete && serviceComplete && expensesComplete && grossProfit.HasValue && expenses != null;
        var phase1 = eligible ? Rate(grossProfit!.Value, expenses!.AfterSales) : null;
        var phase2 = eligible ? Rate(grossProfit!.Value, expenses!.AfterSales + expenses.Sales) : null;
        var phase3 = eligible ? Rate(grossProfit!.Value, expenses!.Total) : null;
        return new AbsorptionRow(branchId, name, center, grossProfit, expenses, phase1, phase2, phase3,
            salesComplete, serviceComplete, expensesComplete, issues);
    }

    private static decimal? Rate(decimal numerator, decimal denominator) =>
        denominator > 0m ? numerator / denominator * 100m : null;
}
