using System.Collections.Immutable;

namespace JoistDetailer.Core;

public enum TextJustification { TopLeft, TopCenter, TopRight, MiddleLeft, MiddleCenter, MiddleRight, BottomLeft, BottomCenter, BottomRight }
public sealed record DrawingTextStyle
{
    public string Font { get; init; } = "Arial";
    public Length Height { get; init; } = new(12);
    public bool Bold { get; init; }
    public bool Italic { get; init; }
    public bool Underline { get; init; }
    public TextJustification Justification { get; init; }
    public string Layer { get; init; } = "TEXT";
    public static string[] Fonts => ["Arial", "Arial Narrow", "Courier New", "Times New Roman"];
    public void Validate(ProjectSnapshot project)
    {
        if (!Fonts.Contains(Font) || Height.Inches is < .125m or > 120 || !Enum.IsDefined(Justification))
            throw new ArgumentException("Choose a listed font, valid justification and text height from 1/8 to 120 inches.");
        if (!project.Settings.Layers.Any(l => l.Name == Layer)) throw new ArgumentException("Choose an existing drawing layer.");
    }
    public static void ValidateText(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (text.Length > 5000 || text.Count(c => c == '\n') > 49 || text.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')))
            throw new ArgumentException("Text supports up to 5000 characters and 50 lines, without control characters.");
    }
}

public sealed record GroupBarMemberOffset(Guid MemberId,PlanPoint Offset);
public sealed record GroupBarRun(ImmutableArray<Guid> Members,string Name,PlanPoint Start,PlanPoint End,PlanPoint Label,PlanPoint Offset,decimal Angle);

/// <summary>Contiguous label runs, ordered geometrically rather than by mark or selection order.</summary>
public static class DesignationBars
{
    public static string Depth(ProjectSnapshot project,Guid id)
    {
        decimal? depth;
        if(project.Supports.FirstOrDefault(s=>s.Id==id) is {} support)
            depth=support.GirderDetail?.Depth.Inches??ApprovedDesignations.CurrentRecord(support)?.NominalDepthInches;
        else
        {
            var j=project.Joists.Single(j=>j.Id==id);
            depth=ApprovedDesignations.Lookup(j.Definition.Designation,ApprovedDesignations.JoistCategory(j.Definition.Designation)).Record?.NominalDepthInches;
        }
        return depth is >0 ? depth.Value.ToString("0.######",System.Globalization.CultureInfo.InvariantCulture)+"\"" : "DEPTH ?";
    }
    public static ImmutableArray<GroupBarRun> Runs(ProjectSnapshot project,DrawingAnnotation item)
    {
        var members = item.Members.Select(id => {
            var offset=item.GroupBarOffsets.FirstOrDefault(o=>o.MemberId==id)?.Offset??default;
            if (project.Supports.FirstOrDefault(s => s.Id == id) is {} s)
            {var label=item.UsePieceMarkBars?s.GirderMark?.PieceMark??s.Name:item.UseNumericDepth?Depth(project,id):s.Section is {} section?ApprovedDesignations.Normalize(section):"UNASSIGNED";return(id,s.Start,s.End,Name:label,Key:item.UseNumericDepth && label=="DEPTH ?"?id.ToString():label,Offset:offset);}
            var j = project.Joists.Single(j => j.Id == id);
            var ends = PlacementOperations.Resolve(j.Placement!, project.Supports, item.Plan);
            var name=item.UsePieceMarkBars?j.PieceMark:item.UseNumericDepth?Depth(project,id):ApprovedDesignations.Normalize(j.Definition.Designation);
            return (id,ends.Start, ends.End, Name:name,Key:item.UseNumericDepth && name=="DEPTH ?"?id.ToString():name,Offset:offset);
        }).ToArray();
        var layout = DimensionGeometry.Parallel(members.Select(m => (m.Start,m.End)).ToArray(),item.Start);
        var (mx,my) = DimensionGeometry.Unit(members[0].Start,members[0].End);
        var nx=my;var ny=-mx;if(nx<0 || nx==0 && ny<0){nx=-nx;ny=-ny;}
        var ordered = members.Select(m => (Station:new Length(JoistGeometry.Round(m.Start.X.Inches*nx+m.Start.Y.Inches*ny)),m.id,m.Name,m.Key,m.Offset)).OrderBy(m=>m.Station.Inches).ToArray();
        var height=(item.TextStyle??new()).Height.Inches;var runs=ImmutableArray.CreateBuilder<GroupBarRun>();
        var angle=(decimal)(Math.Atan2((double)ny,(double)nx)*180/Math.PI);
        for(var start=0;start<ordered.Length;)
        {
            var end=start;while(end+1<ordered.Length && ordered[end+1].Key==ordered[start].Key && ordered[end+1].Offset==ordered[start].Offset)end++;
            var offset=ordered[start].Offset;PlanPoint At(PlanPoint p)=>GridGeometry.Round(new(p.X+offset.X,p.Y+offset.Y));
            var center=layout.At((ordered[start].Station+ordered[end].Station)*.5m);
            var label=At(new(new(center.X.Inches-ny*height*.25m),new(center.Y.Inches+nx*height*.25m)));
            runs.Add(new(ordered[start..(end+1)].Select(m=>m.id).ToImmutableArray(),ordered[start].Name,At(layout.At(ordered[start].Station)),At(layout.At(ordered[end].Station)),label,offset,angle));
            start=end+1;
        }
        return runs.ToImmutable();
    }
    public static DrawingAnnotation MoveRun(ProjectSnapshot p,DrawingAnnotation item,int runIndex,PlanPoint delta)
    {
        var runs=Runs(p,item);if(runIndex<0 || runIndex>=runs.Length)throw new ArgumentException("Choose an existing bar run.");
        var run=runs[runIndex];var moved=GridGeometry.Round(new(run.Offset.X+delta.X,run.Offset.Y+delta.Y));
        return item with {GroupBarOffsets=item.Members.Select(id=>new GroupBarMemberOffset(id,run.Members.Contains(id)?moved:item.GroupBarOffsets.FirstOrDefault(o=>o.MemberId==id)?.Offset??default)).Where(o=>o.Offset!=default).ToImmutableArray()};
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot project,DrawingAnnotation item)
    {
        var style=(item.TextStyle??new(){Bold=item.UsePieceMarkBars}) with {Justification=TextJustification.BottomCenter};var height=style.Height.Inches;
        var lines=ImmutableArray.CreateBuilder<DraftSegment>();var labels=ImmutableArray.CreateBuilder<DraftLabel>();var triangles=ImmutableArray.CreateBuilder<DraftTriangle>();
        foreach(var run in Runs(project,item))
        {
            if(run.Start!=run.End)
            {
                var (nx,ny)=DimensionGeometry.Unit(run.Start,run.End);var arrow=decimal.Min(height*.9m,JoistGeometry.Distance(run.Start,run.End).Inches/3);
                PlanPoint Shift(PlanPoint p,decimal along,decimal above)=>GridGeometry.Round(new(new(p.X.Inches+nx*along-ny*above),new(p.Y.Inches+ny*along+nx*above)));
                lines.Add(new(run.Start,run.End));triangles.Add(new(run.Start,Shift(run.Start,arrow,arrow*.3m),Shift(run.Start,arrow,-arrow*.3m)));triangles.Add(new(run.End,Shift(run.End,-arrow,arrow*.3m),Shift(run.End,-arrow,-arrow*.3m)));
            }
            var text=item.UsePieceMarkBars?(run.Members.Length==1?run.Name:$"{run.Members.Length} - {run.Name}"):$"({run.Members.Length}) {run.Name}";
            labels.Add(new(run.Label,text,run.Angle+item.TextRotationDegrees){Style=style,TextHeight=style.Height});
        }
        return new(lines.ToImmutable(),labels.ToImmutable(),[]) {Triangles=triangles.ToImmutable()};
    }
}
