using System.Globalization;
using TPV.Application.DTOs;

namespace TPV.Web.Reports;

internal static class WorkshopCapacityWorkbook
{
    public const string ContentType = ReportWorkbook.ContentType;

    public static byte[] Create(WorkshopCapacityReportDto report) => ReportWorkbook.Create(
        new ReportWorkbookSheet("Resumen", [51, 105], SummaryRows(report)),
        new ReportWorkbookSheet("Demanda", [35, 23, 28, 23], DemandRows(report)),
        new ReportWorkbookSheet("Técnicos", [33, 16, 23, 23], TechnicianRows(report)),
        new ReportWorkbookSheet("Órdenes", [27, 14, 24, 26, 25, 30, 32, 15], OrderRows(report)));

    private static IEnumerable<object?[]> SummaryRows(WorkshopCapacityReportDto report)
    {
        yield return ["Capacidad del taller", "Valor"];
        yield return ["Punto", report.BranchName];
        yield return ["ID punto", report.BranchId];
        yield return ["Desde", report.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)];
        yield return ["Hasta", report.End.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)];
        yield return ["Hora", "Colombia (America/Bogota)"];
        yield return ["Escenario", "La demanda, la utilización objetivo y las bahías por técnico aplican a esta simulación."];
        yield return ["Utilización objetivo (%)", report.UtilizationTargetPercent];
        yield return ["Bahías por técnico", report.BaysPerTechnician];
        yield return ["Demanda esperada (h)", report.DemandHours];
        yield return [];
        yield return ["Disponibilidad del período", "Valor"];
        yield return ["Técnicos programados", report.ScheduledTechnicians];
        yield return ["Horas programadas", report.ScheduledHours];
        yield return ["Horas disponibles", report.AvailableHours];
        yield return ["Horas disponibles promedio por técnico", report.AverageAvailableHours];
        yield return ["Horas efectivas por técnico", report.EffectiveHoursPerTechnician];
        yield return [];
        yield return ["Capacidad requerida", "Valor"];
        yield return ["Técnicos equivalentes", report.TechniciansEquivalent];
        yield return ["Bahías equivalentes", report.BaysEquivalent];
        yield return ["Técnicos necesarios", report.TechniciansNeeded];
        yield return ["Bahías necesarias", report.BaysNeeded];
        yield return [];
        yield return ["Concentración de órdenes", "Valor"];
        yield return ["Órdenes del punto en el período", report.OrderCount];
        yield return ["Técnico con más órdenes", report.TopTechnicianName];
        yield return ["Órdenes del técnico con más órdenes", report.TopTechnicianOrders];
        yield return ["Concentración (%)", report.ConcentrationPercent];
        yield return [];
        yield return ["Base del promedio", "Incluye a cada técnico programado, incluso si todas sus horas coincidieron con ausencias."];
        yield return ["Resultados sin valor", "Las celdas vacías indican que faltan datos para calcular o identificar el resultado."];
    }

    private static IEnumerable<object?[]> DemandRows(WorkshopCapacityReportDto report)
    {
        yield return ["Tipo de servicio", "Servicios esperados", "Tiempo estándar por servicio (h)", "Demanda esperada (h)"];
        foreach (var row in report.Demand)
            yield return [TypeName(row.ServiceType), row.ExpectedServices, row.StandardHours, row.ExpectedHours];
    }

    private static IEnumerable<object?[]> TechnicianRows(WorkshopCapacityReportDto report)
    {
        yield return ["Técnico", "ID técnico", "Horas programadas", "Horas disponibles"];
        foreach (var row in report.Availability)
            yield return [row.TechnicianName, row.TechnicianId, row.ScheduledHours, row.AvailableHours];
    }

    private static IEnumerable<object?[]> OrderRows(WorkshopCapacityReportDto report)
    {
        yield return ["Orden", "ID orden", "Ingreso (hora Colombia)", "Marca", "Modelo", "Tipo de orden", "Técnico", "ID técnico"];
        foreach (var row in report.Orders)
            yield return [row.OrderNumber, row.Id, FormatDateTime(row.IntakeDateTime), row.Brand, row.Model,
                TypeName(row.OrderType), row.TechnicianName, row.TechnicianId];
    }

    private static string? FormatDateTime(DateTime? value) => value?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string? TypeName(string? value) => value switch
    {
        "CORRECTIVO" => "Correctivo",
        "PREVENTIVO" => "Preventivo",
        "REVISION_PLAN" => "Revisión del plan",
        "GARANTIA" => "Garantía",
        "RETRABAJO" => "Retrabajo",
        "ALISTAMIENTO" => "Alistamiento",
        "REVISION_GARANTIA" => "Revisión de garantía",
        "MANTENIMIENTO_PROGRAMADO" => "Mantenimiento programado",
        "REPARACION" => "Reparación",
        "RETORNO" => "Retorno",
        "OTRO" => "Otro",
        "SIN_TIPO" => "Sin tipo",
        _ => value
    };
}
