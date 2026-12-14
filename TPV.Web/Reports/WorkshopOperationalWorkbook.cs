using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using TPV.Application.DTOs;

namespace TPV.Web.Reports;

internal static class WorkshopOperationalWorkbook
{
    private const string SpreadsheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static byte[] Create(WorkshopOperationalReportDto report)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WritePackageXml(zip, "[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                  <Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """);
            WritePackageXml(zip, "_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            WritePackageXml(zip, "xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets>
                    <sheet name="Resumen" sheetId="1" r:id="rId1"/>
                    <sheet name="Órdenes" sheetId="2" r:id="rId2"/>
                  </sheets>
                </workbook>
                """);
            WritePackageXml(zip, "xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet2.xml"/>
                </Relationships>
                """);
            WriteSheet(zip, "xl/worksheets/sheet1.xml", [42, 30, 24], SummaryRows(report));
            WriteSheet(zip, "xl/worksheets/sheet2.xml",
                [32, 25, 20, 24, 29, 26, 22, 22, 22, 24, 16, 18, 24, 17, 17], OrderRows(report));
        }

        return output.ToArray();
    }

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

    private static void WritePackageXml(ZipArchive zip, string path, string markup)
    {
        using var part = zip.CreateEntry(path).Open();
        part.Write(Encoding.UTF8.GetBytes(markup));
    }

    private static void WriteSheet(ZipArchive zip, string path, IReadOnlyList<int> columnWidths, IEnumerable<object?[]> rows)
    {
        using var part = zip.CreateEntry(path).Open();
        using var xml = XmlWriter.Create(part);
        xml.WriteStartElement("worksheet", SpreadsheetNamespace);
        xml.WriteStartElement("cols", SpreadsheetNamespace);
        for (var index = 0; index < columnWidths.Count; index++)
        {
            xml.WriteStartElement("col", SpreadsheetNamespace);
            var column = (index + 1).ToString(CultureInfo.InvariantCulture);
            xml.WriteAttributeString("min", column);
            xml.WriteAttributeString("max", column);
            xml.WriteAttributeString("width", columnWidths[index].ToString(CultureInfo.InvariantCulture));
            xml.WriteAttributeString("customWidth", "1");
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteStartElement("sheetData", SpreadsheetNamespace);

        foreach (var row in rows)
        {
            xml.WriteStartElement("row", SpreadsheetNamespace);
            foreach (var value in row)
            {
                xml.WriteStartElement("c", SpreadsheetNamespace);
                if (value is int or decimal)
                {
                    xml.WriteElementString("v", SpreadsheetNamespace, Convert.ToString(value, CultureInfo.InvariantCulture));
                }
                else if (value is string text)
                {
                    xml.WriteAttributeString("t", "inlineStr");
                    xml.WriteStartElement("is", SpreadsheetNamespace);
                    xml.WriteStartElement("t", SpreadsheetNamespace);
                    xml.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                    foreach (var rune in text.EnumerateRunes())
                    {
                        if (!rune.IsBmp || XmlConvert.IsXmlChar((char)rune.Value))
                            xml.WriteString(rune.ToString());
                    }
                    xml.WriteEndElement();
                    xml.WriteEndElement();
                }
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
        }

        xml.WriteEndElement();
        xml.WriteEndElement();
    }

    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? FormatDateTime(DateTime? date) => date?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
