using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed partial class GridPreview
{
    private ProjectSnapshot? arcSource;
    private readonly List<PlanPoint> arcPicks=[];
    private DrawingAnnotation? arcPreview;
    private Action<PlanPoint>? arcPointAction;
    public event EventHandler? ArcPropertiesRequested,ArcToLineRequested,LineToArcRequested,ArcToAxisRequested;
    public event EventHandler<ArcTrimEventArgs>? ArcTrimRequested;
    public void BeginArcTool()
    {
        CancelTransientInteraction();ClearSelection();if(annotationProject is null||modelPlan is null)throw new ArgumentException("Choose a drawing plan first.");arcSource=annotationProject;Cursor=Cursors.Cross;Focus();Report("Arc: click start, a point on the arc, then end. Or click two endpoints and press Enter to give a radius. Esc cancels.");
    }
    public void BeginArcPoint(Action<PlanPoint> action,string message){CancelTransientInteraction();ClearSelection();arcPointAction=action;Cursor=Cursors.Cross;Focus();Report(message);}
    private void CancelArcTool(){arcSource=null;arcPicks.Clear();arcPreview=null;arcPointAction=null;}
    private bool PickArcTool(Point at)
    {
        if(arcPointAction is {} callback){var point=PickDrawingPoint(at);CancelTransientInteraction();callback(point);return true;}
        if(arcSource is null)return false;
        try
        {
            var point=PickDrawingPoint(at);if(arcPicks.Contains(point))throw new ArgumentException("Choose a different point.");
            if(arcPicks.Count<2){arcPicks.Add(point);Report(arcPicks.Count==2?"Click the third point, or press Enter to use these two points as endpoints and enter a radius.":"Choose the next point.");}
            else FinishArcTool(DraftArcs.FromThreePoints(modelPlan!,arcPicks[0],arcPicks[1],point));
        }catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}InvalidateVisual();return true;
    }
    private bool MoveArcTool(Point at)
    {
        if(panning || arcSource is null)return false;arcPreview=null;
        try{if(arcPicks.Count==2)arcPreview=DraftArcs.FromThreePoints(modelPlan!,arcPicks[0],arcPicks[1],PickDrawingPoint(at));}catch(ArgumentException){}
        InvalidateOverlay();return true;
    }
    public bool TryCompleteArcRadius()
    {
        if(arcSource is null)return false;
        if(arcPicks.Count!=2){Report("Pick two endpoints before entering a radius.");return true;}
        var dialog=new ArcRadiusDialog(arcPicks[0],arcPicks[1]){Owner=Window.GetWindow(this)};
        if(dialog.ShowDialog()==true && dialog.Result is {} curve)FinishArcTool(DraftArcs.Create(modelPlan!,curve));return true;
    }
    private void FinishArcTool(DrawingAnnotation item)
    {
        var source=arcSource!;CancelArcTool();DetailChanged?.Invoke(this,new(source,item,null));if(annotationProject?.Annotations.Any(a=>a.Id==item.Id)==true)BeginArcTool();
    }
    private void DrawArcTool(DrawingContext dc)
    {
        if(arcPreview is {} a && arcSource is {} p)DrawAnnotation(dc,a,a.Geometry(p),SelectionBrush,false);
        foreach(var point in arcPicks){var at=Map(World(point));dc.DrawRectangle(null,new Pen(SelectionBrush,1),new Rect(at.X-4,at.Y-4,8,8));}
    }
    private void AddArcActions(ContextMenu menu,Guid id,string kind)
    {
        var curve=kind=="axis"?ReferenceSystem?.Axes.FirstOrDefault(a=>a.Id==id)?.Curve:kind=="construction"?annotationProject?.ConstructionLines.FirstOrDefault(l=>l.Id==id)?.Curve:annotationProject?.Annotations.FirstOrDefault(a=>a.Id==id)?.DraftArc;
        void Add(string label,Action action){var item=new MenuItem{Header=label};item.Click+=(_,_)=>action();menu.Items.Add(item);}
        if(curve is not null){Add("Arc properties…",()=>ArcPropertiesRequested?.Invoke(this,EventArgs.Empty));Add("Convert to Line",()=>ArcToLineRequested?.Invoke(this,EventArgs.Empty));}
        else Add("Convert to Arc…",()=>LineToArcRequested?.Invoke(this,EventArgs.Empty));
        if(kind!="axis")
        {
            Add("Trim — keep start",()=>ArcTrimRequested?.Invoke(this,new(id,kind,true)));
            Add("Trim — keep end",()=>ArcTrimRequested?.Invoke(this,new(id,kind,false)));
            if(curve is not null && kind=="annotation")Add("Substitution → Axis…",()=>ArcToAxisRequested?.Invoke(this,EventArgs.Empty));
        }
    }
    internal void ReviewArcPointer(PlanPoint point,string action){EnsureView();var at=Map(World(point));if(action=="pick")PickArcTool(at);else if(action=="move")MoveArcTool(at);else throw new ArgumentException("Unknown review action.");}
}
public sealed class ArcTrimEventArgs(Guid id,string kind,bool keepStart):EventArgs
{public Guid Id{get;}=id;public string Kind{get;}=kind;public bool KeepStart{get;}=keepStart;}

