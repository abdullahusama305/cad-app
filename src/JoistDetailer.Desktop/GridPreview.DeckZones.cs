using System.Collections.Immutable;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private readonly List<PlanPoint> deckZonePicks=[];
    private Action<ImmutableArray<PlanPoint>,decimal,int>? deckZoneDone;
    private Action<ImmutableArray<PlanPoint>,decimal,int,ImmutableArray<DrawingLineReference>>? deckElementsDone;
    private readonly List<DimensionReferenceLine> deckBoundaryElements=[];
    private int deckZoneStep;
    private decimal deckDirection;
    private PlanPoint? deckZoneHover;
    private DrawingAnnotation? deckEdgeZone;
    private Action<DrawingAnnotation>? deckEdgeChanged;
    public void BeginDeckZone(Action<ImmutableArray<PlanPoint>,decimal,int> complete)
    {CancelTransientInteraction();ClearSelection();if(annotationProject is null||modelPlan is null)throw new ArgumentException("Choose a drawing level first.");deckZoneDone=complete;deckZoneStep=0;Cursor=Cursors.Cross;Focus();Report("Deck: click perimeter nodes in order. Click the first node or double-click the last to close. Esc cancels.");}
    public void BeginDeckZoneElements(Action<ImmutableArray<PlanPoint>,decimal,int,ImmutableArray<DrawingLineReference>> complete)
    {
        BeginDeckZone((_,_,_)=>{});deckElementsDone=complete;
        Report("Steel Deck: click existing perimeter elements in order; click the first again to close. Green confirms selection. Esc cancels.");
    }
    public void BeginDeckEdgeOffsets(DrawingAnnotation zone,Action<DrawingAnnotation> changed)
    {CancelTransientInteraction();if(zone.DeckZone is null)throw new ArgumentException("Select a deck zone.");deckEdgeZone=zone;deckEdgeChanged=changed;Cursor=Cursors.Cross;Focus();Report("Click a boundary edge to extend by Offset Step. Shift-click reduces the offset. Esc finishes.");}
    public void BeginDeckForcedEnd(DrawingAnnotation zone,Action<DrawingAnnotation> changed)=>BeginArcPoint(point=>
    {
        try{var at=Map(World(point));var hit=LinkedDimensions.Lines(annotationProject!,zone.Plan,true).Select(l=>(Line:l,Distance:DistanceToSegment(at,Map(World(l.Start)),Map(World(l.End))))).Where(x=>x.Distance<=12).OrderBy(x=>x.Distance).FirstOrDefault();if(hit.Line is null)throw new ArgumentException("Click a straight element perpendicular to the sheets.");var replacement=zone with {DeckZone=DeckZones.ForceEndAt(zone.DeckZone!,hit.Line.Start,hit.Line.End,Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))};changed(replacement);}
        catch(Exception ex)when(MainWindow.IsUserError(ex)){BeginDeckForcedEnd(zone,changed);Report(ex.Message+" · Esc cancels.");}
    },"Force Ends of Sheets: click a perpendicular element. Shift removes its forced end. Esc cancels.");
    private void CancelDeckZone(){deckZoneDone=null;deckElementsDone=null;deckBoundaryElements.Clear();deckZonePicks.Clear();deckZoneHover=null;deckZoneStep=0;deckEdgeZone=null;deckEdgeChanged=null;CancelDeckBundles();}
    private bool PickDeckZone(Point at,int clicks)
    {
        if(deckEdgeZone is {} zone)
        {
            try{var data=zone.DeckZone!;var edges=DeckZones.Layout(data).Edges;var closest=Enumerable.Range(0,edges.Length).Select(i=>(Index:i,Distance:DistanceToSegment(at,Map(World(edges[i].Start)),Map(World(edges[i].End))))).OrderBy(x=>x.Distance).First();if(closest.Distance>14)throw new ArgumentException("Click close to the deck zone boundary.");var offsets=data.EdgeOffsets.IsEmpty?Enumerable.Repeat(data.Preferences.ZoneOffset,data.Boundary.Length).ToImmutableArray():data.EdgeOffsets;offsets=offsets.SetItem(closest.Index,offsets[closest.Index]+data.Preferences.OffsetStep*(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?-1:1));var replacement=zone with {DeckZone=data with {EdgeOffsets=offsets}};_=DeckZones.Layout(replacement.DeckZone);var changed=deckEdgeChanged!;changed(replacement);deckEdgeZone=annotationProject?.Annotations.FirstOrDefault(a=>a.Id==zone.Id)??zone;deckEdgeChanged=changed;Cursor=Cursors.Cross;Focus();}catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}return true;
        }
        if(deckZoneDone is null)return false;
        try
        {
            var point=PickDrawingPoint(at);
            if(deckZoneStep==0)
            {
                if(deckElementsDone is not null)
                {
                    var hit=LinkedDimensions.Lines(annotationProject!,modelPlan!,true).Select(l=>(Line:l,Distance:DistanceToSegment(at,Map(World(l.Start)),Map(World(l.End))))).Where(x=>x.Distance<12).OrderBy(x=>x.Distance).FirstOrDefault();
                    if(hit.Line is null)throw new ArgumentException("Click an existing straight perimeter element. Node-based deck creation also remains available.");
                    if(deckBoundaryElements.Count>0&&hit.Line.Reference==deckBoundaryElements[0].Reference)
                    {var perimeter=DeckZoneInteractions.Perimeter(deckBoundaryElements);deckZonePicks.AddRange(perimeter);deckZoneStep=1;Report("Perimeter closed. Click an interior element to set sheet direction, or Enter for horizontal sheets.");}
                    else if(deckBoundaryElements.Any(l=>l.Reference==hit.Line.Reference))throw new ArgumentException("This element is already selected. Click the first element to close the zone.");
                    else deckBoundaryElements.Add(hit.Line);
                    InvalidateVisual();return true;
                }
                if(deckZonePicks.Count>=3 && Distance(at,Map(World(deckZonePicks[0])))<=10 || clicks>=2 && deckZonePicks.Count>=3){deckZoneStep=1;Report("Click an interior beam or joist to set sheets perpendicular to it. Enter uses a horizontal sheet direction.");}
                else if(!deckZonePicks.Contains(point)){if(deckZonePicks.Count>=100)throw new ArgumentException("Use no more than 100 perimeter nodes.");deckZonePicks.Add(point);}
            }
            else if(deckZoneStep==1)
            {
                var hit=LinkedDimensions.Lines(annotationProject!,modelPlan!,true).Where(l=>annotationProject!.Supports.Any(s=>s.Id==l.Reference.ElementId)||annotationProject!.Joists.Any(j=>j.Id==l.Reference.ElementId)).Select(l=>(Line:l,Distance:DistanceToSegment(at,Map(World(l.Start)),Map(World(l.End))))).Where(x=>x.Distance<12).OrderBy(x=>x.Distance).FirstOrDefault();
                if(hit.Line is null)throw new ArgumentException("Click a straight interior beam or joist, or press Enter for horizontal sheets.");deckDirection=PlanTransform.Normalize(CircularArc.Angle(hit.Line.End.X.Inches-hit.Line.Start.X.Inches,hit.Line.End.Y.Inches-hit.Line.Start.Y.Inches)+90);deckZoneStep=2;Report("Choose the starting node. Sheet direction and offsets can be adjusted in the following window.");
            }
            else
            {var index=Enumerable.Range(0,deckZonePicks.Count).OrderBy(i=>JoistGeometry.Distance(point,deckZonePicks[i]).Inches).First();if(Distance(at,Map(World(deckZonePicks[index])))>14)throw new ArgumentException("Click one of the highlighted perimeter nodes.");var complete=deckZoneDone;var elementsComplete=deckElementsDone;var sources=deckBoundaryElements.Select(l=>l.Reference).ToImmutableArray();var points=deckZonePicks.ToImmutableArray();var direction=deckDirection;CancelDeckZone();if(elementsComplete is not null)elementsComplete(points,direction,index,sources);else complete(points,direction,index);}
        }catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}InvalidateVisual();return true;
    }
    public bool TryCompleteDeckDirection()
    {if(TryCompleteDeckBundle())return true;if(deckZoneDone is null||deckZoneStep!=1)return false;deckDirection=0;deckZoneStep=2;Report("Horizontal sheets selected. Choose the starting node.");return true;}
    private bool MoveDeckZone(Point at){if(deckZoneDone is null||panning)return false;deckZoneHover=PickDrawingPoint(at);InvalidateOverlay();return true;}
    private void DrawDeckZone(DrawingContext dc)
    {
        DrawDeckBundleSelection(dc);if(deckZoneDone is null)return;var pen=new Pen(deckZoneStep>0?Brushes.Yellow:Brushes.LimeGreen,1.5);
        if(deckElementsDone is not null&&deckZoneStep==0)foreach(var line in deckBoundaryElements)dc.DrawLine(pen,Map(World(line.Start)),Map(World(line.End)));
        for(var i=1;i<deckZonePicks.Count;i++)dc.DrawLine(pen,Map(World(deckZonePicks[i-1])),Map(World(deckZonePicks[i])));
        if(deckZonePicks.Count>0 && deckZoneStep==0 && deckZoneHover is {} hover)dc.DrawLine(pen,Map(World(deckZonePicks[^1])),Map(World(hover)));
        if(deckZoneStep>0 && deckZonePicks.Count>2)dc.DrawLine(pen,Map(World(deckZonePicks[^1])),Map(World(deckZonePicks[0])));
        foreach(var p in deckZonePicks){var at=Map(World(p));dc.DrawRectangle(null,pen,new Rect(at.X-4,at.Y-4,8,8));}
    }
}
public partial class MainWindow
{
    private void ForceDeckSheetEnd(object sender,RoutedEventArgs e)=>TryAction(()=>{var item=workspace.Project.Annotations.FirstOrDefault(a=>a.Id==GridPreview.SelectedAnnotationId&&a.DeckZone is not null)??throw new ArgumentException("Select a deck zone first.");GridPreview.BeginDeckForcedEnd(item,changed=>{workspace.ApplyDetailing(workspace.PreviewDeckZone(workspace.Project,changed));Refresh("Forced deck sheet end and bundle quantities updated.");});});
    private void OffsetDeckZoneEdges(object sender,RoutedEventArgs e)=>TryAction(()=>{var item=workspace.Project.Annotations.FirstOrDefault(a=>a.Id==GridPreview.SelectedAnnotationId&&a.DeckZone is not null)??throw new ArgumentException("Select a deck zone first.");GridPreview.BeginDeckEdgeOffsets(item,changed=>{workspace.ApplyDetailing(workspace.PreviewDeckZone(workspace.Project,changed));Refresh("Deck edge offset and generated bundles updated. Shift-click reduces the offset.");});});
    private void ToggleDeckGrid(object sender,RoutedEventArgs e)=>TryAction(()=>{var item=workspace.Project.Annotations.FirstOrDefault(a=>a.Id==GridPreview.SelectedAnnotationId&&a.DeckZone is not null)??throw new ArgumentException("Select a deck zone first.");workspace.ApplyDetailing(workspace.PreviewDeckZone(workspace.Project,item with {DeckZone=item.DeckZone! with {ShowGridLines=!item.DeckZone.ShowGridLines}}));Refresh("Deck grid visibility updated.");});
}
