using System.Globalization;
using System.Xml.Linq;
using JoistDetailer.Core;
namespace JoistDetailer.Export;

public enum ExcelBomLayout { Review, SampleSchedule }
internal static class ExcelPrintBom
{
    private static readonly XNamespace Ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static XElement E(string name,params object[] content)=>new(Ns+name,content);
    private static XAttribute A(string name,object value)=>new(name,value);
    private static string Col(int n){var s="";while(n>0){n--;s=(char)('A'+n%26)+s;n/=26;}return s;}
    internal static string Xml(ProjectSnapshot project,IReadOnlyList<BomRow> rows,bool metric=false,bool selectedList=false,bool referenceAppearance=false,bool includeNotes=true)
    {
        // Four visible sequence columns follow the supplied PDF. Additional sequences receive continuation rows.
        var seq=rows.SelectMany(r=>r.BySequence.Keys).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        var batches=seq.Chunk(4).ToArray();if(batches.Length==0)batches=[[]];
        var data=E("sheetData");var merges=E("mergeCells");var rowNumber=0;
        XElement Row(double height){var r=E("row",A("r",++rowNumber),A("ht",height),A("customHeight",1));data.Add(r);return r;}
        void Cell(XElement row,int col,string value,int style=5,bool numeric=false)=>row.Add(numeric?E("c",A("r",Col(col)+rowNumber),A("s",style),E("v",value)):E("c",A("r",Col(col)+rowNumber),A("s",style),A("t","inlineStr"),E("is",E("t",A("{http://www.w3.org/XML/1998/namespace}space","preserve"),value))));
        void Merge(string range)=>merges.Add(E("mergeCell",A("ref",range)));
        if(referenceAppearance)
        {
            var lines=ReferenceNotes(project,rows,includeNotes);
            if(lines.Count>16)lines=["Refer to joist notes list"];
            for(var n=0;n<6;n++)
            {
                var lineCount=Enumerable.Range(0,3).Select(col=>col*6+n-1).Where(i=>i>=0&&i<lines.Count).Select(i=>lines[i].Split('\n').Sum(line=>Math.Max(1,(line.Length+64)/65))).DefaultIfEmpty(1).Max();
                var noteRow=Row(Math.Max(n==0?25:20,14*lineCount+6));
                for(var col=0;col<3;col++)
                {
                    var index=col*6+n-1;var first=col==0?1:col==1?8:16;var last=col==0?7:col==1?15:23;
                    Cell(noteRow,first,n==0&&col==0?"NOTES:":index>=0&&index<lines.Count?lines[index]:"",7);
                    Merge($"{Col(first)}{rowNumber}:{Col(last)}{rowNumber}");
                }
            }
        }
        else
        {
        var title=Row(26);Cell(title,1,project.ProjectName+" — JOIST BILL OF MATERIAL",6);Merge("A1:W1");
        var info=Row(24);Cell(info,1,"Project: "+project.Information.ProjectNumber+"    Location: "+project.Information.Location+"    Detailer: "+project.Information.Detailer+(metric?"    LENGTHS: mm":"")+(project.Information.JoistLengthAccuracyDenominator is {} precision?"    LENGTH ROUNDING: 1/"+precision+" inch":""),7);Merge("A2:W2");
        var notes=Row(28);Cell(notes,1,(selectedList?"SELECTED JOIST LIST. ":"NOTES: Refer to Notes and Reference Checks. ")+"C/C or CLEAR uses the recorded basis. Unknown end dimensions: ----. Rounding affects display only; engineering review required.",7);Merge("A3:W3");
        }
        foreach(var batch in batches)
        {
            var h=Row(26);var head=rowNumber;Cell(h,1,"SEQUENCE",6);Merge($"A{head}:D{head}");
            var headers=ReferenceJoistList.Headings;
            for(var i=0;i<headers.Length;i++){Cell(h,i+5,headers[i],6);Merge($"{Col(i+5)}{head}:{Col(i+5)}{head+1}");}
            var sh=Row(21);for(var i=0;i<4;i++)Cell(sh,i+1,i<batch.Length?batch[i]:"----",6);
            var first=rowNumber+1;var count=0;
            foreach(var row in rows.Where(r=>batch.Length==0 || batch.Any(r.BySequence.ContainsKey)).OrderBy(r=>long.TryParse(System.Text.RegularExpressions.Regex.Match(r.PieceMark,@"\d+$").Value,out var n)?n:long.MaxValue).ThenBy(r=>r.PieceMark,StringComparer.Ordinal))
            {
                var r=Row(30);var d=row.Definition;var quantity=batch.Length==0?row.Quantity:batch.Sum(k=>row.BySequence.GetValueOrDefault(k));count+=quantity;
                for(var i=0;i<4;i++)Cell(r,i+1,(!referenceAppearance||seq.Length>1) && i<batch.Length && row.BySequence.TryGetValue(batch[i],out var q)?q.ToString(CultureInfo.InvariantCulture):"----",5,(!referenceAppearance||seq.Length>1) && i<batch.Length && row.BySequence.ContainsKey(batch[i]));
                Cell(r,5,quantity.ToString(CultureInfo.InvariantCulture),5,true);
                var values=ReferenceJoistList.Values(project,row,metric,referenceAppearance);
                for(var i=0;i<values.Length;i++)Cell(r,i+6,values[i],i==values.Length-1?7:5);
            }
            var last=rowNumber;
            if(referenceAppearance)for(var blank=last-first+1;blank<20;blank++){var r=Row(22);for(var col=1;col<=23;col++)Cell(r,col,"");}
            var total=Row(26);
            if(referenceAppearance){Merge($"F{rowNumber}:G{rowNumber}");Merge($"H{rowNumber}:W{rowNumber}");}
            else Merge($"F{rowNumber}:W{rowNumber}");
            // Cache the correct value so non-calculating viewers show the same total as Excel.
            if(referenceAppearance)for(var i=1;i<=4;i++)Cell(total,i,"----");
            total.Add(E("c",A("r","E"+rowNumber),A("s",6),E("f",last>=first?$"SUM(E{first}:E{last})":"0"),E("v",count)));Cell(total,6,"TOTAL",referenceAppearance?7:6);if(referenceAppearance)Cell(total,8,"");
        }
        var widths=ReferenceJoistList.Widths;
        var columns=E("cols",widths.Select((w,i)=>E("col",A("min",i+1),A("max",i+1),A("width",w),A("customWidth",1))).ToArray());
        var sheet=E("worksheet",E("sheetPr",E("pageSetUpPr",A("fitToPage",1))),E("dimension",A("ref","A1:W"+rowNumber)),
            E("sheetViews",E("sheetView",A("workbookViewId",0),A("showGridLines",0),A("zoomScale",70),E("pane",A("ySplit",referenceAppearance?8:5),A("topLeftCell",referenceAppearance?"A9":"A6"),A("state","frozen"),A("activePane","bottomLeft")))),
            E("sheetFormatPr",A("defaultRowHeight",24)),columns,data,merges,
            E("printOptions",A("horizontalCentered",1)),E("pageMargins",A("left",.2),A("right",.2),A("top",.3),A("bottom",.3),A("header",.15),A("footer",.15)),
            E("pageSetup",A("paperSize",referenceAppearance?5:8),A("orientation","landscape"),A("fitToWidth",1),A("fitToHeight",0)),E("headerFooter",E("oddFooter",referenceAppearance?"":"&L"+project.ProjectName+"&RPage &P of &N")));
        return new XDocument(new XDeclaration("1.0","utf-8",null),sheet).ToString();
    }
    internal static List<string> ReferenceNotes(ProjectSnapshot project,IReadOnlyList<BomRow> rows,bool includeAssigned)=>ReferenceJoistList.Notes(project,rows,includeAssigned);
    internal static string NotesXml(IReadOnlyList<string> notes)
    {
        var data=E("sheetData");
        XElement Row(int row,string value,int style,double height)=>E("row",A("r",row),A("ht",height),A("customHeight",1),E("c",A("r","A"+row),A("s",style),A("t","inlineStr"),E("is",E("t",A("{http://www.w3.org/XML/1998/namespace}space","preserve"),value))));
        data.Add(Row(1,"NOTES",6,25));for(var i=0;i<notes.Count;i++)data.Add(Row(i+2,notes[i],7,Math.Max(24,16*(1+notes[i].Length/110))));
        return new XDocument(E("worksheet",E("sheetViews",E("sheetView",A("workbookViewId",0),A("showGridLines",0))),E("cols",E("col",A("min",1),A("max",1),A("width",120),A("customWidth",1))),data,E("pageMargins",A("left",.3),A("right",.3),A("top",.3),A("bottom",.3),A("header",0),A("footer",0)),E("pageSetup",A("paperSize",1),A("fitToWidth",1),A("fitToHeight",0)))).ToString();
    }
    internal static string Styles(string original)
    {
        var doc=XDocument.Parse(original);var root=doc.Root!;var fonts=root.Element(Ns+"fonts")!;var borders=root.Element(Ns+"borders")!;var xfs=root.Element(Ns+"cellXfs")!;
        var font=fonts.Elements().Count();fonts.Add(E("font",E("sz",A("val",10)),E("name",A("val","Arial"))));fonts.Add(E("font",E("b"),E("sz",A("val",11)),E("name",A("val","Arial"))));fonts.SetAttributeValue("count",fonts.Elements().Count());
        var border=borders.Elements().Count();borders.Add(E("border",new[]{"left","right","top","bottom"}.Select(n=>E(n,A("style","thin"),E("color",A("rgb","FF000000")))).Append(E("diagonal")).ToArray()));borders.SetAttributeValue("count",borders.Elements().Count());
        for(var i=0;i<3;i++)xfs.Add(E("xf",A("numFmtId",0),A("fontId",i==1?font+1:font),A("fillId",0),A("borderId",border),A("xfId",0),A("applyAlignment",1),E("alignment",A("horizontal",i==2?"left":"center"),A("vertical","center"),A("wrapText",1))));
        xfs.SetAttributeValue("count",xfs.Elements().Count());return doc.ToString();
    }
}
