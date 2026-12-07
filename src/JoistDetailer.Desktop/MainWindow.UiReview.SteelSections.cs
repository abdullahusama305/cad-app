using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    /// <summary>Windows-only: exercise the actual nested browse/Select/Cancel events.</summary>
    private async Task ReviewInlineSteelSections(ProjectWorkspace reviewed,SupportElement column,
        Func<Window,string,Task> capture,Action<bool,string> check)
    {
        var before=ProjectStorage.Serialize(reviewed.Project);
        var editor=new ColumnPropertiesDialog(reviewed,column,()=>{}){Owner=this};
        try
        {
            editor.Show();
            var input=(TextBox)editor.FindName("ColumnSection");var browse=(Button)editor.FindName("ColumnSectionBrowse");
            var initial=input.Text;
            var choice=ApprovedDesignations.Records.First(r=>r.Source.Contains("aisc.org",StringComparison.Ordinal) && r.Designation!=initial);
            void Browse(Action<SteelSectionPicker> exercise)
            {
                Dispatcher.BeginInvoke(new Action(()=>
                {
                    var picker=Application.Current.Windows.OfType<SteelSectionPicker>().Single();
                    try {exercise(picker);}
                    catch(Exception ex){check(false,"V40 section picker event review: "+ex.Message);}
                    finally {if(picker.IsVisible)picker.Close();}
                }));
                browse.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            Browse(picker=>
            {
                var filter=(TextBox)picker.FindName("SectionFilter");
                check(filter.Text==initial,"V40 inline section browser starts filtered to the current draft");
                filter.Text=choice.Designation;
                var rows=((DataGrid)picker.FindName("SectionRecords")).Items.Cast<PublishedMemberRecord>().ToArray();
                check(rows.Length>0 && rows.All(r=>r.Source.Contains("aisc.org",StringComparison.Ordinal)),"V40 inline steel browser contains published steel records only");
                picker.Close();
            });
            check(input.Text==initial,"V40 cancelling the nested section browser retains the editor's draft text");
            Browse(picker=>
            {
                ((TextBox)picker.FindName("SectionFilter")).Text=choice.Designation;
                ((Button)picker.FindName("SelectSection")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
            check(input.Text==choice.Designation,"V40 selecting a published section updates the column draft through the actual browse button");
            check(ProjectStorage.Serialize(reviewed.Project)==before,"V40 nested section selection does not commit the member editor or mutate the project");
            await capture(editor,"v40-column-inline-section-draft");
        }
        finally {editor.Close();}
        check(ProjectStorage.Serialize(reviewed.Project)==before,"V40 cancelling Column Properties after selecting a section preserves the complete project");
        var library=new SteelSectionPicker(column.Section??""){Owner=this};
        try {library.Show();await capture(library,"v40-published-steel-section-picker");}
        finally {library.Close();}
    }
}
