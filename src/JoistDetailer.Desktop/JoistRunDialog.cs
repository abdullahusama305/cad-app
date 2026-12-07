using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class JoistRunDialog : OperationDialog
{
    public JoistRunDialog(ProjectWorkspace workspace,string plan,JoistRunDraft draft,Action<JoistRunRequest> commit)
        : base("Place repeated joists",630,740)
    {
        Message("Coordinate mode uses parallel axis-aligned supports. Station mode supports skew and angled bearing segments: measure each end from that support's start. Signed steps advance along each support, not perpendicular to the joist. Count includes the first member.");
        var mode=Choice("Layout mode",new object[] {"Project coordinate / equal spacing","Separate support stations / skew run"},draft.UseStations?1:0);
        var supports = workspace.Supports.Where(s => s.PlanId == plan && s.Kind != SupportKind.Column)
            .Select(s => (object)new Item(s.Id,$"{s.Name} · {s.Section ?? "section unassigned"}")).ToArray();
        var start = Choice("Left/start bearing support",supports);
        var end = Choice("Right/end bearing support",supports,supports.Length > 1 ? 1 : 0);
        var offsetA=TextField("Start bearing normal offset (+ left / − right)",draft.StartNormalOffset);
        var offsetB=TextField("End bearing normal offset (+ left / − right)",draft.EndNormalOffset);
        Message("+ offset ↑ left side\nSupport start ───→ end\n− offset ↓ right side\nPlan view of each support. Offsets apply to every member in this run and retain the entered bearing line when supports move.");
        if (supports.OfType<Item>().FirstOrDefault(s => s.Id == draft.StartSupportId) is { } first) start.SelectedItem = first;
        if (supports.OfType<Item>().FirstOrDefault(s => s.Id == draft.EndSupportId) is { } last) end.SelectedItem = last;
        var coordinate = TextField("First coordinate (project X or Y)",draft.FirstCoordinate);
        var spacing = TextField("Spacing",draft.Spacing);
        var stationA=TextField("First station on start support",draft.StartStation);
        var stationB=TextField("First station on end support",draft.EndStation);
        var stepA=TextField("Start support step (signed)",draft.StartStep);
        var stepB=TextField("End support step (signed)",draft.EndStep);
        var count = TextField("Quantity",draft.Count);
        var direction = Choice("Coordinate direction",Enum.GetValues<OffsetDirection>().Cast<object>().ToArray());
        direction.SelectedItem = draft.Direction;
        var templates = new[] { new Item(Guid.Empty,"New joist — enter designation below") }
            .Concat(workspace.Project.Joists.Where(j => j.PlanId == plan)
                .Select(j => new Item(j.Id,$"{j.PieceMark} · {j.Definition.Designation} · copy ends/notes/slope"))).Cast<object>().ToArray();
        var template = Choice("Properties",templates);
        if (templates.OfType<Item>().FirstOrDefault(j => j.Id == draft.TemplateJoistId) is { } selected) template.SelectedItem = selected;
        var designation = TextField("Designation for new properties",draft.Designation);
        var retain=OptionalText("Retain designation UNVERIFIED", "");
        var drawn=TextField("Drawn Length % (blank = template or 100)",draft.DrawnLengthPercent);
        var sequence = TextField("Sequence",draft.Sequence);
        var prefix = TextField("Temporary mark prefix (each new joist gets an unused number)",draft.TemporaryMarkPrefix);
        Message("New properties start with zero extensions and unassigned end details. A copied joist retains its recorded ends, notes and slope; its span is derived from the new supports. Designations remain unverified.");
        var preview = Message("");
        void Read()
        {
            draft.DrawnLengthPercent=drawn.Text;
            draft.UseStations=mode.SelectedIndex==1;
            draft.StartStation=stationA.Text; draft.EndStation=stationB.Text; draft.StartStep=stepA.Text; draft.EndStep=stepB.Text;
            foreach(var box in new[] {stationA,stationB,stepA,stepB}) box.IsEnabled=draft.UseStations;
            coordinate.IsEnabled=spacing.IsEnabled=direction.IsEnabled=!draft.UseStations;
            draft.StartSupportId = (start.SelectedItem as Item)?.Id ?? Guid.Empty;
            draft.EndSupportId = (end.SelectedItem as Item)?.Id ?? Guid.Empty;
            draft.StartNormalOffset=offsetA.Text;draft.EndNormalOffset=offsetB.Text;
            draft.TemplateJoistId = template.SelectedItem is Item { Id: var id } && id != Guid.Empty ? id : null;
            draft.FirstCoordinate = coordinate.Text; draft.Spacing = spacing.Text; draft.Count = count.Text;
            draft.Direction = (OffsetDirection)direction.SelectedItem;
            draft.UnverifiedReason=retain.Check.IsChecked==true?retain.Box.Text:null;
            draft.Designation = designation.Text; draft.Sequence = sequence.Text; draft.TemporaryMarkPrefix = prefix.Text;
        }
        void Preview()
        {
            Read(); designation.IsEnabled = draft.TemplateJoistId is null;
            try
            {
                var additions = workspace.PreviewJoistRun(draft.ToRequest(workspace.Project));
                var a = PlacementOperations.Resolve(additions[0].Placement!,workspace.Supports,plan).Start;
                var b = PlacementOperations.Resolve(additions[^1].Placement!,workspace.Supports,plan).Start;
                preview.Text = $"Preview: {additions.Length} joists · {additions[0].PieceMark} through {additions[^1].PieceMark}\n"
                    + $"First ({a.X.ToArchitecturalExact()}, {a.Y.ToArchitecturalExact()}); last ({b.X.ToArchitecturalExact()}, {b.Y.ToArchitecturalExact()})\n"
                    + $"Reference range: {additions.Min(j=>j.Definition.ReferenceLength.Inches):0.######}–{additions.Max(j=>j.Definition.ReferenceLength.Inches):0.######} inches. One Undo removes the entire run.";
                Accept.IsEnabled = true;
            }
            catch (Exception ex) when (MainWindow.IsUserError(ex)) { preview.Text = ex.Message; Accept.IsEnabled = false; }
        }
        foreach (var box in new[] { drawn,coordinate,spacing,stationA,stationB,offsetA,offsetB,stepA,stepB,count,designation,sequence,prefix }) box.TextChanged += (_,_) => Preview();
        foreach (var box in new[] { start,end,direction,template,mode }) box.SelectionChanged += (_,_) => Preview();
        Accept.Content = "Place run";
        Accept.Click += (_,_) => Commit(() => { Read(); commit(draft.ToRequest(workspace.Project)); });
        Preview();
    }
    private sealed record Item(Guid Id,string Label) { public override string ToString() => Label; }
}

public sealed class BeamPlacementDialog : OperationDialog
{
    public BeamPlacementDialog(string section,string division,Action<string,string> begin) : base("Draw repeated beams",540,330)
    {
        Message("Click a start and end point for each beam. The tool stays active for the next beam until Esc. Names use the next available B number.");
        var sectionBox = TextField("Section (optional descriptive text)",section);
        var divisionBox = TextField("Division",division);
        Accept.Content = "Start drawing";
        Accept.Click += (_,_) => Commit(() =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(divisionBox.Text);
            begin(sectionBox.Text.Trim(),divisionBox.Text.Trim());
        });
    }
}
