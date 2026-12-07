using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void SelectAllDrawingItems(object sender,RoutedEventArgs e)=>TryAction(()=>ApplyDrawingSelection(new(){Plan=CanvasPlanPicker.SelectedItem as string??"plan_1"},false));
    private void GroupSelection(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var dialog=new DrawingSelectionDialog(workspace.Project,CanvasPlanPicker.SelectedItem as string??"plan_1"){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Query is {} q)ApplyDrawingSelection(q,dialog.AddToSelection);
    });
    private void ApplyDrawingSelection(DrawingSelectionQuery query,bool add)
    {
        var matches=DrawingSelection.Find(workspace.Project,query);var ids=DrawingSelection.Combine(GridPreview.SelectedDrawingIds,matches,add);
        GridPreview.CancelTransientInteraction();GridPreview.SelectDrawingItems(ids);SynchronizeModelSelectionToTables();
        Status.Text=$"{ids.Count} drawing items selected ({matches.Length} matched). Update edits selected supports/joists; Delete removes the selection; Ctrl+Z restores it.";
    }
    private void DeleteDrawingGroup()=>DeleteDrawingItems(GridPreview.SelectedDrawingIds);
}
