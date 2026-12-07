using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class BeamContinuationDialog : OperationDialog
{
    private sealed record TargetOption(Guid Id,string Name);
    public BeamContinuationDialog(ProjectWorkspace workspace,SupportElement beam,Action changed):base("Beam attachment / cantilever — "+beam.Name,650,600)
    {
        Message("Choose the beam adjoining this beam's original endpoint. A positive cantilever length moves the shared endpoint inward, shortening this beam while the adjoining beam extends to it. Both must start on one straight, opposed centerline. This records geometry, not connection capacity.");
        var side=new ComboBox{ItemsSource=new[]{"Left / start","Right / end"},SelectedIndex=0};BeamPropertiesDialog.Row(Fields,"End of selected beam",side,140);
        var targets=workspace.Supports.Where(s=>s.Kind==SupportKind.Beam && s.Curve is null && s.PlanId==beam.PlanId && s.Id!=beam.Id).Select(s=>new TargetOption(s.Id,s.Name)).ToArray();
        var target=new ComboBox{ItemsSource=targets,DisplayMemberPath="Name",MinWidth=240};BeamPropertiesDialog.Row(Fields,"Attach:",target,140);
        var distance=TextField("Cantilever length","0\"");var summary=Message("");var detach=new Button{Content="Detach existing connection",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(detach);var loading=false;
        bool Start()=>side.SelectedIndex==0;
        DetailingPreview Preview()=>workspace.PreviewBeamContinuation(beam.Id,Start(),(target.SelectedItem as TargetOption)?.Id??throw new ArgumentException("Choose an adjoining beam."),Length.Parse(distance.Text));
        void Refresh(){if(loading)return;try{var preview=Preview();summary.Text=preview.Description;Error.Text="";Accept.IsEnabled=true;}catch(Exception ex)when(MainWindow.IsUserError(ex)){summary.Text="No change committed.";Error.Text=ex.Message;Accept.IsEnabled=false;}}
        void Load(){loading=true;var connection=Start()?beam.StartContinuation:beam.EndContinuation;target.SelectedItem=targets.FirstOrDefault(x=>x.Id==connection?.TargetBeamId);distance.Text=(connection?.CantileverLength??Length.Zero).ToArchitecturalExact();detach.IsEnabled=connection is not null;loading=false;Refresh();}
        side.SelectionChanged+=(_,_)=>Load();target.SelectionChanged+=(_,_)=>Refresh();distance.TextChanged+=(_,_)=>Refresh();Load();
        detach.Click+=(_,_)=>Commit(()=>{var preview=workspace.PreviewDetachBeamContinuation(beam.Id,Start());if(MessageBox.Show(this,preview.Description,"Detach beam continuation",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)throw new ArgumentException("Detachment cancelled; no changes made.");workspace.ApplyDetailing(preview);changed();});
        Accept.Content="Apply attachment";Accept.Click+=(_,_)=>Commit(()=>{workspace.ApplyDetailing(Preview());changed();});
    }
}
public sealed class BeamCantileverGroupDialog : OperationDialog
{
    public BeamCantileverGroupDialog(ProjectWorkspace workspace,IEnumerable<Guid> selection,Action changed):base("Group Update — Beam cantilevers",580,460)
    {
        var ids=selection.ToArray();Message($"{ids.Length} selected beams. Checked values replace the recorded cantilever length at already connected ends. Positive values shorten the selected beam; negative lengths are not allowed. Unconnected ends remain unchanged.");
        var left=new CheckBox{Content="Left cantilever",IsChecked=true};Fields.Children.Add(left);var leftLength=TextField("Length","0\"");var right=new CheckBox{Content="Right cantilever"};Fields.Children.Add(right);var rightLength=TextField("Length","0\"");var summary=Message("");
        DetailingPreview Preview()=>workspace.PreviewCantileverUpdate(ids,left.IsChecked==true,Length.Parse(leftLength.Text),right.IsChecked==true,Length.Parse(rightLength.Text));
        void Refresh(){try{summary.Text=Preview().Description;Error.Text="";Accept.IsEnabled=true;}catch(Exception ex)when(MainWindow.IsUserError(ex)){summary.Text="No change committed.";Error.Text=ex.Message;Accept.IsEnabled=false;}}
        left.Checked+=(_,_)=>Refresh();left.Unchecked+=(_,_)=>Refresh();right.Checked+=(_,_)=>Refresh();right.Unchecked+=(_,_)=>Refresh();leftLength.TextChanged+=(_,_)=>Refresh();rightLength.TextChanged+=(_,_)=>Refresh();Refresh();
        Accept.Content="Apply";Accept.Click+=(_,_)=>Commit(()=>{workspace.ApplyDetailing(Preview());changed();});
    }
}
