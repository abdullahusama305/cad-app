using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class NoteDefinitionDialog : Window
{
    private readonly TextBox code = new();
    private readonly TextBox description = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110 };
    private readonly ComboBox type = new();
    private readonly TextBox revision = new();
    private readonly Action<NoteDefinitionDraft> apply;

    public NoteDefinitionDialog(NoteDefinitionDraft draft, bool revisionMode, Action<NoteDefinitionDraft> apply)
    {
        this.apply = apply;
        Title = revisionMode ? "Create note revision" : "Add project note";
        Width = 580;
        SizeToContent = SizeToContent.Height;
        MaxHeight = 720;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        code.Text = draft.Code;
        code.IsReadOnly = revisionMode;
        description.Text = draft.Description;
        revision.Text = draft.Revision;
        type.ItemsSource = Enum.GetValues<ProjectNoteType>();
        type.SelectedItem = draft.Type;

        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = revisionMode ? "New note revision" : "Project note", FontSize = 20, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "Code" }); panel.Children.Add(code);
        panel.Children.Add(new TextBlock { Text = "Description" }); panel.Children.Add(description);
        panel.Children.Add(new TextBlock { Text = "Note type" });
        type.Margin = new Thickness(0, 3, 0, 10); panel.Children.Add(type);
        panel.Children.Add(new TextBlock { Text = "Revision identifier" }); panel.Children.Add(revision);
        panel.Children.Add(new TextBlock
        {
            Text = "Typical and deck-only notes are retained in the library but cannot be assigned to a joist instance.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = System.Windows.Media.Brushes.SlateGray,
            Margin = new Thickness(0, 2, 0, 12)
        });
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.Firebrick };
        panel.Children.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(new Button { Content = "Cancel", IsCancel = true });
        var save = new Button { Content = revisionMode ? "Create revision" : "Add note", IsDefault = true };
        save.Click += (_, _) =>
        {
            try
            {
                var value = new NoteDefinitionDraft
                {
                    Code = code.Text, Description = description.Text,
                    Type = (ProjectNoteType)type.SelectedItem, Revision = revision.Text
                };
                var preview = value.ToDefinition(Guid.NewGuid());
                preview.ValidateForEditor();
                apply(value);
                DialogResult = true;
            }
            catch (Exception ex) when (MainWindow.IsUserError(ex)) { error.Text = ex.Message; }
        };
        actions.Children.Add(save); panel.Children.Add(actions); Content = panel;
    }
}

internal static class NoteDefinitionEditorValidation
{
    internal static void ValidateForEditor(this NoteDefinition note)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(note.Code);
        ArgumentException.ThrowIfNullOrWhiteSpace(note.Description);
        ArgumentException.ThrowIfNullOrWhiteSpace(note.Revision);
        if (!Enum.IsDefined(note.Type)) throw new ArgumentException("Select a valid note type.");
    }
}
