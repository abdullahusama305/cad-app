using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class BatchEditDialog : OperationDialog
{
    public BatchEditDialog(ProjectSnapshot project,IReadOnlyCollection<Guid> ids,Action<BatchChanges> commit)
        : base("Update Elements",760,720)
    {
        var supports = project.Supports.Where(s => ids.Contains(s.Id)).ToArray();
        var joists = project.Joists.Where(j => ids.Contains(j.Id)).ToArray();
        Message($"Selected: {supports.Length} supports and {joists.Length} joists. Only checked fields change. The whole batch is one undoable edit.");
        var selectedTable = new DataGrid { AutoGenerateColumns = false, IsReadOnly = true,
            CanUserAddRows = false, Height = 145, Margin = new Thickness(0,0,8,8) };
        foreach (var (label,property,width) in new[] { ("Mark","Mark",80d),("Kind","Kind",95d),("Plan","Plan",100d),
            ("Section / designation","Section",160d),("Division / sequence","Division",130d),("Rotation","Rotation",85d) })
            selectedTable.Columns.Add(new DataGridTextColumn { Header = label, Binding = new Binding(property),Width = width });
        selectedTable.ItemsSource = supports.Select(s => new SelectedRow(s.Name,s.Kind.ToString(),s.PlanId,s.Section ?? "—",s.DivisionId,
            s.Kind == SupportKind.Column ? s.RotationDegrees.ToString(CultureInfo.InvariantCulture) : "—"))
            .Concat(joists.Select(j => new SelectedRow(j.PieceMark,"Joist",j.PlanId,j.Definition.Designation,j.SequenceId,"—"))).ToArray();
        Fields.Children.Add(selectedTable);
        var unverified=OptionalText("Retain changed names UNVERIFIED", "");
        Message("If a changed designation is absent from the approved library, check Retain and enter the reason. Otherwise the entire batch is rejected without changes.");
        Func<SupportBatchChanges> supportChanges = () => new();
        Func<JoistBatchChanges> joistChanges = () => new();
        if (supports.Length > 0)
        {
            Heading("Supports");
            var section = OptionalText("Section (blank clears)");
            var division = OptionalText("Division");
            var rotation = OptionalText("Column rotation (degrees)","0");
            rotation.Check.IsEnabled = supports.Any(s => s.Kind == SupportKind.Column);
            var thickness = OptionalText("Wall thickness");
            thickness.Check.IsEnabled = supports.Any(s => s.Kind == SupportKind.ConcreteWall);
            supportChanges = () => new SupportBatchChanges
            {
                UnverifiedReason=unverified.Check.IsChecked==true?unverified.Box.Text:null,
                Section = section.Check.IsChecked == true ? new(section.Box.Text) : null,
                Division = division.Check.IsChecked == true ? new(division.Box.Text) : null,
                Rotation = rotation.Check.IsChecked == true ? new(decimal.Parse(rotation.Box.Text,CultureInfo.InvariantCulture)) : null,
                Thickness = thickness.Check.IsChecked == true ? new(Length.Parse(thickness.Box.Text)) : null
            };
        }
        if (joists.Length > 0)
        {
            Heading("Joists");
            var designation = OptionalText("Designation");
            var sequence = OptionalText("Sequence");
            var tie = Choice("Tie-joist classification", new object[] { "Keep current", "Ordinary joist", "Tie joist" });
            var slope = OptionalText("Slope text (blank clears)");
            var geometry=OptionalText("Replace rise / seat geometry", "0\"");
            var runA=TextField("Start seat run (blank = unknown)","");
            var runB=TextField("End seat run (blank = unknown)","");
            var widthA=TextField("Start seat width (blank = unknown)","");
            var widthB=TextField("End seat width (blank = unknown)","");
            foreach(var box in new[] {runA,runB,widthA,widthB}) box.IsEnabled=false;
            geometry.Check.Checked+=(_,_)=> {foreach(var box in new[] {runA,runB,widthA,widthB}) box.IsEnabled=true;};
            geometry.Check.Unchecked+=(_,_)=> {foreach(var box in new[] {runA,runB,widthA,widthB}) box.IsEnabled=false;};
            Message("Checked geometry detaches beam elevation links and replaces rise and all four optional seat sizes for selected joists. Blank rise and sizes clear numeric geometry; the slope note remains. Positive rise goes from start to end. Reversed joists need the opposite sign.");
            var left = OptionalText("Left extension");
            var right = OptionalText("Right extension");
            var templates = new[] { new LibraryChoice(null,"Keep current template / values"),new LibraryChoice(Guid.Empty,"Clear template reference; keep values") }
                .Concat(project.EndDetailLibrary.Where(t => t.IsCurrent).Select(t => new LibraryChoice(t.Id,$"{t.Name} · {t.Revision}"))).Cast<object>().ToArray();
            var leftTemplate = Choice("Left end template",templates);
            var rightTemplate = Choice("Right end template",templates);
            var notes = Choice("Notes action",Enum.GetValues<BatchNoteAction>().Cast<object>().ToArray());
            var note = Choice("Library note (AssignCurrent replaces that code's revision)",
                project.NoteLibrary.OrderBy(n => n.Code).ThenByDescending(n => n.IsCurrent)
                    .Select(n => (object)new LibraryChoice(n.Id,$"{n.Code} · {n.Revision} · {n.Type}")).ToArray());
            note.IsEnabled = false;
            notes.SelectionChanged += (_,_) => note.IsEnabled = (BatchNoteAction)notes.SelectedItem is BatchNoteAction.AssignCurrent or BatchNoteAction.RemoveCode;
            var marks = OptionalText("Assign temporary marks; prefix", "P");
            Message("Property changes retain current labels. Conflicting or changed automatic marks are flagged for Tools → Joist piece marker. Temporary marks also require marking before Excel export.");
            joistChanges = () => new JoistBatchChanges
            {
                UnverifiedReason=unverified.Check.IsChecked==true?unverified.Box.Text:null,
                IsTieJoist = tie.SelectedIndex == 0 ? null : new(tie.SelectedIndex == 2),
                Designation = designation.Check.IsChecked == true ? new(designation.Box.Text) : null,
                Sequence = sequence.Check.IsChecked == true ? new(sequence.Box.Text) : null,
                SlopeGeometry = geometry.Check.IsChecked==true ? new(new JoistDraft {BearingRise=geometry.Box.Text,LeftSeatRun=runA.Text,RightSeatRun=runB.Text,LeftSeatWidth=widthA.Text,RightSeatWidth=widthB.Text}.Geometry()) : null,
                Slope = slope.Check.IsChecked == true ? new(slope.Box.Text) : null,
                LeftExtension = left.Check.IsChecked == true ? new(Length.Parse(left.Box.Text)) : null,
                RightExtension = right.Check.IsChecked == true ? new(Length.Parse(right.Box.Text)) : null,
                LeftTemplate = TemplateChange(leftTemplate), RightTemplate = TemplateChange(rightTemplate),
                NoteAction = (BatchNoteAction)notes.SelectedItem, NoteId = (note.SelectedItem as LibraryChoice)?.Id,
                TemporaryMarkPrefix = marks.Check.IsChecked == true ? marks.Box.Text : null
            };
        }
        Accept.Click += (_,_) => Commit(() => commit(new BatchChanges(supportChanges(),joistChanges())));
    }
    private static FieldChange<Guid?>? TemplateChange(ComboBox picker) => (picker.SelectedItem as LibraryChoice)?.Id switch
    { null => null, var id when id == Guid.Empty => new(null), var id => new(id) };
    private sealed record LibraryChoice(Guid? Id,string Label) { public override string ToString() => Label; }
    private sealed record SelectedRow(string Mark,string Kind,string Plan,string Section,string Division,string Rotation);
}
