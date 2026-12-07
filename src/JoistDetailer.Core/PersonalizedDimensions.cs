using System.Collections.Immutable;
namespace JoistDetailer.Core;

public sealed record PersonalizedOffsetData(string TopText,string BottomText,Length Distance,bool Right);
/// <summary>V13-intro@4:50 entered offset dimension. Text is annotation, not an arithmetic expression.</summary>
public static class PersonalizedDimensions
{
    public static DrawingAnnotation Create(ProjectSnapshot p,string plan,DrawingLineReference reference,PlanPoint at,PersonalizedOffsetData data)
    {
        var members=p.Supports.Any(s=>s.Id==reference.ElementId)||p.Joists.Any(j=>j.Id==reference.ElementId)?ImmutableArray.Create(reference.ElementId):[];
        var a=new DrawingAnnotation(Guid.NewGuid(),plan,AnnotationKind.PersonalizedOffset,at,default,"","",1,null,members){DimensionLineReferences=[reference],PersonalizedOffset=data};
        (p with {Annotations=p.Annotations.Add(a)}).Validate();return a;
    }
    public static void Validate(ProjectSnapshot p,DrawingAnnotation a)
    {
        var d=a.PersonalizedOffset??throw new ArgumentException("Enter personalized dimension text, distance and side.");
        if(a.Kind!=AnnotationKind.PersonalizedOffset || a.DimensionLineReferences.Length!=1 || !a.DetailAnchors.IsEmpty || !a.BridgingStations.IsEmpty || a.TextRotationDegrees!=0 || a.DetailTextHeight.Inches is <1 or >120 || d.Distance.Inches<=0)
            throw new ArgumentException("A personalized dimension needs one linked line, a positive entered distance and 1–120 inch text.");
        foreach(var text in new[]{d.TopText,d.BottomText})
            if(text is null || text.Length>256 || text.Any(char.IsControl))throw new ArgumentException("Top and bottom text must be single lines of up to 256 characters.");
        var r=a.DimensionLineReferences[0];var members=p.Supports.Any(s=>s.Id==r.ElementId)||p.Joists.Any(j=>j.Id==r.ElementId)?new[]{r.ElementId}:[];
        if(!members.ToHashSet().SetEquals(a.Members))throw new ArgumentException("Personalized dimension member and line references disagree.");
        _=LinkedDimensions.Resolve(p,a.Plan,r);_=Geometry(p,a);
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation a)
    {
        var d=a.PersonalizedOffset??throw new ArgumentException("Missing personalized dimension values.");var line=LinkedDimensions.Resolve(p,a.Plan,a.DimensionLineReferences.Single());
        var (ux,uy)=DimensionGeometry.Unit(line.Start,line.End);var distance=JoistGeometry.Distance(line.Start,line.End).Inches;
        // The grip is a world station projected onto the reference segment, matching the existing
        // wall-thickness tool. Right is clockwise from the stored start-to-end line direction.
        var station=decimal.Clamp((a.Start.X-line.Start.X).Inches*ux+(a.Start.Y-line.Start.Y).Inches*uy,0,distance);
        var side=d.Right?1m:-1m;var nx=uy*side;var ny=-ux*side;
        var first=GridGeometry.Round(new(new(line.Start.X.Inches+ux*station),new(line.Start.Y.Inches+uy*station)));
        var second=GridGeometry.Round(new(new(first.X.Inches+nx*d.Distance.Inches),new(first.Y.Inches+ny*d.Distance.Inches)));
        var angle=(decimal)(Math.Atan2((double)ny,(double)nx)*180/Math.PI);if(angle>90)angle-=180;if(angle<-90)angle+=180;
        var (tx,ty)=PlanTransform.Trig(angle);var center=new PlanPoint((first.X+second.X)*.5m,(first.Y+second.Y)*.5m);var h=a.DetailTextHeight;
        DraftLabel Label(string text,decimal sign)=>new(GridGeometry.Round(new(new(center.X.Inches-ty*h.Inches*1.2m*sign),new(center.Y.Inches+tx*h.Inches*1.2m*sign))),text,angle)
        {TextHeight=h,Style=new(){Height=h,Justification=TextJustification.MiddleCenter,Layer="DIMENSIONS"}};
        var labels=ImmutableArray.CreateBuilder<DraftLabel>();if(d.TopText.Length>0)labels.Add(Label(d.TopText,1));if(d.BottomText.Length>0)labels.Add(Label(d.BottomText,-1));
        // A single blank suppresses native numeric text while preserving editable measured geometry.
        return new([],labels.ToImmutable(),[new(first,second,d.Distance){FirstOrigin=first,SecondOrigin=second,TextOverride=" "}]);
    }
}
