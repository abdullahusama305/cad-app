using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private ProjectSnapshot? quickMoveSource;
    private Action<PlanPoint>? quickMoveCommit;
    private PlanPoint? quickMoveBase,quickMoveTarget;
    private DraftSegment[] quickMoveLines=[];
    public void BeginMemberMove(ProjectSnapshot source,Guid[] ids,Action<PlanPoint> commit)
    {
        if(ids.Length==0)throw new ArgumentException("Select the members to move first.");
        var selected=ids.ToHashSet();
        if(selected.Any(id=>!source.Supports.Any(s=>s.Id==id)&&!source.Joists.Any(j=>j.Id==id)))throw new ArgumentException("The selected members have changed. Select them again.");
        CancelTransientInteraction();LabelEditingEnabled=false;
        quickMoveLines=source.Supports.Where(s=>selected.Contains(s.Id)).SelectMany(s=>CurvedSupports.Segments(s,true)).Concat(source.Joists.Where(j=>selected.Contains(j.Id)).Select(j=>{var line=MemberDrawing.Joist(j,source.Supports);return new DraftSegment(line.Start,line.End);})).ToArray();
        quickMoveSource=source;quickMoveCommit=commit;Focus();Report("Move: pick a base point, then its destination. Esc cancels.");InvalidateOverlay();
    }
    private void CancelQuickMove(){quickMoveSource=null;quickMoveCommit=null;quickMoveBase=quickMoveTarget=null;quickMoveLines=[];}
    private PlanPoint QuickMovePoint(Point at)
    {
        var point=PickDrawingPoint(at);
        if(quickMoveBase is {} origin&&(settings.OrthoEnabled||Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)))
            point=decimal.Abs((point.X-origin.X).Inches)>=decimal.Abs((point.Y-origin.Y).Inches)?point with {Y=origin.Y}:point with {X=origin.X};
        return point;
    }
    private bool MoveQuickMove(Point at)
    {if(quickMoveSource is null)return false;quickMoveTarget=QuickMovePoint(at);UpdateSnap(at);InvalidateOverlay();return true;}
    private bool PickQuickMove(Point at)
    {
        if(quickMoveSource is null)return false;
        var point=QuickMovePoint(at);
        if(quickMoveBase is null){quickMoveBase=quickMoveTarget=point;Report("Move: pick the destination; hold Shift for horizontal/vertical tracking. Esc cancels.");InvalidateOverlay();return true;}
        var delta=new PlanPoint(point.X-quickMoveBase.Value.X,point.Y-quickMoveBase.Value.Y);var commit=quickMoveCommit;
        try{if(delta!=default)commit?.Invoke(delta);CancelQuickMove();InvalidateVisual();}
        catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}
        return true;
    }
    private void DrawQuickMove(DrawingContext dc)
    {
        if(quickMoveBase is not {} origin||quickMoveTarget is not {} target)return;
        var delta=new PlanPoint(target.X-origin.X,target.Y-origin.Y);var pen=new Pen(SelectionBrush,1.2){DashStyle=DashStyles.Dash};
        foreach(var line in quickMoveLines)dc.DrawLine(pen,Map(World(new(line.Start.X+delta.X,line.Start.Y+delta.Y))),Map(World(new(line.End.X+delta.X,line.End.Y+delta.Y))));
        dc.DrawLine(pen,Map(World(origin)),Map(World(target)));
    }
}
