using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private bool restorePlanReference;
    private void ApplyPlanReference()
    {
        if(DrawingPlans.Find(workspace.Project,PlacementPlanFilter.SelectedItem as string) is {} plan)
            ReferenceSystemPicker.SelectedItem=workspace.ReferenceSystems.FirstOrDefault(s=>s.Id==plan.ReferenceSystemId);
    }
    private void ManagePlans(object sender,RoutedEventArgs e)=>new PlanManagerDialog(workspace,CanvasPlanPicker.SelectedItem as string,ActivatePlan) {Owner=this}.ShowDialog();
    private void ActivatePlan(string? name)
    {
        Refresh("Plans and drawing sheets updated.");
        if(name is null) return;
        PlacementPlanFilter.SelectedItem=name;
        if(DrawingPlans.Find(workspace.Project,name) is {} plan)
            ReferenceSystemPicker.SelectedItem=workspace.ReferenceSystems.FirstOrDefault(s=>s.Id==plan.ReferenceSystemId);
        PopulatePlacement(); SynchronizeCanvas(); GridPreview.ZoomExtents();
    }
    private void AddDrawingSchedule(object sender,RoutedEventArgs e)=>new DrawingScheduleDialog(workspace,CanvasPlanPicker.SelectedItem as string ?? "plan_1",null,()=>Refresh("Live drawing schedule added.")) {Owner=this}.ShowDialog();
    private void DeleteSelectedMembers(object sender,RoutedEventArgs e)=>DeleteDrawingItems(SelectedModelIds());
    private void ExportDrawingPackage(object sender,RoutedEventArgs e)
    {
        var dialog=new PackageExportDialog(workspace.Project,PreferredDwgVersion) {Owner=this};
        if(dialog.ShowDialog()==true) Status.Text="Complete drawing package saved: "+dialog.ExportedPath;
    }
    private void LoadDeliverablesDemo(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","deliverables-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Lower roof");
        Status.Text="Synthetic V14 demo: two independent plans, saved sheets, live schedules and complete-package export.";
    });
}
