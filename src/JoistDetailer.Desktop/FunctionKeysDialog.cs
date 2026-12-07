using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public sealed class FunctionKeysDialog : Window
{
    private sealed class Row(int number, FunctionKeyModifiers modifiers, FunctionKeyCommand command)
    {
        public int Number { get; } = number;
        public FunctionKeyModifiers Modifiers { get; } = modifiers;
        public string Key => FunctionKeys.Gesture(Number, Modifiers);
        public FunctionKeyCommand Command { get; set; } = command;
    }
    private sealed record CommandChoice(FunctionKeyCommand Command, string Label);
    public FunctionKeysDialog(ApplicationPreferences initial, Action<ApplicationPreferences> commit)
    {
        Title = "Function keys"; Width = 435; Height = 500; MinWidth = 390; MinHeight = 350;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        var rows = new List<Row>();
        for (var modifier = 0; modifier <= 7; modifier++)
        for (var number = 1; number <= 12; number++)
            if (!FunctionKeys.Reserved(number, (FunctionKeyModifiers)modifier))
                rows.Add(new(number, (FunctionKeyModifiers)modifier, FunctionKeys.Resolve(initial.FunctionKeyBindings, number, (FunctionKeyModifiers)modifier)));
        var root = new DockPanel { Margin = new Thickness(10) };
        var footer = new StackPanel(); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        footer.Children.Add(new TextBlock { Text = "Choose a command in the list. Alt+F4 remains reserved for Windows. Text and table editing keep their own keys.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) });
        var error = new TextBlock { Foreground = System.Windows.Media.Brushes.Firebrick, TextWrapping = TextWrapping.Wrap }; footer.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var clear = new Button { Content = "Clear" }; var reset = new Button { Content = "Defaults" };
        var ok = new Button { Content = "OK", MinWidth = 70 }; var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 70 };
        foreach (var button in new[] { clear, reset, ok, cancel }) buttons.Children.Add(button); footer.Children.Add(buttons);
        var table = new DataGrid { AutoGenerateColumns = false, IsReadOnly = false, CanUserAddRows = false, CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Single, ItemsSource = rows, RowHeight = 23 };
        table.Columns.Add(new DataGridTextColumn { Header = "Key", Binding = new Binding(nameof(Row.Key)), IsReadOnly = true, Width = 140 });
        table.Columns.Add(new DataGridComboBoxColumn { Header = "Command", Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            ItemsSource = Enum.GetValues<FunctionKeyCommand>().Select(c => new CommandChoice(c, FunctionKeys.Label(c))).ToArray(),
            DisplayMemberPath = nameof(CommandChoice.Label), SelectedValuePath = nameof(CommandChoice.Command),
            SelectedValueBinding = new Binding(nameof(Row.Command)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged } });
        root.Children.Add(table);
        void FinishEdit() { if (!table.CommitEdit(DataGridEditingUnit.Cell, true) || !table.CommitEdit(DataGridEditingUnit.Row, true)) throw new ArgumentException("Finish the current key assignment."); }
        void Attempt(Action action) { try { FinishEdit(); action(); error.Text = ""; } catch (Exception ex) when (MainWindow.IsUserError(ex)) { error.Text = ex.Message; } }
        clear.Click += (_, _) => Attempt(() => { if (table.SelectedItem is Row row) { row.Command = FunctionKeyCommand.None; table.Items.Refresh(); } });
        reset.Click += (_, _) => Attempt(() => { foreach (var row in rows) row.Command = FunctionKeys.Resolve(FunctionKeys.Defaults, row.Number, row.Modifiers); table.Items.Refresh(); });
        ok.Click += (_, _) => Attempt(() =>
        {
            var result = initial with { SchemaVersion = ApplicationPreferences.CurrentSchemaVersion,
                FunctionKeyBindings = rows.Where(r => r.Command != FunctionKeyCommand.None).Select(r => new FunctionKeyBinding(r.Number, r.Modifiers, r.Command)).ToImmutableArray() };
            result.Validate(); commit(result); DialogResult = true;
        });
        Content = root;
    }
}
