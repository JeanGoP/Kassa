using System.Globalization;
using System.Text;
using TPV.Application.DTOs;

namespace TPV.Application.Services;

public sealed record GrossProfitSaleFact(string Source, DateTime Date, int BranchId, int DocumentId,
    string DocumentNumber, int? OrderId, string? OrderNumber, string Reference, string Classification,
    decimal Subtotal, decimal Tax, decimal UnitCost, decimal TotalCost, bool RequiresCost, bool ReversesSale,
    bool HasReliableTax, int? ProductBrandId = null, int? VehicleBrandId = null);

public sealed record GrossProfitFactoryReview(int OrderId, string OrderNumber, int BranchId, int? BrandId,
    int? ModelId, string? FuelSystem, int? ReviewMileage, DateOnly ServiceDate, string? Issue = null);

public sealed record GrossProfitReviewTariff(int BrandId, int? ModelId, string? FuelSystem, int ReviewMileage,
    DateOnly From, DateOnly? Until, decimal Amount);

public sealed record GrossProfitReviewRecognition(int OrderId, int ReviewMileage, DateOnly RecognizedOn);

public static class GrossProfitReport
{
    private const string CustomerLabor = "MANO_DE_OBRA";
    private const string FactoryLabor = "MO_FABRICA";
    private const string Unclassified = "SIN_CLASIFICAR";
    private const string Excluded = "FUERA_POSVENTA";
    private const string Motorcycles = "MOTOS";

    private static readonly (string Code, string Label)[] Merchandise =
    [
        ("REPUESTOS", "Repuestos"), ("LUBRICANTES", "Lubricantes"), ("ACCESORIOS", "Accesorios"), ("INSUMOS", "Insumos")
    ];

    private static readonly IReadOnlyDictionary<string, string> CategoryCodes = new Dictionary<string, string>
    {
        ["REPUESTO"] = "REPUESTOS", ["REPUESTOS"] = "REPUESTOS",
        ["LUBRICANTE"] = "LUBRICANTES", ["LUBRICANTES"] = "LUBRICANTES",
        ["ACCESORIO"] = "ACCESORIOS", ["ACCESORIOS"] = "ACCESORIOS",
        ["INSUMO"] = "INSUMOS", ["INSUMOS"] = "INSUMOS",
        ["MANO DE OBRA"] = CustomerLabor, ["MANO OBRA"] = CustomerLabor,
        ["MOTO"] = Motorcycles, ["MOTOS"] = Motorcycles,
        ["MOTOCICLETA"] = Motorcycles, ["MOTOCICLETAS"] = Motorcycles,
        ["FUERA POSVENTA"] = Excluded
    };

    public static GrossProfitReportDto Calculate(DateOnly start, DateOnly end,
        IReadOnlyList<TechnicianPerformanceOption> points, IEnumerable<GrossProfitSaleFact> sales,
        IEnumerable<GrossProfitFactoryReview> reviews, IReadOnlyDictionary<string, string> classificationMap,
        IReadOnlyList<GrossProfitReviewTariff> tariffs, IReadOnlyList<GrossProfitReviewRecognition> recognitions, int? brandId = null)
    {
        var names = points.ToDictionary(point => point.Id, point => point.Name);
        var overrides = new Dictionary<string, string>();
        foreach (var (path, code) in classificationMap)
        {
            if (CategoryCodes.TryGetValue(Normalize(code), out var category))
                overrides.TryAdd(NormalizePath(path), category);
        }

        var salesLines = sales.Where(sale => names.ContainsKey(sale.BranchId))
            .Select(sale => SaleLine(sale, names[sale.BranchId], overrides, brandId));
        var recognizedReviews = recognitions.ToLookup(recognition => (recognition.OrderId, recognition.ReviewMileage));
        var tariffsByStop = tariffs.ToLookup(tariff => (tariff.BrandId, tariff.ReviewMileage));
        var factoryLines = reviews.Where(review => names.ContainsKey(review.BranchId)).Select(review =>
            FactoryLine(review, names[review.BranchId], start, end,
                recognizedReviews[(review.OrderId, review.ReviewMileage.GetValueOrDefault())],
                tariffsByStop[(review.BrandId.GetValueOrDefault(), review.ReviewMileage.GetValueOrDefault())]));

        var lines = salesLines.Concat(factoryLines).OfType<ClassifiedLine>()
            .OrderByDescending(line => line.Line.Date).ThenByDescending(line => line.Line.DocumentId)
            .ThenBy(line => line.Line.Reference).ToArray();
        var byPoint = lines.ToLookup(line => line.Line.BranchId);
        var totals = Summarize(lines);
        var resultByPoint = points.Select(point =>
        {
            var (totalsForPoint, streamsForPoint) = Summarize(byPoint[point.Id]);
            return new GrossProfitPoint(point.Id, point.Name, totalsForPoint, streamsForPoint);
        }).ToArray();

        return new GrossProfitReportDto(start, end, resultByPoint, totals.Totals, totals.Streams,
            lines.Select(line => line.Line).ToArray(), lines.Length);
    }

