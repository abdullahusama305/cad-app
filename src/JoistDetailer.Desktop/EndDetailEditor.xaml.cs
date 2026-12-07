using System.Windows.Controls;
using System.Windows;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class EndDetailEditor : UserControl
{
    public void SetShoeHoleEnabled(bool enabled)=>ShoeHoleField.IsEnabled=enabled;
    private void EditSectionParameters(object sender,RoutedEventArgs e)
    {if(DataContext is EndDraft draft)new SectionParametersDialog(draft.SectionParameters,p=>{draft.SectionParameters=p;NotifyEdit();}){Owner=Window.GetWindow(this)}.ShowDialog();}
    private void EditConnection(object sender,RoutedEventArgs e)
    {
        if(DataContext is EndDraft draft) new SeatConnectionDialog(draft.Connection,c=>{draft.Connection=c;NotifyEdit();}) {Owner=Window.GetWindow(this)}.ShowDialog();
    }
    private void NotifyEdit()=>RaiseEvent(new TextChangedEventArgs(TextBox.TextChangedEvent,UndoAction.None));
    public EndDetailEditor() => InitializeComponent();
}
