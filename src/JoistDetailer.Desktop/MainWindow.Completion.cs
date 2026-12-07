using System.Collections.Immutable;
using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void LoadReviewDemo(object sender,RoutedEventArgs e) => TryAction(() =>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","review-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Roof");
        Status.Text="V22: rotated grid with linked columns and verified designations. Display → Drawing layers; Tools → Construction lines / Rotate grid.";
    });
    private void LoadConnectionDemo(object sender,RoutedEventArgs e) => TryAction(() =>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","connection-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Connections");
        Status.Text="V21 synthetic study: Tools → Seat / connection details, or edit either end in member properties. Re-mark after changes.";
    });
    private void LoadSlopeSkewDemo(object sender,RoutedEventArgs e) => TryAction(() =>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","slope-skew-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Slope skew");
        Status.Text="V20 synthetic study: edit Joist Properties → Slope and skew; use separate support stations for skew runs.";
    });
    private void LoadReferenceDemo(object sender,RoutedEventArgs e) => TryAction(() =>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","reference-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Demo");
        Status.Text="V19 synthetic study: Libraries → Engineering reference catalog for SJI inputs, batch candidates and standard seats.";
    });
    private void LoadCompletionDemo(object sender,RoutedEventArgs e) => TryAction(() =>
    {
        var candidate = JoistDetailer.Workspace.ProjectWorkspace.FromSample(ProjectStorage.Load(
            System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","completion-workflow-demo.joist.json")));
        if (!ConfirmSave()) return;
        AdoptWorkspace(candidate); Refresh("Synthetic V12 demo: grid attachments, member dimensions, group bar, equipment, bridging and issue A. Use Tools → Approved designation library to review exact names; project suitability requires a separate check.");
        GridPreview.ZoomExtents();
    });
    private void AlignGridItems(object sender,RoutedEventArgs e) => new GridAlignmentDialog(workspace,() => Refresh("Grid presentation aligned.")) { Owner = this }.ShowDialog();
    private void AddRevisionCloud(object sender,RoutedEventArgs e) => new AnnotationDialog(workspace,CanvasPlanPicker.SelectedItem as string ?? "plan_1",[],null,() => Refresh("Revision cloud added."),AnnotationKind.RevisionCloud) { Owner = this }.ShowDialog();
    private void AttachSupportToGrid(object sender,RoutedEventArgs e)
    {
        var support = workspace.Supports.FirstOrDefault(s => s.Id == GridPreview.SelectedObjectId);
        if (support is null) { Status.Text = "Select one support first."; return; }
        new GridAttachmentDialog(workspace,support,() => Refresh("Grid attachment updated; attached members recalculated.")) { Owner = this }.ShowDialog();
    }
    private void SteelSectionCatalog(object sender,RoutedEventArgs e) => OpenApprovedDesignations(sender,e);
    private ImmutableArray<Guid> SelectedJoistIds() => workspace.Project.Joists.Where(j => GridPreview.SelectedObjectIds.Contains(j.Id)).Select(j => j.Id).ToImmutableArray();
    private void ReferenceChecks(object sender,RoutedEventArgs e) => new EngineeringDialog(workspace,() => Refresh("Reference data / member loads updated.")) { Owner = this }.ShowDialog();
    private void DrawingIssues(object sender,RoutedEventArgs e) => new IssueHistoryDialog(workspace,() => Refresh("Drawing issue recorded. Existing issued marks are reserved.")) { Owner = this }.ShowDialog();
    private void DrawingAnnotations(object sender,RoutedEventArgs e) => new AnnotationManager(workspace,CanvasPlanPicker.SelectedItem as string ?? "plan_1",SelectedModelIds().ToImmutableArray(),() => Refresh("Drawing annotations updated.")) { Owner = this }.ShowDialog();
    private void MoveMemberLabels(object sender,RoutedEventArgs e)
    {
        var ids = SelectedJoistIds(); if (ids.IsEmpty) { Status.Text = "Select joists to move their labels."; return; }
        new LabelOffsetDialog(offset => { workspace.OffsetJoistLabels(ids,offset); Refresh("Label positions updated."); }) { Owner = this }.ShowDialog();
    }
}
