using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void EditDimensionText(object sender, RoutedEventArgs e)
    {
        if (GridPreview.SelectedAnnotationId is {} annotationId && workspace.Project.Annotations.Any(a => a.Id == annotationId && a.Kind == AnnotationKind.PointDimension))
        { EditSelectedDetail(); return; }
        var id = GridPreview.SelectedDimensionId ?? (GridDimensions.SelectedItem as GridDimensionDisplay)?.Id;
        var dimension = workspace.GridDimensions.FirstOrDefault(d => d.Id == id);
        if (dimension is null) { Status.Text = "Select a grid or point dimension to customize its text."; return; }
        new GridDimensionDialog(workspace, dimension, () => Refresh("Dimension text updated. Clear the custom text to restore the measurement.", selectedDimension: dimension.Id)) { Owner = this }.ShowDialog();
    }
    private void ShowGridManager(object sender,RoutedEventArgs e) => OpenEditor("Grids");
    private void StartDimensionChain(object sender,RoutedEventArgs e)
    { SelectViewportTool(sender,e); GridPreview.InteractionMode = GridViewportMode.DimensionChain; GridPreview.Focus(); }
    private void StartColumnPlacement(object sender,RoutedEventArgs e)
    { SelectViewportTool(sender,e); GridPreview.InteractionMode = GridViewportMode.ColumnPoint; GridPreview.Focus(); }

    private void LoadInteractionStudy(object sender,RoutedEventArgs e)
    {
        if (!ConfirmSave()) return;
        TryAction(() =>
        {
            var sample = ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","interaction-workflow-demo.joist.json"));
            AdoptWorkspace(JoistDetailer.Workspace.ProjectWorkspace.FromSample(sample));
            ActivatePlan("Roof");
            Refresh("Interaction study: double-click an axis for its table or a dimension for custom text. This is a drafting example.");
            GridPreview.ZoomExtents();
        });
    }
    private void LoadSample2Study(object sender,RoutedEventArgs e)
    {
        if (!ConfirmSave()) return;
        TryAction(() =>
        {
            var sample = ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","sample2-grid-study.joist.json"));
            AdoptWorkspace(JoistDetailer.Workspace.ProjectWorkspace.FromSample(sample));
            Refresh("Sample 2 grid study: observed spacings only; drawn extents are presentation choices.");
            GridPreview.ZoomExtents();
        });
    }
    private void ToggleAxisBubbleEditing(object sender,RoutedEventArgs e)
    {
        var enable = GridPreview.InteractionMode != GridViewportMode.EditBubbles;
        SelectViewportTool(sender,e);
        if (enable) GridPreview.InteractionMode = GridViewportMode.EditBubbles;
        GridPreview.Focus();
    }

    private void ToggleBubbleScaling(object sender,RoutedEventArgs e)
    {
        GridPreview.ScaleGridBubblesWithZoom = ((MenuItem)sender).IsChecked;
        GridPreview.InvalidateVisual();
    }

    private void CanvasAxisSubstitutionRequested(object? sender,EventArgs e) => SubstituteAxis(this,new RoutedEventArgs());
    private void CanvasOffsetRequested(object? sender,EventArgs e) => OffsetAxis(this,new RoutedEventArgs());

    private void CanvasAxisEdited(object? sender,GridAxisEditedEventArgs e)
    {
        if (SelectedReferenceSystem is not { } system) return;
        var mode = GridPreview.InteractionMode;
        TryAction(() =>
        {
            if(CanvasPlanPicker.SelectedItem is string plan && DrawingPlans.Names(workspace.Project).Contains(plan))workspace.SetAxisLevelDisplay(plan,e.Axis);else workspace.ReplaceAxis(system.Id,e.Axis);
            Refresh("Grid presentation updated. Undo restores the previous position.",selectedSystem:system.Id,selectedAxis:e.Axis.Id);
        });
        if (mode == GridViewportMode.EditBubbles) GridPreview.InteractionMode = mode;
    }

    private void CanvasColumnPointChosen(object? sender,CanvasPointEventArgs e)
    {
        var plan = CanvasPlanPicker.SelectedItem as string ?? "plan_1";
        TryAction(() =>
        {
            var support = workspace.AddColumnAtPoint(plan,e.Point,SelectedReferenceSystem?.Id);
            Refresh($"Column {support.Name} added. Double-click to edit its section; Esc ends placement.",selectedSupport:support.Id);
        });
        GridPreview.InteractionMode = GridViewportMode.ColumnPoint;
    }

    private void OpenAxesTable(Guid? selected)
    {
        if (SelectedReferenceSystem is not { } system) return;
        var dialog = new AxisTableDialog(workspace.Project.ProjectName,system,selected,replacement =>
        {
            workspace.ReplaceReferenceSystem(replacement);
            Refresh("Axis table applied. Linked members and dimensions updated; Undo restores the complete edit.",selectedSystem:system.Id,selectedAxis:selected);
        }) { Owner = this };
        dialog.ShowDialog();
    }
}
