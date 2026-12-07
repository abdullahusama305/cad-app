using System.Collections.Immutable;

namespace JoistDetailer.Core;

public sealed record BeamDrawingCircle(PlanPoint Center,Length Radius);
public sealed record BeamDrawingGeometry(ImmutableArray<DraftSegment> Lines,ImmutableArray<BeamDrawingCircle> Circles);

/// <summary>Explicit schematic drawing policy, shared by viewport and native export. No connection design.</summary>
public static class BeamDrawing
{
    public static BeamDetail? TransformDetail(BeamDetail? detail,OrthogonalTransform transform)=>detail is null?null:detail with
    {Orientation=transform.Operation is not (AssemblyTransform.MirrorHorizontal or AssemblyTransform.MirrorVertical)?detail.Orientation:detail.Orientation switch
        {BeamOrientation.Near=>BeamOrientation.Far,BeamOrientation.Far=>BeamOrientation.Near,_=>detail.Orientation}};
    public static ImmutableArray<DraftSegment> WidthLines(SupportElement beam)
    {
        var width=beam.Kind==SupportKind.ConcreteWall?beam.Thickness:beam.Label?.ShowWidth==true?beam.DisplaySectionWidth:null;
        if(width is not {} w || beam.Kind==SupportKind.Column)return [];
        if(beam.Curve is not null)return [];
        var ends=BeamWorkflows.DrawnSegment(beam);var (x,y)=DimensionGeometry.Unit(ends.Start,ends.End);
        PlanPoint Shift(PlanPoint p,decimal sign)=>GridGeometry.Round(new(new(p.X.Inches-y*w.Inches*.5m*sign),new(p.Y.Inches+x*w.Inches*.5m*sign)));
        return [new(Shift(ends.Start,1),Shift(ends.End,1)),new(Shift(ends.Start,-1),Shift(ends.End,-1))];
    }
    public static ImmutableArray<CircularArc> WidthArcs(SupportElement beam)
    {
        var width=beam.Kind==SupportKind.ConcreteWall?beam.Thickness:beam.Label?.ShowWidth==true?beam.DisplaySectionWidth:null;
        if(width is not {} w || CurvedSupports.DrawnArc(beam) is not {} arc)return [];
        if(w.Inches>=arc.Radius.Inches*2)throw new ArgumentException("Displayed width must be smaller than the arc diameter.");
        return [arc with {Radius=arc.Radius+w*.5m},arc with {Radius=arc.Radius-w*.5m}];
    }
    public static ImmutableArray<DraftSegment> ChannelCue(SupportElement beam)
    {
        if(beam.Kind!=SupportKind.Beam || beam.BeamDetail?.Orientation is not {} orientation || orientation==BeamOrientation.Unspecified || ApprovedDesignations.CurrentRecord(beam)?.Series is not ("C" or "MC"))return [];
        var ends=BeamWorkflows.DrawnSegment(beam);var (x,y)=CurvedSupports.Tangent(beam,.5m);var c=CurvedSupports.AtFraction(beam,.5m);
        // A fixed-size U direction cue, not an offset of the physical beam/web or a section projection.
        const decimal radius=6;
        var local=orientation switch
        {
            BeamOrientation.Near=>new[]{(-1m,-1m),(-1m,1m),(1m,1m),(1m,-1m)},
            BeamOrientation.Far=>new[]{(-1m,1m),(-1m,-1m),(1m,-1m),(1m,1m)},
            BeamOrientation.Top=>new[]{(1m,-1m),(-1m,-1m),(-1m,1m),(1m,1m)},
            _=>new[]{(-1m,-1m),(1m,-1m),(1m,1m),(-1m,1m)}
        };
        PlanPoint Point((decimal Along,decimal Normal) q)=>GridGeometry.Round(new(new(c.X.Inches+radius*(x*q.Along-y*q.Normal)),new(c.Y.Inches+radius*(y*q.Along+x*q.Normal))));
        return Enumerable.Range(0,3).Select(i=>new DraftSegment(Point(local[i]),Point(local[i+1]))).ToImmutableArray();
    }
    public static BeamDrawingGeometry StudGeometry(SupportElement beam,BeamStud stud,Length legacyRadius)
    {
        var kind=beam.BeamDetail?.StudGlyph??BeamStudGlyph.Legacy;
        if(kind==BeamStudGlyph.None)return new([],[]);
        var r=kind==BeamStudGlyph.Legacy?legacyRadius:beam.BeamDetail?.StudSymbolRadius??new Length(2.4m);
        if(r.Inches<=0)throw new ArgumentException("Stud drawing radius must be positive.");
        // Legacy cross arms follow global axes, preserving the previous viewport/export behavior.
        var (x,y)=kind==BeamStudGlyph.Legacy?(1m,0m):CurvedSupports.Tangent(beam,stud.Station.Inches/CurvedSupports.Length(beam).Inches);
        PlanPoint At(decimal along,decimal normal)=>GridGeometry.Round(new(new(stud.Position.X.Inches+r.Inches*(x*along-y*normal)),new(stud.Position.Y.Inches+r.Inches*(y*along+x*normal))));
        ImmutableArray<DraftSegment> lines=kind switch
        {
            BeamStudGlyph.Legacy or BeamStudGlyph.Cross or BeamStudGlyph.CircleCross=>[new(At(-1,0),At(1,0)),new(At(0,-1),At(0,1))],
            BeamStudGlyph.Tick=>[new(At(0,-1),At(0,1))],_=>[]
        };
        return new(lines,kind is BeamStudGlyph.Legacy or BeamStudGlyph.Circle or BeamStudGlyph.CircleCross?[new(stud.Position,r)]:[]);
    }
}
