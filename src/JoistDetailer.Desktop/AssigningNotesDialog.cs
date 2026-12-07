using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;

/// <summary>Draft-only note selection. Internal content revisions never need to be entered by the user.</summary>
public sealed class AssigningNotesDialog : Window
{
    private sealed record Row(PieceNote Note,string Description){public string Code=>Note.Code;}
    public ImmutableArray<PieceNote> Result {get;private set;}
    public AssigningNotesDialog(ProjectSnapshot project,ImmutableArray<PieceNote> initial)
    {
        Result=initial;Title="Assigning Notes";Width=850;Height=480;MinWidth=650;MinHeight=330;MaxHeight=SystemParameters.WorkArea.Height-40;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        string Description(PieceNote n)=>project.NoteLibrary.FirstOrDefault(d=>string.Equals(d.Code,n.Code,StringComparison.OrdinalIgnoreCase)&&d.Revision==n.ContentRevision)?.Description??"";
        var selected=new ObservableCollection<Row>(initial.Select(n=>new Row(n,Description(n))));var available=new ObservableCollection<Row>();
        void FillAvailable(){available.Clear();foreach(var n in project.NoteLibrary.Where(n=>n.IsCurrent&&n.CanAssignToJoist&&!selected.Any(a=>string.Equals(a.Code,n.Code,StringComparison.OrdinalIgnoreCase))).OrderBy(n=>n.Code,StringComparer.OrdinalIgnoreCase))available.Add(new(new(n.Code,n.Revision),n.Description));}
        FillAvailable();var root=new DockPanel{Margin=new Thickness(10)};Content=root;
        var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var ok=new Button{Content="OK",MinWidth=75,IsDefault=true};var cancel=new Button{Content="Cancel",MinWidth=75,IsCancel=true};footer.Children.Add(ok);footer.Children.Add(cancel);
        ok.Click+=(_,_)=>{Result=selected.Select(r=>r.Note).ToImmutableArray();DialogResult=true;};
        var layout=new Grid();layout.ColumnDefinitions.Add(new());layout.ColumnDefinitions.Add(new(){Width=new GridLength(120)});layout.ColumnDefinitions.Add(new());root.Children.Add(layout);
        DataGrid List(string title,ObservableCollection<Row> source,int column){var panel=new DockPanel();Grid.SetColumn(panel,column);layout.Children.Add(panel);var heading=new TextBlock{Text=title,Margin=new Thickness(0,0,0,5)};DockPanel.SetDock(heading,Dock.Top);panel.Children.Add(heading);var grid=new DataGrid{ItemsSource=source,AutoGenerateColumns=false,CanUserAddRows=false,IsReadOnly=true,SelectionMode=DataGridSelectionMode.Extended};grid.Columns.Add(new DataGridTextColumn{Header="Notes",Binding=new Binding("Code"),Width=70});grid.Columns.Add(new DataGridTextColumn{Header="Description",Binding=new Binding("Description"),Width=new DataGridLength(1,DataGridLengthUnitType.Star)});panel.Children.Add(grid);return grid;}
        var left=List("Available Notes",available,0);var right=List("Assigned Notes",selected,2);var buttons=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,8,0)};Grid.SetColumn(buttons,1);layout.Children.Add(buttons);
        void Button(string text,Action action){var button=new Button{Content=text,Margin=new Thickness(0,4,0,4)};button.Click+=(_,_)=>action();buttons.Children.Add(button);}
        void Add(IEnumerable<Row> rows){foreach(var row in rows.ToArray()){selected.Add(row);available.Remove(row);}}
        void Remove(IEnumerable<Row> rows){foreach(var row in rows.ToArray())selected.Remove(row);FillAvailable();}
        Button("Add →",()=>Add(left.SelectedItems.Cast<Row>()));Button("← Remove",()=>Remove(right.SelectedItems.Cast<Row>()));Button("Add All >>",()=>Add(available));Button("<< Remove All",()=>Remove(selected));
    }
}
