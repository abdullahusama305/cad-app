using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class AxisTableDialog : Window
{
    public AxisTableDialog(string projectName, ReferenceSystem system, Guid? selected, Action<ReferenceSystem> commit)
    {
        Title = "Axes — " + projectName; Width = 780; Height = 455;
        MinWidth = 720; MinHeight = 390; ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var draft = new AxisTableDraft(system);
        var tables = new List<DataGrid>(); var tabs = new TabControl();
        var root = new DockPanel { Margin = new Thickness(10) };
        var footer = new StackPanel(); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var controls = new Grid { Margin = new Thickness(0, 8, 0, 6) };
        controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(155) });
        controls.ColumnDefinitions.Add(new ColumnDefinition());
        footer.Children.Add(controls);
        var modes = new StackPanel();
        var keepSpacing = new RadioButton { Content = "Keep Spacing", Margin = new Thickness(4), GroupName = "Modification" };
        var keepRunning = new RadioButton { Content = "Keep Running", Margin = new Thickness(4), GroupName = "Modification", IsChecked = true };
        modes.Children.Add(keepSpacing); modes.Children.Add(keepRunning);
        controls.Children.Add(new GroupBox { Header = "Modification", Content = modes });
        var addFields = new Grid { Margin = new Thickness(5) };
        foreach (var width in new[] { 65d, 125d, 75d, 125d, 65d }) addFields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
        addFields.RowDefinitions.Add(new RowDefinition()); addFields.RowDefinitions.Add(new RowDefinition());
        var reference = new ComboBox { DisplayMemberPath = nameof(AxisTableRow.Name), SelectedValuePath = nameof(AxisTableRow.Id), Margin = new Thickness(2) };
        var spacing = new TextBox { Text = "1'", Margin = new Thickness(2) };
        var name = new TextBox { Margin = new Thickness(2) };
        var add = new Button { Content = "Add", Margin = new Thickness(2) };
        void Cell(UIElement element, int row, int col) { Grid.SetRow(element, row); Grid.SetColumn(element, col); addFields.Children.Add(element); }
        Cell(new TextBlock { Text = "Reference:", VerticalAlignment = VerticalAlignment.Center }, 0, 0); Cell(reference, 0, 1);
        Cell(new TextBlock { Text = "Spacing:", VerticalAlignment = VerticalAlignment.Center }, 0, 2); Cell(spacing, 0, 3);
        Cell(new TextBlock { Text = "Name:", VerticalAlignment = VerticalAlignment.Center }, 1, 0); Cell(name, 1, 1); Cell(add, 1, 4);
        var addGroup = new GroupBox { Header = "Add", Content = addFields }; Grid.SetColumn(addGroup, 1); controls.Children.Add(addGroup);
        var hint = new TextBlock { Text = "Ctrl + D to add a line identical to the selected line. Apply commits all table edits together.", TextWrapping = TextWrapping.Wrap };
        footer.Children.Add(hint);
        var error = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap }; footer.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var duplicate = new Button { Content = "Duplicate (Ctrl+D)", MinWidth = 120 };
        var apply = new Button { Content = "Apply", MinWidth = 75 };
        var close = new Button { Content = "Close", IsCancel = true, MinWidth = 75 };
        buttons.Children.Add(duplicate); buttons.Children.Add(apply); buttons.Children.Add(close); footer.Children.Add(buttons); root.Children.Add(tabs);
        bool syncing = false;
        DataGrid? Active() => tabs.SelectedIndex >= 0 && tabs.SelectedIndex < tables.Count ? tables[tabs.SelectedIndex] : null;
        void References()
        {
            var active = Active(); if (active is null) return;
            var id = (active.SelectedItem as AxisTableRow)?.Id ?? (reference.SelectedItem as AxisTableRow)?.Id;
            var rows = draft.Rows.Where(r => (int)r.Family == tabs.SelectedIndex).ToArray();
            reference.ItemsSource = rows; reference.SelectedItem = rows.FirstOrDefault(r => r.Id == id) ?? rows.FirstOrDefault();
        }
        void Populate(Guid? choose = null)
        {
            for (var i = 0; i < tables.Count; i++)
            {
                var id = choose ?? (tables[i].SelectedItem as AxisTableRow)?.Id;
                var rows = draft.Rows.Where(r => (int)r.Family == i).ToArray();
                tables[i].ItemsSource = rows; tables[i].SelectedItem = rows.FirstOrDefault(r => r.Id == id);
                if (tables[i].SelectedItem is {} item) tables[i].ScrollIntoView(item);
            }
            References();
        }
        void Synchronize()
        {
            foreach (var table in tables)
                if (!table.CommitEdit(DataGridEditingUnit.Cell, true) || !table.CommitEdit(DataGridEditingUnit.Row, true))
                    throw new ArgumentException("Finish the current cell edit before continuing.");
            draft.Recalculate();
        }
        void Attempt(Action action)
        {
            if (syncing) return;
            syncing = true;
            try { action(); error.Text = ""; }
            catch (Exception ex) when (MainWindow.IsUserError(ex)) { error.Text = ex.Message; }
            finally { syncing = false; }
        }
        foreach (var family in Enum.GetValues<GridAxisFamily>())
        {
            var table = new DataGrid { AutoGenerateColumns = false, IsReadOnly = false, CanUserAddRows = false, CanUserDeleteRows = false,
                CanUserSortColumns = false, SelectionUnit = DataGridSelectionUnit.FullRow, SelectionMode = DataGridSelectionMode.Single,
                RowHeight = 23, FontSize = 12, ColumnHeaderHeight = 25 };
            void Text(string label, string property, double width) => table.Columns.Add(new DataGridTextColumn
            { Header = label, Binding = new Binding(property) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus }, Width = width });
            Text("Name", nameof(AxisTableRow.Name), 65); Text("Spacing", nameof(AxisTableRow.Spacing), 85);
            Text("Running", nameof(AxisTableRow.Running), 85); Text("Start", nameof(AxisTableRow.Start), 85);
            Text("End", nameof(AxisTableRow.End), 85); Text("Length", nameof(AxisTableRow.Length), 85);
            table.Columns.Add(new DataGridComboBoxColumn { Header = "Side", Width = 90, ItemsSource = Enum.GetValues<GridBubblePlacement>(), SelectedItemBinding = new Binding(nameof(AxisTableRow.Bubbles)) });
            table.Columns.Add(new DataGridComboBoxColumn { Header = "State", Width = 85, ItemsSource = Enum.GetValues<GridAxisDisplayState>(), SelectedItemBinding = new Binding(nameof(AxisTableRow.State)) });
            table.CellEditEnding += (_, e) =>
            {
                if (e.EditAction == DataGridEditAction.Commit && !syncing)
                    Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { if (IsVisible) Attempt(() => { draft.Recalculate(); References(); }); }));
            };
            table.SelectionChanged += (_, _) => { if (!syncing) References(); };
            tables.Add(table); tabs.Items.Add(new TabItem { Header = family + " Axes", Content = table });
        }
        tabs.SelectedIndex = (int)(draft.Rows.FirstOrDefault(r => r.Id == selected)?.Family ?? GridAxisFamily.X);
        tabs.SelectionChanged += (_, e) => { if (e.Source == tabs) References(); };
        reference.SelectionChanged += (_, _) => { if (reference.SelectedItem is AxisTableRow row) name.Text = draft.SuggestedName(row.Id); };
        Populate(selected);
        void Mode(AxisTableModification mode)
        {
            if (syncing) return;
            Attempt(() => { Synchronize(); draft.Modification = mode; });
            syncing = true;
            keepSpacing.IsChecked = draft.Modification == AxisTableModification.KeepSpacing;
            keepRunning.IsChecked = draft.Modification == AxisTableModification.KeepRunning;
            syncing = false;
        }
        keepSpacing.Checked += (_, _) => Mode(AxisTableModification.KeepSpacing);
        keepRunning.Checked += (_, _) => Mode(AxisTableModification.KeepRunning);
        void Duplicate() => Attempt(() =>
        {
            var id = (Active()?.SelectedItem as AxisTableRow)?.Id ?? throw new ArgumentException("Select an axis to duplicate.");
            Synchronize(); var row = draft.Duplicate(id); Populate(row.Id);
        });
        duplicate.Click += (_, _) => Duplicate();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control) { Duplicate(); e.Handled = true; } };
        add.Click += (_, _) => Attempt(() =>
        {
            var id = (reference.SelectedItem as AxisTableRow)?.Id ?? throw new ArgumentException("Select a reference axis.");
            var enteredName = name.Text; var enteredSpacing = spacing.Text;
            Synchronize(); var row = draft.AddOffset(id, enteredSpacing, enteredName); Populate(row.Id);
        });
        apply.Click += (_, _) => Attempt(() =>
        {
            Synchronize(); var replacement = draft.ToReferenceSystem(); commit(replacement);
            var mode = draft.Modification; draft = new AxisTableDraft(replacement) { Modification = mode }; Populate();
        });
        close.Click += (_, _) => Close(); Content = root;
    }
}
