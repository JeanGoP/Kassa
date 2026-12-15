using System.Globalization;
using System.Text;
using Microsoft.VisualBasic.FileIO;
using TPV.Application.DTOs;

namespace TPV.Application.Services;

public enum AbsorptionExpenseArea { AfterSales, Sales, Administration, Collections }

public sealed record PostSalesExpense(DateOnly Date, string? CostCenter, AbsorptionExpenseArea Area, string Account,
    string Document, string Line, decimal Amount, bool IsError);

public sealed record PostSalesExpenseClosing(string? CostCenter, int? BranchId, bool SalesComplete,
    bool ServiceComplete, bool ExpensesComplete, decimal? ControlTotal);

public sealed record PostSalesExpenseSource(IReadOnlyList<PostSalesExpense> Expenses, IReadOnlyList<PostSalesExpenseClosing> Closings);

public static class PostSalesExpenseCsv
{
    public const int MaxBytes = 1_048_576;
    private const int MaxRecords = 15_000;

    private static readonly string[] Columns = ["tipo", "nit", "fecha", "centro_costo", "punto_id", "area", "cuenta",
        "documento", "linea", "importe_neto", "estado", "ventas_completas", "servicio_completo", "gastos_completos", "total_control"];

    private static readonly IReadOnlyDictionary<string, AbsorptionExpenseArea> Areas =
        new Dictionary<string, AbsorptionExpenseArea>(StringComparer.OrdinalIgnoreCase)
        {
            ["POSVENTA"] = AbsorptionExpenseArea.AfterSales, ["VENTAS"] = AbsorptionExpenseArea.Sales,
            ["ADMINISTRACION"] = AbsorptionExpenseArea.Administration, ["CARTERA"] = AbsorptionExpenseArea.Collections
        };

    public static string AreaName(AbsorptionExpenseArea area) => Areas.First(pair => pair.Value == area).Key;

    public static bool TryMonth(string? value, out DateOnly firstDay) =>
        DateOnly.TryParseExact(value + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out firstDay) &&
        firstDay.Year is >= 2000 and < 9999;

    public static string? Center(string? input) => string.IsNullOrWhiteSpace(input) ? null : input.Trim().ToUpperInvariant();

    public static string Nit(string? input) => new((input ?? "").Where(char.IsAsciiDigit).ToArray());

