using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public enum CanvasQuickCommand {Copy,Move,Delete,Labels}
public sealed class CanvasQuickCommandEventArgs(CanvasQuickCommand command):EventArgs
{public CanvasQuickCommand Command {get;}=command;}
public sealed partial class GridPreview
{
    public event EventHandler<CanvasQuickCommandEventArgs>? QuickCommandRequested;
    private ViewportHitIndex? memberHitIndex;
    private Point? pointerPosition;
    private static ViewportPoint ScreenPoint(Point p)=>new(p.X,p.Y);
    private void RebuildMemberHitIndex(bool includeLabels=true)
    {
        var targets=new List<ViewportHitTarget>();
        ViewportBounds? Label(Dictionary<Guid,Rect> rectangles,Guid id)=>includeLabels&&rectangles.TryGetValue(id,out var r)?new(r.Left,r.Top,r.Right,r.Bottom):null;
        foreach(var j in ModelJoists())
        {var p=JoistPoints(j);var line=MemberDrawing.Trim(p.Start,p.End,j.DrawnLengthPercent);targets.Add(new(j.Id,(int)CanvasObjectKind.Joist,[new(ScreenPoint(Map(World(line.Start))),ScreenPoint(Map(World(line.End))))],Label(joistLabelRects,j.Id)));}
        foreach(var s in ModelSupports())
        {
            var lines=SupportSegments(s).Concat(BeamDrawing.WidthLines(s)).Select(l=>new ViewportSegment(ScreenPoint(Map(World(l.Start))),ScreenPoint(Map(World(l.End))))).ToArray();
            targets.Add(new(s.Id,(int)CanvasObjectKind.Support,lines,Label(supportLabelRects,s.Id)));
        }
        memberHitIndex=new(targets);
    }
    private IReadOnlyList<ViewportHit> MemberHits(Point at)
    {
        EnsureView();
        if(memberHitIndex is null||sceneDirty)RebuildMemberHitIndex(!sceneDirty);
        return memberHitIndex!.Query(ScreenPoint(at),10);
    }
    public bool CycleNearbySelection(bool reverse=false)
    {
        if(InteractionMode!=GridViewportMode.Select||quickMoveSource is not null||pointerPosition is not {} at)return false;
        var hits=MemberHits(at);var next=ViewportHitIndex.Cycle(hits,selectedObjectId,reverse);if(next is not {} hit)return false;
        SelectObject(hit.Id,(CanvasObjectKind)hit.Kind);NotifyModelSelection();
        Report($"Nearby member {hits.ToList().FindIndex(h=>h.Id==hit.Id)+1} of {hits.Count} · Tab / Shift+Tab cycles · Enter edits");return true;
    }
    private bool OpenMemberQuickContext(Point at)
    {
        var hits=MemberHits(at);if(hits.Count==0)return false;
        var hit=hits.FirstOrDefault(h=>h.Id==selectedObjectId);if(hit.Id==Guid.Empty)hit=hits[0];
        CancelTransientInteraction();if(!selectedObjects.Contains(hit.Id))SelectObject(hit.Id,(CanvasObjectKind)hit.Kind);else{selectedObjectId=hit.Id;selectedObjectKind=(CanvasObjectKind)hit.Kind;}NotifyModelSelection();
        var support=modelSupports.FirstOrDefault(s=>s.Id==hit.Id);
        var copyShortcut=selectedObjects.Count==1?(hit.Kind==(int)CanvasObjectKind.Joist?"C":support?.Kind==SupportKind.Beam?"O":"Ctrl+C"):"Ctrl+C";
        var menu=new ContextMenu{Cursor=System.Windows.Input.Cursors.Arrow};
        void Add(string title,string shortcut,Action action,ItemsControl? parent=null){var item=new MenuItem{Header=title,InputGestureText=shortcut};item.Click+=(_,_)=>action();(parent??menu).Items.Add(item);}
        Add("Properties…","Enter",()=>EditRequested?.Invoke(this,EventArgs.Empty));
        Add("Copy",copyShortcut,()=>QuickCommandRequested?.Invoke(this,new(CanvasQuickCommand.Copy)));
        Add("Move","M",()=>QuickCommandRequested?.Invoke(this,new(CanvasQuickCommand.Move)));
        Add("Delete","Del",()=>QuickCommandRequested?.Invoke(this,new(CanvasQuickCommand.Delete)));
        Add("Edit label position","F2",()=>QuickCommandRequested?.Invoke(this,new(CanvasQuickCommand.Labels)));
        if(hit.Kind==(int)CanvasObjectKind.Joist||support?.Kind==SupportKind.Beam)
        {
            var more=new MenuItem{Header="More drafting tools"};menu.Items.Add(more);
            Add("Offset…","O",()=>MemberOffsetRequested?.Invoke(this,EventArgs.Empty),more);
            if(support?.Kind==SupportKind.Beam)
            {Add("Angular offset…","",()=>AngularOffsetRequested?.Invoke(this,EventArgs.Empty),more);Add("Convert to Arc…","",()=>BeamConvertArcRequested?.Invoke(this,EventArgs.Empty),more);Add("Convert to Line","",()=>BeamConvertLineRequested?.Invoke(this,EventArgs.Empty),more);}
        }
        AddVisibilityActions(menu,hit.Id);menu.PlacementTarget=this;menu.IsOpen=true;return true;
    }
    private void UpdateCanvasCursor()
    {Cursor=panning||InteractionMode==GridViewportMode.Pan?Cursors.SizeAll:pointerPosition is null?Cursors.Arrow:Cursors.None;}
    private void DrawCrosshair(DrawingContext dc)
    {
        if(IsPaperPreview||panning||InteractionMode==GridViewportMode.Pan||pointerPosition is not {} at)return;
        var pen=new Pen(IsPaperPreview?Brushes.Black:CachedColor("#D8D8D8"),1);
        var active=InteractionMode!=GridViewportMode.Select||quickMoveSource is not null;
        var arm=active?32d:18d;const double gap=4;
        dc.DrawLine(pen,new(at.X-arm,at.Y),new(at.X-gap,at.Y));dc.DrawLine(pen,new(at.X+gap,at.Y),new(at.X+arm,at.Y));
        dc.DrawLine(pen,new(at.X,at.Y-arm),new(at.X,at.Y-gap));dc.DrawLine(pen,new(at.X,at.Y+gap),new(at.X,at.Y+arm));
        dc.DrawRectangle(null,pen,new Rect(at.X-gap,at.Y-gap,gap*2,gap*2));
    }
}
