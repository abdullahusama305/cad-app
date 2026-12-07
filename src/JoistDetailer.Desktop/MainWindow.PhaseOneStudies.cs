using System.IO;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void LoadPhaseOneStudy(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var file=(sender as MenuItem)?.Tag as string??throw new ArgumentException("Choose a packaged study.");
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples",file)));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);
        var plan=workspace.Project.Plans.FirstOrDefault()?.Name??workspace.Project.Joists.FirstOrDefault()?.PlanId??workspace.Project.Supports.FirstOrDefault()?.PlanId;
        if(plan is not null)ActivatePlan(plan);GridPreview.ZoomExtents();
        Status.Text="Review study loaded. Source scope and assumptions are recorded in the packaged guide; entered loads and details require project review.";
    });
}