    public static bool IsLabor(string? classification, string? sku) =>
        Normalize(sku) is "MANO OBRA" or "MANO DE OBRA" ||
        CategoryCodes.GetValueOrDefault(NormalizeSegments(classification).LastOrDefault() ?? "") == CustomerLabor;

    private static ClassifiedLine? SaleLine(GrossProfitSaleFact sale, string branchName,
        IReadOnlyDictionary<string, string> overrides, int? brandId)
    {
        var segments = NormalizeSegments(sale.Classification);
        var code = IsLabor(sale.Classification, sale.Reference)
            ? CustomerLabor
            : overrides.GetValueOrDefault(string.Join("/", segments)) ??
                segments.Reverse().Select(segment => CategoryCodes.GetValueOrDefault(segment))
                    .FirstOrDefault(category => category != null) ?? Unclassified;
        if (code is Motorcycles or Excluded) return null;
        var lineBrand = code == CustomerLabor && sale.OrderId.HasValue ? sale.VehicleBrandId : sale.ProductBrandId;
        if (brandId.HasValue && lineBrand != brandId) return null;

        var isMerchandise = code != CustomerLabor && code != Unclassified;
        var needsCost = isMerchandise && sale.RequiresCost;
        var hasCost = sale.UnitCost > 0m || sale.TotalCost > 0m;
        var cost = needsCost ? (hasCost ? sale.TotalCost * (sale.ReversesSale ? -1m : 1m) : (decimal?)null)
            : isMerchandise ? 0m : (decimal?)null;
        decimal? net = sale.HasReliableTax ? (sale.Subtotal - sale.Tax) * (sale.ReversesSale ? -1m : 1m) : null;

        var issues = new List<string>();
        if (code == Unclassified) issues.Add("Clasificación sin corriente de posventa");
        if (needsCost && !hasCost) issues.Add("Costo histórico sin respaldo");
        if (!sale.HasReliableTax) issues.Add("Base sin impuestos sin verificar");
        return new ClassifiedLine(code, new GrossProfitLine(sale.Source, sale.Date, sale.BranchId, branchName,
            sale.DocumentId, sale.DocumentNumber, sale.OrderId, sale.OrderNumber, sale.Reference,
            sale.Classification, Label(code), net, cost, issues.Count == 0 ? null : string.Join(". ", issues)));
    }

