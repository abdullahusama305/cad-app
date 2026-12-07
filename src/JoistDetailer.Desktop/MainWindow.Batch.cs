using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private string beamSection = "";
    private string beamDivision = "1";
    private JoistRunDraft lastRun = new();

    private void StartBeamPlacement(object sender,RoutedEventArgs e)
    {
        SelectViewportTool(sender,e);
        var dialog = new BeamPlacementDialog(beamSection,beamDivision,(section,division) =>
        { beamSection = section; beamDivision = division; }) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        GridPreview.InteractionMode = GridViewportMode.BeamPoints; GridPreview.Focus();
    }

    private void CanvasBeamPointsChosen(object? sender,BeamPointsEventArgs e)
    {
        TryAction(() =>
        {
            var beam = workspace.AddBeamBetweenPoints(CanvasPlanPicker.SelectedItem as string ?? "plan_1",
                e.Start,e.End,beamSection,beamDivision);
            Refresh($"Beam {beam.Name} added. Click the next start and end; Esc finishes.",selectedSupport:beam.Id);
        });
        GridPreview.InteractionMode = GridViewportMode.BeamPoints;
    }

    private void StartJoistRunPlacement(object sender,RoutedEventArgs e)
    {
        SelectViewportTool(sender,e);
        GridPreview.InteractionMode = GridViewportMode.JoistRunSupports; GridPreview.Focus();
    }

    private void OpenJoistRun(object sender,RoutedEventArgs e) => ShowJoistRun(null);
    private void CanvasRunSupportsChosen(object? sender,RunSupportsEventArgs e) => ShowJoistRun(e);

    private void RepeatSelectedJoist(object sender,RoutedEventArgs e)
    {
        if (GridPreview.SelectedObjectIds.Count != 1 || GridPreview.SelectedObjectKind != CanvasObjectKind.Joist
            || workspace.Project.Joists.FirstOrDefault(j => j.Id == GridPreview.SelectedObjectId) is not { Placement: not null } joist)
        { Status.Text = "Select one placed joist to repeat it along its bearing supports."; return; }
        TryAction(() =>
        {
            ShowJoistRun(null,JoistRepeatDraft.FromSelection(workspace.Project,lastRun,joist));
        });
    }

    private void ShowJoistRun(RunSupportsEventArgs? picks,JoistRunDraft? repeated=null)
    {
        var plan = CanvasPlanPicker.SelectedItem as string ?? "plan_1";
        var draft = (repeated??lastRun) with { };
        if (picks is not null)
        { draft.UseStations=false;draft.StartSupportId = picks.Start; draft.EndSupportId = picks.End; draft.FirstCoordinate = picks.Coordinate.ToArchitecturalExact(); }
        if (GridPreview.SelectedObjectKind == CanvasObjectKind.Joist && GridPreview.SelectedObjectId is { } id
            && workspace.Project.Joists.Any(j => j.Id == id && j.PlanId == plan)) draft.TemplateJoistId = id;
        var dialog = new JoistRunDialog(workspace,plan,draft,request =>
        {
            var joists = workspace.AddJoistRun(request);
            lastRun = draft with { };
            Refresh($"Added {joists.Length} joists as one run. Temporary marks assigned; BOM updated.");
            RestoreModelSelection(joists.Select(j => j.Id));
        }) { Owner = this };
        var placed=dialog.ShowDialog()==true;
        GridPreview.InteractionMode = placed && picks is not null ? GridViewportMode.JoistRunSupports : GridViewportMode.Select; GridPreview.Focus();
    }

    private void BulkEditSelection(object sender,RoutedEventArgs e)
    {
        var ids = GridPreview.SelectedObjectIds.ToArray();
        if (ids.Length == 0) { Status.Text = "Ctrl+click members, drag a selection box, or select table rows first."; return; }
        SelectViewportTool(sender,e);
        var dialog = new BatchEditDialog(workspace.Project,ids,changes =>
        {
            var changed = workspace.BulkEdit(ids,changes);
            Refresh(changed == 0 ? "No values changed." : $"Batch applied to {ids.Length} selected elements. One Undo restores it.");
            RestoreModelSelection(ids);
        }) { Owner = this };
        dialog.ShowDialog();
    }

    private void RestoreModelSelection(IEnumerable<Guid> ids,Guid? primary = null)
    {
        var known = workspace.Supports.Select(s => s.Id).Concat(workspace.Project.Joists.Select(j => j.Id)).ToHashSet();
        GridPreview.SelectObjects(ids.Where(known.Contains),primary);
        SynchronizeModelSelectionToTables();
    }

    private void SynchronizeModelSelectionToTables()
    {
        var ids = GridPreview.SelectedObjectIds.ToHashSet();
        var wasRefreshing = refreshing; refreshing = true;
        try
        {
            if (ids.Count > 0) { GridAxes.SelectedItem = null; GridDimensions.SelectedItem = null; }
            void Select(DataGrid grid,Func<object,Guid> id)
            {
                var wanted = grid.Items.Cast<object>().Where(row => ids.Contains(id(row))).ToArray();
                if (grid.SelectedItems.Cast<object>().Select(id).ToHashSet().SetEquals(wanted.Select(id))) return;
                grid.SelectedItems.Clear();
                foreach (var row in wanted) grid.SelectedItems.Add(row);
            }
            Select(SupportsGrid,row => ((SupportDisplay)row).Id);
            Select(PlacementJoists,row => ((PlacementJoistDisplay)row).Id);
            Select(Joists,row => ((JoistDisplay)row).Id);
            PlacementPreview.SelectedSupportId = GridPreview.SelectedObjectKind == CanvasObjectKind.Support ? GridPreview.SelectedObjectId : null;
            PlacementPreview.SelectedJoistId = GridPreview.SelectedObjectKind == CanvasObjectKind.Joist ? GridPreview.SelectedObjectId : null;
            EditSupportButton.IsEnabled = SupportsGrid.SelectedItems.Count > 0;
            DeleteSupportButton.IsEnabled = SupportsGrid.SelectedItems.Count == 1 && ids.Count == 1;
            EditButton.IsEnabled = Joists.SelectedItems.Count > 0;
            DeleteButton.IsEnabled = Joists.SelectedItems.Count == 1 && ids.Count == 1;
            PlaceJoistButton.IsEnabled = PlacementJoists.SelectedItems.Count == 1 && ids.Count == 1 && SupportsGrid.Items.Count >= 2;
            ClearPlacementButton.IsEnabled = PlaceJoistButton.IsEnabled && (PlacementJoists.SelectedItem as PlacementJoistDisplay)?.IsPlaced == true;
            if (ids.Count > 0) EditAxisButton.IsEnabled = OffsetAxisButton.IsEnabled = DeleteAxisButton.IsEnabled = DeleteDimensionButton.IsEnabled = false;
        }
        finally { refreshing = wasRefreshing; }
        UpdateSelectionProperties();
    }
}
