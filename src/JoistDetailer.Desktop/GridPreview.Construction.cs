using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    public Guid? SelectedConstructionId {get;private set;}
    public event EventHandler? ConstructionEditRequested,ConstructionDeleteRequested,ConstructionOffsetRequested;
    private ConstructionLine? HitConstruction(Point at)=>VisibleConstructionLines().Select(l=>(Line:l,Distance:l.Curve is {} curve?CurveDistance(at,curve):DistanceToSegment(at,Map(World(l.Start)),Map(World(l.End)))))
        .Where(p=>p.Distance<=5).OrderBy(p=>p.Distance).FirstOrDefault().Line;
    private void SelectConstruction(Guid id){ClearSelection();SelectedConstructionId=id;InvalidateVisual();Report("Construction line selected. Enter edits, Delete removes, right-click offsets.");}
    private bool OpenConstructionContext(Point at)
    {
        var line=HitConstruction(at);if(line is null)return false;
        CancelTransientInteraction();SelectConstruction(line.Id);var menu=new ContextMenu{Cursor=System.Windows.Input.Cursors.Arrow};
        void Add(string label,Action action){var item=new MenuItem {Header=label};item.Click+=(_,_)=>action();menu.Items.Add(item);}
        AddArcActions(menu,line.Id,"construction");
        Add("Properties…",()=>ConstructionEditRequested?.Invoke(this,EventArgs.Empty));
        Add("Offset…",()=>ConstructionOffsetRequested?.Invoke(this,EventArgs.Empty));
        Add("Delete construction line",()=>ConstructionDeleteRequested?.Invoke(this,EventArgs.Empty));
        AddVisibilityActions(menu,line.Id);
        menu.PlacementTarget=this;menu.IsOpen=true;return true;
    }
}
public sealed class ConstructionOffsetDialog : OperationDialog
{
    public ConstructionOffsetDialog(JoistDetailer.Workspace.ProjectWorkspace w,Guid id,Action changed):base("Item Offset (Construction Line)",380,410)
    {
        MinWidth=350;Width=380;
        var line=w.Project.ConstructionLines.Single(l=>l.Id==id);Message("Reference: "+line.Name);
        var count=TextField("Number of item(s):","1");var spacing=TextField("Distance between items:","1'");
        var side=Choice("Side looking from start to end",new object[]{"Left","Right"});
        Message("Offset to Construction Line. The original remains in place.");
        Accept.Click+=(_,_)=>Commit(()=>{w.OffsetConstructionLine(id,Length.Parse(spacing.Text),int.Parse(count.Text),side.SelectedIndex==0?OffsetDirection.Positive:OffsetDirection.Negative);changed();});
    }
}
public partial class MainWindow
{
    private void EditConstruction()
    {
        if(GridPreview.SelectedConstructionId is not {} id)return;
        new ConstructionLinesDialog(workspace,CanvasPlanPicker.SelectedItem as string??"plan_1",()=>Refresh("Construction reference updated."),id){Owner=this}.ShowDialog();
    }
    private void DeleteConstruction(){if(GridPreview.SelectedConstructionId is {} id)DeleteDrawingItems([id]);}
    private void OffsetConstruction()
    {
        if(GridPreview.SelectedConstructionId is not {} id)return;
        new ConstructionOffsetDialog(workspace,id,()=>Refresh("Construction lines offset. Undo restores the drawing.")){Owner=this}.ShowDialog();
    }
}
