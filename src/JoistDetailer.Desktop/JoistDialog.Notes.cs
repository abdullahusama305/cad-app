using System.Collections.Immutable;
using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public partial class JoistDialog
{
    private ProjectSnapshot? notesProject;
    private void InitializeNotes(ProjectSnapshot? project)
    {
        notesProject=project;AssigningNotesButton.IsEnabled=project is not null;RefreshNoteSummary();
    }
    private ImmutableArray<PieceNote> DraftNotes()=>draft.Notes.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Select(line=>{var parts=line.Split('|',StringSplitOptions.TrimEntries);if(parts.Length!=2)throw new ArgumentException("The saved note assignment is incomplete.");return new PieceNote(parts[0],parts[1]);}).ToImmutableArray();
    private void RefreshNoteSummary()=>AssignedNoteSummary.Text=string.Join(", ",draft.Notes.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Select(line=>line.Split('|')[0].Trim()));
    private void OpenAssigningNotes(object sender,RoutedEventArgs e)
    {
        if(notesProject is null)return;
        try{var dialog=new AssigningNotesDialog(notesProject,DraftNotes()){Owner=this};if(dialog.ShowDialog()!=true)return;draft.Notes=string.Join(Environment.NewLine,dialog.Result.Select(n=>n.Code+" | "+n.ContentRevision));RefreshNoteSummary();}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}
    }
}
