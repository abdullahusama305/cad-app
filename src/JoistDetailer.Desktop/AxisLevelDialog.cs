using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class AxisLevelDialog:OperationDialog
{
    public AxisLevelDialog(ProjectWorkspace w,Guid id,string currentPlan,Action changed):base("Modify axis length",470,590)
    {
        var source=w.Project;var axis=source.ReferenceSystems.SelectMany(s=>s.Axes).Single(a=>a.Id==id);
        var plans=DrawingPlans.Names(source);var level=Choice("Display level",plans.Cast<object>().ToArray());level.SelectedItem=plans.Contains(currentPlan)?currentPlan:plans[0];
        var start=TextField("Start","");var end=TextField("End","");var sx=TextField("Start bubble offset X","");var sy=TextField("Start bubble offset Y","");var ex=TextField("End bubble offset X","");var ey=TextField("End bubble offset Y","");
        start.IsEnabled=end.IsEnabled=axis.Curve is null;
        void Fill(){var a=AxisLevelDisplays.ForPlan(source,axis,(string)level.SelectedItem);start.Text=a.Start.ToArchitecturalExact();end.Text=a.End.ToArchitecturalExact();sx.Text=a.StartBubbleOffset.X.ToArchitecturalExact();sy.Text=a.StartBubbleOffset.Y.ToArchitecturalExact();ex.Text=a.EndBubbleOffset.X.ToArchitecturalExact();ey.Text=a.EndBubbleOffset.Y.ToArchitecturalExact();}
        level.SelectionChanged+=(_,_)=>Fill();Fill();
        Message("Changes apply to this level's drawing only. Structural axis coordinates and attached members stay fixed. Arched axis extents use Arc Properties; bubble offsets remain level-specific.");
        var reset=new System.Windows.Controls.Button{Content="Use global defaults",MinWidth=130};Buttons.Children.Insert(0,reset);reset.Click+=(_,_)=>Commit(()=>{if(!w.IsCurrent(source))throw new ArgumentException("The project changed; reopen this dialog.");w.ResetAxisLevelDisplay(id,(string)level.SelectedItem);changed();});
        Accept.Click+=(_,_)=>Commit(()=>{if(!w.IsCurrent(source))throw new ArgumentException("The project changed; reopen this dialog.");w.SetAxisLevelDisplay(new(id,(string)level.SelectedItem,axis.Curve is null?Length.Parse(start.Text):null,axis.Curve is null?Length.Parse(end.Text):null,new(Length.Parse(sx.Text),Length.Parse(sy.Text)),new(Length.Parse(ex.Text),Length.Parse(ey.Text))));changed();});
    }
}
public partial class MainWindow
{
    private void ManageAxisLevel(object? sender,EventArgs e)=>TryAction(()=>
    {
        var id=GridPreview.SelectedAxisId??throw new ArgumentException("Select an axis first.");new AxisLevelDialog(workspace,id,CanvasPlanPicker.SelectedItem as string??"",()=>Refresh("Axis drawing extents and bubbles updated for the selected level.")){Owner=this}.ShowDialog();
    });
}