public partial class MainWindow
{
    private void StartArcTool(object sender,RoutedEventArgs e)=>TryAction(()=>GridPreview.BeginArcTool());
    private (string Kind,Guid Id,CircularArc? Curve,PlanPoint Start,PlanPoint End) SelectedArcItem()
    {
        if(GridPreview.SelectedAnnotationId is {} id && workspace.Project.Annotations.FirstOrDefault(a=>a.Id==id && a.Kind is AnnotationKind.DraftArc or AnnotationKind.DraftLine) is {} a)return("annotation",id,a.DraftArc,a.Start,a.End);
        if(GridPreview.SelectedConstructionId is {} lineId && workspace.Project.ConstructionLines.FirstOrDefault(l=>l.Id==lineId) is {} l)return("construction",l.Id,l.Curve,l.Start,l.End);
        if(GridPreview.SelectedAxisId is {} axisId && SelectedReferenceSystem?.Axes.FirstOrDefault(g=>g.Id==axisId) is {} axis)return("axis",axis.Id,GridGeometry.Curve(axis),GridGeometry.Point(axis,axis.Start),GridGeometry.Point(axis,axis.End));
        throw new ArgumentException("Select an arc, straight drawing line, axis or construction reference.");
    }
    private void EditArcProperties(object? sender,EventArgs e)=>TryAction(()=>
    {
        var item=SelectedArcItem();var arc=item.Curve??throw new ArgumentException("Choose an arc.");var original=workspace.Project.Annotations.FirstOrDefault(a=>a.Id==item.Id);var dialog=new ArcPropertiesDialog(workspace.Project,arc,original?.Layer){Owner=this};
        if(dialog.ShowDialog()!=true||dialog.Result is not {} result)return;
        if(item.Kind=="annotation")workspace.ApplyDraftPrimitive(workspace.Project,DraftArcs.WithCurve(original!,result) with {DraftLayer=dialog.ResultLayer});
        else workspace.ApplyDetailing(item.Kind=="axis"?workspace.PreviewAxisCurve(SelectedReferenceSystem!.Id,item.Id,result):workspace.PreviewConstructionCurve(item.Id,result));Refresh("Arc properties updated. Undo restores the previous geometry.");
    });
    private void ConvertArcToLine(object? sender,EventArgs e)=>TryAction(()=>
    {
        var item=SelectedArcItem();if(item.Kind=="annotation")workspace.ApplyDraftPrimitive(workspace.Project,DraftArcs.ToLine(workspace.Project.Annotations.Single(a=>a.Id==item.Id)));
        else workspace.ApplyDetailing(item.Kind=="axis"?workspace.PreviewAxisCurve(SelectedReferenceSystem!.Id,item.Id,null):workspace.PreviewConstructionCurve(item.Id,null));Refresh("Arc converted to its endpoint chord. Undo restores the arc.");
    });
    private void ConvertLineToArc(object? sender,EventArgs e)=>TryAction(()=>
    {
        var item=SelectedArcItem();var midpoint=new PlanPoint((item.Start.X+item.End.X)*.5m,(item.Start.Y+item.End.Y)*.5m);var dialog=new ArcPointDialog(workspace.Project,midpoint){Owner=this};if(dialog.ShowDialog()!=true||dialog.Result is not {} point)return;
        if(item.Kind=="annotation")workspace.ApplyDetailing(workspace.PreviewLineToArc(item.Id,point));
        else {var curve=CircularArc.FromThreePoints(item.Start,point,item.End);workspace.ApplyDetailing(item.Kind=="axis"?workspace.PreviewAxisCurve(SelectedReferenceSystem!.Id,item.Id,curve):workspace.PreviewConstructionCurve(item.Id,curve));}Refresh("Line converted to arc. Undo restores the original.");
    });
    private void ConvertArcToAxis(object? sender,EventArgs e)=>TryAction(()=>
    {
        var item=SelectedArcItem();if(item.Kind!="annotation"||item.Curve is null)throw new ArgumentException("Select a drawing arc first.");var systems=workspace.ReferenceSystems;if(systems.IsEmpty)throw new ArgumentException("Create a reference system first.");
        new ArcAxisDialog(workspace,item.Id,()=>Refresh("Arc substituted with an arched global axis.")){Owner=this}.ShowDialog();
    });
    private void TrimArcItem(object? sender,ArcTrimEventArgs e)
    {
        GridPreview.BeginArcPoint(point=>TryAction(()=>{var preview=e.Kind=="construction"?workspace.PreviewTrimConstruction(e.Id,point,e.KeepStart):workspace.Project.Annotations.Single(a=>a.Id==e.Id).DraftArc is not null?workspace.PreviewTrimArc(e.Id,point,e.KeepStart):workspace.PreviewTrimLine(e.Id,point,e.KeepStart);workspace.ApplyDetailing(preview);Refresh("Drawing trimmed. Undo restores the entire item.");}),"Trim: pick the cut point. The "+(e.KeepStart?"start":"end")+" portion is retained; Esc cancels.");
    }
}
public sealed class ArcAxisDialog:OperationDialog
{
    public ArcAxisDialog(ProjectWorkspace w,Guid id,Action changed):base("Substitution — arched global axis",450,380)
    {
        var source=w.Project;var systems=Choice("Reference System",source.ReferenceSystems.Select(s=>(object)s.Name).ToArray());var name=TextField("Name","ARC1");Message("Retains the arc geometry and substitutes an axis. New column references can attach at its intersections.");
        Accept.Click+=(_,_)=>Commit(()=>{if(!w.IsCurrent(source))throw new ArgumentException("The project changed; reopen substitution.");w.ApplyDetailing(w.PreviewArcToAxis(id,source.ReferenceSystems[systems.SelectedIndex].Id,name.Text));changed();});
    }
}
