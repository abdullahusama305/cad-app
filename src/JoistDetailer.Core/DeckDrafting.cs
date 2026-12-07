using System.Collections.Immutable;
namespace JoistDetailer.Core;

public sealed record StartDeckData(bool BottomToTop=false,decimal RotationDegrees=0);
public sealed record DeckZoneEdgeReference(Guid ZoneId,int EdgeIndex);
public sealed record EdgeOfDeckData(Length Length,bool Right=false,bool UseEos=false,decimal StationFraction=.5m)
{
    public DeckZoneEdgeReference? ZoneEdge {get;init;}
}
/// <summary>Source V08@2:12/2:24. Symbol stroke proportions and member-centerline normal dimension are explicit drawing policies, not engineering rules.</summary>
public static class DeckDrafting
{
    public static DrawingAnnotation CreateStart(string plan,PlanPoint at,StartDeckData data)=>new(Guid.NewGuid(),plan,AnnotationKind.StartDeck,at,at,"","",1,null,[]){StartDeck=data};
    public static DrawingAnnotation CreateEdge(ProjectSnapshot p,string plan,Guid memberId,EdgeOfDeckData data)
    {var at=Member(p,plan,memberId,data.StationFraction).At;return new(Guid.NewGuid(),plan,AnnotationKind.EdgeOfDeck,at,at,"","",1,null,[memberId]){EdgeOfDeck=data};}
    public static DrawingAnnotation CreateZoneEdge(ProjectSnapshot p,Guid zoneId,int edgeIndex,decimal fraction=.5m,bool useEos=false)
    {
        var zone=p.Annotations.SingleOrDefault(a=>a.Id==zoneId&&a.DeckZone is not null)??throw new ArgumentException("Select an existing deck zone.");
        var item=new DrawingAnnotation(Guid.NewGuid(),zone.Plan,AnnotationKind.EdgeOfDeck,default,default,"","",1,null,[])
            {EdgeOfDeck=new(new(1),false,useEos,fraction){ZoneEdge=new(zoneId,edgeIndex)}};
        var geometry=ZoneEdge(p,item);return item with {Start=geometry.Start,End=geometry.Start,EdgeOfDeck=item.EdgeOfDeck with {Length=geometry.Length}};
    }
    public static (PlanPoint Start,PlanPoint End,Length Length) ZoneEdge(ProjectSnapshot p,DrawingAnnotation a)
    {
        var d=a.EdgeOfDeck??throw new ArgumentException("Choose an Edge of Deck dimension.");var reference=d.ZoneEdge??throw new ArgumentException("Choose a zone-linked Edge of Deck dimension.");
        var zone=p.Annotations.SingleOrDefault(z=>z.Id==reference.ZoneId&&z.Plan==a.Plan&&z.DeckZone is not null)?.DeckZone??throw new ArgumentException("The Edge of Deck dimension needs its deck zone on this plan.");
        if(reference.EdgeIndex<0||reference.EdgeIndex>=zone.Boundary.Length||d.StationFraction is <0 or >1)throw new ArgumentException("The deck edge or station no longer exists. Remove or revise its dimension first.");
        var first=zone.Boundary[reference.EdgeIndex];var last=zone.Boundary[(reference.EdgeIndex+1)%zone.Boundary.Length];var(x,y)=DimensionGeometry.Unit(first,last);
        var at=GridGeometry.Round(new(new(first.X.Inches+(last.X.Inches-first.X.Inches)*d.StationFraction),new(first.Y.Inches+(last.Y.Inches-first.Y.Inches)*d.StationFraction)));
        var offset=(zone.EdgeOffsets.IsEmpty?zone.Preferences.ZoneOffset:zone.EdgeOffsets[reference.EdgeIndex]).Inches;
        var sign=Math.Sign(DeckZones.SignedArea(zone.Boundary));var end=GridGeometry.Round(new(new(at.X.Inches+y*offset*sign),new(at.Y.Inches-x*offset*sign)));
        return(at,end,new(decimal.Abs(offset)));
    }
    public static PlanPoint Anchor(ProjectSnapshot p,DrawingAnnotation a)=>a.EdgeOfDeck!.ZoneEdge is not null?ZoneEdge(p,a).Start:Member(p,a.Plan,a.Members.Single(),a.EdgeOfDeck.StationFraction).At;
    public static DrawingAnnotation MoveEdge(ProjectSnapshot p,DrawingAnnotation a,PlanPoint point)
    {
        var d=a.EdgeOfDeck??throw new ArgumentException("Choose an Edge of Deck dimension.");
        if(d.ZoneEdge is {} reference)
        {
            var zone=p.Annotations.Single(z=>z.Id==reference.ZoneId).DeckZone!;var first=zone.Boundary[reference.EdgeIndex];var last=zone.Boundary[(reference.EdgeIndex+1)%zone.Boundary.Length];var(x,y)=DimensionGeometry.Unit(first,last);
            var f=decimal.Clamp(((point.X-first.X).Inches*x+(point.Y-first.Y).Inches*y)/JoistGeometry.Distance(first,last).Inches,0,1);
            var moved=a with {EdgeOfDeck=d with {StationFraction=f}};var zoneAt=Anchor(p,moved);return moved with {Start=zoneAt,End=zoneAt};
        }
        var id=a.Members.Single();decimal fraction;
        if(p.Supports.FirstOrDefault(s=>s.Id==id)?.Curve is {} curve)fraction=curve.Fraction(point,true);
        else{var from=Member(p,a.Plan,id,0);var to=Member(p,a.Plan,id,1);fraction=decimal.Clamp(((point.X.Inches-from.At.X.Inches)*from.X+(point.Y.Inches-from.At.Y.Inches)*from.Y)/JoistGeometry.Distance(from.At,to.At).Inches,0,1);}
        var at=Member(p,a.Plan,id,fraction).At;return a with {Start=at,End=at,EdgeOfDeck=d with {StationFraction=fraction}};
    }
    public static (PlanPoint At,decimal X,decimal Y) Member(ProjectSnapshot p,string plan,Guid id,decimal fraction)
    {
        if(fraction is <0 or >1)throw new ArgumentException("Choose a station between 0 and 100 percent of the member.");
        var support=p.Supports.FirstOrDefault(s=>s.Id==id&&s.PlanId==plan);
        if(support is {Kind:SupportKind.Column})throw new ArgumentException("Edge of deck requires a joist, girder, beam or wall; a column is not a valid starting item.");
        if(support?.Curve is {} curve){var t=curve.UnitTangent(fraction);return(curve.Point(fraction),t.X,t.Y);}
        var joist=p.Joists.FirstOrDefault(j=>j.Id==id&&j.PlanId==plan);var pair=support is not null?(support.Start,support.End):joist?.Placement is {} placement?PlacementOperations.Resolve(placement,p.Supports,plan):throw new ArgumentException("Choose a placed joist, girder, beam or wall on this plan.");
        var(x,y)=DimensionGeometry.Unit(pair.Item1,pair.Item2);return(GridGeometry.Round(new(new(pair.Item1.X.Inches+(pair.Item2.X.Inches-pair.Item1.X.Inches)*fraction),new(pair.Item1.Y.Inches+(pair.Item2.Y.Inches-pair.Item1.Y.Inches)*fraction))),x,y);
    }
    public static void Validate(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.Quantity!=1||a.WeightPounds is not null||a.DetailAnchors.IsDefault||!a.DetailAnchors.IsEmpty||!a.DimensionLineReferences.IsEmpty||!a.BridgingStations.IsEmpty||a.DetailTextHeight.Inches is <1 or >120||a.DeckZone is not null||a.DeckLabel is not null||!a.DraftIntermediatePoints.IsEmpty)throw new ArgumentException("Deck drafting symbols have one instance, no material weight, and 1–120 inch text.");
        if(a.Kind==AnnotationKind.StartDeck)
        {if(a.StartDeck is not {} d||a.EdgeOfDeck is not null||!a.Members.IsEmpty||d.RotationDegrees is <-360 or >360)throw new ArgumentException("Start Deck needs an orientation, rotation within ±360° and a free placement point.");}
        else if(a.Kind==AnnotationKind.EdgeOfDeck)
        {if(a.EdgeOfDeck is not {} d||a.StartDeck is not null)throw new ArgumentException("Edge of Deck needs its dimension properties.");
            if(d.ZoneEdge is not null){if(!a.Members.IsEmpty||d.Length.Inches is <0 or >100000)throw new ArgumentException("A zone-edge dimension uses its zone reference, not member links.");_=ZoneEdge(p,a);}
            else{if(a.Members.Length!=1||d.Length.Inches is <=0 or >100000)throw new ArgumentException("Edge of Deck needs one member and a positive entered length within 100,000 inches.");_=Member(p,a.Plan,a.Members[0],d.StationFraction);}}
        else throw new ArgumentException("Choose Start Deck or Edge of Deck drafting.");
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.Kind==AnnotationKind.EdgeOfDeck)
        {
            var d=a.EdgeOfDeck!;
            if(d.ZoneEdge is not null)
            {
                var edge=ZoneEdge(p,a);var text=edge.Length.ToArchitecturalExact()+" "+(d.UseEos?"EOS":"EOD");
                // Zero extension is a real state. Keep an editable text witness instead of a degenerate CAD dimension.
                return edge.Length.Inches==0?new([], [new(edge.Start,text){TextHeight=a.DetailTextHeight,Style=new(){Height=a.DetailTextHeight,Layer="DIMENSIONS"}}],[]):new([],[],[new(edge.Start,edge.End,edge.Length){FirstOrigin=edge.Start,SecondOrigin=edge.End,TextOverride=text}]);
            }
            var at=Member(p,a.Plan,a.Members.Single(),d.StationFraction);var side=d.Right?-1:1;var end=GridGeometry.Round(new(new(at.At.X.Inches-at.Y*d.Length.Inches*side),new(at.At.Y.Inches+at.X*d.Length.Inches*side)));
            return new([],[],[new(at.At,end,d.Length){FirstOrigin=at.At,SecondOrigin=end,TextOverride=d.Length.ToArchitecturalExact()+" "+(d.UseEos?"EOS":"EOD")}]);
        }
        var start=a.StartDeck!;var h=a.DetailTextHeight.Inches;var(c,s)=PlanTransform.Trig(start.RotationDegrees);
        PlanPoint P(decimal x,decimal y)=>GridGeometry.Round(new(new(a.Start.X.Inches+x*c-y*s),new(a.Start.Y.Inches+x*s+y*c)));
        var lines=new[]{new DraftSegment(P(-h,0),P(h,0)),new(P(0,h),P(0,-h*5)),new(P(0,-h*5),P(-h,-h*3.5m)),new(P(0,-h*5),P(h,-h*3.5m))}.ToImmutableArray();
        return new(lines,[new(P(h*1.5m,h),"START\nDECK",PlanTransform.Normalize(start.RotationDegrees+(start.BottomToTop?90:0))){TextHeight=a.DetailTextHeight,Style=new(){Height=a.DetailTextHeight,Layer="DECK"}}],[]){Arcs=[new(a.Start,new(h),0,180),new(a.Start,new(h),180,360)]};
    }
}
