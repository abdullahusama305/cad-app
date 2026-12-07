using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class DrawingLayersDialog : OperationDialog
{
    public DrawingLayersDialog(ProjectWorkspace w,Action changed) : base("Drawing layers and marks",540,650)
    {
        Message("Visibility is saved with this project and included in DWG layers. Hiding a layer keeps all geometry, labels and material quantities intact.");
        var boxes=DrawingLayers.All.Select(name=>new CheckBox {Content=name.Replace('_',' '),Tag=name,IsChecked=DrawingLayers.Visible(w.Project,name),Margin=new(0,5,0,5)}).ToArray();
        foreach(var box in boxes) Fields.Children.Add(box);
        var all=new Button {Content="Show all"}; all.Click+=(_,_)=>{foreach(var box in boxes) box.IsChecked=true;}; Fields.Children.Add(all);
        Accept.Click+=(_,_)=>Commit(()=>{w.SetDrawingLayers(boxes.Where(b=>b.IsChecked!=true).Select(b=>(string)b.Tag));changed();});
    }
}
public sealed class GridRotationDialog : OperationDialog
{
    public GridRotationDialog(ProjectWorkspace w,ReferenceSystem system,Guid? selected,string plan,Action changed) : base("Rotate grid / reference system",840,880)
    {
        Message("Angles are counterclockwise from the current orientation. Pick a pivot in the preview or type exact coordinates. Linked columns and framing follow their intersections. Cancel leaves the drawing unchanged.");
        var scope=Choice("Rotate",new object[]{"Entire reference system","Selected axis"},selected is null?0:1);
        var axes=Choice("Axis",system.Axes.Select(a=>(object)a.Name).ToArray(),Math.Max(0,system.Axes.ToList().FindIndex(a=>a.Id==selected)));
        var angle=TextField("Angle (0–360 degrees)","0"); var direction=Choice("Direction",new object[]{"Counterclockwise","Clockwise"});
        var x=TextField("Pivot X",system.OriginX.ToArchitecturalExact()); var y=TextField("Pivot Y",system.OriginY.ToArchitecturalExact());
        var preview=new GridPreview {Height=340,MinWidth=400,Settings=w.Settings,ReferenceSystem=system,Dimensions=w.GridDimensions,InteractionMode=GridViewportMode.ReferencePoint};
        preview.SetModel(w.Supports,w.Project.Joists,plan);preview.SetAnnotations(w.Project);Fields.Children.Add(preview);
        preview.ColumnPointChosen+=(_,e)=>{x.Text=e.Point.X.ToArchitecturalExact();y.Text=e.Point.Y.ToArchitecturalExact();};
        var summary=Message("Click the preview to choose a pivot. Press Preview after changing angle or pivot.");
        (Guid? Axis,decimal Angle,PlanPoint Pivot) Read()
        {
            var degrees=decimal.Parse(angle.Text,CultureInfo.InvariantCulture);
            if(degrees<0 || degrees>360) throw new ArgumentException("Angle must be from 0 through 360 degrees.");
            return(scope.SelectedIndex==0?null:system.Axes[axes.SelectedIndex].Id,degrees*(direction.SelectedIndex==0?1:-1),new(Length.Parse(x.Text),Length.Parse(y.Text)));
        }
        var check=new Button {Content="Preview rotation"};Fields.Children.Add(check);
        check.Click+=(_,_)=>{try{var r=Read();var p=w.PreviewGridRotation(system.Id,r.Axis,r.Angle,r.Pivot);preview.ReferenceSystem=p.ReferenceSystems.Single(s=>s.Id==system.Id);preview.SetModel(p.Supports,p.Joists,plan);preview.SetAnnotations(p);preview.ZoomExtents();summary.Text="Preview only. Apply commits one undoable operation.";Error.Text="";}catch(Exception e)when(MainWindow.IsUserError(e)){Error.Text=e.Message;}};
        Accept.Click+=(_,_)=>Commit(()=>{var r=Read();w.RotateGrid(system.Id,r.Axis,r.Angle,r.Pivot);changed();});
    }
}
public sealed class ConstructionLinesDialog : OperationDialog
{
    public ConstructionLinesDialog(ProjectWorkspace w,string plan,Action changed,Guid? selected=null) : base("Construction lines",620,820)
    {
        Message("Construction lines are drafting references and never appear in the bill of materials. Columns can snap to their intersections. Editing a referenced line updates linked columns and framing; deleting it requires removing those links first.");
        var lines=w.Project.ConstructionLines.Where(l=>l.PlanId==plan).ToArray();
        var choose=Choice("Line",new object[]{"New line"}.Concat(lines.Select(l=>(object)l.Name)).ToArray());
        var name=TextField("Name","CL"+(lines.Length+1));var x=TextField("Start X","0\"");var y=TextField("Start Y","0\"");
        var mode=Choice("Definition",new object[]{"Horizontal","Vertical","Angle and length","Exact endpoints"});
        var length=TextField("Length","40'");var angle=TextField("Angle from positive X, counterclockwise (degrees)","0");
        var ex=TextField("End X (exact endpoints)","40'");var ey=TextField("End Y (exact endpoints)","0\"");
        var endpoint=Choice("Pick from drawing",new object[]{"Start point","End point (exact endpoints)"});
        var preview=new GridPreview {Height=240,MinWidth=380,Settings=w.Settings,ReferenceSystem=w.ReferenceSystems.FirstOrDefault(s=>s.Id==w.Project.Plans.SingleOrDefault(p=>p.Name==plan)?.ReferenceSystemId) ?? w.ReferenceSystems.FirstOrDefault(),InteractionMode=GridViewportMode.ReferencePoint};
        preview.SetModel(w.Supports,w.Project.Joists,plan);preview.SetAnnotations(w.Project);Fields.Children.Add(preview);
        preview.ColumnPointChosen+=(_,e)=>{if(endpoint.SelectedIndex==0){x.Text=e.Point.X.ToArchitecturalExact();y.Text=e.Point.Y.ToArchitecturalExact();}else{ex.Text=e.Point.X.ToArchitecturalExact();ey.Text=e.Point.Y.ToArchitecturalExact();mode.SelectedIndex=3;}};
        var visible=new CheckBox {Content="Visible",IsChecked=true};Fields.Children.Add(visible);
        var moveX=TextField("Move both endpoints by X","0\"");var moveY=TextField("Move both endpoints by Y","0\"");
        var rotate=TextField("Rotate existing line about entered start (degrees; 0 keeps direction)","0");
        var delete=new CheckBox {Content="Delete selected line",Margin=new(0,10,0,10)};Fields.Children.Add(delete);
        choose.SelectionChanged+=(_,_)=>{if(choose.SelectedIndex<1)return;var l=lines[choose.SelectedIndex-1];name.Text=l.Name;x.Text=l.Start.X.ToArchitecturalExact();y.Text=l.Start.Y.ToArchitecturalExact();ex.Text=l.End.X.ToArchitecturalExact();ey.Text=l.End.Y.ToArchitecturalExact();mode.SelectedIndex=3;visible.IsChecked=l.Visible;};
        if(selected is {} chosen)choose.SelectedIndex=Array.FindIndex(lines,l=>l.Id==chosen)+1;
        Accept.Click+=(_,_)=>Commit(()=>{
            var old=choose.SelectedIndex==0?null:lines[choose.SelectedIndex-1];
            if(delete.IsChecked==true){if(old is null)throw new ArgumentException("Select a line to delete.");w.RemoveConstructionLine(old.Id);}
            else {
                var start=new PlanPoint(Length.Parse(x.Text),Length.Parse(y.Text));
                var l=mode.SelectedIndex==3?new ConstructionLine(Guid.NewGuid(),plan,name.Text.Trim(),start,new(Length.Parse(ex.Text),Length.Parse(ey.Text))):ConstructionLine.AtAngle(plan,name.Text.Trim(),start,Length.Parse(length.Text),mode.SelectedIndex==0?0:mode.SelectedIndex==1?90:decimal.Parse(angle.Text,CultureInfo.InvariantCulture));
                l=l.Rotate(decimal.Parse(rotate.Text,CultureInfo.InvariantCulture),start) with {Id=old?.Id ?? l.Id,Visible=visible.IsChecked==true};
                var dx=Length.Parse(moveX.Text);var dy=Length.Parse(moveY.Text);l=l with {Start=new(l.Start.X+dx,l.Start.Y+dy),End=new(l.End.X+dx,l.End.Y+dy)};
                if(old is null) w.AddConstructionLine(l);else w.ReplaceConstructionLine(l);
            }changed();
        });
    }
}
public partial class MainWindow
{
    private void SubstituteAxis(object sender,RoutedEventArgs e)=>TryAction(()=>{workspace.ConvertAxisToConstruction(SelectedReferenceSystem?.Id ?? throw new ArgumentException("Select a reference system."),GridPreview.SelectedAxisId ?? throw new ArgumentException("Select an axis."),CanvasPlanPicker.SelectedItem as string ?? "plan_1");Refresh("Axis converted to a construction reference; linked columns retained.");});
    private void ManageDrawingLayers(object sender,RoutedEventArgs e)=>new DrawingLayersDialog(workspace,()=>{GridPreview.CancelTransientInteraction();GridPreview.ClearSelection();Refresh("Drawing visibility saved.");}){Owner=this}.ShowDialog();
    private void RotateReferenceGrid(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var system=SelectedReferenceSystem ?? throw new ArgumentException("Select a reference system first.");
        new GridRotationDialog(workspace,system,GridPreview.SelectedAxisId,CanvasPlanPicker.SelectedItem as string ?? "plan_1",()=>Refresh("Grid rotated; linked intersections recalculated.")){Owner=this}.ShowDialog();
    });
    private void ManageConstructionLines(object sender,RoutedEventArgs e)=>new ConstructionLinesDialog(workspace,CanvasPlanPicker.SelectedItem as string ?? "plan_1",()=>Refresh("Construction references updated.")){Owner=this}.ShowDialog();
}
