using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void OnElementDisplayRequested(object? sender,ElementDisplayEventArgs e)=>TryAction(()=>{
        if(e.Hide){workspace.HideOnLevel(e.Id,e.Plan);Refresh("Element hidden on "+e.Plan+". Display management restores it; Undo restores the previous display.");}
        else ShowElementDisplay(e.Id);
    });
    private void ShowElementDisplay(Guid id)
    {
        var dialog=new ElementDisplayDialog(workspace.Project,id,hidden=>workspace.SetElementVisibility(id,hidden)){Owner=this};if(dialog.ShowDialog()==true)Refresh("Element display levels updated. Model geometry, marks and quantities are unchanged.");
    }
    private void ManageElementDisplay(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var selected=GridPreview.SelectedDrawingIds.Where(id=>DrawingVisibility.IsEligible(workspace.Project,id)).ToArray();
        if(selected.Length==1){ShowElementDisplay(selected[0]);return;}
        // A catalog is also available when every instance is hidden and cannot be clicked.
        var items=workspace.Project.ReferenceSystems.SelectMany(r=>r.Axes.Select(a=>a.Id)).Concat(workspace.Project.ConstructionLines.Select(c=>c.Id)).Concat(workspace.Supports.Select(s=>s.Id)).Concat(workspace.Project.Joists.Select(j=>j.Id)).ToArray();
        if(items.Length==0)throw new ArgumentException("Add an axis, construction line or structural member first.");
        var dialog=new ElementDisplayPicker(workspace.Project,items){Owner=this};if(dialog.ShowDialog()==true&&dialog.Selected is {} id)ShowElementDisplay(id);
    });
    private void HideElementOnLevel(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var selected=GridPreview.SelectedDrawingIds.Where(id=>DrawingVisibility.IsEligible(workspace.Project,id)).ToArray();if(selected.Length!=1)throw new ArgumentException("Select one axis, construction line or structural member.");
        var plan=CanvasPlanPicker.SelectedItem as string??"";workspace.HideOnLevel(selected[0],plan);Refresh("Element hidden on "+plan+". Display → Display management restores hidden elements.");
    });
    private sealed class ElementDisplayPicker:OperationDialog
    {
        public Guid? Selected {get;private set;}
        public ElementDisplayPicker(ProjectSnapshot project,IEnumerable<Guid> ids):base("Display Management — choose element",520,450)
        {
            Message("Select an element, including elements hidden on every level.");var rows=ids.Select(id=>new Row(id,DrawingVisibility.Label(project,id)+" · "+string.Join(", ",DrawingVisibility.ApplicablePlans(project,id)))).OrderBy(r=>r.Label,StringComparer.Ordinal).ToArray();var list=new ListBox {ItemsSource=rows,DisplayMemberPath="Label",MinHeight=200};Fields.Children.Add(list);Accept.Content="Manage display…";Accept.Click+=(_,_)=>Commit(()=>{Selected=(list.SelectedItem as Row)?.Id??throw new ArgumentException("Choose an element.");});
        }
        private sealed record Row(Guid Id,string Label);
    }
}
