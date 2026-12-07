using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed record CanvasDetailOptions(AnnotationKind Kind)
{
    public string Text { get; init; } = "";
    public string DetailNumber { get; init; } = "1";
    public string SheetReference { get; init; } = "S-1";
    public Length TextHeight { get; init; } = new(6);
    public bool ShowMemberSummary { get; init; } = true;
    public bool Repeat { get; init; } = true;
    public DimensionDirection Direction { get; init; }
    public string? DimensionTextOverride { get; init; }
    public void Validate()
    {
        DimensionText.Validate(DimensionTextOverride);
        if (DimensionTextOverride is not null && Kind != AnnotationKind.PointDimension) throw new ArgumentException("Custom dimension text requires a point dimension.");
        if(Kind is not (AnnotationKind.LeaderNote or AnnotationKind.DetailCallout or AnnotationKind.PointDimension or AnnotationKind.JoistEndDiagram)) throw new ArgumentException("Choose a supported canvas detail tool.");
        ArgumentNullException.ThrowIfNull(Text); ArgumentNullException.ThrowIfNull(DetailNumber); ArgumentNullException.ThrowIfNull(SheetReference);
        if(TextHeight.Inches is <1 or >120 || Text.Length>5000 || Text.Count(c=>c=='\n')>49 || !Enum.IsDefined(Direction)) throw new ArgumentException("Use 1–120 inch text, at most 50 lines / 5000 characters, and a horizontal/vertical direction.");
        if(Kind==AnnotationKind.LeaderNote && string.IsNullOrWhiteSpace(Text) && !ShowMemberSummary) throw new ArgumentException("Enter a note or enable the member summary.");
        if(Kind==AnnotationKind.DetailCallout && new[] {DetailNumber,SheetReference}.Any(t=>string.IsNullOrWhiteSpace(t) || t.Length>20 || t.Any(char.IsControl))) throw new ArgumentException("Detail and sheet references require 1–20 characters without line breaks.");
    }
}

public sealed record DetailSnap(DrawingAnchor Anchor,PlanPoint Point,string Label);
public static class CanvasDetailing
{
    public static IEnumerable<DetailSnap> Snaps(ProjectSnapshot project,string plan)
    {
        foreach(var snap in DraftPrimitives.Snaps(project,plan).Where(s=>s.Label.StartsWith("Arc ",StringComparison.Ordinal)))yield return new(new(null,LabelAnchor.Start,snap.Point),snap.Point,snap.Label);
        foreach(var s in project.Supports.Where(s=>s.PlanId==plan && DrawingLayers.Visible(project,DrawingLayers.For(s)) && DrawingVisibility.Visible(project,s.Id,plan)))
            foreach(var snap in Points(s.Id,s.Name,s.Kind==SupportKind.Column)) yield return snap;
        foreach(var j in project.Joists.Where(j=>j.PlanId==plan && j.Placement is not null && DrawingLayers.Visible(project,"JOISTS") && DrawingVisibility.Visible(project,j.Id,plan)))
            foreach(var snap in Points(j.Id,j.PieceMark,false)) yield return snap;
        IEnumerable<DetailSnap> Points(Guid id,string name,bool column)
        {
            foreach(var location in column?new[] {LabelAnchor.Start}:Enum.GetValues<LabelAnchor>())
            {
                var anchor=new DrawingAnchor(id,location,default);
                yield return new(anchor,anchor.Resolve(project,plan),name+" / "+location);
            }
        }
    }
    // Label movement retains all point references, including absolute free anchors.
    public static DrawingAnnotation MoveLabel(DrawingAnnotation item,PlanPoint point)
    { if(item.DeckZone is {} zone){var delta=new PlanPoint(point.X-item.Start.X,point.Y-item.Start.Y);return item with {Start=point,End=new(item.End.X+delta.X,item.End.Y+delta.Y),DeckZone=DeckZones.Translate(zone,delta)};}if(item.IsLeaderPath)return LeaderPaths.SetPoint(item,item.LeaderPoints.Length-1,point);if(!item.IsLinkedDimension && !item.IsDetailMarkup && item.Kind is not (AnnotationKind.EdgeOfDeck or AnnotationKind.StartDeck or AnnotationKind.RevisionCloud or AnnotationKind.ManualDeckLabel or AnnotationKind.Note or AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions or AnnotationKind.GroupMark)) RequireDetail(item); return item with {Start=point}; }
    public static DrawingAnnotation Reanchor(DrawingAnnotation item,int index,DrawingAnchor anchor)
    {
        if(item.IsLeaderPath){if(anchor.MemberId is not null)throw new ArgumentException("Continuous leader vertices are independent drawing points.");return LeaderPaths.SetPoint(item,index,anchor.Position);}
        RequireDetail(item);
        ArgumentNullException.ThrowIfNull(anchor);
        if(index<0 || index>=item.DetailAnchors.Length) throw new ArgumentException("Choose an existing point grip.");
        var anchors=item.DetailAnchors.SetItem(index,anchor);
        return item with {DetailAnchors=anchors,Members=DetailMarkup.References(anchors)};
    }
    private static void RequireDetail(DrawingAnnotation item)
    {if(!item.IsDetailMarkup) throw new ArgumentException("Choose a detail annotation.");}
}

