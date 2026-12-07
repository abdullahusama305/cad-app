using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Microsoft.Win32;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class NotesLibraryDialog : Window
{
    private sealed record NoteTypeChoice(ProjectNoteType Value,string Label);
    public NotesLibraryDialog(ProjectWorkspace workspace)
    {
        Title="Note Library";Width=720;Height=560;MinWidth=520;MinHeight=320;MaxHeight=SystemParameters.WorkArea.Height-40;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        var rows=new ObservableCollection<NoteLibraryRow>(workspace.NoteLibrary.Where(n=>n.IsCurrent).OrderBy(n=>n.Code,StringComparer.OrdinalIgnoreCase).Select(NoteLibraryRow.From));
        var root=new DockPanel{Margin=new Thickness(10)};Content=root;
        var footer=new StackPanel();DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var error=new TextBlock{Foreground=Brushes.Firebrick,TextWrapping=TextWrapping.Wrap};footer.Children.Add(error);
        var buttons=new DockPanel{Margin=new Thickness(0,8,0,0)};footer.Children.Add(buttons);
        var template=new Button{Content="Template notes…",MinWidth=110,HorizontalAlignment=HorizontalAlignment.Left};DockPanel.SetDock(template,Dock.Left);buttons.Children.Add(template);
        var close=new Button{Content="Close",MinWidth=75,HorizontalAlignment=HorizontalAlignment.Right,IsDefault=true};buttons.Children.Add(close);
        var grid=new DataGrid{ItemsSource=rows,AutoGenerateColumns=false,CanUserAddRows=true,CanUserDeleteRows=true,IsReadOnly=false,SelectionUnit=DataGridSelectionUnit.CellOrRowHeader,HeadersVisibility=DataGridHeadersVisibility.All,RowHeaderWidth=20,GridLinesVisibility=DataGridGridLinesVisibility.All};root.Children.Add(grid);
        grid.Columns.Add(new DataGridTextColumn{Header="Notes",Binding=new Binding(nameof(NoteLibraryRow.Code)){UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged},Width=80});
        var textStyle=new Style(typeof(TextBlock));textStyle.Setters.Add(new Setter(TextBlock.TextWrappingProperty,TextWrapping.Wrap));
        var editStyle=new Style(typeof(TextBox));editStyle.Setters.Add(new Setter(TextBox.TextWrappingProperty,TextWrapping.Wrap));editStyle.Setters.Add(new Setter(TextBox.AcceptsReturnProperty,true));
        grid.Columns.Add(new DataGridTextColumn{Header="Description",Binding=new Binding(nameof(NoteLibraryRow.Description)){UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged},Width=new DataGridLength(1,DataGridLengthUnitType.Star),ElementStyle=textStyle,EditingElementStyle=editStyle});
        grid.Columns.Add(new DataGridComboBoxColumn{Header="Note type",SelectedValueBinding=new Binding(nameof(NoteLibraryRow.Type)){UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged},SelectedValuePath="Value",DisplayMemberPath="Label",Width=180,ItemsSource=new[]{new NoteTypeChoice(ProjectNoteType.JoistAndGirder,"Joist and Girder Notes"),new(ProjectNoteType.JoistOnly,"Joist notes only"),new(ProjectNoteType.GirderOnly,"Girder notes only"),new(ProjectNoteType.TypicalJoist,"Typical notes for joist"),new(ProjectNoteType.TypicalGirder,"Typical notes for girder"),new(ProjectNoteType.DeckOnly,"Deck notes only")}});
        grid.BeginningEdit+=(_,e)=>{if(e.Column.DisplayIndex==0&&e.Row.Item is NoteLibraryRow r&&(r.Type is ProjectNoteType.TypicalJoist or ProjectNoteType.TypicalGirder))e.Cancel=true;};
        template.Click+=(_,_)=>{try{var file=new OpenFileDialog{Filter="Project template (*.joist-template.json)|*.joist-template.json",Title="Template notes"};if(file.ShowDialog(this)!=true)return;var added=ProjectTemplateStorage.Load(file.FileName).NoteLibrary??[];foreach(var n in added.Where(n=>n.IsCurrent)){if(rows.Any(r=>string.Equals(r.Code,n.Code,StringComparison.OrdinalIgnoreCase)&&r.Description==n.Description&&r.Type==n.Type))continue;rows.Add(new(){Code=n.Type is ProjectNoteType.TypicalJoist or ProjectNoteType.TypicalGirder?"":n.Code,Description=n.Description,Type=n.Type});}}catch(Exception ex)when(MainWindow.IsUserError(ex)){error.Text=ex.Message;}};
        var committed=false;
        bool Commit(){try{if(!grid.CommitEdit(DataGridEditingUnit.Cell,true)||!grid.CommitEdit(DataGridEditingUnit.Row,true))throw new ArgumentException("Finish the current note entry before closing.");workspace.UpdateNotesLibrary(rows);committed=true;return true;}catch(Exception ex)when(MainWindow.IsUserError(ex)){error.Text=ex.Message;return false;}}
        close.Click+=(_,_)=>{if(Commit())DialogResult=true;};Closing+=(_,e)=>{if(!committed&&!Commit())e.Cancel=true;};
    }
}
