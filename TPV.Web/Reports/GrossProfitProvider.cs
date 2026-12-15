using System.Globalization;
using TPV.Application.DTOs;
using TPV.Application.Services;
using TPV.Infrastructure.Persistence;

namespace TPV.Web.Reports;

internal static class GrossProfitProvider
{
    public static async Task<GrossProfitReportDto> LoadAsync(ApplicationDbContext db, IConfiguration configuration,
        WorkshopReportScope scope, GrossProfitQuery filters, CancellationToken cancellationToken)
    {
        var (classifications, tariffs, recognitions) = ReadSettings(configuration, scope.TenantId);
        var orders = GrossProfitQueries.FilteredOrders(db, scope, filters);
        var sales = await GrossProfitQueries.SalesAsync(db, scope, filters, orders, cancellationToken);
        var reviews = await GrossProfitQueries.FactoryReviewsAsync(db, filters, orders, recognitions, cancellationToken);
        var points = scope.Points.Where(point => !scope.BranchId.HasValue || point.Id == scope.BranchId).ToArray();
        return GrossProfitReport.Calculate(filters.Start, filters.End, points, sales, reviews,
            classifications, tariffs, recognitions, filters.BrandId);
    }

    private static (Dictionary<string, string>, GrossProfitReviewTariff[], GrossProfitReviewRecognition[]) ReadSettings(IConfiguration configuration, int tenantId)
    {
        var section = configuration.GetSection($"Reports:GrossProfit:{tenantId}");
        var classifications = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in section.GetSection("Classifications").GetChildren())
        {
            if (entry["Path"] is { Length: > 0 } path && entry["Stream"] is { Length: > 0 } stream)
                classifications.TryAdd(path, stream);
        }

        var tariffs = new List<GrossProfitReviewTariff>();
        foreach (var entry in section.GetSection("ReviewTariffs").GetChildren())
        {
            var brandId = PositiveInt(entry["BrandId"]);
            var modelId = PositiveInt(entry["ModelId"]);
            var stop = PositiveInt(entry["ReviewMileage"]);
            var from = ParseDay(entry["From"]);
            var until = ParseDay(entry["Until"]);
            if (!brandId.HasValue || !stop.HasValue || !from.HasValue ||
                (!string.IsNullOrWhiteSpace(entry["ModelId"]) && !modelId.HasValue) ||
                (!string.IsNullOrWhiteSpace(entry["Until"]) && !until.HasValue) || until < from ||
                !decimal.TryParse(entry["Amount"], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
                amount < 0m || amount > 999_999_999m)
                continue;
            tariffs.Add(new GrossProfitReviewTariff(brandId.Value, modelId, entry["FuelSystem"], stop.Value, from.Value, until, amount));
        }

        var recognitions = new List<GrossProfitReviewRecognition>();
        foreach (var entry in section.GetSection("ReviewRecognitions").GetChildren())
        {
            var orderId = PositiveInt(entry["OrderId"]);
            var stop = PositiveInt(entry["ReviewMileage"]);
            var date = ParseDay(entry["RecognizedOn"]);
            if (orderId.HasValue && stop.HasValue && date.HasValue)
                recognitions.Add(new GrossProfitReviewRecognition(orderId.Value, stop.Value, date.Value));
        }
        return (classifications, tariffs.ToArray(), recognitions.ToArray());
    }

    private static int? PositiveInt(string? value) => int.TryParse(value, CultureInfo.InvariantCulture, out var number) && number > 0
        ? number : null;

    private static DateOnly? ParseDay(string? value) => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
        DateTimeStyles.None, out var date) ? date : null;
}
