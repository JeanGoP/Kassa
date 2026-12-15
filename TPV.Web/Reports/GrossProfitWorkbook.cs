using System.Globalization;
using TPV.Application.DTOs;

namespace TPV.Web.Reports;

internal static class GrossProfitWorkbook
{
    public static byte[] Create(GrossProfitReportDto report, GrossProfitQuery filters) => ReportWorkbook.Create(
        new ReportWorkbookSheet("Resumen", [50, 125], SummaryRows(report, filters)),
        new ReportWorkbookSheet("Puntos", [30, 23, 22, 25, 24, 23, 24, 23, 23, 18], PointRows(report)),
        new ReportWorkbookSheet("Corrientes", [31, 22, 23, 22, 23, 17, 18], StreamRows(report)),
        new ReportWorkbookSheet("Documentos", [21, 27, 24, 12, 31, 14, 27, 25, 37, 26, 19, 20, 62], DocumentRows(report)));

    private static IEnumerable<object?[]> SummaryRows(GrossProfitReportDto report, GrossProfitQuery filters)
    {
        yield return ["Utilidad bruta de posventa", "Valor"];
        yield return ["Desde (hora Colombia)", Day(report.Start)];
        yield return ["Hasta (hora Colombia)", Day(report.End)];
        yield return ["Punto", report.Points.Count == 1 ? report.Points[0].BranchName : "Puntos autorizados"];
        yield return ["ID marca", filters.BrandId];
        yield return ["ID modelo", filters.ModelId];
        yield return ["ID técnico de cabecera", filters.TechnicianId];
        yield return ["Tipo de orden", filters.OrderType];
        yield return [];
        var total = report.Totals;
        yield return ["Venta neta de mercancía registrada", total.NetMerchandiseSales];
        yield return ["Costo histórico registrado", total.MerchandiseCost];
        yield return ["Utilidad de mercancía", total.MerchandiseProfit];
        yield return ["Mano de obra cliente", total.CustomerLabor];
        yield return ["Mano de obra fábrica valorizada", total.ValuedFactoryLabor];
        yield return ["Mano de obra fábrica", total.FactoryLabor];
        yield return ["Venta total de mano de obra", total.TotalLabor];
        yield return ["Utilidad bruta de posventa", total.GrossProfit];
        yield return ["Líneas con información pendiente", total.DataIssues];
        yield return ["Líneas de detalle", report.LineCount];
        yield return [];
        yield return ["Moneda", "COP. La venta usa la base sin impuestos de línea y resta devoluciones y notas crédito aplicadas."];
        yield return ["Costo", "Usa el valor registrado en la factura. La devolución que reintegra inventario revierte el costo."];
        yield return ["Mano de obra fábrica", "La revisión se valora a la tarifa vigente al realizarse y se incluye en la fecha de reconocimiento."];
        yield return ["Celdas vacías", "Indican un indicador sin base o pendiente por información incompleta. Consulte la hoja Documentos."];
    }

    private static IEnumerable<object?[]> PointRows(GrossProfitReportDto report)
    {
        yield return ["Punto", "Venta neta mercancía", "Costo histórico", "Utilidad mercancía", "Mano de obra cliente",
            "Fábrica valorizada", "Mano de obra fábrica", "Venta total MO", "Utilidad bruta", "Líneas pendientes"];
        foreach (var point in report.Points)
        {
            var total = point.Totals;
            yield return [point.BranchName, total.NetMerchandiseSales, total.MerchandiseCost, total.MerchandiseProfit,
                total.CustomerLabor, total.ValuedFactoryLabor, total.FactoryLabor, total.TotalLabor, total.GrossProfit, total.DataIssues];
        }
    }

    private static IEnumerable<object?[]> StreamRows(GrossProfitReportDto report)
    {
        yield return ["Punto", "Corriente", "Venta neta registrada", "Costo registrado", "Utilidad", "Margen (%)", "Líneas pendientes"];
        foreach (var stream in report.Streams)
            yield return ["Consolidado", stream.Label, stream.NetSales, stream.Cost, stream.Profit, stream.MarginPercent, stream.Issues];
        foreach (var point in report.Points)
        foreach (var stream in point.Streams)
            yield return [point.BranchName, stream.Label, stream.NetSales, stream.Cost, stream.Profit, stream.MarginPercent, stream.Issues];
    }

    private static IEnumerable<object?[]> DocumentRows(GrossProfitReportDto report)
    {
        yield return ["Fecha (hora Colombia)", "Punto", "Origen", "ID punto", "Documento", "ID documento", "OT", "ID OT", "Referencia",
            "Clasificación / corriente", "Venta neta (COP)", "Costo neto (COP)", "Información pendiente"];
        foreach (var line in report.Lines)
            yield return [line.Date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), line.BranchName, line.Source,
                line.BranchId, line.DocumentNumber, line.DocumentId, line.OrderNumber, line.OrderId, line.Reference,
                $"{line.Classification} / {line.Stream}", line.NetAmount, line.Cost, line.Issue];
    }

    private static string Day(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