    private static ClassifiedLine? FactoryLine(GrossProfitFactoryReview review, string branchName, DateOnly start,
        DateOnly end, IEnumerable<GrossProfitReviewRecognition> recognitions, IEnumerable<GrossProfitReviewTariff> tariffs)
    {
        var confirmations = recognitions.ToArray();
        var validRecognition = confirmations.Length == 1 && confirmations[0].RecognizedOn >= review.ServiceDate;
        var date = validRecognition ? confirmations[0].RecognizedOn : review.ServiceDate;
        if (!validRecognition && (date < start || date > end))
        {
            var affectedDates = confirmations.Where(record => record.RecognizedOn >= start && record.RecognizedOn <= end)
                .Select(record => (DateOnly?)record.RecognizedOn);
            date = affectedDates.Min() ?? date;
        }
        if (date < start || date > end) return null;

        var matching = tariffs.Where(tariff =>
            tariff.From <= review.ServiceDate && (!tariff.Until.HasValue || tariff.Until.Value >= review.ServiceDate) &&
            (!tariff.ModelId.HasValue || tariff.ModelId == review.ModelId) &&
            (string.IsNullOrWhiteSpace(tariff.FuelSystem) || Normalize(tariff.FuelSystem) == Normalize(review.FuelSystem)))
            .ToArray();
        var issue = review.Issue;
        if (issue == null)
        {
            if (review.ReviewMileage == null) issue = "Falta la parada en la línea de trabajo";
            else if (review.BrandId == null) issue = "Falta la marca formal para consultar la tarifa";
            else if (!validRecognition) issue = confirmations.Length == 0 ? "Reconocimiento de fábrica pendiente"
                : "Fecha de reconocimiento inválida o duplicada";
            else if (matching.Length == 0) issue = "Sin tarifa vigente para la revisión";
            else if (matching.Length > 1) issue = "Hay más de una tarifa vigente para la revisión";
        }

        var reference = review.ReviewMileage.HasValue
            ? $"Revisión {review.ReviewMileage.Value.ToString("N0", CultureInfo.GetCultureInfo("es-CO"))} km"
            : "Revisión sin parada";
        return new ClassifiedLine(FactoryLabor, new GrossProfitLine("Revisión de fábrica", date.ToDateTime(TimeOnly.MinValue),
            review.BranchId, branchName, review.OrderId, review.OrderNumber, review.OrderId, review.OrderNumber, reference,
            "REVISIÓN DE FÁBRICA", Label(FactoryLabor), issue == null ? matching[0].Amount : null, null, issue));
    }

    private static (GrossProfitTotals Totals, GrossProfitStream[] Streams) Summarize(IEnumerable<ClassifiedLine> lines)
    {
        var lookup = lines.ToLookup(line => line.Code, line => line.Line);
        var streams = Merchandise.Select(item =>
        {
            var current = lookup[item.Code];
            var income = current.Sum(line => line.NetAmount ?? 0m);
            var cost = current.Sum(line => line.Cost ?? 0m);
            var issues = current.Count(line => line.Issue != null);
            decimal? profit = issues == 0 ? income - cost : null;
            return new GrossProfitStream(item.Code, item.Label, income, cost, profit,
                profit.HasValue && income > 0 ? decimal.Round(profit.Value / income * 100m, 2) : null, issues);
        }).ToArray();
        var unclassified = lookup[Unclassified].Count();
        var merchandiseIssues = unclassified + streams.Sum(stream => stream.Issues);
        var customer = lookup[CustomerLabor];
        var factory = lookup[FactoryLabor];
        var customerIssues = customer.Count(line => line.Issue != null);
        var factoryIssues = factory.Count(line => line.Issue != null);
        decimal? merchandiseProfit = merchandiseIssues == 0 ? streams.Sum(stream => stream.Profit!.Value) : null;
        decimal? customerLabor = customerIssues == 0 ? customer.Sum(line => line.NetAmount ?? 0m) : null;
        var valuedFactoryLabor = factory.Sum(line => line.NetAmount ?? 0m);
        decimal? factoryLabor = factoryIssues == 0 ? valuedFactoryLabor : null;
        var totalLabor = customerLabor + factoryLabor;

        return (new GrossProfitTotals(streams.Sum(stream => stream.NetSales), streams.Sum(stream => stream.Cost),
            merchandiseProfit, customerLabor, valuedFactoryLabor, factoryLabor, totalLabor,
            merchandiseProfit + totalLabor, merchandiseIssues + customerIssues + factoryIssues), streams);
    }

    private static string Label(string code) => code switch
    {
        CustomerLabor => "Mano de obra cliente",
        FactoryLabor => "Mano de obra fábrica",
        Unclassified => "Sin clasificar",
        _ => Merchandise.First(item => item.Code == code).Label
    };

    private static string NormalizePath(string? value) => string.Join("/", NormalizeSegments(value));

    private static string[] NormalizeSegments(string? value) => (value ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries)
        .Select(Normalize).Where(segment => segment.Length > 0).ToArray();

    private static string Normalize(string? value)
    {
        var letters = (value ?? "").Replace('_', ' ').Replace('-', ' ').Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark).ToArray();
        return string.Join(" ", new string(letters).Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    }

    private sealed record ClassifiedLine(string Code, GrossProfitLine Line);
}
