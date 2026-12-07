using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using JoistDetailer.Core;

namespace JoistDetailer.Export;

/// <summary>
/// Writes the reviewed BOM projection as a dependency-free Office Open XML workbook.
/// The worksheet layout is provisional until a customer workbook is supplied.
/// </summary>
public static class ExcelBomExporter
{
    private const string SpreadsheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    internal static string BaseStyles => Styles;

    public static void Save(string path, ProjectSnapshot project,ExcelBomLayout layout=ExcelBomLayout.Review)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if(!Enum.IsDefined(layout))throw new ArgumentException("Choose a supported BOM layout.");
        var rows = BomProjection.Build(project);
        GirderDetailing.EnsureReady(project);
        var absolute = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(absolute)!;
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException($"Folder does not exist: {directory}");
        var temporary = absolute + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: false))
            {
                var extra = ExcelReviewSheets.Create(project);
                XNamespace sheetsNs = SpreadsheetNamespace, relNs = "http://schemas.openxmlformats.org/package/2006/relationships", docRelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships", typesNs = "http://schemas.openxmlformats.org/package/2006/content-types";
                var workbook = XDocument.Parse(Workbook); var relationships = XDocument.Parse(WorkbookRelationships); var contentTypes = XDocument.Parse(ContentTypes);
                for (var i=0;i<extra.Length;i++)
                {
                    var number = i+4; var relationship = "rId"+(i+5);
                    workbook.Root!.Element(sheetsNs+"sheets")!.Add(new XElement(sheetsNs+"sheet",new XAttribute("name",extra[i].Name),new XAttribute("sheetId",number),new XAttribute(docRelNs+"id",relationship)));
                    relationships.Root!.Add(new XElement(relNs+"Relationship",new XAttribute("Id",relationship),new XAttribute("Type",docRelNs.NamespaceName+"/worksheet"),new XAttribute("Target",$"worksheets/sheet{number}.xml")));
                    contentTypes.Root!.Add(new XElement(typesNs+"Override",new XAttribute("PartName",$"/xl/worksheets/sheet{number}.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")));
                    AddText(archive,$"xl/worksheets/sheet{number}.xml",ExcelReviewSheets.Xml(extra[i]));
                }
                if(layout==ExcelBomLayout.SampleSchedule)
                {
                    var number=extra.Length+4;var relationship="rId"+(extra.Length+5);
                    workbook.Root!.Element(sheetsNs+"sheets")!.AddFirst(new XElement(sheetsNs+"sheet",new XAttribute("name","Joist BOM Print"),new XAttribute("sheetId",number),new XAttribute(docRelNs+"id",relationship)));
                    workbook.Root.Add(new XElement(sheetsNs+"definedNames",new XElement(sheetsNs+"definedName",new XAttribute("name","_xlnm.Print_Titles"),new XAttribute("localSheetId",0),"'Joist BOM Print'!$1:$3")));
                    relationships.Root!.Add(new XElement(relNs+"Relationship",new XAttribute("Id",relationship),new XAttribute("Type",docRelNs.NamespaceName+"/worksheet"),new XAttribute("Target",$"worksheets/sheet{number}.xml")));
                    contentTypes.Root!.Add(new XElement(typesNs+"Override",new XAttribute("PartName",$"/xl/worksheets/sheet{number}.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")));
                    AddText(archive,$"xl/worksheets/sheet{number}.xml",ExcelPrintBom.Xml(project,rows));
                }
                AddText(archive, "[Content_Types].xml", contentTypes.ToString());
                AddText(archive, "_rels/.rels", PackageRelationships);
                AddText(archive, "docProps/core.xml", CoreProperties(project.ProjectName));
                AddText(archive, "docProps/app.xml", ApplicationProperties);
                AddText(archive, "xl/workbook.xml", workbook.ToString());
                AddText(archive, "xl/_rels/workbook.xml.rels", relationships.ToString());
                AddText(archive, "xl/styles.xml", layout==ExcelBomLayout.SampleSchedule?ExcelPrintBom.Styles(Styles):Styles);
                AddText(archive, "xl/worksheets/sheet1.xml", Worksheet(project.ProjectName, rows));
                AddText(archive, "xl/worksheets/sheet2.xml", NoteLibraryWorksheet(project.NoteLibrary));
                AddText(archive, "xl/worksheets/sheet3.xml", EndDetailLibraryWorksheet(project.EndDetailLibrary));
            }
            File.Move(temporary, absolute, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static void AddText(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string Worksheet(string projectName, IReadOnlyList<BomRow> rows)
    {
        var output = new StringBuilder();
        using var writer = XmlWriter.Create(output, new XmlWriterSettings
        {
            OmitXmlDeclaration = false,
            Encoding = new UTF8Encoding(false),
            Indent = false
        });
        writer.WriteStartElement("worksheet", SpreadsheetNamespace);
        writer.WriteStartElement("sheetViews");
        writer.WriteStartElement("sheetView"); writer.WriteAttributeString("workbookViewId", "0");
        writer.WriteStartElement("pane");
        writer.WriteAttributeString("ySplit", "3"); writer.WriteAttributeString("topLeftCell", "A4");
        writer.WriteAttributeString("activePane", "bottomLeft"); writer.WriteAttributeString("state", "frozen");
        writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
        writer.WriteStartElement("cols");
        Column(writer, 1, 1, 12); Column(writer, 2, 2, 8); Column(writer, 3, 3, 18);
        Column(writer, 4, 7, 18); Column(writer, 8, 8, 28); Column(writer, 9, 10, 24);
        writer.WriteEndElement();
        writer.WriteStartElement("sheetData");
        writer.WriteStartElement("row"); writer.WriteAttributeString("r", "1"); writer.WriteAttributeString("ht", "28"); writer.WriteAttributeString("customHeight", "1");
        InlineCell(writer, "A1", projectName + " — Joist Bill of Materials", 1); writer.WriteEndElement();
        writer.WriteStartElement("row"); writer.WriteAttributeString("r", "2");
        InlineCell(writer, "A2", "Provisional Phase 1 BOM export — formatting pending the original customer workbook/template.", 2); writer.WriteEndElement();
        writer.WriteStartElement("row"); writer.WriteAttributeString("r", "3");
        var headers = new[] { "Mark", "Qty", "Designation", "Reference length", "Left extension", "Right extension", "Horizontal OAL", "Notes", "Plans", "Sequences" };
        for (var column = 0; column < headers.Length; column++) InlineCell(writer, Address(column + 1, 3), headers[column], 3);
        writer.WriteEndElement();
        for (var index = 0; index < rows.Count; index++)
        {
            var rowNumber = index + 4;
            var row = rows[index];
            writer.WriteStartElement("row"); writer.WriteAttributeString("r", rowNumber.ToString(CultureInfo.InvariantCulture));
            InlineCell(writer, Address(1, rowNumber), row.PieceMark, 4);
            NumberCell(writer, Address(2, rowNumber), row.Quantity, 4);
            InlineCell(writer, Address(3, rowNumber), row.Definition.Designation, 4);
            InlineCell(writer, Address(4, rowNumber), row.Definition.ReferenceLength.ToArchitecturalExact(), 4);
            InlineCell(writer, Address(5, rowNumber), row.Definition.Left.TopExtension.ToArchitecturalExact(), 4);
            InlineCell(writer, Address(6, rowNumber), row.Definition.Right.TopExtension.ToArchitecturalExact(), 4);
            InlineCell(writer, Address(7, rowNumber), row.Definition.HorizontalOverallLength.ToArchitecturalExact(), 4);
            InlineCell(writer, Address(8, rowNumber), string.Join(", ", row.Definition.Notes.Select(n => n.Code)), 4);
            InlineCell(writer, Address(9, rowNumber), Counts(row.ByPlan), 4);
            InlineCell(writer, Address(10, rowNumber), Counts(row.BySequence), 4);
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
        writer.WriteStartElement("mergeCells"); writer.WriteAttributeString("count", "2");
        Merge(writer, "A1:J1"); Merge(writer, "A2:J2"); writer.WriteEndElement();
        writer.WriteStartElement("autoFilter"); writer.WriteAttributeString("ref", $"A3:J{Math.Max(3, rows.Count + 3)}"); writer.WriteEndElement();
        writer.WriteStartElement("pageMargins");
        writer.WriteAttributeString("left", "0.25"); writer.WriteAttributeString("right", "0.25");
        writer.WriteAttributeString("top", "0.5"); writer.WriteAttributeString("bottom", "0.5");
        writer.WriteAttributeString("header", "0.2"); writer.WriteAttributeString("footer", "0.2"); writer.WriteEndElement();
        writer.WriteStartElement("pageSetup"); writer.WriteAttributeString("orientation", "landscape");
        writer.WriteAttributeString("fitToWidth", "1"); writer.WriteAttributeString("fitToHeight", "0"); writer.WriteEndElement();
        writer.WriteEndElement();
        writer.Flush();
        // XmlWriter reports StringBuilder's UTF-16 backing encoding; the ZIP entry is UTF-8.
        return output.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\"", StringComparison.Ordinal);
    }

    private static string NoteLibraryWorksheet(IReadOnlyList<NoteDefinition> notes)
    {
        var output = new StringBuilder();
        using var writer = XmlWriter.Create(output, new XmlWriterSettings
        {
            OmitXmlDeclaration = false,
            Encoding = new UTF8Encoding(false),
            Indent = false
        });
        writer.WriteStartElement("worksheet", SpreadsheetNamespace);
        writer.WriteStartElement("sheetViews"); writer.WriteStartElement("sheetView");
        writer.WriteAttributeString("workbookViewId", "0");
        writer.WriteStartElement("pane"); writer.WriteAttributeString("ySplit", "1");
        writer.WriteAttributeString("topLeftCell", "A2"); writer.WriteAttributeString("activePane", "bottomLeft");
        writer.WriteAttributeString("state", "frozen"); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
        writer.WriteStartElement("cols");
        Column(writer, 1, 1, 14); Column(writer, 2, 2, 12); Column(writer, 3, 3, 22);
        Column(writer, 4, 4, 70); Column(writer, 5, 5, 14); writer.WriteEndElement();
        writer.WriteStartElement("sheetData");
        writer.WriteStartElement("row"); writer.WriteAttributeString("r", "1");
        var headers = new[] { "Code", "Revision", "Type", "Description", "State" };
        for (var column = 0; column < headers.Length; column++) InlineCell(writer, Address(column + 1, 1), headers[column], 3);
        writer.WriteEndElement();
        var ordered = notes.OrderBy(note => note.Code, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(note => note.IsCurrent).ThenBy(note => note.Revision, StringComparer.Ordinal).ToArray();
        for (var index = 0; index < ordered.Length; index++)
        {
            var row = index + 2;
            var note = ordered[index];
            writer.WriteStartElement("row"); writer.WriteAttributeString("r", row.ToString(CultureInfo.InvariantCulture));
            InlineCell(writer, Address(1, row), note.Code, 4);
            InlineCell(writer, Address(2, row), note.Revision, 4);
            InlineCell(writer, Address(3, row), note.Type.ToString(), 4);
            InlineCell(writer, Address(4, row), note.Description, 4);
            InlineCell(writer, Address(5, row), note.IsCurrent ? "Current" : "Historical", 4);
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
        writer.WriteStartElement("autoFilter"); writer.WriteAttributeString("ref", $"A1:E{Math.Max(1, ordered.Length + 1)}"); writer.WriteEndElement();
        writer.WriteStartElement("pageMargins");
        writer.WriteAttributeString("left", "0.25"); writer.WriteAttributeString("right", "0.25");
        writer.WriteAttributeString("top", "0.5"); writer.WriteAttributeString("bottom", "0.5");
        writer.WriteAttributeString("header", "0.2"); writer.WriteAttributeString("footer", "0.2"); writer.WriteEndElement();
        writer.WriteStartElement("pageSetup"); writer.WriteAttributeString("orientation", "landscape");
        writer.WriteAttributeString("fitToWidth", "1"); writer.WriteAttributeString("fitToHeight", "0"); writer.WriteEndElement();
        writer.WriteEndElement(); writer.Flush();
        return output.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\"", StringComparison.Ordinal);
    }

    private static string EndDetailLibraryWorksheet(IReadOnlyList<EndDetailTemplate> templates)
    {
        var output = new StringBuilder();
        using var writer = XmlWriter.Create(output, new XmlWriterSettings
        {
            OmitXmlDeclaration = false,
            Encoding = new UTF8Encoding(false),
            Indent = false
        });
        writer.WriteStartElement("worksheet", SpreadsheetNamespace);
        writer.WriteStartElement("sheetViews"); writer.WriteStartElement("sheetView");
        writer.WriteAttributeString("workbookViewId", "0");
        writer.WriteStartElement("pane"); writer.WriteAttributeString("ySplit", "1");
        writer.WriteAttributeString("topLeftCell", "A2"); writer.WriteAttributeString("activePane", "bottomLeft");
        writer.WriteAttributeString("state", "frozen"); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
        writer.WriteStartElement("cols");
        Column(writer, 1, 1, 16); Column(writer, 2, 2, 12); Column(writer, 3, 3, 45);
        Column(writer, 4, 9, 18); Column(writer, 10, 10, 14); Column(writer, 11, 12, 24); writer.WriteEndElement();
        writer.WriteStartElement("sheetData");
        writer.WriteStartElement("row"); writer.WriteAttributeString("r", "1");
        var headers = new[] { "Name", "Revision", "Description", "Top extension", "Seat / detail type",
            "Clearance", "Bearing depth", "Seat hole", "Bottom chord extension", "State", "Condition code", "Applicable supports" };
        for (var column = 0; column < headers.Length; column++) InlineCell(writer, Address(column + 1, 1), headers[column], 3);
        writer.WriteEndElement();
        var ordered = templates.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(item => item.IsCurrent).ThenBy(item => item.Revision, StringComparer.Ordinal).ToArray();
        for (var index = 0; index < ordered.Length; index++)
        {
            var row = index + 2;
            var item = ordered[index];
            writer.WriteStartElement("row"); writer.WriteAttributeString("r", row.ToString(CultureInfo.InvariantCulture));
            InlineCell(writer, Address(1, row), item.Name, 4);
            InlineCell(writer, Address(2, row), item.Revision, 4);
            InlineCell(writer, Address(3, row), item.Description, 4);
            InlineCell(writer, Address(4, row), item.Detail.TopExtension.ToArchitecturalExact(), 4);
            InlineCell(writer, Address(5, row), item.Detail.SeatType ?? "", 4);
            InlineCell(writer, Address(6, row), Optional(item.Detail.Clearance), 4);
            InlineCell(writer, Address(7, row), Optional(item.Detail.BearingDepth), 4);
            InlineCell(writer, Address(8, row), Optional(item.Detail.SeatHole), 4);
            InlineCell(writer, Address(9, row), Optional(item.Detail.BottomChordExtension), 4);
            InlineCell(writer, Address(10, row), item.IsCurrent ? "Current" : "Historical", 4);
            InlineCell(writer, Address(11, row), item.ConditionCode, 4);
            InlineCell(writer, Address(12, row), item.ApplicableSupports.IsEmpty ? "Any" : string.Join(", ",item.ApplicableSupports), 4);
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
        writer.WriteStartElement("autoFilter"); writer.WriteAttributeString("ref", $"A1:L{Math.Max(1, ordered.Length + 1)}"); writer.WriteEndElement();
        writer.WriteStartElement("pageMargins");
        writer.WriteAttributeString("left", "0.25"); writer.WriteAttributeString("right", "0.25");
        writer.WriteAttributeString("top", "0.5"); writer.WriteAttributeString("bottom", "0.5");
        writer.WriteAttributeString("header", "0.2"); writer.WriteAttributeString("footer", "0.2"); writer.WriteEndElement();
        writer.WriteStartElement("pageSetup"); writer.WriteAttributeString("orientation", "landscape");
        writer.WriteAttributeString("fitToWidth", "1"); writer.WriteAttributeString("fitToHeight", "0"); writer.WriteEndElement();
        writer.WriteEndElement(); writer.Flush();
        return output.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\"", StringComparison.Ordinal);
    }

    private static string Optional(Length? value) => value?.ToArchitecturalExact() ?? "";

    private static string Counts(IEnumerable<KeyValuePair<string, int>> counts) =>
        string.Join(", ", counts.Select(pair => $"{pair.Key}: {pair.Value}"));

    private static void Column(XmlWriter writer, int min, int max, decimal width)
    {
        writer.WriteStartElement("col"); writer.WriteAttributeString("min", min.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("max", max.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("width", width.ToString(CultureInfo.InvariantCulture)); writer.WriteAttributeString("customWidth", "1"); writer.WriteEndElement();
    }

    private static void InlineCell(XmlWriter writer, string reference, string value, int style)
    {
        writer.WriteStartElement("c"); writer.WriteAttributeString("r", reference); writer.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString("t", "inlineStr"); writer.WriteStartElement("is"); writer.WriteStartElement("t");
        if (value.Length != value.Trim().Length) writer.WriteAttributeString("xml", "space", null, "preserve");
        writer.WriteString(Clean(value)); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
    }

    private static void NumberCell(XmlWriter writer, string reference, int value, int style)
    {
        writer.WriteStartElement("c"); writer.WriteAttributeString("r", reference); writer.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
        writer.WriteStartElement("v"); writer.WriteString(value.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement(); writer.WriteEndElement();
    }

    private static string Clean(string value) => new(value.Where(c => c is '\t' or '\n' or '\r' || c >= ' ').ToArray());

    private static string Address(int column, int row) => $"{(char)('A' + column - 1)}{row}";

    private static void Merge(XmlWriter writer, string reference)
    {
        writer.WriteStartElement("mergeCell"); writer.WriteAttributeString("ref", reference); writer.WriteEndElement();
    }

    private static string CoreProperties(string title)
    {
        var escaped = System.Security.SecurityElement.Escape(title) ?? "Joist BOM";
        var timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        return $"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:dcterms="http://purl.org/dc/terms/" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"><dc:title>{escaped} — Joist Bill of Materials</dc:title><dc:creator>Joist Detailer</dc:creator><cp:lastModifiedBy>Joist Detailer</cp:lastModifiedBy><dcterms:created xsi:type="dcterms:W3CDTF">{timestamp}</dcterms:created><dcterms:modified xsi:type="dcterms:W3CDTF">{timestamp}</dcterms:modified></cp:coreProperties>""";
    }

    private const string ContentTypes = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/worksheets/sheet3.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/><Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/><Override PartName="/docProps/app.xml" ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/></Types>""";
    private const string PackageRelationships = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/><Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties" Target="docProps/app.xml"/></Relationships>""";
    private const string ApplicationProperties = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties" xmlns:vt="http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes"><Application>Joist Detailer</Application><AppVersion>1.0</AppVersion></Properties>""";
    private const string Workbook = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><bookViews><workbookView/></bookViews><sheets><sheet name="Joist BOM" sheetId="1" r:id="rId1"/><sheet name="Note Library" sheetId="2" r:id="rId2"/><sheet name="End Detail Library" sheetId="3" r:id="rId3"/></sheets><calcPr calcId="191029"/></workbook>""";
    private const string WorkbookRelationships = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet2.xml"/><Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet3.xml"/><Relationship Id="rId4" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>""";
    private const string Styles = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><fonts count="4"><font><sz val="10"/><name val="Aptos"/><family val="2"/></font><font><b/><sz val="18"/><color rgb="FFFFFFFF"/><name val="Aptos Display"/></font><font><i/><sz val="10"/><color rgb="FF684D12"/><name val="Aptos"/></font><font><b/><sz val="10"/><color rgb="FFFFFFFF"/><name val="Aptos"/></font></fonts><fills count="4"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF17365D"/><bgColor indexed="64"/></patternFill></fill><fill><patternFill patternType="solid"><fgColor rgb="FF2F75B5"/><bgColor indexed="64"/></patternFill></fill></fills><borders count="2"><border><left/><right/><top/><bottom/><diagonal/></border><border><left style="thin"><color rgb="FFD9E2F3"/></left><right style="thin"><color rgb="FFD9E2F3"/></right><top style="thin"><color rgb="FFD9E2F3"/></top><bottom style="thin"><color rgb="FFD9E2F3"/></bottom><diagonal/></border></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="5"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/><xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="center"/></xf><xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="center" wrapText="1"/></xf><xf numFmtId="0" fontId="3" fillId="3" borderId="1" xfId="0" applyAlignment="1"><alignment vertical="center" wrapText="1"/></xf><xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf></cellXfs><cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles></styleSheet>""";
}
