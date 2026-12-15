using System.Globalization;
using TPV.Application.DTOs;
using TPV.Application.Services;

namespace TPV.Web.Reports;

internal static class PostSalesAbsorptionWorkbook
{
    public static byte[] Create(PostSalesAbsorptionResult result, string? sourceHash) => ReportWorkbook.Create(
        new ReportWorkbookSheet("Fases", [29, 17, 23, 21, 20, 21, 21, 21, 18, 18, 19], PhaseRows(result.Report)),
        new ReportWorkbookSheet("Gastos ERP", [18, 27, 18, 24, 23, 30, 18, 20, 19, 42], ExpenseRows(result.ExpenseDetails)),
        new ReportWorkbookSheet("Cobertura", [30, 17, 17, 18, 18, 22, 75], CoverageRows(result)),
        new ReportWorkbookSheet("Criterios", [42, 120], CriteriaRows(result.Report, sourceHash)));

    private static IEnumerable<object?[]> PhaseRows(PostSalesAbsorptionReportDto report)
    {
        yield return ["Mes", report.Month];
        yield return ["Punto", "Centro de costo", "Utilidad bruta (COP)", "Gasto posventa", "Gasto ventas",
            "Gasto administración", "Gasto cartera", "Gasto total", "Fase 1 (%)", "Fase 2 (%)", "Fase 3 (%)"];
        if (report.Consolidated != null) yield return PhaseRow(report.Consolidated);
        foreach (var point in report.Points) yield return PhaseRow(point);
        if (report.CentralExpenses is { } central)
            yield return ["Gastos sin centro", null, null, central.AfterSales, central.Sales, central.Administration,
                central.Collections, central.Total];
    }

    private static object?[] PhaseRow(AbsorptionRow row) => [row.BranchName, row.CostCenter, row.GrossProfit,
        row.Expenses?.AfterSales, row.Expenses?.Sales, row.Expenses?.Administration, row.Expenses?.Collections,
        row.Expenses?.Total, row.Phase1Percent, row.Phase2Percent, row.Phase3Percent];

    private static IEnumerable<object?[]> ExpenseRows(IEnumerable<AbsorptionExpenseDetail> details)
    {
        yield return ["Fecha", "Punto", "Centro de costo", "Área", "Cuenta", "Documento", "Línea", "Importe neto (COP)", "Estado", "Tratamiento"];
        foreach (var row in details)
        {
            var detail = row.Expense;
            yield return [detail.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                row.BranchName ?? (detail.CostCenter == null ? "Sin centro" : null), detail.CostCenter,
                PostSalesExpenseCsv.AreaName(detail.Area), detail.Account, detail.Document, detail.Line, detail.Amount,
                detail.IsError ? "Error" : "Aplicado", row.Disposition];
        }
    }

    private static IEnumerable<object?[]> CoverageRows(PostSalesAbsorptionResult result)
    {
        yield return ["Punto", "Centro de costo", "Ventas completas", "Servicio completo", "Gastos completos", "Control ERP", "Observaciones"];
        var controls = result.Closings.ToDictionary(closing => closing.CostCenter ?? "");
        if (result.Report.Consolidated is { } consolidated) yield return CoverageRow(consolidated, null);
        foreach (var point in result.Report.Points)
        {
            var center = PostSalesExpenseCsv.Center(point.CostCenter);
            var closing = center == null ? null : controls.GetValueOrDefault(center);
            yield return CoverageRow(point, closing?.BranchId == point.BranchId ? closing?.ControlTotal : null);
        }
        if (result.Report.Consolidated != null && controls.TryGetValue("", out var central))
            yield return ["Gastos sin centro", null, null, null, central.ExpensesComplete ? "SI" : "NO", central.ControlTotal,
                "El indicador del cierre corresponde al archivo. La conciliación se valida en el consolidado."];
    }

    private static object?[] CoverageRow(AbsorptionRow point, decimal? control) => [point.BranchName, point.CostCenter,
        point.SalesComplete ? "SI" : "NO", point.ServiceComplete ? "SI" : "NO", point.ExpensesComplete ? "SI" : "NO",
        control, string.Join(" ", point.Issues)];

    private static IEnumerable<object?[]> CriteriaRows(PostSalesAbsorptionReportDto report, string? sourceHash)
    {
        yield return ["Criterio", "Detalle"];
        yield return ["Mes", report.Month];
        yield return ["SHA-256 del CSV recibido", sourceHash];
        yield return ["Líneas de gasto", report.ExpenseLineCount];
        yield return ["Líneas excluidas", report.ExcludedLineCount];
        yield return ["Utilidad bruta de posventa", "Usa el informe interno 6.4 del mismo período, empresa y punto."];
        yield return ["Fase 1", "Utilidad bruta ÷ gasto posventa × 100"];
        yield return ["Fase 2", "Utilidad bruta ÷ (gasto posventa + gasto ventas) × 100"];
        yield return ["Fase 3", "Utilidad bruta ÷ gasto de las cuatro áreas × 100"];
        yield return ["Consolidado", "Suma los importes por punto y agrega una vez el gasto sin centro de costo."];
        yield return ["Exclusiones", "Cuentas configuradas por empresa y documentos marcados como error en el CSV."];
        yield return ["Conciliación", "El total de control se compara con filas aplicadas antes de excluir cuentas."];
        yield return ["Celdas sin porcentaje", "Falta cierre, conciliación, utilidad bruta verificable o gasto positivo para la fase."];
        foreach (var issue in report.Issues) yield return ["Incidencia", issue];
    }
}