/// <summary>Transient exact-point command. Hover and unfinished clicks never change the project.</summary>
public sealed class CanvasDetailSession
{
    public ProjectSnapshot Source { get; }
    public string Plan { get; }
    public CanvasDetailOptions Options { get; }
    public ImmutableArray<DrawingAnchor> Picks { get; private set; } = [];
    public bool Completed { get; private set; }
    public bool Cancelled { get; private set; }
    private int RequiredPoints=>Options.Kind==AnnotationKind.PointDimension?2:1;
    public bool PickingLocation=>Picks.Length==RequiredPoints;
    public string Prompt=>PickingLocation?"Click the label, bubble, dimension line or diagram location. Esc cancels.":Options.Kind==AnnotationKind.JoistEndDiagram?"Click a placed joist endpoint or midpoint. Esc cancels.":$"Click {(Picks.IsEmpty?"the first":"the second")} reference point. Member snaps create links; Alt keeps a free point. Esc cancels.";
    public CanvasDetailSession(ProjectSnapshot source,string plan,CanvasDetailOptions options)
    { options.Validate(); ArgumentException.ThrowIfNullOrWhiteSpace(plan); Source=source; Plan=plan; Options=options; }
    public void Cancel() {Cancelled=true; Picks=[];}
    public DrawingAnnotation? Preview(DrawingAnchor point)
    { EnsureActive(); return PickingLocation?Build(point.Resolve(Source,Plan)):null; }
    public DrawingAnnotation? Pick(DrawingAnchor point)
    {
        EnsureActive(); var position=point.Resolve(Source,Plan);
        if(!PickingLocation)
        {
            if(Options.Kind==AnnotationKind.JoistEndDiagram && !Source.Joists.Any(j=>j.Id==point.MemberId && j.PlanId==Plan && j.Placement is not null)) throw new ArgumentException("Snap to a placed joist endpoint or midpoint.");
            if(Options.Kind==AnnotationKind.PointDimension && !Picks.IsEmpty)
            {
                var first=Picks[0].Resolve(Source,Plan);
                if(Options.Direction switch {DimensionDirection.Horizontal=>first.X==position.X,DimensionDirection.Vertical=>first.Y==position.Y,_=>first==position}) throw new ArgumentException("Choose points with separation in the selected dimension direction.");
            }
            Picks=Picks.Add(point); return null;
        }
        var result=Build(position); Completed=true; return result;
    }
    private DrawingAnnotation Build(PlanPoint location)
    {
        var diagram=Options.Kind==AnnotationKind.JoistEndDiagram;
        var item=new DrawingAnnotation(Guid.NewGuid(),Plan,Options.Kind,location,default,Options.Kind is AnnotationKind.LeaderNote or AnnotationKind.PointDimension?Options.Text:"","",1,null,DetailMarkup.References(Picks))
        {DetailAnchors=diagram?[]:Picks,DetailTextHeight=Options.TextHeight,DetailNumber=Options.Kind==AnnotationKind.DetailCallout?Options.DetailNumber:"",SheetReference=Options.Kind==AnnotationKind.DetailCallout?Options.SheetReference:"",ShowMemberSummary=Options.ShowMemberSummary,DimensionDirection=Options.Direction};
        item = item with { DimensionTextOverride = Options.DimensionTextOverride };
        (Source with {Annotations=Source.Annotations.Add(item)}).Validate();
        return item;
    }
    private void EnsureActive() {if(Completed || Cancelled) throw new InvalidOperationException("Start a new detail placement command.");}
}

public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewCanvasDetail(ProjectSnapshot source,DrawingAnnotation item)
    {
        if(!IsCurrent(source)) throw new InvalidOperationException("The project changed during the canvas operation. Start it again.");
        if(item.Kind==AnnotationKind.DeckZone)return PreviewDeckZone(source,item);
        if(item.IsDetailMarkup) return PreviewDetailMarkup(item);
        if(!item.IsLinkedDimension && item.Kind is not (AnnotationKind.EdgeOfDeck or AnnotationKind.StartDeck or AnnotationKind.RevisionCloud or AnnotationKind.ManualDeckLabel or AnnotationKind.Note or AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions or AnnotationKind.GroupMark))throw new ArgumentException("Choose a supported annotation.");
        var old=Project.Annotations.FirstOrDefault(a=>a.Id==item.Id);var result=Project with {Annotations=old is null?Project.Annotations.Add(item):Project.Annotations.Replace(old,item)};result.Validate();
        return new(Project,result,"Member dimension or group bar; references retained.",old is null?[item.Id]:[]);
    }
}
