using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void EditFunctionKeys(object sender, RoutedEventArgs e) => new FunctionKeysDialog(preferences, result =>
    {
        ApplicationPreferencesStorage.Save(preferencesPath, result);
        preferences = result; RefreshFunctionKeyHints(); Status.Text = "Function keys saved.";
    }) { Owner = this }.ShowDialog();

    private void RefreshFunctionKeyHints()
    {
        string Hint(FunctionKeyCommand command) => string.Join(", ", preferences.FunctionKeyBindings.Where(b => b.Command == command).Select(b => b.Gesture));
        EditBubblesMenu.InputGestureText = Hint(FunctionKeyCommand.EditAxisBubbles);
        EditLabelsMenu.InputGestureText = Hint(FunctionKeyCommand.EditLabels);
        ZoomExtentsMenu.InputGestureText = Hint(FunctionKeyCommand.ZoomExtents);
    }

    private bool HandleFunctionKey(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key < Key.F1 || key > Key.F12 || Keyboard.Modifiers.HasFlag(ModifierKeys.Windows)) return false;
        // A function key inside an editor must not change the main drawing tool.
        for (var node = Keyboard.FocusedElement as DependencyObject; node is not null;
             node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
            if (node is System.Windows.Controls.Primitives.TextBoxBase or ComboBox or DataGrid) return false;
        var modifiers = FunctionKeyModifiers.None;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) modifiers |= FunctionKeyModifiers.Shift;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) modifiers |= FunctionKeyModifiers.Control;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) modifiers |= FunctionKeyModifiers.Alt;
        var command = FunctionKeys.Resolve(preferences.FunctionKeyBindings, (int)key - (int)Key.F1 + 1, modifiers);
        switch (command)
        {
            case FunctionKeyCommand.None: return false;
            case FunctionKeyCommand.Help: ShowBuildInformation(this, e); break;
            case FunctionKeyCommand.EditLabels: ToggleMemberLabelEditing(this, e); break;
            case FunctionKeyCommand.EditAxisBubbles: ToggleAxisBubbleEditing(this, e); break;
            case FunctionKeyCommand.ZoomExtents: GridPreview.ZoomExtents(); break;
            case FunctionKeyCommand.Select: SelectViewportTool(this, e); break;
            case FunctionKeyCommand.Dimension: DimensionViewportTool(this, e); break;
            case FunctionKeyCommand.DimensionChain: StartDimensionChain(this, e); break;
            case FunctionKeyCommand.PlaceColumns: StartColumnPlacement(this, e); break;
            case FunctionKeyCommand.DrawBeams: StartBeamPlacement(this, e); break;
            case FunctionKeyCommand.PlaceJoists: StartJoistRunPlacement(this, e); break;
            case FunctionKeyCommand.Undo: Undo(this, e); break;
            case FunctionKeyCommand.Redo: Redo(this, e); break;
            case FunctionKeyCommand.Save: _=SaveProjectAsync(false); break;
            default: return false;
        }
        e.Handled = true; return true;
    }
}
