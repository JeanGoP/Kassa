using System.Globalization;
using TPV.Application.DTOs;

namespace TPV.Web.Reports;

internal static class TechnicianPerformanceWorkbook
{
    public const string ContentType = ReportWorkbook.ContentType;

    public static byte[] Create(TechnicianPerformanceReportDto report) => ReportWorkbook.Create(
        new ReportWorkbookSheet("Resumen", [48, 105], SummaryRows(report)),
        new ReportWorkbookSheet("Técnicos", [30, 29, 13, 14, 24, 19, 19, 19, 19, 18, 18, 19, 22, 26], TechnicianRows(report)),
        new ReportWorkbookSheet("Órdenes", [25, 13, 30, 13, 29, 14, 25, 26, 32, 19, 19, 20, 22, 21, 21], OrderRows(report)));

    private static IEnumerable<object?[]> SummaryRows(TechnicianPerformanceReportDto report)
    {
        yield return ["Indicadores de técnicos", "Valor"];
        yield return ["Desde", FormatDate(report.Start)];
        yield return ["Hasta", FormatDate(report.End)];
        yield return ["Hora", "Colombia (America/Bogota)"];
        yield return ["Punto", FilterName(report.BranchName, report.BranchId, "Punto", "Todos los puntos autorizados")];
        yield return ["Técnico", FilterName(report.TechnicianName, report.TechnicianId, "Técnico", "Todos los técnicos")];
        yield return ["Marca", report.Brand ?? "Todas las marcas"];
        yield return ["Modelo", report.Model ?? "Todos los modelos"];
        yield return ["Tipo de orden", OrderTypeName(report.OrderType) ?? "Todos los tipos de orden"];
        yield return ["Base de las horas disponibles", "Jornada programada del punto menos las ausencias que coinciden con ella."];
        if (report.Brand != null || report.Model != null || report.OrderType != null)
            yield return ["Base con filtros de órdenes", "Marca, modelo y tipo de orden filtran el trabajo y mantienen la jornada completa del punto como base."];
        yield return ["Utilización de referencia mínima (%)", report.UtilizationMinimumPercent];
        yield return ["Utilización de referencia máxima (%)", report.UtilizationMaximumPercent];
        yield return [];
        yield return ["Total del período", "Valor"];
        var totals = report.Totals;
        yield return ["Horas programadas", totals.ScheduledHours];
        yield return ["Horas disponibles", totals.AvailableHours];
        yield return ["Horas trabajadas", totals.WorkedHours];
        yield return ["Horas facturadas", totals.BilledHours];
        yield return ["Utilización (%)", totals.UtilizationPercent];
        yield return ["Eficiencia (%)", totals.EfficiencyPercent];
        yield return ["Productividad (%)", totals.ProductivityPercent];
        yield return ["Horas manuales", totals.ManualWorkedHours];
        yield return ["Trabajos terminados sin tiempo estándar", totals.CompletedWithoutStandard];
        yield return ["Trabajos sin fecha de finalización verificable", report.CompletedWithoutDate];
        yield return ["Trabajos terminados sin técnico identificado", report.CompletedWithoutTechnician];
        yield return [];
        yield return ["Cálculo de las horas trabajadas", "Suman los tramos cerrados del cronómetro, sin pausas. Las horas manuales se muestran aparte."];
        yield return ["Cálculo de las horas facturadas", "Suman el tiempo estándar registrado de trabajos terminados a cargo del cliente o de la fábrica."];
        yield return ["Tasas sin valor", "Indican que faltan horas para el cálculo o que hay trabajos terminados sin tiempo estándar."];
    }

    private static IEnumerable<object?[]> TechnicianRows(TechnicianPerformanceReportDto report)
    {
        yield return ["Punto", "Técnico", "ID punto", "ID técnico", "Marca filtrada", "Horas programadas", "Horas disponibles",
            "Horas trabajadas", "Horas facturadas", "Utilización (%)", "Eficiencia (%)", "Productividad (%)", "Horas manuales", "Sin tiempo estándar"];
        foreach (var row in report.Rows)
            yield return [row.BranchName, row.TechnicianName, row.BranchId, row.TechnicianId, row.Brand, row.ScheduledHours,
                row.AvailableHours, row.WorkedHours, row.BilledHours, row.UtilizationPercent, row.EfficiencyPercent,
                row.ProductivityPercent, row.ManualWorkedHours, row.CompletedWithoutStandard];
    }

    private static IEnumerable<object?[]> OrderRows(TechnicianPerformanceReportDto report)
    {
        yield return ["Orden", "ID orden", "Punto", "ID punto", "Técnico", "ID técnico", "Marca", "Modelo", "Tipo de orden",
            "Horas trabajadas", "Horas facturadas", "Horas manuales", "Sin tiempo estándar", "Sin fecha verificable", "Sin técnico"];
        foreach (var order in report.Orders)
            yield return [order.OrderNumber, order.OrderId, order.BranchName, order.BranchId, order.TechnicianName, order.TechnicianId,
                order.Brand, order.Model, OrderTypeName(order.OrderType), order.WorkedHours, order.BilledHours, order.ManualWorkedHours,
                order.CompletedWithoutStandard, order.CompletedWithoutDate, order.CompletedWithoutTechnician];
    }

    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string FilterName(string? name, int? id, string label, string unfiltered) =>
        !id.HasValue ? unfiltered : string.IsNullOrWhiteSpace(name) ? $"{label} #{id.Value}" : name;

    private static string? OrderTypeName(string? type) => type switch
    {
        "GARANTIA" => "Garantía",
        "REVISION_GARANTIA" => "Revisión de garantía",
        "MANTENIMIENTO_PROGRAMADO" => "Mantenimiento programado",
        "REPARACION" => "Reparación",
        "RETORNO" => "Retorno",
        "OTRO" => "Otro",
        "SIN_TIPO" => "Sin tipo",
        _ => type
    };
}
