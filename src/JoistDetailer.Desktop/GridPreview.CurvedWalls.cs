using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private bool curvedWallTool,curvedWallShape;
    private readonly List<PlanPoint> curvedWallPicks=[];
    private CircularArc? curvedWallPreview;
    public event EventHandler<CurvedBeamPointsEventArgs>? CurvedWallPointsChosen;
    public void BeginCurvedWall()
    {
        CancelTransientInteraction();ClearSelection();if(annotationProject is null||modelPlan is null)throw new ArgumentException("Choose a level first.");curvedWallTool=true;Cursor=Cursors.Cross;Focus();Report("Arched wall: Ctrl-click two endpoints, press Enter, then choose a point on the arc. Esc before two endpoints cancels.");
    }
    private void CancelCurvedWall(){curvedWallTool=curvedWallShape=false;curvedWallPicks.Clear();curvedWallPreview=null;}
    public bool TryShapeCurvedWall()
    {
        if(!curvedWallTool||curvedWallShape||curvedWallPicks.Count!=2)return false;curvedWallShape=true;Report("Choose a point on the wall arc. Esc cancels this unfinished wall.");return true;
    }
    private bool PickCurvedWall(Point at)
    {
        if(!curvedWallTool)return false;
        try
        {
            var point=PickDrawingPoint(at);
            if(!curvedWallShape)
            {
                if(!Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){Report("Hold Ctrl to choose the wall endpoints.");return true;}
                if(curvedWallPicks.Contains(point))throw new ArgumentException("Choose a different endpoint.");
                if(curvedWallPicks.Count<2)curvedWallPicks.Add(point);Report(curvedWallPicks.Count==2?"Press Enter, then choose a point on the arc.":"Ctrl-click the second endpoint.");
            }
            else {var curve=CircularArc.FromThreePoints(curvedWallPicks[0],point,curvedWallPicks[1]);CancelCurvedWall();CurvedWallPointsChosen?.Invoke(this,new(curve,modelPlan!,null,null));}
        }catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}InvalidateVisual();return true;
    }
    private bool MoveCurvedWall(Point at)
    {
        if(!curvedWallTool||panning)return false;curvedWallPreview=null;
        if(curvedWallShape)try{curvedWallPreview=CircularArc.FromThreePoints(curvedWallPicks[0],PickDrawingPoint(at),curvedWallPicks[1]);}catch(ArgumentException){}InvalidateOverlay();return true;
    }
    private void DrawCurvedWall(DrawingContext dc)
    {
        if(curvedWallPreview is {} curve)DrawCircularArc(dc,curve,new Pen(SelectionBrush,1.5));else if(curvedWallPicks.Count==2)dc.DrawLine(new Pen(SelectionBrush,1),Map(World(curvedWallPicks[0])),Map(World(curvedWallPicks[1])));
        foreach(var point in curvedWallPicks){var at=Map(World(point));dc.DrawRectangle(null,new Pen(SelectionBrush,1),new Rect(at.X-4,at.Y-4,8,8));}
    }
}
public partial class MainWindow
{private void StartCurvedWallPlacement(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginCurvedWall();});}
