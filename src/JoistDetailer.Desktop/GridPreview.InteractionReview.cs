using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    internal (long Scenes,long Frames,int Members,int Texts) ReviewViewportCounters=>(sceneBuildCount,overlayFrameCount,memberHitIndex?.Count??0,textCache.Count);
    internal void ReviewRenderViewport(){var group=new DrawingGroup();using var dc=group.Open();OnRender(dc);}
    internal void ReviewHoverViewport(PlanPoint point)
    {EnsureView();pointerPosition=Map(World(point));UpdateCanvasCursor();UpdateSnap(pointerPosition.Value);InvalidateOverlay();}
    internal void ReviewPanViewport(double dx,double dy,bool finish)
    {
        EnsureView();panning=true;var camera=new ViewportCamera(centerX,centerY,pixelsPerInch).Pan(dx,dy);centerX=camera.CenterX;centerY=camera.CenterY;
        if(finish){panning=false;InvalidateVisual();}else InvalidateOverlay();
    }
    internal IReadOnlyList<ViewportHit> ReviewMemberHits(PlanPoint point,double dx=0,double dy=0)
    {EnsureView();var at=Map(World(point));return MemberHits(new(at.X+dx,at.Y+dy));}
    internal bool ReviewQuickMovePending=>quickMoveSource is not null;
    internal void ReviewQuickMovePointer(PlanPoint point,bool pick)
    {EnsureView();var at=Map(World(point));pointerPosition=at;if(pick)PickQuickMove(at);else MoveQuickMove(at);}
}

public partial class MainWindow
{
    // Runs only inside --ui-review on Windows. Render counters are not a frame-rate claim.
    private async Task ReviewViewportInteractions(Func<Window,string,Task> capture,Action<bool,string> check)
    {
        var source=workspace.Project;var before=ProjectStorage.Serialize(source);
        var joist=source.Joists.FirstOrDefault(j=>j.Placement is not null&&j.PlanId==(PlacementPlanFilter.SelectedItem as string));
        if(joist is null)throw new InvalidOperationException("Viewport review needs a placed joist on the visible plan.");
        var line=MemberDrawing.Joist(joist,source.Supports);var middle=new PlanPoint((line.Start.X+line.End.X)*.5m,(line.Start.Y+line.End.Y)*.5m);
        GridPreview.CancelTransientInteraction();GridPreview.ReviewRenderViewport();var built=GridPreview.ReviewViewportCounters;
        for(var i=0;i<40;i++){GridPreview.ReviewHoverViewport(middle with {X=middle.X+new Length(i)});GridPreview.ReviewRenderViewport();}
        check(GridPreview.ReviewViewportCounters.Scenes==built.Scenes,"V42 pointer hover reuses the retained drawing instead of rebuilding member/annotation geometry");
        for(var i=0;i<30;i++){GridPreview.ReviewPanViewport(2,-1,false);GridPreview.ReviewRenderViewport();}
        check(GridPreview.ReviewViewportCounters.Scenes==built.Scenes,"V42 middle-pan frames reuse translated drawing commands");
        GridPreview.ReviewPanViewport(-60,30,true);GridPreview.ReviewRenderViewport();
        check(GridPreview.ReviewViewportCounters.Scenes==built.Scenes+1,"V42 ending pan rebuilds current hit bounds once");
        check(GridPreview.ReviewMemberHits(middle,9,0).Any(h=>h.Id==joist.Id)||GridPreview.ReviewMemberHits(middle,0,9).Any(h=>h.Id==joist.Id),"V42 member picking reaches nine DIP from a centerline");
        var commits=0;GridPreview.SelectObject(joist.Id,CanvasObjectKind.Joist);GridPreview.BeginMemberMove(source,[joist.Id],_=>commits++);
        GridPreview.ReviewQuickMovePointer(middle,true);GridPreview.ReviewQuickMovePointer(middle with {X=middle.X+new Length(24)},false);
        await capture(this,"v42-crosshair-and-move-preview");
        check(GridPreview.ReviewQuickMovePending&&commits==0,"V42 move preview waits for destination before committing");
        GridPreview.CancelTransientInteraction();check(!GridPreview.ReviewQuickMovePending&&commits==0,"V42 Escape cancellation discards a move preview without invoking its commit callback");
        check(before==ProjectStorage.Serialize(workspace.Project),"V42 pan zoom hover selection and cancelled move preserve the complete project");
    }
}
