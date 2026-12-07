using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Export;

namespace JoistDetailer.Desktop;

public sealed class DwgExportDialog : OperationDialog
{
    private readonly ProjectSnapshot project;
    private readonly ComboBox plan,reference,version;
    private readonly CheckBox draft,monochrome,designations,open;
    private readonly TextBlock details;
    private DwgTemplateSelection? template;
    public DwgExportOptions? Options { get; private set; }
    public bool OpenAfterExport => open.IsChecked == true;

    public DwgExportDialog(ProjectSnapshot project,string? currentPlan,Guid? currentReference,DwgFileVersion preferredVersion=DwgFileVersion.AutoCad2013)
        : base("Drawings transfer to CAD software",690,700)
    {
        this.project = project;
        Message("Export one plan at its original coordinates. The DWG contains editable lines, text, grid dimensions and a paper layout. Select the matching grid reference system.");
        var plans = DrawingPlans.Names(project).ToArray();
        var planItems = plans.Length == 0 ? new[] { new PlanChoice(null,"Grids only (no member plans)") }
            : plans.Select(p => new PlanChoice(p,p)).ToArray();
        plan = Choice("Plan",planItems.Cast<object>().ToArray(),Math.Max(0,Array.FindIndex(planItems,p => p.Id == currentPlan)));
        var references = new[] { new ReferenceChoice(null,"No grids / grid dimensions") }
            .Concat(project.ReferenceSystems.Select(s => new ReferenceChoice(s.Id,s.Name))).ToArray();
        reference = Choice("Reference system",references.Cast<object>().ToArray(),Math.Max(0,Array.FindIndex(references,r => r.Id == currentReference)));
        if(DrawingPlans.Find(project,(plan.SelectedItem as PlanChoice)?.Id) is {} initialPlan) reference.SelectedItem=references.Single(r=>r.Id==initialPlan.ReferenceSystemId);
        plan.SelectionChanged+=(_,_)=> {if(DrawingPlans.Find(project,(plan.SelectedItem as PlanChoice)?.Id) is {} selectedPlan) reference.SelectedItem=references.Single(r=>r.Id==selectedPlan.ReferenceSystemId);};
        version = Choice("DWG format",new object[] { "AutoCAD 2013 format (AC1027)","AutoCAD 2018 format (AC1032)" },preferredVersion==DwgFileVersion.AutoCad2018?1:0);
        CheckBox Check(string label,bool value) { var c = new CheckBox { Content = label,IsChecked = value,Margin = new Thickness(0,4,0,7) }; Fields.Children.Add(c); return c; }
        monochrome = Check("Black/white drawing (ACI 7); uncheck to keep project layer colors",project.Settings.MonochromePlot);
        designations = Check("Include designation text beside piece marks",true);
        draft = Check("Draft export: allow pending marks, omitted unplaced joists or clipped layout",false);
        var (width,height) = DwgExporter.Sheet(project.Settings);
        Message($"Model: full-size inches (1:1). Project default sheet: {width:0.##} × {height:0.##} inches at {project.Settings.DrawingScaleLabel}. Tools → Plans and drawing sheets can override size/scale per plan. The preview below shows effective settings.");
        var templateText=Message("Title block: generated project sheet");
        var templateButtons=new StackPanel {Orientation=Orientation.Horizontal};Fields.Children.Add(templateButtons);
        var chooseTemplate=new Button {Content="DWG template…"};var clearTemplate=new Button {Content="Use generated block"};templateButtons.Children.Add(chooseTemplate);templateButtons.Children.Add(clearTemplate);
        chooseTemplate.Click+=(_,_)=>{var d=new DwgTemplateDialog(project,template,(plan.SelectedItem as PlanChoice)?.Id) {Owner=this};if(d.ShowDialog()==true){template=d.Selection;templateText.Text="Title block: "+template?.Block;RefreshPreview();}};
        clearTemplate.Click+=(_,_)=>{template=null;templateText.Text="Title block: generated project sheet";RefreshPreview();};
        details = Message(""); details.Background = Brushes.White; details.Padding = new Thickness(8);
        Message("Beams and joists are reference centerlines; column symbols do not represent section dimensions. Choose the printer/media in AutoCAD Page Setup. Edits made in AutoCAD do not update this project's BOM.");
        open = Check("Open exported file with the associated CAD application",false);
        foreach (var combo in new[] { plan,reference,version }) combo.SelectionChanged += (_,_) => RefreshPreview();
        foreach (var check in new[] { monochrome,designations,draft })
        { check.Checked += (_,_) => RefreshPreview(); check.Unchecked += (_,_) => RefreshPreview(); }
        Accept.Content = "Choose DWG file…";
        Accept.Click += (_,_) => Commit(() =>
        {
            var options = ReadOptions(); var report = DwgExporter.Preview(project,options);
            if (!report.CanExport) throw new InvalidOperationException("Resolve the reported issues or enable Draft export.");
            Options = options;
        });
        RefreshPreview();
    }
    private DwgExportOptions ReadOptions() => new((plan.SelectedItem as PlanChoice)?.Id,(reference.SelectedItem as ReferenceChoice)?.Id)
    { Version = version.SelectedIndex == 1 ? DwgFileVersion.AutoCad2018 : DwgFileVersion.AutoCad2013,
      Template=template,AllowDraft = draft.IsChecked == true,Monochrome = monochrome.IsChecked == true,IncludeDesignations = designations.IsChecked == true };
    private void RefreshPreview()
    {
        Accept.IsEnabled = false; Error.Text = "";
        try
        {
            var r = DwgExporter.Preview(project,ReadOptions());
            details.Text = $"Sheet: {r.SheetWidthInches:0.##} × {r.SheetHeightInches:0.##} inches at 1:{r.ScaleDenominator}\n"
                + $"Included: {r.PlacedJoists} placed joists, {r.Supports} supports, {r.GridAxes} axes, {r.Dimensions} dimensions.\n"
                + $"Omitted unplaced joists: {r.UnplacedJoists} · Pending marks: {r.PendingMarks}\n"
                + (r.Warnings.Length == 0 ? "Ready to export." : string.Join("\n",r.Warnings));
            details.Foreground = r.CanExport ? Brushes.Black : Brushes.Firebrick;
            Accept.IsEnabled = r.CanExport;
        }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { details.Text = "Export is unavailable for this scope."; Error.Text = ex.Message; }
    }
    private sealed record PlanChoice(string? Id,string Label) { public override string ToString() => Label; }
    private sealed record ReferenceChoice(Guid? Id,string Label) { public override string ToString() => Label; }
}
