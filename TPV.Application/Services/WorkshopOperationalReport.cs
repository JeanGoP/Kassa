using TPV.Application.DTOs;

namespace TPV.Application.Services;

public static class WorkshopOperationalReport
{
    public static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");

    public static WorkshopOperationalReportDto Calculate(
        IReadOnlyList<WorkshopOrderFact> facts, DateOnly start, DateOnly end, DateOnly cutoff,
        IReadOnlyList<int> ageLimits)
    {
        var cutoffAt = cutoff.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var cutoffUtc = TimeZoneInfo.ConvertTimeToUtc(cutoffAt, TimeZone);
        var orders = new List<WorkshopOperationalOrder>();
        var intakes = new List<WorkshopOrderFact>();
        var stays = new List<decimal>();
        var deliveredCount = 0;
        var onTimeCount = 0;
        var withoutPromiseCount = 0;

        foreach (var fact in facts)
        {
            var intakeDay = DateOnly.FromDateTime(fact.IntakeAt);
            var intakeInPeriod = intakeDay >= start && intakeDay <= end;
            var deliveryAt = fact.DeliveryAt >= fact.IntakeAt ? fact.DeliveryAt : null;
            var promiseAt = fact.PromisedAt >= fact.IntakeAt ? fact.PromisedAt : null;
            var deliveryDay = deliveryAt.HasValue ? DateOnly.FromDateTime(deliveryAt.Value) : (DateOnly?)null;
            var deliveredInPeriod = deliveryDay >= start && deliveryDay <= end;
            var wasIntaken = fact.IntakeAt < cutoffAt;
            var wasCancelled = fact.CancelledAtUtc < cutoffUtc;
            var wasDelivered = deliveryAt < cutoffAt;
            var missingCancellation = fact.Status is "CANCELADA" or "ANULADA" && !fact.CancelledAtUtc.HasValue;
            var missingDelivery = fact.Status is "FINALIZADA" or "CERRADA" && !deliveryAt.HasValue;
            var incompleteDates = missingCancellation || missingDelivery ||
                (fact.DeliveryAt.HasValue && !deliveryAt.HasValue) ||
                (fact.PromisedAt.HasValue && !promiseAt.HasValue);
            var uncertainStatus = (missingCancellation || missingDelivery || (fact.DeliveryAt.HasValue && !deliveryAt.HasValue))
                && !wasCancelled && !wasDelivered;
            var openAtCutoff = wasIntaken && !wasCancelled && !wasDelivered && !uncertainStatus;

            if (!intakeInPeriod && !deliveredInPeriod && !openAtCutoff && !(wasIntaken && uncertainStatus))
                continue;

            if (intakeInPeriod)
                intakes.Add(fact);

            decimal? stayHours = null;
            if (deliveredInPeriod && deliveryAt.HasValue)
            {
                deliveredCount++;
                if (!promiseAt.HasValue)
                    withoutPromiseCount++;
                else if (deliveryAt <= promiseAt)
                    onTimeCount++;

                stayHours = (decimal)(deliveryAt.Value - fact.IntakeAt).Ticks / TimeSpan.TicksPerHour;
                stays.Add(stayHours.Value);
            }

            var statusAtCutoff = !wasIntaken ? "SIN_INGRESO" :
                wasCancelled ? "ANULADA" :
                wasDelivered ? "ENTREGADA" :
                openAtCutoff ? "ABIERTA" : "FECHA_INCOMPLETA";

            orders.Add(new WorkshopOperationalOrder(
                fact.Id, fact.OrderNumber, fact.Branch, fact.Brand, fact.Model, fact.Technician, fact.OrderType,
                fact.IntakeAt, promiseAt, deliveryAt, statusAtCutoff,
                openAtCutoff ? cutoff.DayNumber - intakeDay.DayNumber : null,
                openAtCutoff && promiseAt < cutoffAt, deliveredInPeriod,
                stayHours.HasValue ? decimal.Round(stayHours.Value, 2) : null, incompleteDates));
        }

        var daily = intakes
            .GroupBy(row => (Day: DateOnly.FromDateTime(row.IntakeAt), row.OrderType))
            .OrderBy(group => group.Key.Day).ThenBy(group => group.Key.OrderType)
            .Select(group => new WorkshopDailyIntakes(group.Key.Day, group.Key.OrderType, group.Count()))
            .ToList();
        var buckets = new List<WorkshopAgeBucket>();
        var minDays = 0;
        foreach (var maxDays in ageLimits)
        {
            buckets.Add(new WorkshopAgeBucket(minDays, maxDays,
                orders.Count(row => row.AgeAtCutoffDays >= minDays && row.AgeAtCutoffDays <= maxDays)));
            minDays = maxDays + 1;
        }
        buckets.Add(new WorkshopAgeBucket(minDays, null, orders.Count(row => row.AgeAtCutoffDays >= minDays)));

        stays.Sort();
        var middle = stays.Count / 2;
        var median = stays.Count == 0 ? (decimal?)null :
            stays.Count % 2 == 0 ? (stays[middle - 1] + stays[middle]) / 2 : stays[middle];

        return new WorkshopOperationalReportDto(
            start, end, cutoff, intakes.Count, orders.Count(row => row.AgeAtCutoffDays.HasValue),
            orders.Count(row => row.IsOverdueAtCutoff), deliveredCount, withoutPromiseCount,
            deliveredCount > 0 ? decimal.Round(onTimeCount * 100m / deliveredCount, 2) : null,
            stays.Count > 0 ? decimal.Round(stays.Average(), 2) : null,
            median.HasValue ? decimal.Round(median.Value, 2) : null,
            orders.Count(row => row.IncompleteDates),
            "Los tickets quedan pendientes hasta contar con importes históricos sin IVA y devoluciones trazables por línea.",
            daily, buckets, orders);
    }
}
