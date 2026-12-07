using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void ReviewDuplicates(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        new DuplicateReviewDialog(workspace,()=>{GridPreview.ClearSelection();Refresh("Exact duplicates consolidated. Ctrl+Z restores all identities and references.");}){Owner=this}.ShowDialog();
    });
}

public sealed class DuplicateReviewDialog : Window
{
    public DuplicateReviewDialog(ProjectWorkspace workspace,Action changed)
    {
        Title="Review duplicate geometry";Width=720;Height=540;MinWidth=480;MinHeight=340;ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var source=workspace.Project;var review=workspace.DuplicateReview();var choices=new List<(CheckBox Box,DuplicateRemoval[] Removals)>();
        var root=new DockPanel{Margin=new Thickness(12)};Content=root;
        var hint=new TextBlock{Text=review.IsEmpty?"No exact duplicate member or grid geometry was found.":$"{review.Length} overlapping groups. Choose matching duplicates to consolidate. Different properties and issued identities require manual review. Equal piece marks at different positions are allowed.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};
        DockPanel.SetDock(hint,Dock.Top);root.Children.Add(hint);
        var footer=new StackPanel{Margin=new Thickness(0,10,0,0)};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var error=new TextBlock{Foreground=Brushes.Firebrick,TextWrapping=TextWrapping.Wrap};footer.Children.Add(error);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};footer.Children.Add(actions);
        var remove=new Button{Content="Consolidate selected",MinWidth=145,IsEnabled=false};actions.Children.Add(remove);
        actions.Children.Add(new Button{Content="Close",IsCancel=true,MinWidth=75,Margin=new Thickness(8,0,0,0)});
        var rows=new StackPanel();root.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        foreach(var group in review)
        {
            var panel=new StackPanel{Margin=new Thickness(8)};
            var keep=group.Group.Items.First(i=>i.Id==group.KeepId);
            var box=new CheckBox{Content=$"Keep {keep.Label}; consolidate {group.RemovableIds.Length} matching duplicate(s)",IsEnabled=!group.RemovableIds.IsEmpty,Margin=new Thickness(0,0,0,4)};
            panel.Children.Add(box);
            panel.Children.Add(new TextBlock{Text=string.Join(", ",group.Group.Items.Select(i=>i.Label)),TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray});
            foreach(var blocker in group.Blockers)panel.Children.Add(new TextBlock{Text=blocker,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});
            rows.Children.Add(new GroupBox{Header=group.Group.Plan+" · "+group.Group.Category,Content=panel,Margin=new Thickness(0,0,0,8)});
            choices.Add((box,group.RemovableIds.Select(id=>new DuplicateRemoval(id,group.KeepId)).ToArray()));
            void Update(object sender,RoutedEventArgs e)=>remove.IsEnabled=choices.Any(c=>c.Box.IsChecked==true);
            box.Checked+=Update;box.Unchecked+=Update;
        }
        remove.Click+=(_,_)=>
        {
            try
            {
                if(!workspace.IsCurrent(source))throw new ArgumentException("The drawing changed. Close and reopen the duplicate review.");
                var selected=choices.Where(c=>c.Box.IsChecked==true).SelectMany(c=>c.Removals).ToArray();
                workspace.ApplyDetailing(workspace.PreviewRemoveDuplicates(selected));changed();DialogResult=true;
            }
            catch(Exception ex)when(MainWindow.IsUserError(ex)){error.Text=ex.Message;}
        };
    }
}
