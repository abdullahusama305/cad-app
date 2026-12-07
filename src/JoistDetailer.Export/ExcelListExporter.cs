using System.Collections.Immutable;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using JoistDetailer.Core;

namespace JoistDetailer.Export;

public sealed record ExcelListOptions(ImmutableArray<string> Divisions)
{
    public bool ListByDivision {get;init;}=true;
    public bool IncludeDescriptionSheet {get;init;}
    public bool ReferenceAppearance {get;init;}=true;
    public bool IncludeNotes {get;init;}=true;
    public bool Metric {get;init;}

    public ImmutableArray<BomRow> Rows(ProjectSnapshot project)
    {
        if(Divisions.IsDefaultOrEmpty || Divisions.Distinct(StringComparer.Ordinal).Count()!=Divisions.Length)
            throw new ArgumentException("Choose at least one distinct division for the joist list.");
        var available=project.Joists.Select(j=>j.SequenceId).ToHashSet(StringComparer.Ordinal);
        if(Divisions.Any(d=>!available.Contains(d)))throw new ArgumentException("A selected division no longer exists. Reopen the list selection.");
        var groups=BomProjection.BuildDraft(project);
        var selected=Divisions.ToHashSet(StringComparer.Ordinal);
        var rows=groups.Where(r=>r.BySequence.Keys.Any(selected.Contains)).Select(r=>
        {
            if(r.NeedsRemark)throw new InvalidOperationException($"Selected piece mark {r.PieceMark} needs re-marking before list export.");
            var members=project.Joists.Where(j=>string.Equals(j.PieceMark,r.PieceMark,StringComparison.OrdinalIgnoreCase) && selected.Contains(j.SequenceId)).ToArray();
            return r with {Quantity=members.Length,BySequence=members.GroupBy(j=>j.SequenceId).ToImmutableSortedDictionary(g=>g.Key,g=>g.Count()),ByPlan=members.GroupBy(j=>j.PlanId).ToImmutableSortedDictionary(g=>g.Key,g=>g.Count())};
        }).ToImmutableArray();
        if(rows.IsEmpty)throw new ArgumentException("The selected divisions have no joists.");
        return rows;
    }
}

/// <summary>Selected joist lists, separate from the complete project/audit workbook.</summary>
public static class ExcelListExporter
{
    private static readonly XNamespace S="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace R="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace P="http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace C="http://schemas.openxmlformats.org/package/2006/content-types";
    public static void Save(string path,ProjectSnapshot project,ExcelListOptions options)
    {
        var rows=options.Rows(project);
        var sheets=new List<(string Name,string Xml)>();var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string SheetName(string proposed)
        {
            var stem=new string(proposed.Select(c=>"[]:*?/\\".Contains(c)?'_':c).ToArray()).Trim('\'');if(stem.Length==0)stem="List";
            var result=stem[..Math.Min(31,stem.Length)];var number=2;
            while(!used.Add(result)){var suffix=" "+number++;result=stem[..Math.Min(31-suffix.Length,stem.Length)]+suffix;}return result;
        }
        if(options.ListByDivision)
            foreach(var division in options.Divisions)
            {
                var subset=new ExcelListOptions([division]).Rows(project);
                sheets.Add((SheetName("Division "+division),ExcelPrintBom.Xml(project with {ProjectName=project.ProjectName+" — Division "+division},subset,options.Metric,true,options.ReferenceAppearance,options.IncludeNotes)));
            }
        else sheets.Add((SheetName("Joist BOM Print"),ExcelPrintBom.Xml(project,rows,options.Metric,true,options.ReferenceAppearance,options.IncludeNotes)));
        var printSheets=sheets.Count;
        if(options.ReferenceAppearance && ExcelPrintBom.ReferenceNotes(project,rows,options.IncludeNotes).Count>16)
        {
            var values=ExcelPrintBom.ReferenceNotes(project,rows,options.IncludeNotes);
            sheets.Add((SheetName("Notes"),ExcelPrintBom.NotesXml(values)));
        }
        else if(options.IncludeNotes && !options.ReferenceAppearance)
        {
            var notes=rows.SelectMany(r=>r.Definition.Notes).Distinct().OrderBy(n=>n.Code,StringComparer.Ordinal).ThenBy(n=>n.ContentRevision,StringComparer.Ordinal);
            sheets.Add((SheetName("Notes"),ExcelReviewSheets.Xml(new("Notes","Notes assigned to the selected joists",["Code","Revision","Text"],notes.Select(n=>new[]{n.Code,n.ContentRevision,project.NoteLibrary.FirstOrDefault(d=>d.Code==n.Code && d.Revision==n.ContentRevision)?.Description??"Unresolved note text"})))));
        }
        if(options.IncludeDescriptionSheet)
        {
            var selected=options.Divisions.ToHashSet(StringComparer.Ordinal);
            var warnings=EngineeringReview.Build(project).Where(r=>project.Joists.Any(j=>j.Id==r.Id && selected.Contains(j.SequenceId)) && (r.NeedsAttention || r.RetainedNonstandard || r.ExpiredSelection))
                .Select(r=>new[]{"Engineering review",r.Mark+" / "+r.Designation+": "+r.Check.Status+" — "+r.Check.Reason+(r.RetainedNonstandard?" (retained nonstandard)":"")+(r.ExpiredSelection?" (selection expired)":"")});
            string[][] description=[["Project",project.ProjectName],["Project number",project.Information.ProjectNumber],["Location",project.Information.Location],["Divisions (output order)",string.Join(", ",options.Divisions)],["Joist quantity",rows.Sum(r=>r.Quantity).ToString(CultureInfo.InvariantCulture)],["Distinct marks",rows.Length.ToString(CultureInfo.InvariantCulture)],["Lengths",options.Metric?"Millimeters; exact decimal conversion from saved inches":"Architectural imperial inches"],["Rounding",project.Information.JoistLengthAccuracyDenominator is {} accuracy?"Nearest 1/"+accuracy+" inch; midpoints away from zero; geometry remains exact":"Exact saved dimensions"],["Scope","Selected joists only. Does not contain girder, bridging, deck or complete project audit schedules."],["Approval","Drafting list; engineering review required."]];
            sheets.Add((SheetName("Description"),ExcelReviewSheets.Xml(new("Description","Joist list export description",["Field","Value"],description.Concat(warnings)))));
        }
        SaveSheets(path,sheets,printSheets,options.ReferenceAppearance?8:3);
    }

