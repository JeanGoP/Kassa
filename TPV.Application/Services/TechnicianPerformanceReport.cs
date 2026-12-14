using TPV.Application.DTOs;

namespace TPV.Application.Services;

public static class TechnicianPerformanceReport
{
    public const int MaxPeriodDays = 93;
    public const string UnspecifiedBrand = "Sin marca";

    public static (DateTimeOffset From, DateTimeOffset Until) Period(DateOnly start, DateOnly end) => (
        TimeZoneInfo.ConvertTimeToUtc(start.ToDateTime(TimeOnly.MinValue), WorkshopOperationalReport.TimeZone),
        TimeZoneInfo.ConvertTimeToUtc(end.AddDays(1).ToDateTime(TimeOnly.MinValue), WorkshopOperationalReport.TimeZone));

    public static string NormalizeBrand(string? brand) => string.IsNullOrWhiteSpace(brand) ? UnspecifiedBrand : brand.Trim();

    public static TechnicianPerformanceReportDto Calculate(DateOnly start, DateOnly end, int? branchId,
        int? technicianId, string? brand, decimal minimum, decimal maximum,
        IEnumerable<TechnicianPerformanceAvailability> availability, IEnumerable<TechnicianPerformanceWork> works,
        IEnumerable<TechnicianPerformanceSession> sessions)
    {
        var (from, until) = Period(start, end);
        bool InScope(int point, int? technician) => (!branchId.HasValue || branchId == point) &&
            (!technicianId.HasValue || technicianId == technician);
        bool MatchesBrand(string? value) => brand == null ||
            StringComparer.OrdinalIgnoreCase.Equals(NormalizeBrand(value), brand);

        var hours = new Dictionary<(int BranchId, int TechnicianId), RecordedHours>();
        foreach (var entry in availability.Where(row => InScope(row.BranchId, row.TechnicianId)))
        {
            var row = Row(entry.BranchId, entry.BranchName, entry.TechnicianId, entry.TechnicianName);
            row.ScheduledHours += entry.ScheduledMinutes / 60m;
            row.AvailableHours += entry.AvailableMinutes / 60m;
        }

        foreach (var session in sessions.Where(row => InScope(row.BranchId, row.TechnicianId) && MatchesBrand(row.Brand)))
        {
            if (session.EndedAt is not DateTimeOffset endAt) continue;
            var left = session.StartedAt > from ? session.StartedAt : from;
            var right = endAt < until ? endAt : until;
            if (right > left)
                Row(session.BranchId, session.BranchName, session.TechnicianId, session.TechnicianName).WorkedHours +=
                    (decimal)(right - left).Ticks / TimeSpan.TicksPerHour;
        }

        var completedWithoutDate = 0;
        var completedWithoutTechnician = 0;
        foreach (var work in works.Where(row => InScope(row.BranchId, row.TechnicianId) && MatchesBrand(row.Brand)))
        {
            if (!work.CompletedAt.HasValue)
            {
                completedWithoutDate++;
                continue;
            }
            if (work.CompletedAt < from || work.CompletedAt >= until) continue;
            if (work.TechnicianId is not int id || id <= 0)
            {
                completedWithoutTechnician++;
                continue;
            }

            var row = Row(work.BranchId, work.BranchName, id, work.TechnicianName);
            if (work.StandardHours > 0) row.BilledHours += work.StandardHours.Value;
            else row.CompletedWithoutStandard++;
            if (work.ManualHours > 0)
                row.ManualWorkedHours += work.ManualHours.Value;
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
            totals.Metrics(), rows, completedWithoutDate, completedWithoutTechnician);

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

        private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
