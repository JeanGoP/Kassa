using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace TPV.Web.Reports;

internal sealed record ReportWorkbookSheet(string Name, IReadOnlyList<int> ColumnWidths, IEnumerable<object?[]> Rows);

internal static class ReportWorkbook
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private const string SpreadsheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string ContentNamespace = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string PackageRelationships = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string DocumentRelationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static byte[] Create(params ReportWorkbookSheet[] sheets)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteXml(zip, "[Content_Types].xml", xml =>
            {
                xml.WriteStartElement("Types", ContentNamespace);
                ContentTypeEntry(xml, "Default", "Extension", "rels", "application/vnd.openxmlformats-package.relationships+xml");
                ContentTypeEntry(xml, "Default", "Extension", "xml", "application/xml");
                ContentTypeEntry(xml, "Override", "PartName", "/xl/workbook.xml",
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
                for (var index = 1; index <= sheets.Length; index++)
                    ContentTypeEntry(xml, "Override", "PartName", $"/xl/{WorksheetPath(index)}",
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
                xml.WriteEndElement();
            });
            WriteXml(zip, "_rels/.rels", xml =>
            {
                xml.WriteStartElement("Relationships", PackageRelationships);
                Relationship(xml, 1, "officeDocument", "xl/workbook.xml");
                xml.WriteEndElement();
            });
            WriteXml(zip, "xl/workbook.xml", xml =>
            {
                xml.WriteStartElement("workbook", SpreadsheetNamespace);
                xml.WriteAttributeString("xmlns", "r", null, DocumentRelationships);
                xml.WriteStartElement("sheets", SpreadsheetNamespace);
                for (var index = 0; index < sheets.Length; index++)
                {
                    var id = Number(index + 1);
                    xml.WriteStartElement("sheet", SpreadsheetNamespace);
                    xml.WriteAttributeString("name", sheets[index].Name);
                    xml.WriteAttributeString("sheetId", id);
                    xml.WriteAttributeString("r", "id", DocumentRelationships, $"rId{id}");
                    xml.WriteEndElement();
                }
                xml.WriteEndElement();
                xml.WriteEndElement();
            });
            WriteXml(zip, "xl/_rels/workbook.xml.rels", xml =>
            {
                xml.WriteStartElement("Relationships", PackageRelationships);
                for (var index = 1; index <= sheets.Length; index++)
                    Relationship(xml, index, "worksheet", WorksheetPath(index));
                xml.WriteEndElement();
            });
            for (var index = 0; index < sheets.Length; index++)
            {
                var sheet = sheets[index];
                WriteXml(zip, $"xl/{WorksheetPath(index + 1)}", xml => WriteSheet(xml, sheet));
            }
        }

        return output.ToArray();
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string WorksheetPath(int index) => $"worksheets/sheet{Number(index)}.xml";

    private static void WriteXml(ZipArchive zip, string path, Action<XmlWriter> write)
    {
        using var part = zip.CreateEntry(path).Open();
        using var xml = XmlWriter.Create(part);
        write(xml);
    }

    private static void ContentTypeEntry(XmlWriter xml, string element, string attribute, string value, string contentType)
    {
        xml.WriteStartElement(element, ContentNamespace);
        xml.WriteAttributeString(attribute, value);
        xml.WriteAttributeString("ContentType", contentType);
        xml.WriteEndElement();
    }

    private static void Relationship(XmlWriter xml, int index, string type, string target)
    {
        xml.WriteStartElement("Relationship", PackageRelationships);
        xml.WriteAttributeString("Id", $"rId{Number(index)}");
        xml.WriteAttributeString("Type", $"{DocumentRelationships}/{type}");
        xml.WriteAttributeString("Target", target);
        xml.WriteEndElement();
    }

    private static void WriteSheet(XmlWriter xml, ReportWorkbookSheet sheet)
    {
        xml.WriteStartElement("worksheet", SpreadsheetNamespace);
        xml.WriteStartElement("cols", SpreadsheetNamespace);
        for (var index = 0; index < sheet.ColumnWidths.Count; index++)
        {
            xml.WriteStartElement("col", SpreadsheetNamespace);
            var column = Number(index + 1);
            xml.WriteAttributeString("min", column);
            xml.WriteAttributeString("max", column);
            xml.WriteAttributeString("width", Number(sheet.ColumnWidths[index]));
            xml.WriteAttributeString("customWidth", "1");
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteStartElement("sheetData", SpreadsheetNamespace);
        foreach (var row in sheet.Rows)
        {
            xml.WriteStartElement("row", SpreadsheetNamespace);
            foreach (var value in row)
                WriteCell(xml, value);
            xml.WriteEndElement();
        }
        xml.WriteEndElement();
        xml.WriteEndElement();
    }

    private static void WriteCell(XmlWriter xml, object? value)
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
}
