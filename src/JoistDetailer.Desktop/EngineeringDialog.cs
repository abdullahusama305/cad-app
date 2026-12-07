using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using Microsoft.Win32;

namespace JoistDetailer.Desktop;
public sealed class EngineeringDialog : OperationDialog
{
    private readonly ProjectWorkspace workspace;
    private readonly Action changed;
    private readonly DataGrid grid = new() { IsReadOnly = true,AutoGenerateColumns = true,Height = 220,SelectionMode = DataGridSelectionMode.Extended };
    private readonly TextBlock catalog;
    private readonly TextBox total,live,series,reviewer,reason;
    private readonly ComboBox candidates;
    public EngineeringDialog(ProjectWorkspace workspace,Action changed) : base("Reference data and designation checks",1100,850)
    {
        this.workspace = workspace; this.changed = changed;
        Message("Select members below. SJI mode screens horizontal K/KCS/LH/DLH uniform service loads; imported legacy catalogs keep their exact-row rules. A table pass covers only the listed load/deflection checks.");
        catalog = Message("");
        Button("Use bundled SJI 2020 ASD K/KCS/LH/DLH reference data",() => { workspace.ImportCatalog(BuiltInReferenceCatalog.Sji2020ExtendedAsd); Updated(); });
        Button("Export installed reference catalog (.json)",() =>
        {
            var installed=workspace.Project.Catalog ?? throw new ArgumentException("Install reference data first.");
            var file=new SaveFileDialog {Filter="Reference catalog (*.json)|*.json",FileName="reference-catalog.json"};
            if(file.ShowDialog(this)==true) File.WriteAllText(file.FileName,JsonSerializer.Serialize(installed,new JsonSerializerOptions {WriteIndented=true}));
        });
        Button("Import reviewed reference catalog (.json)",() => { var file = new OpenFileDialog { Filter = "Reference catalog (*.json)|*.json" }; if (file.ShowDialog(this) == true) { workspace.ImportCatalog(EngineeringCatalog.Load(file.FileName)); Updated(); } });
        Button("Save empty catalog schema",() =>
        {
            var file = new SaveFileDialog { Filter = "JSON (*.json)|*.json",FileName = "reviewed-reference-catalog.json" };
            if (file.ShowDialog(this) == true) File.WriteAllText(file.FileName,JsonSerializer.Serialize(new EngineeringCatalog(1,"REPLACE WITH CATALOG ID","REPLACE WITH EDITION","REPLACE WITH SOURCE / LICENSE","REVIEWER REQUIRED",DateOnly.FromDateTime(DateTime.Today),[],[]),new JsonSerializerOptions { WriteIndented = true }));
        });
        Fields.Children.Add(grid);
        total = TextField("Uniform total load (lb/ft)",""); live = TextField("Uniform live load (lb/ft)","");
        Button("Apply TL / LL to selected members",() => { workspace.SetJoistLoads(Selected(),new(Parse(total.Text),Parse(live.Text))); Updated(); });
        Button("Preview published seat-depth conditions…",()=> {var ids=Selected(); if(ids.Length==0) throw new ArgumentException("Select joists first."); new SeatDepthReferenceDialog(workspace,ids,Updated) {Owner=this}.ShowDialog();});
        Button("Set SJI span / self-weight / deflection inputs…",() => { var ids=Selected(); if(ids.Length==0) throw new ArgumentException("Select members first."); new SjiInputDialog(workspace,ids,Updated) {Owner=this}.ShowDialog(); });
        Button("Preview batch SJI candidate selection…",() => { var ids=Selected(); if(ids.Length==0) throw new ArgumentException("Select members first."); new SjiBatchDialog(workspace,ids,false,Updated) {Owner=this}.ShowDialog(); });
        Button("Preview standard bearing-seat depths…",() => { var ids=Selected(); if(ids.Length==0) throw new ArgumentException("Select members first."); new SjiBatchDialog(workspace,ids,true,Updated) {Owner=this}.ShowDialog(); });
        series = TextField("Candidate family or depth + family (K, 24K, 24LH, 52DLH)","K");
        candidates = Choice("Candidates at the selected member's applicable span",[]);
        var candidateDetails=Message("");
        candidates.SelectionChanged+=(_,_)=>candidateDetails.Text=candidates.SelectedItem is CatalogLoadRow row
            ? $"{row.Designation}: span {row.Span.ToArchitecturalExact()}, total capacity {row.TotalCapacityPlf} lb/ft, L/360 load {row.LiveCapacityPlf} lb/ft, approximate weight {row.ApproximateWeightPlf?.ToString(CultureInfo.InvariantCulture) ?? "not recorded"} lb/ft. {row.SourcePage}. SJI live limit uses the selected deflection criterion." : "";
        Button("Find candidates for one selected member",() =>
        {
            var member = One(); var found=EngineeringChecks.Candidates(member.Definition,workspace.Project.Catalog,series.Text.Trim());candidates.ItemsSource=found;
            if(found.IsEmpty && workspace.Project.Catalog is {Calculation:CatalogCalculation.Sji2020Asd} installed)
                throw new ArgumentException(SjiCandidateRequest.Parse(series.Text).NoCandidateReason(member.Definition,installed));
            candidates.DisplayMemberPath = nameof(CatalogLoadRow.Designation); candidates.SelectedIndex = 0;
        });
        Button("Use selected candidate",() =>
        {
            var member = One(); var row = candidates.SelectedItem as CatalogLoadRow ?? throw new ArgumentException("Find and choose a candidate first.");
            if (!EngineeringChecks.Candidates(member.Definition,workspace.Project.Catalog,series.Text.Trim()).Contains(row)) throw new InvalidOperationException("Inputs changed. Find candidates again.");
            workspace.SelectCandidate(member.Id,row); Updated();
        });
        reviewer = TextField("Reviewer for nonstandard acknowledgement",""); reason = TextField("Nonstandard retention reason","");
        Button("Keep nonstandard designation…",() =>
        {
            var member = One();
            if (MessageBox.Show(this,"Keep this designation as nonstandard? Its failed/unsupported status will remain visible. The acknowledgement expires after relevant property or reference-data changes.","Non-Standard Designation",MessageBoxButton.YesNo,MessageBoxImage.Question) == MessageBoxResult.Yes)
            { workspace.AcceptNonStandard(member.Id,reviewer.Text,reason.Text); Updated(); }
        });
        Button("Clear selected member acknowledgement",() => { workspace.ClearNonStandard(One().Id); Updated(); });
        Accept.Content = "Close"; Accept.Click += (_,_) => DialogResult = true; Populate();
    }
    private static decimal Parse(string value) => decimal.Parse(value,NumberStyles.Number,CultureInfo.InvariantCulture);
    private Guid[] Selected() => grid.SelectedItems.Cast<CheckRow>().Select(r => r.Id).ToArray();
    private JoistInstance One() { var ids = Selected(); if (ids.Length != 1) throw new ArgumentException("Select exactly one member."); return workspace.Project.Joists.Single(j => j.Id == ids[0]); }
    private void Updated() { changed(); Populate(); candidates.ItemsSource = null; }
    private void Populate()
    {
        var selected = Selected().ToHashSet(); var p = workspace.Project;
        catalog.Text = p.Catalog is { } c ? $"{c.Id} / {c.Edition} · {c.ReviewedBy}, {c.ReviewedOn} · {c.Rows.Length} load rows / {c.KcsRows?.Length??0} KCS envelopes / {c.Shapes.Length} shapes\n{c.RulesReference}" : "Use the bundled SJI 2020 ASD reference data or import a reviewed catalog. The bundled profile is a published reference, not project engineering approval.";
        var rows = p.Joists.Select(j => { var check = EngineeringChecks.Check(j.Definition,p.Catalog); return new CheckRow(j.Id,j.PieceMark,j.PlanId,j.Definition.Designation,j.Definition.ReferenceLength.ToArchitecturalExact(),j.Definition.Loads?.TotalPlf,j.Definition.Loads?.LivePlf,check.Status == DesignationStatus.Valid ? "Table pass" : check.Status.ToString(),j.ReferenceSelection is { } stamp ? stamp.CatalogId+" / "+stamp.Edition+(EngineeringChecks.IsCurrentSelection(j,p.Catalog) ? " (current inputs)" : " (inputs changed)") : "",EngineeringChecks.IsCurrentAcceptance(j,p.Catalog) ? "Retained nonstandard" : j.NonStandardAcceptance is null ? "" : "Expired acknowledgement",check.Reason); }).ToArray();
        grid.ItemsSource = rows; foreach (var row in rows.Where(r => selected.Contains(r.Id))) grid.SelectedItems.Add(row);
    }
    private void Button(string text,Action action)
    {
        var b = new Button { Content = text,HorizontalAlignment = HorizontalAlignment.Left,Margin = new Thickness(0,4,0,5) };
        b.Click += (_,_) => { try { Error.Text = ""; action(); } catch(Exception ex) when(MainWindow.IsUserError(ex)) { Error.Text = ex.Message; } }; Fields.Children.Add(b);
    }
    private sealed record CheckRow(Guid Id,string Mark,string Plan,string Designation,string Span,decimal? TL,decimal? LL,string Status,string SelectedFrom,string Acknowledgement,string Reason);
}
