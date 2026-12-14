using TPV.Application.DTOs;

namespace TPV.Application.Services;

public static class TechnicianPerformanceReport
{
    public const int MaxPeriodDays = 93;
    public const string UnspecifiedBrand = "Sin marca";
    public const string UnspecifiedModel = "Sin modelo";
    public const string UnspecifiedOrderType = "SIN_TIPO";

    public static (DateTimeOffset From, DateTimeOffset Until) Period(DateOnly start, DateOnly end) => (
        TimeZoneInfo.ConvertTimeToUtc(start.ToDateTime(TimeOnly.MinValue), WorkshopOperationalReport.TimeZone),
        TimeZoneInfo.ConvertTimeToUtc(end.AddDays(1).ToDateTime(TimeOnly.MinValue), WorkshopOperationalReport.TimeZone));

    public static string NormalizeBrand(string? brand) => string.IsNullOrWhiteSpace(brand) ? UnspecifiedBrand : brand.Trim();
    public static string NormalizeModel(string? model) => string.IsNullOrWhiteSpace(model) ? UnspecifiedModel : model.Trim();
    public static string NormalizeOrderType(string? orderType) =>
        string.IsNullOrWhiteSpace(orderType) ? UnspecifiedOrderType : orderType.Trim().ToUpperInvariant();

    public static TechnicianPerformanceReportDto Calculate(DateOnly start, DateOnly end, int? branchId,
        int? technicianId, string? brand, decimal minimum, decimal maximum,
        IEnumerable<TechnicianPerformanceAvailability> availability, IEnumerable<TechnicianPerformanceWork> works,
        IEnumerable<TechnicianPerformanceSession> sessions, string? model = null, string? orderType = null)
    {
        var (from, until) = Period(start, end);
        bool InScope(int point, int? technician) => (!branchId.HasValue || branchId == point) &&
            (!technicianId.HasValue || technicianId == technician);
        bool MatchesOrder(string? orderBrand, TechnicianPerformanceOrderInfo? order) =>
            Matches(NormalizeBrand(orderBrand), brand) && Matches(NormalizeModel(order?.Model), model) &&
            Matches(NormalizeOrderType(order?.OrderType), orderType);

        var hours = new Dictionary<(int BranchId, int TechnicianId), RecordedHours>();
        var details = new Dictionary<(int OrderId, int? TechnicianId), RecordedOrder>();
        foreach (var entry in availability.Where(row => InScope(row.BranchId, row.TechnicianId)))
        {
            var row = Row(entry.BranchId, entry.BranchName, entry.TechnicianId, entry.TechnicianName);
            row.ScheduledHours += entry.ScheduledMinutes / 60m;
            row.AvailableHours += entry.AvailableMinutes / 60m;
        }

        foreach (var session in sessions.Where(row => InScope(row.BranchId, row.TechnicianId) && MatchesOrder(row.Brand, row.Order)))
        {
            if (session.EndedAt is not DateTimeOffset endAt) continue;
            var left = session.StartedAt > from ? session.StartedAt : from;
            var right = endAt < until ? endAt : until;
            if (right <= left) continue;
            var workedHours = (decimal)(right - left).Ticks / TimeSpan.TicksPerHour;
            Row(session.BranchId, session.BranchName, session.TechnicianId, session.TechnicianName).WorkedHours += workedHours;
            if (session.Order != null)
                Detail(session.Order, session.BranchId, session.BranchName, session.TechnicianId, session.TechnicianName, session.Brand)
                    .Hours.WorkedHours += workedHours;
        }

        var completedWithoutDate = 0;
        var completedWithoutTechnician = 0;
        foreach (var work in works.Where(row => InScope(row.BranchId, row.TechnicianId) && MatchesOrder(row.Brand, row.Order)))
        {
            if (work.CompletedAt.HasValue && (work.CompletedAt < from || work.CompletedAt >= until)) continue;
            var id = work.TechnicianId > 0 ? work.TechnicianId : null;
            var detail = work.Order == null ? null : Detail(work.Order, work.BranchId, work.BranchName, id, work.TechnicianName, work.Brand);
            if (!work.CompletedAt.HasValue)
            {
                completedWithoutDate++;
                if (detail != null) detail.CompletedWithoutDate++;
                continue;
            }
            if (!id.HasValue)
            {
                completedWithoutTechnician++;
                if (detail != null) detail.CompletedWithoutTechnician++;
                continue;
            }

            Row(work.BranchId, work.BranchName, id.Value, work.TechnicianName).RecordCompletion(work);
            detail?.Hours.RecordCompletion(work);
        }

        var totals = new RecordedHours(string.Empty, string.Empty);
        var rows = hours.OrderBy(entry => entry.Value.BranchName).ThenBy(entry => entry.Key.BranchId)
            .ThenBy(entry => entry.Value.TechnicianName).ThenBy(entry => entry.Key.TechnicianId)
            .Select(entry =>
            {
                totals.Add(entry.Value);
                return new TechnicianPerformanceRow(entry.Key.BranchId, entry.Value.BranchName, entry.Key.TechnicianId,
                    entry.Value.TechnicianName, brand, entry.Value.Metrics());
            }).ToArray();
        return new TechnicianPerformanceReportDto(start, end, branchId, technicianId, brand, minimum, maximum,
            totals.Metrics(), rows, completedWithoutDate, completedWithoutTechnician)
        {
            Model = model,
            OrderType = orderType,
            Orders = details.Values.OrderBy(row => row.Hours.BranchName).ThenBy(row => row.Order.Number)
                .ThenBy(row => row.Order.Id).ThenBy(row => row.Hours.TechnicianName).ThenBy(row => row.TechnicianId)
                .Select(row => row.ToDto()).ToArray(),
        };

        RecordedHours Row(int point, string pointName, int technician, string? name)
        {
            var key = (point, technician);
            if (!hours.TryGetValue(key, out var row))
            {
                row = new RecordedHours(pointName, string.IsNullOrWhiteSpace(name) ? $"Técnico #{technician}" : name);
                hours.Add(key, row);
            }
            return row;
        }

        RecordedOrder Detail(TechnicianPerformanceOrderInfo order, int point, string pointName, int? technician,
            string? name, string? orderBrand)
        {
            var key = (order.Id, technician);
            if (!details.TryGetValue(key, out var detail))
            {
                var displayName = !string.IsNullOrWhiteSpace(name) ? name :
                    technician.HasValue ? $"Técnico #{technician}" : "Sin técnico";
                detail = new RecordedOrder(order, point, technician, NormalizeBrand(orderBrand),
                    new RecordedHours(pointName, displayName));
                details.Add(key, detail);
            }
            return detail;
        }
    }

