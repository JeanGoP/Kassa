using System.Globalization;
using TPV.Application.DTOs;

namespace TPV.Web.Reports;

internal static class WorkshopOperationalWorkbook
{
    public const string ContentType = ReportWorkbook.ContentType;

    public static byte[] Create(WorkshopOperationalReportDto report) => ReportWorkbook.Create(
        new ReportWorkbookSheet("Resumen", [42, 30, 24], SummaryRows(report)),
        new ReportWorkbookSheet("Órdenes", [32, 25, 20, 24, 29, 26, 22, 22, 22, 24, 16, 18, 24, 17, 17], OrderRows(report)));

    private static IEnumerable<object?[]> SummaryRows(WorkshopOperationalReportDto report)
    {
        yield return ["Taller operativo", "Valor"];
        yield return ["Desde", FormatDate(report.Start)];
        yield return ["Hasta", FormatDate(report.End)];
        yield return ["Fecha de corte", FormatDate(report.Cutoff)];
        yield return ["Hora", "Colombia (America/Bogota)"];
        yield return ["Entradas", report.Intakes];
        yield return ["Abiertas al corte", report.OpenAtCutoff];
        yield return ["Vencidas al corte", report.OverdueAtCutoff];
        yield return ["Entregadas", report.Delivered];
        yield return ["Entregadas sin promesa", report.DeliveredWithoutPromise];
        yield return ["Entregas a tiempo (%)", report.OnTimePercent];
        yield return ["Estadía promedio (h)", report.AverageStayHours];
        yield return ["Estadía mediana (h)", report.MedianStayHours];
        yield return ["Órdenes con fechas incompletas", report.OrdersWithIncompleteDates];
        yield return ["Tickets", report.TicketAvailabilityNote];
        yield return [];
        yield return ["Antigüedad mínima (días)", "Antigüedad máxima (días)", "Órdenes abiertas"];
        foreach (var bucket in report.Aging)
            yield return [bucket.MinimumDays, bucket.MaximumDays, bucket.Count];
        yield return [];
        yield return ["Día", "Tipo de orden", "Entradas"];
        foreach (var row in report.DailyIntakes)
            yield return [FormatDate(row.Day), row.OrderType, row.Count];
    }

    private static IEnumerable<object?[]> OrderRows(WorkshopOperationalReportDto report)
    {
        yield return ["Orden", "Punto", "Marca", "Modelo", "Técnico", "Tipo de orden", "Ingreso",
            "Promesa", "Entrega", "Estado al corte", "Días abierta", "Vencida al corte",
            "Entregada en el periodo", "Estadía (h)", "Revisar fechas"];
        foreach (var order in report.Orders)
            yield return [order.OrderNumber, order.Branch, order.Brand, order.Model, order.Technician, order.OrderType,
                FormatDateTime(order.IntakeAt), FormatDateTime(order.PromisedAt), FormatDateTime(order.DeliveryAt),
                order.StatusAtCutoff, order.AgeAtCutoffDays, order.IsOverdueAtCutoff ? "Sí" : "No",
                order.DeliveredInPeriod ? "Sí" : "No", order.StayHours, order.IncompleteDates ? "Sí" : "No"];
    }

    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? FormatDateTime(DateTime? date) => date?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