    public static PostSalesExpenseSource Parse(string file, string companyNit, DateOnly month)
    {
        if (Encoding.UTF8.GetByteCount(file) > MaxBytes)
            throw new FormatException("El archivo supera el máximo de 1 MB.");

        using var parser = new TextFieldParser(new StringReader(file.TrimStart('\uFEFF')))
        {
            TrimWhiteSpace = true,
            HasFieldsEnclosedInQuotes = true
        };
        parser.SetDelimiters(";");

        try
        {
            var header = parser.ReadFields();
            if (header == null || !header.SequenceEqual(Columns, StringComparer.OrdinalIgnoreCase))
                throw new FormatException("El encabezado del CSV no coincide con la plantilla de absorción.");

            var expenses = new List<PostSalesExpense>();
            var closings = new List<PostSalesExpenseClosing>();
            var documents = new HashSet<(string, string)>();
            var centersClosed = new HashSet<string>(StringComparer.Ordinal);
            var nit = Nit(companyNit);
            while (!parser.EndOfData)
            {
                var line = parser.LineNumber;
                var fields = parser.ReadFields();
                if (fields == null) break;
                if (expenses.Count + closings.Count >= MaxRecords)
                    throw new FormatException($"El archivo admite hasta {MaxRecords:N0} registros.");
                if (fields.Length != Columns.Length)
                    throw Invalid(line, "la cantidad de columnas debe coincidir con la plantilla");
                if (nit.Length == 0 || Nit(fields[1]) != nit || fields[1].Any(character =>
                    !char.IsAsciiDigit(character) && character is not ('.' or '-' or ' ')))
                    throw Invalid(line, "el NIT no coincide con la empresa activa");
                if (!DateOnly.TryParseExact(fields[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                    date.Year != month.Year || date.Month != month.Month)
                    throw Invalid(line, "la fecha debe pertenecer al mes seleccionado y usar AAAA-MM-DD");

                var center = Center(DecodeTemplateCell(fields[3]));
                if (center?.Length > 80 || center?.Any(char.IsControl) == true)
                    throw Invalid(line, "el código de centro de costo es inválido");
                switch (fields[0].ToUpperInvariant())
                {
                    case "CIERRE":
                        if (date != month || fields.Skip(5).Take(6).Any(value => value.Length > 0))
                            throw Invalid(line, "el cierre usa el primer día del mes y deja vacíos los campos del gasto");
                        int? branchId = null;
                        if (center != null)
                        {
                            if (!int.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
                                throw Invalid(line, "indique el ID del punto en el cierre del centro");
                            branchId = id;
                        }
                        else if (fields[4].Length > 0)
                            throw Invalid(line, "el cierre sin centro debe dejar vacío el ID del punto");
                        var salesComplete = Coverage(fields[11], line, center == null);
                        var serviceComplete = Coverage(fields[12], line, center == null);
                        var expensesComplete = Coverage(fields[13], line);
                        decimal? total = fields[14].Length == 0 ? null : Money(fields[14], line, "total_control");
                        if (expensesComplete && !total.HasValue)
                            throw Invalid(line, "el cierre de gastos requiere el total de control del ERP, incluso si es cero");
                        if (!centersClosed.Add(center ?? ""))
                            throw Invalid(line, "el centro de costo tiene más de un cierre");
                        closings.Add(new PostSalesExpenseClosing(center, branchId, salesComplete, serviceComplete, expensesComplete, total));
                        break;
                    case "GASTO":
                        if (fields[4].Length > 0 || fields.Skip(11).Any(value => value.Length > 0) ||
                            !Areas.TryGetValue(fields[5], out var area))
                            throw Invalid(line, "indique el área y deje vacíos el ID del punto y los campos del cierre");
                        var account = Required(fields[6], 80, line, "la cuenta");
                        var document = Required(fields[7], 100, line, "el documento");
                        var detail = Required(fields[8], 50, line, "la línea");
                        var state = fields[10].ToUpperInvariant();
                        if (state is not ("APLICADO" or "ERROR"))
                            throw Invalid(line, "el estado debe ser APLICADO o ERROR");
                        if (!documents.Add((document.ToUpperInvariant(), detail.ToUpperInvariant())))
                            throw Invalid(line, "el documento y la línea ya se encuentran en el archivo");
                        var amount = Money(fields[9], line, "importe_neto");
                        expenses.Add(new PostSalesExpense(date, center, area, account, document, detail, amount, state == "ERROR"));
                        break;
                    default:
                        throw Invalid(line, "el tipo debe ser CIERRE o GASTO");
                }
            }
            if (expenses.Count + closings.Count == 0) throw new FormatException("El CSV solo contiene el encabezado.");
            return new PostSalesExpenseSource(expenses, closings);
        }
        catch (MalformedLineException ex)
        {
            throw Invalid(ex.LineNumber, "las comillas o los separadores del CSV son inválidos");
        }
    }

    public static string Template(string companyNit, DateOnly month, IEnumerable<AbsorptionPoint> points)
    {
        var template = new StringBuilder("\uFEFF").AppendLine(string.Join(';', Columns));
        var date = month.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var nit = Nit(companyNit);
        foreach (var point in points.Where(point => !string.IsNullOrWhiteSpace(point.CostCenter)))
            AppendRow(template, ["CIERRE", nit, date, point.CostCenter!, point.Id.ToString(CultureInfo.InvariantCulture),
                "", "", "", "", "", "", "NO", "NO", "NO", ""]);
        AppendRow(template, ["CIERRE", nit, date, "", "", "", "", "", "", "", "", "", "", "NO", ""]);
        return template.ToString();
    }

    private static void AppendRow(StringBuilder text, IEnumerable<string> fields) =>
        text.AppendLine(string.Join(';', fields.Select(value => value.Length == 0 ? "" :
            $"\"{(NeedsExcelEscape(value[0]) ? "'" : "")}{value.Replace("\"", "\"\"")}\"")));

    private static string DecodeTemplateCell(string value) =>
        value.Length >= 2 && value[0] == '\'' && NeedsExcelEscape(value[1]) ? value[1..] : value;

    private static bool NeedsExcelEscape(char ch) => ch is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n';

    private static string Required(string value, int max, long line, string field) =>
        value.Length > 0 && value.Length <= max && !value.Any(char.IsControl) ? value
            : throw Invalid(line, $"{field} debe contener entre 1 y {max} caracteres");

    private static bool Coverage(string value, long line, bool optional = false) => value.ToUpperInvariant() switch
    {
        "SI" or "SÍ" => true,
        "NO" => false,
        "" when optional => false,
        _ => throw Invalid(line, "los campos de cobertura deben indicar SI o NO")
    };

    private static decimal Money(string value, long line, string field)
    {
        if (!decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var number) ||
            number is > 999_999_999_999_999m or < -999_999_999_999_999m || decimal.Round(number, 2) != number)
            throw Invalid(line, $"{field} debe expresar COP con máximo dos decimales y sin separadores de miles");
        return number;
    }

    private static FormatException Invalid(long line, string message) => new($"Fila {line}. {message}.");
}
