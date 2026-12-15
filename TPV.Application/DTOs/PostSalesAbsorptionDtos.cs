namespace TPV.Application.DTOs;

public sealed class PostSalesAbsorptionRequest
{
    public string? Month { get; set; }
    public int? BranchId { get; set; }
    public string? ExpenseCsv { get; set; }
    public bool Export { get; set; }
}

public sealed record AbsorptionPoint(int Id, string Name, string? CostCenter);

public sealed record AbsorptionExpenses(decimal AfterSales, decimal Sales, decimal Administration, decimal Collections)
{
    public decimal Total => AfterSales + Sales + Administration + Collections;
}

public sealed record AbsorptionRow(int? BranchId, string BranchName, string? CostCenter, decimal? GrossProfit,
    AbsorptionExpenses? Expenses, decimal? Phase1Percent, decimal? Phase2Percent, decimal? Phase3Percent,
    bool SalesComplete, bool ServiceComplete, bool ExpensesComplete, IReadOnlyList<string> Issues);

public sealed record PostSalesAbsorptionReportDto(string Month, AbsorptionRow? Consolidated, IReadOnlyList<AbsorptionRow> Points,
    AbsorptionExpenses? CentralExpenses, int IssueCount, IReadOnlyList<string> Issues, int ExpenseLineCount, int ExcludedLineCount);
