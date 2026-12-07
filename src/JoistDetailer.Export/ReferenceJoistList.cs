using System.Collections.Immutable;
using System.Globalization;
using JoistDetailer.Core;
namespace JoistDetailer.Export;

/// <summary>Printed U.S. table observed in supplied project BOMs; the editable screen is a separate view.</summary>
public static class ReferenceJoistList
{
    public static ImmutableArray<string> Headings=>["QTY","MARK","TYPE","ELEV. / SLOPE","EXTL","C/C OR CLEAR","EXTR","FL / TYPE","CL","FR / TYPE","CR","BDL","BDR","SHL","SHR","BCXL","BCXR","OAL","NOTES"];
    public static ImmutableArray<double> Widths=>[5,5,5,5,6,9,16,11,11,16,11,8,9,8,9,10,10,10,10,10,10,16,46];
    public static IEnumerable<BomRow> Ordered(IEnumerable<BomRow> rows)=>rows.OrderBy(r=>long.TryParse(System.Text.RegularExpressions.Regex.Match(r.PieceMark,@"\d+$").Value,out var n)?n:long.MaxValue).ThenBy(r=>r.PieceMark,StringComparer.Ordinal);
    public static string[] Values(ProjectSnapshot p,BomRow row,bool metric,bool normalizeDesignation=true)
    {
        var d=row.Definition;string L(Length? value)=>ProjectLengthDisplay.Format(value,p.Information,metric);
        return [row.PieceMark,normalizeDesignation?ApprovedDesignations.Normalize(d.Designation):d.Designation,!string.IsNullOrWhiteSpace(d.Slope)?d.Slope:JoistGeometry.Calculate(d).SlopePerFoot is {} slope?slope.ToString("0.######",CultureInfo.InvariantCulture)+" in/ft":"----",L(d.Left.TopExtension),L(d.ReferenceLength),L(d.Right.TopExtension),d.Left.SeatType??"----",L(d.Left.Clearance),d.Right.SeatType??"----",L(d.Right.Clearance),L(d.Left.BearingDepth),L(d.Right.BearingDepth),L(d.Left.SeatHole),L(d.Right.SeatHole),L(d.Left.BottomChordExtension),L(d.Right.BottomChordExtension),L(d.HorizontalOverallLength),string.Join(", ",d.Notes.Select(n=>n.Code=="DT"?"DT":"("+n.Code+")"))];
    }
    public static List<string> Notes(ProjectSnapshot project,IReadOnlyList<BomRow> rows,bool includeAssigned)
    {
        var typical=project.NoteLibrary.Where(n=>n.IsCurrent&&n.Type==ProjectNoteType.TypicalJoist).Select(n=>n.Description);
        IEnumerable<string> assigned=includeAssigned?rows.SelectMany(r=>r.Definition.Notes).Distinct().OrderBy(n=>n.Code,StringComparer.Ordinal).ThenBy(n=>n.ContentRevision,StringComparer.Ordinal)
            .Select(n=>project.NoteLibrary.FirstOrDefault(d=>string.Equals(d.Code,n.Code,StringComparison.OrdinalIgnoreCase)&&d.Revision==n.ContentRevision)).Where(n=>n is not null).Select(n=>"("+n!.Code+") "+n.Description):[];
        return typical.Concat(assigned).ToList();
    }
}
