using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Export;
using System.Collections.Immutable;

namespace JoistDetailer.Desktop;

public sealed class ExcelListExportDialog : Window
{
    public ExcelListOptions? Result {get;private set;}
    public ExcelListExportDialog(ProjectSnapshot project,string actionLabel="Save workbook…")
    {
        Title=actionLabel=="Save workbook…"?"Lists to Export":"Lists to Print";Width=620;Height=440;MaxHeight=SystemParameters.WorkArea.Height-40;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        var available=new ObservableCollection<string>(project.Joists.Select(j=>j.SequenceId).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));var selected=new ObservableCollection<string>();
        var left=new ListBox {ItemsSource=available,SelectionMode=SelectionMode.Extended};var right=new ListBox {ItemsSource=selected,SelectionMode=SelectionMode.Extended};
        var root=new DockPanel {Margin=new Thickness(12)};Content=root;
        
        var footer=new StackPanel();DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var prefs=project.Information.ListExport??new();
        var error=new TextBlock {Foreground=Brushes.Firebrick,TextWrapping=TextWrapping.Wrap};footer.Children.Add(error);var buttons=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};footer.Children.Add(buttons);
        var ok=new Button {Content="OK",IsDefault=true,MinWidth=80};buttons.Children.Add(ok);buttons.Children.Add(new Button {Content="Cancel",IsCancel=true,MinWidth=80});
        ok.Click+=(_,_)=>{try {var options=new ExcelListOptions(selected.ToImmutableArray()){ListByDivision=prefs.ListByDivision,IncludeNotes=prefs.IncludeNotes,IncludeDescriptionSheet=false,ReferenceAppearance=true,Metric=prefs.Units==ProjectListUnits.Metric};_=options.Rows(project);Result=options;DialogResult=true;}catch(Exception ex)when(MainWindow.IsUserError(ex)){error.Text=ex.Message;}};
        var grid=new Grid();grid.ColumnDefinitions.Add(new());grid.ColumnDefinitions.Add(new(){Width=GridLength.Auto});grid.ColumnDefinitions.Add(new());grid.ColumnDefinitions.Add(new(){Width=GridLength.Auto});root.Children.Add(grid);
        var excluded=new GroupBox {Header="Exclude list",Content=left};grid.Children.Add(excluded);var included=new GroupBox {Header="Print list",Content=right};Grid.SetColumn(included,2);grid.Children.Add(included);
        var transfer=new StackPanel {VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6)};Grid.SetColumn(transfer,1);grid.Children.Add(transfer);var order=new StackPanel {VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6)};Grid.SetColumn(order,3);grid.Children.Add(order);
        void Action(Panel panel,string label,Action action){var b=new Button {Content=label,Margin=new Thickness(2),MinWidth=70};b.Click+=(_,_)=>action();panel.Children.Add(b);}
        void Move(ObservableCollection<string> from,ObservableCollection<string> to,IEnumerable<string> rows){foreach(var row in rows.ToArray()){from.Remove(row);to.Add(row);}}
        Action(transfer,"Add →",()=>Move(available,selected,left.SelectedItems.Cast<string>()));Action(transfer,"Add All >>",()=>Move(available,selected,available));Action(transfer,"← Remove",()=>Move(selected,available,right.SelectedItems.Cast<string>()));Action(transfer,"<< Remove All",()=>Move(selected,available,selected));
        void Order(int delta){if(right.SelectedItem is not string row)return;var index=selected.IndexOf(row);var next=index+delta;if(next<0||next>=selected.Count)return;selected.Move(index,next);right.SelectedItem=row;}
        Action(order,"Move up",()=>Order(-1));Action(order,"Move down",()=>Order(1));
    }
}
