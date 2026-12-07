using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class TieJoistPreferencesDialog : OperationDialog
{
    public TieJoistPreferencesDialog(ProjectWorkspace workspace,Action changed):base("Tie joist creation preferences",570,620)
    {
        var p=workspace.Project;var old=p.TieJoistPreferences;var enabled=new CheckBox{Content="Use these preferences for new tie joists",IsChecked=old is not null};Fields.Children.Add(enabled);
        var panel=new StackPanel{Margin=new Thickness(10)};Fields.Children.Add(new GroupBox{Header="Girder(s) attached to columns",Content=panel});
        var columns=new RadioButton{Content="Attach joists to columns",GroupName="TieTarget",IsChecked=old?.Bearing is null or TieJoistBearing.Column,Margin=new(4)};
        var girders=new RadioButton{Content="Attach joists to girders",GroupName="TieTarget",IsChecked=old?.Bearing is TieJoistBearing.LeftGirder or TieJoistBearing.RightGirder,Margin=new(4)};
        var left=new RadioButton{Content="Attach to left",GroupName="TieSide",IsChecked=old?.Bearing!=TieJoistBearing.RightGirder,Margin=new(25,4,4,4)};var right=new RadioButton{Content="Attach to right",GroupName="TieSide",IsChecked=old?.Bearing==TieJoistBearing.RightGirder,Margin=new(25,4,4,4)};
        panel.Children.Add(columns);panel.Children.Add(girders);panel.Children.Add(left);panel.Children.Add(right);
        var excluded=new ListBox{DisplayMemberPath="Name",Height=145,MinWidth=170,SelectionMode=SelectionMode.Extended};var included=new ListBox{DisplayMemberPath="Name",Height=145,MinWidth=170,SelectionMode=SelectionMode.Extended};var ids=(old?.PlanIds??[]).ToHashSet();
        var levels=new Grid();levels.ColumnDefinitions.Add(new());levels.ColumnDefinitions.Add(new(){Width=GridLength.Auto});levels.ColumnDefinitions.Add(new());var buttons=new StackPanel{Margin=new Thickness(6)};Grid.SetColumn(buttons,1);Grid.SetColumn(included,2);levels.Children.Add(excluded);levels.Children.Add(buttons);levels.Children.Add(included);panel.Children.Add(new GroupBox{Header="Apply to levels — excluded / included",Content=levels});
        void Refresh(){excluded.ItemsSource=p.Plans.Where(x=>!ids.Contains(x.Id)).ToArray();included.ItemsSource=p.Plans.Where(x=>ids.Contains(x.Id)).ToArray();left.IsEnabled=right.IsEnabled=girders.IsChecked==true;}
        void Move(string label,Action action){var b=new Button{Content=label,Margin=new Thickness(2),MinWidth=45};b.Click+=(_,_)=>{action();Refresh();};buttons.Children.Add(b);}
        Move("→",()=>{foreach(var plan in excluded.SelectedItems.Cast<DrawingPlan>())ids.Add(plan.Id);});Move("←",()=>{foreach(var plan in included.SelectedItems.Cast<DrawingPlan>())ids.Remove(plan.Id);});Move("→→",()=>{foreach(var plan in p.Plans)ids.Add(plan.Id);});Move("←←",ids.Clear);columns.Checked+=(_,_)=>Refresh();girders.Checked+=(_,_)=>Refresh();Refresh();
        Message("Side convention: looking from a tie joist's start toward its end, left is the positive normal and right the negative normal. The original help does not define a rotated-grid convention. Only one linked girder on that side can be selected automatically; ambiguous choices reject before changing the project.");
        Message("Existing joists stay unchanged until Apply tie preferences to selected joists is used. Other bearings stay explicitly attached. Create a level first if the level list is empty.");
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{workspace.SetTieJoistPreferences(enabled.IsChecked==true?new(columns.IsChecked==true?TieJoistBearing.Column:left.IsChecked==true?TieJoistBearing.LeftGirder:TieJoistBearing.RightGirder,p.Plans.Where(x=>ids.Contains(x.Id)).Select(x=>x.Id).ToImmutableArray()):null);changed();});
    }
}