    private static bool Matches(string value, string? filter) =>
        string.IsNullOrWhiteSpace(filter) || StringComparer.OrdinalIgnoreCase.Equals(value, filter.Trim());

    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private sealed record RecordedOrder(TechnicianPerformanceOrderInfo Order, int BranchId, int? TechnicianId,
        string Brand, RecordedHours Hours)
    {
        public int CompletedWithoutDate { get; set; }
        public int CompletedWithoutTechnician { get; set; }

        public TechnicianPerformanceOrderRow ToDto() => new(Order.Id, Order.Number, BranchId, Hours.BranchName,
            TechnicianId, Hours.TechnicianName, Brand, NormalizeModel(Order.Model), NormalizeOrderType(Order.OrderType),
            Round(Hours.WorkedHours), Round(Hours.BilledHours), Round(Hours.ManualWorkedHours), Hours.CompletedWithoutStandard,
            CompletedWithoutDate, CompletedWithoutTechnician);
    }

    private sealed class RecordedHours(string branchName, string technicianName)
    {
        public string BranchName { get; } = branchName;
        public string TechnicianName { get; } = technicianName;
        public decimal ScheduledHours { get; set; }
        public decimal AvailableHours { get; set; }
        public decimal WorkedHours { get; set; }
        public decimal BilledHours { get; set; }
        public decimal ManualWorkedHours { get; set; }
        public int CompletedWithoutStandard { get; set; }

        public void RecordCompletion(TechnicianPerformanceWork work)
        {
            if (work.StandardHours > 0) BilledHours += work.StandardHours.Value;
            else CompletedWithoutStandard++;
            if (work.ManualHours > 0) ManualWorkedHours += work.ManualHours.Value;
        }

        public void Add(RecordedHours row)
        {
            ScheduledHours += row.ScheduledHours;
            AvailableHours += row.AvailableHours;
            WorkedHours += row.WorkedHours;
            BilledHours += row.BilledHours;
            ManualWorkedHours += row.ManualWorkedHours;
            CompletedWithoutStandard += row.CompletedWithoutStandard;
        }

        public TechnicianPerformanceMetrics Metrics() => new(
            Round(ScheduledHours), Round(AvailableHours), Round(WorkedHours), Round(BilledHours),
            Percent(WorkedHours, AvailableHours),
            CompletedWithoutStandard == 0 ? Percent(BilledHours, WorkedHours) : null,
            CompletedWithoutStandard == 0 ? Percent(BilledHours, AvailableHours) : null,
            CompletedWithoutStandard, Round(ManualWorkedHours));

        private static decimal? Percent(decimal numerator, decimal denominator) =>
            denominator > 0 ? Round(100m * numerator / denominator) : null;

    }
}