    internal static void SaveSheets(string path,IReadOnlyList<(string Name,string Xml)> sheets,int printSheets,int titleRows=3,string? styles=null)
    {
        if(sheets.Count==0)throw new ArgumentException("A workbook needs at least one worksheet.");
        var absolute=Path.GetFullPath(path);if(!Directory.Exists(Path.GetDirectoryName(absolute)))throw new DirectoryNotFoundException("Choose an existing export folder.");
        var temporary=absolute+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var zip=new ZipArchive(stream,ZipArchiveMode.Create))
            {
                void Add(string name,string xml){using var writer=new StreamWriter(zip.CreateEntry(name).Open(),new UTF8Encoding(false));writer.Write(xml);}
                XElement Rel(string id,string type,string target)=>new(P+"Relationship",new XAttribute("Id",id),new XAttribute("Type",R.NamespaceName+"/"+type),new XAttribute("Target",target));
                Add("_rels/.rels",new XDocument(new XElement(P+"Relationships",Rel("rId1","officeDocument","xl/workbook.xml"))).ToString());
                var workbook=new XElement(S+"workbook",new XAttribute(XNamespace.Xmlns+"r",R),new XElement(S+"bookViews",new XElement(S+"workbookView",new XAttribute("activeTab",0))),new XElement(S+"sheets",sheets.Select((s,i)=>new XElement(S+"sheet",new XAttribute("name",s.Name),new XAttribute("sheetId",i+1),new XAttribute(R+"id","rId"+(i+1))))));
                workbook.Add(new XElement(S+"definedNames",sheets.Take(printSheets).Select((s,i)=>new XElement(S+"definedName",new XAttribute("name","_xlnm.Print_Titles"),new XAttribute("localSheetId",i),"'"+s.Name.Replace("'","''")+"'!$1:$"+titleRows))));
                Add("xl/workbook.xml",new XDocument(workbook).ToString());
                Add("xl/_rels/workbook.xml.rels",new XDocument(new XElement(P+"Relationships",sheets.Select((_,i)=>Rel("rId"+(i+1),"worksheet","worksheets/sheet"+(i+1)+".xml")),Rel("rId"+(sheets.Count+1),"styles","styles.xml"))).ToString());
                XElement Type(string name,string content)=>new(C+"Override",new XAttribute("PartName",name),new XAttribute("ContentType",content));
                Add("[Content_Types].xml",new XDocument(new XElement(C+"Types",new XElement(C+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),new XElement(C+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")),Type("/xl/workbook.xml","application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),Type("/xl/styles.xml","application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"),sheets.Select((_,i)=>Type("/xl/worksheets/sheet"+(i+1)+".xml","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")))).ToString());
                Add("xl/styles.xml",styles??ExcelPrintBom.Styles(ExcelBomExporter.BaseStyles));
                for(var i=0;i<sheets.Count;i++)Add("xl/worksheets/sheet"+(i+1)+".xml",sheets[i].Xml);
            }
            File.Move(temporary,absolute,true);
        }
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
}
