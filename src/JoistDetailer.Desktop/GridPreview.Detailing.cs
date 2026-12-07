using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class CanvasDetailChangedEventArgs(ProjectSnapshot source,DrawingAnnotation item,CanvasDetailOptions? repeat) : EventArgs
{ public ProjectSnapshot Source {get;}=source; public DrawingAnnotation Item {get;}=item; public CanvasDetailOptions? Repeat {get;}=repeat; }

public sealed partial class GridPreview
{
    private static bool IsCanvasAnnotation(DrawingAnnotation a)=>a.Kind is AnnotationKind.ManualDeckLabel or AnnotationKind.StartDeck or AnnotationKind.DeckZone or AnnotationKind.EdgeOfDeck || a.IsLinkedDimension || a.BridgingStyle is not null || a.IsDraftPrimitive || a.IsDetailMarkup || a.Kind is AnnotationKind.RevisionCloud or AnnotationKind.Note or AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions or AnnotationKind.GroupMark;
    public Guid? SelectedAnnotationId {get;private set;}
    public event EventHandler<CanvasDetailChangedEventArgs>? DetailChanged;
    public event EventHandler? DetailEditRequested;
    public event EventHandler? DetailDeleteRequested;
    public event EventHandler? BridgingStationsRequested;
    public event EventHandler? DetailDetachRequested;
    private CanvasDetailSession? detailSession;
    private DrawingAnnotation? detailPreview,detailDragOriginal;
    private ProjectSnapshot? detailDragSource;
    private DrawingAnchor? detailHover;
    private int detailGrip;
    private PlanPoint detailDragStart;
    private bool detailDragValid;
    private string detailSnapLabel="";
    private readonly Dictionary<Guid,List<Rect>> detailLabelBounds=[];
    private readonly Dictionary<Guid,List<(Point A,Point B)>> detailSegments=[];
    private DetailSnap[] detailSnaps=[];
    public void BeginCanvasDetail(CanvasDetailOptions options)
    {
        if(annotationProject is null || modelPlan is null) throw new InvalidOperationException("Choose a drawing plan first.");
        CancelTransientInteraction(); LabelEditingEnabled=false; ClearSelection();
        InteractionMode=GridViewportMode.DetailPoints;
        detailSession=new(annotationProject,modelPlan,options);
        Report(detailSession.Prompt); Focus(); InvalidateVisual();
    }
    public void SelectDetail(Guid? id)
    {
        ClearSelection();
        SelectedAnnotationId=annotationProject?.Annotations.Any(a=>a.Id==id && a.Plan==modelPlan && IsCanvasAnnotation(a))==true?id:null;
        if(SelectedAnnotationId is not null) Report(annotationProject!.Annotations.Single(a=>a.Id==SelectedAnnotationId).IsDraftPrimitive?"Drawing item selected. Drag its center to move or endpoint/corner grips to resize; Enter edits, Delete removes.":"Detail selected. Drag its square label grip or round point grips; Enter edits, Delete removes, Esc cancels a drag.");
        InvalidateVisual();
    }
    private void CancelCanvasDetail()
    {
        CancelLeaderPath();
        detailSession?.Cancel(); detailSession=null; detailPreview=detailDragOriginal=null; detailDragSource=null; detailHover=null;
    }
    private DrawingAnnotation PresentedDetail(DrawingAnnotation item)=>detailDragOriginal?.Id==item.Id && detailPreview is {} preview?preview:item;
    private DrawingAnchor PickDetailPoint(Point at,bool link)
    {
        var joistOnly=detailSession is {PickingLocation:false,Options.Kind:AnnotationKind.JoistEndDiagram};
        var hit=settings.ObjectSnapEnabled?detailSnaps.Where(s=>!joistOnly || modelJoists.Any(j=>j.Id==s.Anchor.MemberId))
            .Select(s=>(Snap:s,Distance:Distance(Map(World(s.Point)),at)))
            .Where(s=>s.Distance<=10).OrderBy(s=>s.Distance).ThenByDescending(s=>s.Snap.Anchor.MemberId is {} id && selectedObjects.Contains(id)).FirstOrDefault().Snap:null;
        var point=hit?.Point ?? PickDrawingPoint(at);
        var linked=link && hit?.Anchor.MemberId is not null && !Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);
        detailSnapLabel=linked?"Linked: "+hit!.Label:hit is not null?"Free: "+hit.Label:ExactObjectSnap(at)?.Label ?? "Free point";
        return linked?hit!.Anchor:new(null,LabelAnchor.Start,point);
    }
    private void HandleDetailClick(Point at)
    {
        if(leaderPathSession is not null){PickLeaderPath(at);return;}
        if(detailSession is not {} session) return;
        try
        {
            var item=session.Pick(PickDetailPoint(at,!session.PickingLocation));
            if(item is not null)
            {
                detailSession=null; detailPreview=null; detailHover=null;
                DetailChanged?.Invoke(this,new(session.Source,item,session.Options.Repeat?session.Options:null));
            }
            else Report(session.Prompt);
        }
        catch(Exception ex) when(MainWindow.IsUserError(ex)) {Report(ex.Message);}
        InvalidateVisual();
    }
    private bool MoveCanvasDetail(Point at)
    {
        if(MoveLeaderPath(at))return true;
        if(panning) return false;
        if(detailSession is {} session)
        {
            try {detailHover=PickDetailPoint(at,!session.PickingLocation); detailPreview=session.Preview(detailHover); Report(detailSnapLabel+" · "+session.Prompt);}
            catch(Exception ex) when(MainWindow.IsUserError(ex)) {detailPreview=null; Report(ex.Message);}
            InvalidateOverlay(); return true;
        }
        if(detailDragOriginal is not {} original || detailDragSource is not {} source) return false;
        try
        {
            detailHover=PickDetailPoint(at,detailGrip>=0 && !original.IsLeaderPath);
            var point=detailHover.Resolve(source,original.Plan);
            var item=original.EdgeOfDeck is not null?DeckDrafting.MoveEdge(source,original,point):original.IsLeaderPath?LeaderPaths.SetPoint(original,detailGrip<0?original.LeaderPoints.Length-1:detailGrip,point):original.Kind==AnnotationKind.RevisionCloud?RevisionCloudGeometry.MoveGrip(original,detailGrip,point,new(point.X-detailDragStart.X,point.Y-detailDragStart.Y)):original.BridgingStyle is not null?BridgingDrawing.MoveGrip(source,original,detailGrip,point,new(point.X-detailDragStart.X,point.Y-detailDragStart.Y)):original.UseDesignationBars && detailGrip>=0?DesignationBars.MoveRun(source,original,detailGrip,new(point.X-detailDragStart.X,point.Y-detailDragStart.Y)):original.IsDraftPrimitive?(detailGrip<0?DraftPrimitives.Move(original,new(point.X-detailDragStart.X,point.Y-detailDragStart.Y)):DraftPrimitives.SetGrip(original,detailGrip,point)):detailGrip<0?CanvasDetailing.MoveLabel(original,new(original.Start.X+point.X-detailDragStart.X,original.Start.Y+point.Y-detailDragStart.Y))
                :CanvasDetailing.Reanchor(original,detailGrip,detailHover);
            (source with {Annotations=source.Annotations.Replace(original,item)}).Validate();
            detailPreview=item; detailDragValid=true;
            Report(detailSnapLabel+" · release to apply; Esc cancels.");
        }
        catch(Exception ex) when(MainWindow.IsUserError(ex)) {detailDragValid=false; detailPreview=null; Report(ex.Message+" Release keeps the original.");}
        InvalidateVisual(); return true;
    }
    private bool SelectOrDragDetail(Point at,bool edit)
    {
        if(InteractionMode!=GridViewportMode.Select || annotationProject is not {} source) return false;
        var selected=source.Annotations.FirstOrDefault(a=>a.Id==SelectedAnnotationId && a.Plan==modelPlan);
        if(selected is not null && !edit)
        {
            var grips=selected.EdgeOfDeck is not null?new[]{(Index:-1,Point:DeckDrafting.Anchor(source,selected))}:selected.IsLeaderPath?LeaderPathGrips(selected):selected.Kind==AnnotationKind.RevisionCloud?RevisionCloudGeometry.Grips(selected):selected.BridgingStyle is not null?BridgingGrips(selected):selected.UseDesignationBars?GroupBarGrips(selected):selected.IsDraftPrimitive?PrimitiveGrips(selected):selected.DetailAnchors.Select((a,i)=>(Index:i,Point:a.Resolve(source,selected.Plan))).Prepend((Index:-1,Point:selected.Start));
            var hit=grips.Select(g=>(g.Index,Distance:Distance(at,Map(World(g.Point))))).Where(g=>g.Distance<=7).OrderBy(g=>g.Distance).ToArray();
            if(hit.Length>0)
            {
                detailGrip=hit[0].Index; detailDragOriginal=detailPreview=selected; detailDragSource=source; detailDragValid=true;
                detailDragStart=PickDetailPoint(at,false).Resolve(source,selected.Plan); CaptureMouse();
                Report(selected.UseDesignationBars?(detailGrip<0?"Move the whole bar chain; individual positions stay relative. Esc cancels.":"Move this label/bar run; other runs and members stay fixed. Esc cancels."):selected.BridgingStyle is not null?(detailGrip==-2?"Drag tag grip; the bridging row stays fixed. Esc cancels.":"Drag bridging grip; linked rows move along their joists. Esc cancels."):selected.IsDraftPrimitive?"Drag drawing grip. Points stay independent of framing; Esc cancels.":detailGrip<0?"Drag label grip; reference points stay fixed. Esc cancels.":"Drag reference point; snap links to a member, Alt makes it free. Esc cancels."); return true;
            }
        }
        var id=HitDetail(at); if(id is null) return false;
        SelectDetail(id);
        if(!edit && Keyboard.Modifiers.HasFlag(ModifierKeys.Control|ModifierKeys.Shift))
        {
            detailGrip=-1;detailDragOriginal=detailPreview=source.Annotations.Single(a=>a.Id==id);detailDragSource=source;detailDragValid=true;
            if(detailDragOriginal.UseDesignationBars)detailGrip=GroupBarAt(detailDragOriginal,at);
            detailDragStart=PickDetailPoint(at,false).Resolve(source,modelPlan!);CaptureMouse();return true;
        }
        if(edit) DetailEditRequested?.Invoke(this,EventArgs.Empty); return true;
    }
    private Guid? HitDetail(Point at)
    {
        foreach(var pair in styledTextBounds.Reverse()) if(pair.Value.Any(g=>g.FillContains(at))) return pair.Key;
        foreach(var pair in detailLabelBounds.Reverse()) if(pair.Value.Any(r=>r.Contains(at))) return pair.Key;
        return detailSegments.SelectMany(pair=>pair.Value.Select(s=>(Id:pair.Key,Distance:DistanceToSegment(at,s.A,s.B))))
            .Where(h=>h.Distance<=6).OrderBy(h=>h.Distance).Select(h=>(Guid?)h.Id).FirstOrDefault();
    }
    private bool FinishDetailDrag()
    {
        if(detailDragOriginal is not {} original) return false;
        var replacement=detailDragValid?detailPreview:null; var source=detailDragSource!;
        detailDragOriginal=detailPreview=null; detailDragSource=null; detailHover=null; ReleaseMouseCapture();
        if(replacement is not null && replacement!=original) DetailChanged?.Invoke(this,new(source,replacement,null));
        InvalidateVisual(); return true;
    }
    private void TrackDetailLine(DrawingAnnotation item,Point a,Point b,bool track)
    {if(track && IsCanvasAnnotation(item)) detailSegments[item.Id].Add((a,b));}
    private bool OpenDetailContext(Point at)
    {
        var id=HitDetail(at); if(id is null) return false;
        CancelTransientInteraction(); SelectDetail(id); var menu=new ContextMenu{Cursor=System.Windows.Input.Cursors.Arrow};
        void Add(string text,Action action) {var item=new MenuItem {Header=text}; item.Click+=(_,_)=>action(); menu.Items.Add(item);}
        if(annotationProject!.Annotations.Single(a=>a.Id==id).IsLinkedBridging)Add("Linked stations…",()=>BridgingStationsRequested?.Invoke(this,EventArgs.Empty));
        if(annotationProject!.Annotations.Single(a=>a.Id==id).Kind is AnnotationKind.DraftArc or AnnotationKind.DraftLine)AddArcActions(menu,id.Value,"annotation");
        Add("Properties…",()=>DetailEditRequested?.Invoke(this,EventArgs.Empty));
        if(annotationProject!.Annotations.Single(a=>a.Id==id).IsDraftPrimitive) Add("Copy by offset…",()=>PrimitiveCopyRequested?.Invoke(this,EventArgs.Empty));
        if(annotationProject!.Annotations.Single(a=>a.Id==id).Kind is AnnotationKind.DraftLine or AnnotationKind.DraftPoint or AnnotationKind.DraftRectangle)Add("Angular offset…",()=>AngularOffsetRequested?.Invoke(this,EventArgs.Empty));
        if(annotationProject!.Annotations.Single(a=>a.Id==id).DetailAnchors.Any(a=>a.MemberId is not null)) Add("Detach member links…",()=>DetailDetachRequested?.Invoke(this,EventArgs.Empty));
        Add("Delete detail",()=>DetailDeleteRequested?.Invoke(this,EventArgs.Empty));
        menu.PlacementTarget=this; menu.IsOpen=true; return true;
    }
    private void DrawCanvasDetail(DrawingContext dc)
    {
        DrawLeaderPath(dc);
        if(detailSession is not null && detailPreview is {} preview && annotationProject is {} p) DrawAnnotation(dc,preview,preview.Geometry(p),SelectionBrush,false);
        if(detailSession is {} pending)
            foreach(var picked in pending.Picks) dc.DrawEllipse(null,new Pen(SelectionBrush,1.5),Map(World(picked.Resolve(pending.Source,pending.Plan))),4,4);
        if(annotationProject?.Annotations.FirstOrDefault(a=>a.Id==SelectedAnnotationId && a.Plan==modelPlan) is {} selected)
        {
            selected=PresentedDetail(selected);
            if(selected.IsLeaderPath)
            {foreach(var grip in LeaderPathGrips(selected)){var at=Map(World(grip.Point));if(grip.Index<0)dc.DrawRectangle(BackgroundBrush,new Pen(SelectionBrush,2),new Rect(at.X-5,at.Y-5,10,10));else dc.DrawEllipse(BackgroundBrush,new Pen(SelectionBrush,2),at,5,5);}}
            else if(selected.BridgingStyle is not null)
            {foreach(var grip in BridgingGrips(selected)){var at=Map(World(grip.Point));if(grip.Index<0)dc.DrawRectangle(BackgroundBrush,new Pen(SelectionBrush,2),new Rect(at.X-5,at.Y-5,10,10));else dc.DrawEllipse(BackgroundBrush,new Pen(SelectionBrush,2),at,5,5);}}
            else if(selected.UseDesignationBars)
            {foreach(var grip in GroupBarGrips(selected)){var at=Map(World(grip.Point));dc.DrawRectangle(BackgroundBrush,new Pen(SelectionBrush,grip.Index<0?1:2),new Rect(at.X-5,at.Y-5,10,10));}}
            else if(selected.Kind==AnnotationKind.RevisionCloud)
            {foreach(var grip in RevisionCloudGeometry.Grips(selected)){var at=Map(World(grip.Point));dc.DrawRectangle(BackgroundBrush,new Pen(SelectionBrush,2),new Rect(at.X-5,at.Y-5,10,10));}}
            else if(selected.IsDraftPrimitive)
            {
                foreach(var grip in PrimitiveGrips(selected)) {var at=Map(World(grip.Point));if(grip.Index<0)dc.DrawRectangle(BackgroundBrush,new Pen(SelectionBrush,2),new Rect(at.X-5,at.Y-5,10,10));else dc.DrawEllipse(BackgroundBrush,new Pen(SelectionBrush,2),at,5,5);}
            }
            else
            {
            var point=Map(World(selected.EdgeOfDeck is not null?DeckDrafting.Anchor(annotationProject,selected):selected.Start));
            dc.DrawRectangle(BackgroundBrush,new Pen(SelectionBrush,2),new Rect(point.X-5,point.Y-5,10,10));
            foreach(var a in selected.DetailAnchors) dc.DrawEllipse(BackgroundBrush,new Pen(SelectionBrush,2),Map(World(a.Resolve(annotationProject,selected.Plan))),5,5);
        }
        }
        if(detailHover is {} hover && annotationProject is {} project)
        {
            var at=Map(World(hover.Resolve(project,modelPlan!))); var pen=new Pen(hover.MemberId is null?SnapBrush:Brushes.Cyan,1.5);
            dc.DrawRectangle(null,pen,new Rect(at.X-5,at.Y-5,10,10)); DrawText(dc,detailSnapLabel,new(at.X+10,at.Y+10),pen.Brush,11);
            if(detailSession is {PickingLocation:false,Picks.IsEmpty:false} session)
                dc.DrawLine(new Pen(SelectionBrush,1) {DashStyle=DashStyles.Dash},Map(World(session.Picks[0].Resolve(project,session.Plan))),at);
        }
    }
    // Harness drives the same picking/drag handlers; real OS input still needs Windows acceptance.
    internal void ReviewDetailPointer(PlanPoint point,string action)
    {
        EnsureView(); var at=Map(World(point));
        switch(action)
        {
            case "pick": HandleDetailClick(at); break;
            case "move": MoveCanvasDetail(at); break;
            case "grip": SelectOrDragDetail(at,false); break;
            case "release": FinishDetailDrag(); break;
            default: throw new ArgumentException("Unknown review action.");
        }
    }
}
