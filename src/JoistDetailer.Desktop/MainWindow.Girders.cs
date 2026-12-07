using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void LoadBeamWorkflowDemo(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","beam-workflows-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Beam study");
        Status.Text="Double-click B1: fixed stud spacing, linked levels and 80% drawn length. B2 uses the inverted HSS width. Edit plan elevations to update linked beam ends.";
    });
    private void LoadPhaseOneDemo(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","phase1-workflows-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Demo");
        Status.Text="Section formulas and rounding: Libraries → Smart sections gallery → Rules. Beam fields: double-click B1. Excel export includes a sample-style print sheet.";
    });
    private void LoadEdgeGirderSectionDemo(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","edge-girder-sections-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Demo");
        Status.Text="V33 synthetic study: Libraries → Smart sections gallery for Edge/Offset and girder values. Tools → Girder detailing for end assignments. G1 follows revisions; G2 keeps its fixed sections.";
    });
    private void ManageGirders(object sender,RoutedEventArgs e)=>new GirderManager(workspace,CanvasPlanPicker.SelectedItem as string ?? "plan_1",()=>Refresh("Girder details updated.")) {Owner=this}.ShowDialog();
    private void MarkGirders(object sender,RoutedEventArgs e)=>new GirderMarkDialog(workspace,CanvasPlanPicker.SelectedItem as string ?? "plan_1",SelectedModelIds().Where(id=>workspace.Supports.Any(s=>s.Id==id && s.GirderDetail is not null)).ToArray(),()=>Refresh("Girder marks updated.")) {Owner=this}.ShowDialog();
    private void LoadGirderDemo(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","girder-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Girder study");
        Status.Text="V16 synthetic demo: recorded girder details, panel stations, marks, schedules and reference diagrams.";
    });
}
