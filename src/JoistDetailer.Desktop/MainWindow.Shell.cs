using System.Collections.Immutable;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private readonly Dictionary<string, (string Title, FrameworkElement Content)> editorPanels = [];
    private readonly Dictionary<string, Window> editorWindows = [];
    private bool pendingConstructionOffset;
    private (Guid SystemId, GridOffsetRequest Request)? pendingOffset;
    private GridAxisFamily axisListFamily;
    private void ShowXAxes(object sender, RoutedEventArgs e) { axisListFamily = GridAxisFamily.X; PopulateGrids(); }
    private void ShowYAxes(object sender, RoutedEventArgs e) { axisListFamily = GridAxisFamily.Y; PopulateGrids(); }

    private void InitializeEditorPanels()
    {
        foreach (TabItem tab in EditorsHost.Items)
        {
            var content = tab.Content as FrameworkElement
                ?? throw new InvalidOperationException("The editor panel has no content.");
            tab.Content = null;
            editorPanels.Add((string)tab.Header, ((string)tab.Tag,content));
        }
        EditorsHost.Items.Clear();
    }

    private void ShowEditorPanel(object sender, RoutedEventArgs e)
    {
        var key = sender switch { MenuItem item => item.Tag as string, Button button => button.Tag as string, _ => null };
        if (key == "Grids") OpenAxesTable(GridPreview.SelectedAxisId);
        else if (key is not null) OpenEditor(key);
    }

    private void OpenEditor(string key)
    {
        if (editorWindows.TryGetValue(key,out var existing))
        { existing.Show(); existing.WindowState = WindowState.Normal; existing.Activate(); return; }
        var panel = editorPanels[key];
        var window = new Window
        {
            Title = panel.Title + " — " + workspace.Project.ProjectName, Owner = this,
            Width = key == "Supports" ? 1180 : 990, Height = key == "Grids" ? 560 : 620,
            MinWidth = 700, MinHeight = 380, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = panel.Content
        };
        window.Closed += (_,_) => { window.Content = null; editorWindows.Remove(key); };
        window.PreviewKeyDown += WindowKeyDown;
        editorWindows.Add(key,window);
        window.Show();
    }

    private void SynchronizeCanvas()
    {
        var wasRefreshing = refreshing;
        refreshing = true;
        CanvasReferencePicker.ItemsSource = workspace.ReferenceSystems;
        CanvasReferencePicker.SelectedItem = SelectedReferenceSystem;
        CanvasPlanPicker.ItemsSource = PlacementPlanFilter.ItemsSource;
        CanvasPlanPicker.SelectedItem = PlacementPlanFilter.SelectedItem;
        ObjectSnapToggle.IsChecked = workspace.Settings.ObjectSnapEnabled;
        GridSnapToggle.IsChecked = workspace.Settings.SnapEnabled;
        GridPreview.SetModel(workspace.Supports, workspace.Project.Joists, PlacementPlanFilter.SelectedItem as string);
        GridPreview.SetAnnotations(workspace.Project);
        foreach (var pair in editorWindows) pair.Value.Title = editorPanels[pair.Key].Title + " — " + workspace.Project.ProjectName;
        refreshing = wasRefreshing;
    }

    private void CanvasReferenceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (refreshing) return;
        ReferenceSystemPicker.SelectedItem = CanvasReferencePicker.SelectedItem;
        GridPreview.InteractionMode = GridViewportMode.Select;
        pendingOffset = null;
    }

    private void CanvasPlanChanged(object sender, SelectionChangedEventArgs e)
    {
        if (refreshing) return;
        GridPreview.CancelTransientInteraction();
        PlacementPlanFilter.SelectedItem = CanvasPlanPicker.SelectedItem;
        GridPreview.ClearSelection();
        SynchronizeCanvas();
    }

    private void CanvasCoordinatesChanged(object? sender, CanvasCoordinatesEventArgs e) =>
        CoordinateStatus.Text = $"X: {e.X.Format(16,MidpointRounding.AwayFromZero)}   Y: {e.Y.Format(16,MidpointRounding.AwayFromZero)}";

    private void CanvasObjectSelected(object? sender, CanvasObjectEventArgs e)
    {
        if (refreshing) return;
        if (e.Kind == CanvasObjectKind.Joist && PlanFilter.SelectedItem as string != AllPlans)
        { refreshing = true; PlanFilter.SelectedItem = AllPlans; refreshing = false; PopulateInstances(); }
        SynchronizeModelSelectionToTables();
    }

    private void CanvasEditRequested(object? sender, EventArgs e) => EditCanvasSelection(this,new RoutedEventArgs());
    private void EditCanvasSelection(object sender, RoutedEventArgs e)
    {
        if(GridPreview.SelectedConstructionId is not null){EditConstruction();return;}
        if(GridPreview.SelectedAnnotationId is not null) {EditSelectedDetail(); return;}
        if(GridPreview.SelectedDimensionId is not null) {EditDimensionText(sender,e); return;}
        if (GridPreview.SelectedObjectIds.Count > 1) BulkEditSelection(sender,e);
        else if (GridPreview.SelectedAxisId is not null) EditAxis(sender,e);
        else if (GridPreview.SelectedObjectKind == CanvasObjectKind.Support && GridPreview.SelectedObjectId is not null) EditSupport(sender,e);
        else if (GridPreview.SelectedObjectKind == CanvasObjectKind.Joist && GridPreview.SelectedObjectId is not null) EditJoist(sender,e);
        else Status.Text = "Select an axis, support or joist to edit its properties.";
    }

    private void DeleteCanvasSelection(object sender, RoutedEventArgs e)=>DeleteDrawingItems(GridPreview.SelectedDrawingIds);

    private void CanvasOffsetSideChosen(object? sender, OffsetSideEventArgs e)
    {
        var pending = pendingOffset; pendingOffset = null;var construction=pendingConstructionOffset;pendingConstructionOffset=false;
        if (pending is null) return;
        TryAction(() =>
        {
            if(construction){workspace.OffsetAxisToConstruction(pending.Value.SystemId,pending.Value.Request with {Direction=e.Direction},CanvasPlanPicker.SelectedItem as string??"plan_1");Refresh($"Created {pending.Value.Request.Count} construction references. Original axes retained.");return;}
            var created = workspace.AddOffsetAxes(pending.Value.SystemId, pending.Value.Request with { Direction = e.Direction });
            Refresh($"Created {created.Length} offset axes.", selectedSystem:pending.Value.SystemId, selectedAxis:created[^1].Id);
        });
    }

    private void CloseProject(object sender, RoutedEventArgs e)
    {
        if (!ConfirmSave()) return;
        AdoptWorkspace(ProjectWorkspace.NewDrawing("Untitled project",ProjectSettings.VideoWorkspaceDefaults,phaseOneDefaults:true,applicationVersion:ApplicationVersion,startingDate:DateOnly.FromDateTime(DateTime.Today)));
        Refresh("Ready.");
    }
    private void QuitApplication(object sender, RoutedEventArgs e) => Close();
    private void RefreshLists(object sender, RoutedEventArgs e) { Refresh("Drawing and lists refreshed."); GridPreview.InvalidateVisual(); }
    private void PanViewportTool(object sender, RoutedEventArgs e)
    {
        SelectViewportTool(sender,e);
        GridPreview.InteractionMode = GridViewportMode.Pan;
        Status.Text = "Pan: drag with the left mouse button. Esc returns to selection.";
    }
    private void RestoreVideoColors(object sender, RoutedEventArgs e)
    {
        var preset = ProjectSettings.VideoWorkspaceDefaults;
        workspace.ReplaceSettings(workspace.Settings with { WorkspaceBackgroundHex = preset.WorkspaceBackgroundHex,
            Layers = workspace.Settings.Layers.Select(layer => layer with { ScreenColorHex =
                preset.Layers.FirstOrDefault(item => string.Equals(item.Name,layer.Name,StringComparison.OrdinalIgnoreCase))?.ScreenColorHex
                ?? layer.ScreenColorHex }).ToImmutableArray() });
        Refresh("Video color preset applied. Undo restores the previous colors.");
    }
    private void MatchVideoGridlines(object sender, RoutedEventArgs e)
    {
        workspace.ReplaceSettings(workspace.Settings.WithVideoGridlines());
        Refresh("Video gridline pattern applied to drawing and DWG export. Undo restores the previous style.");
    }
    private void ToggleObjectSnap(object sender, RoutedEventArgs e)
    { workspace.ReplaceSettings(workspace.Settings with { ObjectSnapEnabled = ObjectSnapToggle.IsChecked == true }); Refresh("Object snap updated."); }
    private void ToggleGridSnap(object sender, RoutedEventArgs e)
    { workspace.ReplaceSettings(workspace.Settings with { SnapEnabled = GridSnapToggle.IsChecked == true }); Refresh("Grid snap updated."); }
    private void AddTypedSupport(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement element || !Enum.TryParse<SupportKind>(element.Tag as string,out var kind)) return;
        if (kind == SupportKind.Column)
        { SelectViewportTool(sender,e); GridPreview.InteractionMode = GridViewportMode.ColumnPoint; GridPreview.Focus(); return; }
        if (kind == SupportKind.Beam) { StartBeamPlacement(sender,e); return; }
        var id = Guid.NewGuid();
        var dialog = new SupportDialog(new SupportDraft { PlanId = PlacementPlanFilter.SelectedItem as string ?? "plan_1", Kind = kind },
            draft => workspace.AddSupport(draft.ToSupport(id)),SelectedReferenceSystem,preferences.Positions,isNew:true) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("Support added.", selectedSupport:id);
    }
    private void ShowProjectProperties(object sender, RoutedEventArgs e) => MessageBox.Show(this,
        $"Project: {workspace.Project.ProjectName}\nFile: {workspace.FilePath ?? "Not saved"}\n"
        + $"Joists: {workspace.Project.Joists.Length}\nPiece marks: {workspace.Bom.Length}\nScale: {workspace.Settings.DrawingScaleLabel}",
        "Project properties",MessageBoxButton.OK,MessageBoxImage.Information);
    private void EditProjectInformation(object sender, RoutedEventArgs e)
    {
        var dialog = new ProjectInformationDialog(ProjectInformationDraft.From(workspace.Project),
            draft => workspace.ReplaceInformation(draft.ProjectName,draft.ToInformation())) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("General information saved.");
    }
    private void ShowBuildInformation(object sender, RoutedEventArgs e) => MessageBox.Show(this,
        $"Joist Detailer — Windows development build {typeof(MainWindow).Assembly.GetName().Version?.ToString(3)}\n\nDisplay → Match video gridlines applies the video's long/short dash pattern to this project and its DWG export.\n\nJoist Properties → Slope and skew adds numeric rise and seat geometry; repeated placement supports separate bearing stations. Libraries → Engineering reference catalog includes SJI 2020 ASD screening, batch candidates and standard seat depths. Ctrl+click or box-select members; Ctrl+E opens bulk update. "
        + "Tools → Detail annotations → Place on drawing provides click placement, member snaps and editable point/label grips.\nThe beam and joist toolbar tools support repeated placement. Esc finishes. Tools → Joist piece marker previews grouping and re-marking; orange labels with * need marking.\n\nSelect an axis and press O for offset, D for dimension. "
        + "Double-click an axis, support or joist for properties. Wheel zooms; middle mouse pans; Display → Zoom extents fits the drawing.\n\n"
        + "Tools → Rotate / mirror framing assembly, Reverse joist ends and Place linked bridging rows provide exact detailing operations with previews and undo. File → Export → Complete drawing package writes all configured plans, the workbook, source and manifest. Tools → Plans and drawing sheets manages plan copies and sheet settings. Add live schedules for notes, end values and joist quantities. Tools → Drag member labels moves labels on the drawing. File → Export → Native DWG writes one editable drawing for AutoCAD review. Tools provides issue archives, annotations and grid attachments. Libraries imports reviewed reference data for uniform-load checks and steel section selection. Project-specific engineering review and complete structural/end rules are still required. "
        + "Unplaced sample joists appear in lists; their CAD locations have not been inferred from the PDFs.",
        "Build status and controls",MessageBoxButton.OK,MessageBoxImage.Information);
}
