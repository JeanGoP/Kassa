using TPV.Domain.Entities;

namespace TPV.Application.Services;

public record TechnicianAvailabilityMinutes(int ScheduledMinutes, int AbsenceMinutes, int AvailableMinutes);

public static class TechnicianAvailabilityCalculator
{
    private readonly record struct Interval(DateTime Start, DateTime End)
    {
        public long Ticks => (End - Start).Ticks;
    }

    public static IReadOnlyDictionary<int, TechnicianAvailabilityMinutes> Calculate(DateOnly from, DateOnly to,
        IEnumerable<TechnicianShift> shifts, IEnumerable<TechnicianAbsence> absences)
    {
        if (to < from) throw new ArgumentException("La fecha final debe ser igual o posterior a la inicial.", nameof(to));
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to == DateOnly.MaxValue ? DateTime.MaxValue : to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var absenceGroups = absences.Where(a => a.IsActive && a.StartsAt < end && a.EndsAt > start)
            .ToLookup(a => (a.TenantId, a.BranchId, a.TechnicianId));
        var result = new Dictionary<int, TechnicianAvailabilityMinutes>();

        foreach (var group in shifts.Where(s => s.IsActive && s.StartsAt < end && s.EndsAt > start)
            .GroupBy(s => (s.TenantId, s.BranchId, s.TechnicianId)))
        {
            var scheduled = Merge(group.Select(s => new Interval(s.StartsAt, s.EndsAt)), start, end);
            var absent = Merge(absenceGroups[group.Key].Select(a => new Interval(a.StartsAt, a.EndsAt)), start, end);
            var scheduledMinutes = checked((int)(scheduled.Sum(s => s.Ticks) / TimeSpan.TicksPerMinute));
            var absenceMinutes = checked((int)(OverlapTicks(scheduled, absent) / TimeSpan.TicksPerMinute));
            result.TryGetValue(group.Key.TechnicianId, out var accumulated);
            result[group.Key.TechnicianId] = new TechnicianAvailabilityMinutes(
                (accumulated?.ScheduledMinutes ?? 0) + scheduledMinutes,
                (accumulated?.AbsenceMinutes ?? 0) + absenceMinutes,
                (accumulated?.AvailableMinutes ?? 0) + scheduledMinutes - absenceMinutes);
        }

        return result;
    }

    private static List<Interval> Merge(IEnumerable<Interval> source, DateTime periodStart, DateTime periodEnd)
    {
        var sorted = source.Select(i => new Interval(
                i.Start > periodStart ? i.Start : periodStart,
                i.End < periodEnd ? i.End : periodEnd))
            .Where(i => i.End > i.Start)
            .OrderBy(i => i.Start);
        var merged = new List<Interval>();
        foreach (var interval in sorted)
        {
            if (merged.Count == 0 || interval.Start > merged[^1].End)
            {
                merged.Add(interval);
            }
            else if (interval.End > merged[^1].End)
            {
                merged[^1] = new Interval(merged[^1].Start, interval.End);
            }
        }
        return merged;
    }

    private static long OverlapTicks(IReadOnlyList<Interval> shifts, IReadOnlyList<Interval> absences)
    {
        long ticks = 0;
        var i = 0;
        var j = 0;
        while (i < shifts.Count && j < absences.Count)
        {
            var shift = shifts[i];
            var absence = absences[j];
            var start = shift.Start > absence.Start ? shift.Start : absence.Start;
            var end = shift.End < absence.End ? shift.End : absence.End;
            if (end > start) ticks += (end - start).Ticks;
            if (shift.End <= absence.End) i++;
            else j++;
        }
        return ticks;
    }
}
