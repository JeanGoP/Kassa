namespace TPV.Application.DTOs;

public sealed class GrossProfitQuery
{
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public int? BranchId { get; set; }
    public int? BrandId { get; set; }
    public int? ModelId { get; set; }
    public int? TechnicianId { get; set; }
    public string? OrderType { get; set; }
    public bool Export { get; set; }
}

public sealed record GrossProfitModelOption(int Id, string Name, int BrandId);

public sealed record GrossProfitOptions(IReadOnlyList<TechnicianPerformanceOption> Points,
    IReadOnlyList<TechnicianPerformanceOption> Brands, IReadOnlyList<GrossProfitModelOption> Models,
    IReadOnlyList<TechnicianPerformanceOption> Technicians, IReadOnlyList<string> OrderTypes);

public sealed record GrossProfitLine(string Source, DateTime Date, int BranchId, string BranchName,
    int DocumentId, string DocumentNumber, int? OrderId, string? OrderNumber, string Reference,
    string Classification, string Stream, decimal? NetAmount, decimal? Cost, string? Issue);

public sealed record GrossProfitTotals(decimal NetMerchandiseSales, decimal MerchandiseCost,
    decimal? MerchandiseProfit, decimal? CustomerLabor, decimal ValuedFactoryLabor, decimal? FactoryLabor,
    decimal? TotalLabor, decimal? GrossProfit, int DataIssues);

public sealed record GrossProfitStream(string Code, string Label, decimal NetSales, decimal Cost,
    decimal? Profit, decimal? MarginPercent, int Issues);

public sealed record GrossProfitPoint(int BranchId, string BranchName, GrossProfitTotals Totals,
    IReadOnlyList<GrossProfitStream> Streams);

public sealed record GrossProfitReportDto(DateOnly Start, DateOnly End, IReadOnlyList<GrossProfitPoint> Points,
    GrossProfitTotals Totals, IReadOnlyList<GrossProfitStream> Streams, IReadOnlyList<GrossProfitLine> Lines, int LineCount);
