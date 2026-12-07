using System.Collections.Immutable;
namespace JoistDetailer.Core;

public static class GirderDrawing
{
    public static AnnotationGeometry Elevation(ProjectSnapshot project,DrawingAnnotation a)
    {
        if(a.Members.Length!=1) throw new ArgumentException("A girder reference diagram links to exactly one detailed girder.");
        var s=project.Supports.SingleOrDefault(s=>s.Id==a.Members[0] && s.PlanId==a.Plan && s.GirderDetail is not null)
            ?? throw new ArgumentException("Girder diagram references a missing detailed girder or another plan.");
        var d=s.GirderDetail!; var span=GirderDetailing.Span(s); var x=a.Start.X; var y=a.Start.Y;
        var lines=ImmutableArray.CreateBuilder<DraftSegment>(); var labels=ImmutableArray.CreateBuilder<DraftLabel>();
        void Line(Length ax,Length ay,Length bx,Length by)=>lines.Add(new(new(ax,ay),new(bx,by)));
        void Text(Length tx,Length ty,string text)=>labels.Add(new(new(tx,ty),text) {TextHeight=new(4)});
        Line(x,y,x+span,y); Line(x,y-d.Depth,x+span,y-d.Depth); Line(x,y,x,y-d.Depth); Line(x+span,y,x+span,y-d.Depth);
        Text(x,y+new Length(60),$"{GirderDetailing.Label(s)} — {s.Section} — REFERENCE DIAGRAM");
        Text(x,y+new Length(48),"Recorded span / depth / panel stations; not a fabrication detail");
        Text(x,y-d.Depth-new Length(36),$"Depth {d.Depth.ToArchitecturalExact()} | Horizontal OAL {GirderDetailing.Overall(s).ToArchitecturalExact()}");
        string Value(Length? value)=>value?.ToArchitecturalExact() ?? "—";
        string End(EndDetail e)=>$"EXT {Value(e.TopExtension)} | Type {e.SeatType ?? "—"} | C {Value(e.Clearance)} | BD {Value(e.BearingDepth)} | SH {Value(e.SeatHole)} | BCX {Value(e.BottomChordExtension)}";
        Text(x,y-d.Depth-new Length(50),"START: "+End(d.Left)); Text(x,y-d.Depth-new Length(62),"END: "+End(d.Right));
        if(d.LeftSection is {} ls || d.RightSection is not null)Text(x,y-d.Depth-new Length(86),"Sections: "+(d.LeftSection?.Reference.Name??"Manual")+" / "+(d.RightSection?.Reference.Name??"Manual"));
        if(d.Left.SectionParameters is {} lp)Text(x,y-d.Depth-new Length(98),"START recorded: "+lp.Summary());
        if(d.Right.SectionParameters is {} rp)Text(x,y-d.Depth-new Length(110),"END recorded: "+rp.Summary());
        foreach(var panel in d.Panels.OrderBy(p=>p.Station.Inches))
        {
            Line(x+panel.Station,y+new Length(3),x+panel.Station,y-new Length(3));
            Text(x+panel.Station,y+new Length(10),panel.Tag);
            Text(x+panel.Station,y+new Length(22),"TL "+(panel.TotalKips?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "—"));
            Text(x+panel.Station,y+new Length(32),"LL "+(panel.LiveKips?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "—"));
            Text(x+panel.Station,y-d.Depth-new Length(12),$"{panel.Station.ToArchitecturalExact()}");
        }
        Text(x,y-d.Depth-new Length(74),"Panel loads in kips; — means not specified.");
        return new(lines.ToImmutable(),labels.ToImmutable(),[new(new(x,y-d.Depth-new Length(24)),new(x+span,y-d.Depth-new Length(24)),span)]);
    }
}
