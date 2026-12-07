using System.Collections.Immutable;
namespace JoistDetailer.Core;

public enum DimensionDirection { Horizontal, Vertical, Aligned }
/// <summary>Position is an absolute free point or an exact offset from a linked member's start/midpoint/end.</summary>
public sealed record DrawingAnchor(Guid? MemberId,LabelAnchor Location,PlanPoint Position)
{
    public PlanPoint Resolve(ProjectSnapshot p,string plan)
    {
        if(!Enum.IsDefined(Location)) throw new ArgumentException("Choose a start, midpoint or end anchor.");
        if(MemberId is not {} id) return Position;
        var s=p.Supports.SingleOrDefault(s=>s.Id==id && s.PlanId==plan);
        var j=p.Joists.SingleOrDefault(j=>j.Id==id && j.PlanId==plan);
        if(s?.Curve is not null)return CurvedSupports.LabelPosition(s with {Label=new(Location,true,false,false,0,Position)});
        var pair=s is not null?(s.Start,s.End):j?.Placement is {} placement?PlacementOperations.Resolve(placement,p.Supports,plan):throw new ArgumentException("Detail anchor references a missing/unplaced member or another plan.");
        return new MemberLabel(Location,true,false,false,0,Position).Position(pair.Item1,pair.Item2);
    }
}
public static class DetailMarkup
{
    public static ImmutableArray<Guid> References(IEnumerable<DrawingAnchor> anchors)=>anchors.Where(a=>a.MemberId is not null).Select(a=>a.MemberId!.Value).Distinct().ToImmutableArray();
    internal static void Validate(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.IsLeaderPath){LeaderPaths.Validate(p,a);return;}
        if(a.TextRotationDegrees!=0 || a.DetailTextHeight.Inches is <1 or >120 || !Enum.IsDefined(a.DimensionDirection)) throw new ArgumentException("Detail markup uses upright text, 1–120 inches high, and a horizontal/vertical/aligned dimension direction.");
        ArgumentNullException.ThrowIfNull(a.DetailNumber); ArgumentNullException.ThrowIfNull(a.SheetReference);
        if(a.Text.Length>5000 || a.Text.Count(c=>c=='\n')>49) throw new ArgumentException("Limit a leader note to 50 lines and 5000 characters.");
        if(a.Kind==AnnotationKind.SeatConnectionDiagram)
        {
            if(a.Members.Length!=1 || !a.DetailAnchors.IsEmpty || !SeatConnections.Ends(p).Any(e=>e.Id==a.Members[0] && e.Plan==a.Plan && e.Left==a.ConnectionAtStart && e.End.Connection is not null)) throw new ArgumentException("A connection diagram requires one joist/girder end with entered seat geometry on its plan.");
        }
        else if(a.Kind==AnnotationKind.JoistEndDiagram)
        {
            if(a.Members.Length!=1 || !a.DetailAnchors.IsEmpty || !p.Joists.Any(j=>j.Id==a.Members[0] && j.PlanId==a.Plan)) throw new ArgumentException("A joist end diagram requires one joist on its plan.");
        }
        else
        {
            if(a.DetailAnchors.Length!=(a.Kind==AnnotationKind.PointDimension?2:1) || a.DetailAnchors.Any(t=>t is null)) throw new ArgumentException("A leader needs one point; a dimension needs two points.");
            if(!References(a.DetailAnchors).ToHashSet().SetEquals(a.Members)) throw new ArgumentException("Detail member references disagree with their anchors.");
            foreach(var anchor in a.DetailAnchors) _=anchor.Resolve(p,a.Plan);
            if(a.Kind==AnnotationKind.LeaderNote && string.IsNullOrWhiteSpace(a.Text) && (!a.ShowMemberSummary || a.Members.IsEmpty)) throw new ArgumentException("Enter leader text or enable a linked member summary.");
            if(a.Kind==AnnotationKind.DetailCallout && (string.IsNullOrWhiteSpace(a.DetailNumber) || string.IsNullOrWhiteSpace(a.SheetReference) || a.DetailNumber.Length>20 || a.SheetReference.Length>20 || a.DetailNumber.Any(char.IsControl) || a.SheetReference.Any(char.IsControl))) throw new ArgumentException("Enter detail and sheet references of 1–20 characters without line breaks.");
        }
        if(a.BridgingStations.IsDefault || !a.BridgingStations.IsEmpty) throw new ArgumentException("Detail markup cannot store bridging stations.");
        _=Geometry(p,a);
    }
    public static string MemberSummary(ProjectSnapshot p,Guid id)
    {
        var j=p.Joists.FirstOrDefault(j=>j.Id==id);
        if(j is not null) return $"{j.PieceMark}{(BomProjection.BuildRows(p).Any(r=>r.PieceMark==j.PieceMark && r.NeedsRemark)?" *":"")} — {ApprovedDesignations.Normalize(j.Definition.Designation)}";
        var s=p.Supports.Single(s=>s.Id==id); return $"{GirderDetailing.Label(s)}{(GirderDetailing.NeedsRemark(p,s)?" *":"")} — {(s.Section is {} section?ApprovedDesignations.Normalize(section):s.Kind.ToString())}";
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.IsLeaderPath)return LeaderPaths.Geometry(a);
        if(a.Kind==AnnotationKind.SeatConnectionDiagram)
        {
            var end=SeatConnections.Ends(p).Single(e=>e.Id==a.Members.Single() && e.Plan==a.Plan && e.Left==a.ConnectionAtStart);
            var joist=p.Joists.FirstOrDefault(j=>j.Id==end.Id);
            var status="Bearing depth "+(end.End.BearingDepth?.ToArchitecturalExact() ?? "unknown")+(joist is null?"": " | "+SeatDepthReferences.Status(joist.Definition,a.ConnectionAtStart));
            return SeatConnections.Diagram(end.End.Connection ?? throw new ArgumentException("The referenced seat connection was cleared. Remove its diagram before clearing it."),a.Start,a.DetailTextHeight,MemberSummary(p,end.Id)+(a.ConnectionAtStart?" START":" END"),status);
        }
        var lines=ImmutableArray.CreateBuilder<DraftSegment>(); var labels=ImmutableArray.CreateBuilder<DraftLabel>(); var dims=ImmutableArray.CreateBuilder<DraftDimension>(); var arcs=ImmutableArray.CreateBuilder<DraftArc>();
        var h=a.DetailTextHeight; var at=a.Start;
        void Line(PlanPoint x,PlanPoint y) {if(x!=y) lines.Add(new(x,y));}
        void Text(PlanPoint point,string value)=>labels.Add(new(point,value) {TextHeight=h});
        string L(Length? n)=>n is null?"—":ProjectLengthDisplay.Format(n,p.Information);
        if(a.Kind==AnnotationKind.JoistEndDiagram)
        {
            var j=p.Joists.Single(j=>j.Id==a.Members.Single() && j.PlanId==a.Plan); var d=j.Definition;
            var calculated=JoistGeometry.Calculate(d);
            var rise=d.SlopeGeometry?.Rise ?? Length.Zero;
            var left=new PlanPoint(at.X-d.Left.TopExtension,at.Y+(calculated.StartTipElevation ?? Length.Zero));
            var right=new PlanPoint(at.X+d.ReferenceLength+d.Right.TopExtension,at.Y+(calculated.EndTipElevation ?? Length.Zero));
            var top=new Length(Math.Max(at.Y.Inches,Math.Max(left.Y.Inches,right.Y.Inches)));
            var bottom=new Length(Math.Min(at.Y.Inches,Math.Min(left.Y.Inches,right.Y.Inches)));
            Line(left,right);
            foreach(var bearing in new[] {at,new PlanPoint(at.X+d.ReferenceLength,at.Y+rise)}) lines.Add(new(new(bearing.X,bearing.Y-h*2),new(bearing.X,bearing.Y+h*2)){StyleLayer="BEARING"});
            Text(new(left.X,top+h*10),MemberSummary(p,j.Id)+" — RECORDED END DETAILS");
            Text(new(left.X,top+h*8),d.SlopeGeometry is null?"Reference diagram only; no slope, chord, web or connection design":"Straight-line slope geometry; no chord, web or connection design");
            Text(new(left.X,top+h*6),"Reference basis: "+d.ReferenceBasis+" | Slope description: "+(d.Slope ?? "—"));
            dims.Add(new(new(at.X,bottom-h*4),new(at.X+d.ReferenceLength,bottom-h*4),d.ReferenceLength) {FirstOrigin=at,SecondOrigin=new(at.X+d.ReferenceLength,at.Y+rise),TextOverride=p.Information.JoistLengthAccuracyDenominator is null?null:L(d.ReferenceLength)});
            dims.Add(new(new(left.X,bottom-h*8),new(right.X,bottom-h*8),d.HorizontalOverallLength) {FirstOrigin=left,SecondOrigin=right,TextOverride=p.Information.JoistLengthAccuracyDenominator is null?null:L(d.HorizontalOverallLength)});
            string End(EndDetail e)=>$"EXT {L(e.TopExtension)} | Type {e.SeatType ?? "—"} | C {L(e.Clearance)} | BD {L(e.BearingDepth)} | SH {L(e.SeatHole)} | BCX {L(e.BottomChordExtension)}";
            Text(new(left.X,bottom-h*12),"START: "+End(d.Left)); Text(new(left.X,bottom-h*14),"END: "+End(d.Right));
            if(d.Left.SectionParameters is {} lp)Text(new(left.X,bottom-h*22),"START recorded: "+lp.Summary());
            if(d.Right.SectionParameters is {} rp)Text(new(left.X,bottom-h*24),"END recorded: "+rp.Summary());
            Text(new(left.X,bottom-h*16),$"Templates: {d.LeftTemplate?.ToString() ?? "Manual"} / {d.RightTemplate?.ToString() ?? "Manual"}");
            Text(new(left.X,bottom-h*18),"Notes: "+string.Join("; ",d.Notes.Select(n=>n.Code+" / "+n.ContentRevision)));
            if(d.Left.DepthReference is not null || d.Right.DepthReference is not null)
                Text(new(left.X,bottom-h*20),SeatDepthReferences.Summary(d).Replace("\n"," | "));
            if(d.SlopeGeometry is not null || d.EndSkew is not null)
            {
                var summary=JoistGeometry.Summary(d).Split('\n');
                for(var i=0;i<summary.Length;i++) Text(new(left.X,bottom-h*(22+i*2)),summary[i]);
                Text(new(left.X,bottom-h*32),"Offsets are geometry only; seat depth / connection design by manufacturer.");
                Text(new(left.X,bottom-h*34),JoistGeometry.Convention);
                var insetY=bottom-h*42;
                foreach(var end in new[] {(X:at.X,Width:d.SlopeGeometry?.LeftSeatWidth,Offset:calculated.LeftSkewOffset,Name:"START"),
                    (X:at.X+d.ReferenceLength,Width:d.SlopeGeometry?.RightSeatWidth,Offset:calculated.RightSkewOffset,Name:"END")})
                {
                    if(end.Width is not {} width || end.Offset is not {} offset) continue;
                    Line(new(end.X-offset*.5m,insetY-width*.5m),new(end.X+offset*.5m,insetY+width*.5m));
                    Line(new(end.X-h*3,insetY),new(end.X+h*3,insetY));
                    Text(new(end.X-h*3,insetY-width*.5m-h*3),end.Name+" bearing line in local plan: width "+L(width)+" / axial offset "+L(offset));
                }
            }
        }
        else if(a.Kind==AnnotationKind.PointDimension)
        {
            var first=a.DetailAnchors[0].Resolve(p,a.Plan); var second=a.DetailAnchors[1].Resolve(p,a.Plan); var horizontal=a.DimensionDirection==DimensionDirection.Horizontal;
            if(a.LinearDimensionAngleDegrees is {} tracking) dims.Add(DimensionGeometry.Projected(first,second,at,tracking));
            else if(a.DimensionDirection==DimensionDirection.Aligned) dims.Add(DimensionGeometry.Aligned(first,second,at));
            else
            {
            var x=horizontal?new PlanPoint(first.X,at.Y):new(at.X,first.Y); var y=horizontal?new PlanPoint(second.X,at.Y):new(at.X,second.Y);
            var measure=new Length(decimal.Abs((horizontal?second.X-first.X:second.Y-first.Y).Inches));
            if(measure==Length.Zero) throw new ArgumentException("Dimension points have zero separation in the chosen direction.");
            dims.Add(new(x,y,measure) {FirstOrigin=first,SecondOrigin=second});
            }
            dims[0] = dims[0] with { TextOverride = a.DimensionTextOverride };
            var captions=a.Text.Replace("\r","").Split('\n');
            for(var i=0;i<captions.Length;i++)
                if(!string.IsNullOrWhiteSpace(captions[i])) Text(new(at.X,at.Y+h*(3+(captions.Length-1-i)*1.8m)),captions[i]);
        }
        else
        {
            var tip=a.DetailAnchors.Single().Resolve(p,a.Plan); var end=at; var horizontalLanding=false;
            if(tip==at) throw new ArgumentException("Place the leader label away from its anchor point.");
            if(a.Kind==AnnotationKind.DetailCallout)
            {
                var radius=h*(Math.Max(a.DetailNumber.Length,a.SheetReference.Length)*.6m+1.5m);
                if(decimal.Abs((tip.X-at.X).Inches)<radius.Inches && decimal.Abs((tip.Y-at.Y).Inches)<radius.Inches) throw new ArgumentException("Place the callout bubble farther from its anchor.");
                arcs.Add(new(at,radius,0,180)); arcs.Add(new(at,radius,180,360)); Line(new(at.X-radius,at.Y),new(at.X+radius,at.Y));
                Text(new(at.X-h*(a.DetailNumber.Length*.5m),at.Y+h*.6m),a.DetailNumber);
                Text(new(at.X-h*(a.SheetReference.Length*.5m),at.Y-h*1.6m),a.SheetReference);
                horizontalLanding=decimal.Abs((tip.Y-at.Y).Inches)<radius.Inches;
                end=horizontalLanding?new(at.X+radius*Math.Sign((tip.X-at.X).Inches),at.Y):new(at.X,at.Y+radius*Math.Sign((tip.Y-at.Y).Inches));
            }
            else
            {
                var values=(a.ShowMemberSummary && a.Members.Length==1?new[] {MemberSummary(p,a.Members[0])}:Array.Empty<string>()).Concat(a.Text.Replace("\r","").Split('\n')).Where(t=>t.Length>0).ToArray();
                for(var i=0;i<values.Length;i++) Text(new(at.X+h,at.Y-h*i*1.8m),values[i]);
            }
            var elbow=horizontalLanding?new PlanPoint(tip.X,end.Y):new PlanPoint(end.X,tip.Y); Line(tip,elbow); Line(elbow,end);
            var next=tip==elbow?end:elbow; var dx=Math.Sign((next.X-tip.X).Inches); var dy=Math.Sign((next.Y-tip.Y).Inches);
            var arrow=h*.8m;
            Line(tip,new(tip.X+arrow*dx+arrow*.4m*dy,tip.Y+arrow*dy+arrow*.4m*dx));
            Line(tip,new(tip.X+arrow*dx-arrow*.4m*dy,tip.Y+arrow*dy-arrow*.4m*dx));
        }
        return new(lines.ToImmutable(),labels.ToImmutable(),dims.ToImmutable()) {Arcs=arcs.ToImmutable()};
    }
    public static DrawingAnnotation Remap(DrawingAnnotation a,IReadOnlyDictionary<Guid,Guid> ids)=>a with {Members=a.Members.Select(id=>ids[id]).ToImmutableArray(),DeckZone=a.DeckZone is {} zone?zone with {BoundarySources=zone.BoundarySources.Select(r=>r with {ElementId=ids.GetValueOrDefault(r.ElementId,r.ElementId)}).ToImmutableArray()}:null,EdgeOfDeck=a.EdgeOfDeck?.ZoneEdge is {} edge?a.EdgeOfDeck with {ZoneEdge=edge with {ZoneId=ids.GetValueOrDefault(edge.ZoneId,edge.ZoneId)}}:a.EdgeOfDeck,DimensionLineReferences=a.DimensionLineReferences.Select(r=>r with {ElementId=ids.GetValueOrDefault(r.ElementId,r.ElementId)}).ToImmutableArray(),GroupBarOffsets=a.GroupBarOffsets.Select(o=>o with {MemberId=ids[o.MemberId]}).ToImmutableArray(),DetailAnchors=a.DetailAnchors.Select(t=>t with {MemberId=t.MemberId is {} id?ids[id]:null}).ToImmutableArray()};
    public static DrawingAnnotation Transform(DrawingAnnotation a,OrthogonalTransform transform)=>a.Kind==AnnotationKind.DraftArc?DraftArcs.WithCurve(a,a.DraftArc!.Transform(transform)):a.Kind==AnnotationKind.DraftRectangle?DraftShapes.TransformRectangle(a,transform):a with
    {
        Start=transform.Point(a.Start),End=transform.Point(a.End),
        DeckZone=a.DeckZone is {} zone?DeckZones.Transform(zone,transform):null,
        StartDeck=a.StartDeck is {} deckStart?deckStart with {RotationDegrees=transform.Angle(deckStart.RotationDegrees)}:null,
        EdgeOfDeck=a.EdgeOfDeck is {ZoneEdge:null} edge&&transform.Operation is AssemblyTransform.MirrorHorizontal or AssemblyTransform.MirrorVertical?edge with {Right=!edge.Right}:a.EdgeOfDeck,
        CloudVertices=a.CloudVertices.Select(transform.Point).ToImmutableArray(),
        DraftIntermediatePoints=a.DraftIntermediatePoints.Select(transform.Point).ToImmutableArray(),
        LeaderPoints=a.LeaderPoints.Select(transform.Point).ToImmutableArray(),
        LinearDimensionFreeStart=a.LinearDimensionFreeStart is {} free?transform.Point(free):null,
        LinearDimensionAngleDegrees=a.LinearDimensionAngleDegrees is {} angle?transform.Angle(angle):a.Kind==AnnotationKind.PointDimension && a.DimensionDirection!=DimensionDirection.Aligned && transform.Operation==AssemblyTransform.RotateArbitrary?transform.Angle(a.DimensionDirection==DimensionDirection.Horizontal?0:90):null,
        GroupBarOffsets=a.GroupBarOffsets.Select(o=>o with {Offset=transform.Vector(o.Offset)}).ToImmutableArray(),
        BridgingStyle=a.BridgingStyle is {} bs?BridgingDrawing.TransformStyle(bs,transform):null,
        DetailAnchors=a.DetailAnchors.Select(t=>t with {Position=t.MemberId is null?transform.Point(t.Position):transform.Vector(t.Position)}).ToImmutableArray(),
        DimensionDirection=a.Kind==AnnotationKind.PointDimension && a.DimensionDirection!=DimensionDirection.Aligned && transform.Operation is AssemblyTransform.Rotate90 or AssemblyTransform.Rotate270
            ?a.DimensionDirection==DimensionDirection.Horizontal?DimensionDirection.Vertical:DimensionDirection.Horizontal:a.DimensionDirection
    };
}
