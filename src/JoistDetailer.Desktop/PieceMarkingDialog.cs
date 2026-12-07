using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

/// <summary>Classic piece-marker layout, with an explicit before/after preview for the rebuilt model.</summary>
public sealed class PieceMarkingDialog : OperationDialog
{
    private readonly ProjectWorkspace workspace;
    private readonly ImmutableArray<Guid> selection;
    private readonly Action<CombinedMarkingPreview> commit;
    private readonly CheckBox joists = Check("Joists",true), girders = Check("Girders",true);
    private readonly TextBox girderPrefix = new() {Text="G"}, girderStart = new() {Text="1"};
    private readonly ComboBox division = new(), level = new() {ItemsSource=new[]{"Bottom - top","Top - bottom","Plan name"},SelectedIndex=0};
    private readonly TextBox prefix = new() { Text = "J" }, tiePrefix = new() { Text = "TJ" };
    private readonly TextBox start = new() { Text = "1" }, tieStart = new() { Text = "1", IsEnabled = false };
    private readonly CheckBox continuous = Check("Use continuous number for TJ", true);
    private readonly CheckBox selectedOnly = Check("Selected items only");
    private readonly CheckBox replace = Check("Replace existing marks", true);
    private readonly CheckBox regroupSelected = Check("Regroup with retained items in scope", true);
    private readonly CheckBox regroupOthers = Check("Regroup with other items (outside scope)");
    private readonly ComboBox plan = new() { Margin = new Thickness(0,3,0,8) };
    private readonly DataGrid table = new() { Height = 205, Margin = new Thickness(0,6,0,6) };
    private readonly TextBlock summary = new() { TextWrapping = TextWrapping.Wrap };
    private MarkScanCorner corner = MarkScanCorner.BottomLeft;
    private CombinedMarkingPreview? preview;
    private readonly CheckBox useDesign=Check("Use design marks");
    private ProjectSnapshot? designProject;
    private readonly ProjectSnapshot openingSource;

    public PieceMarkingDialog(ProjectWorkspace workspace, IEnumerable<Guid> selectedIds, Action<CombinedMarkingPreview> commit)
        : base("Joists and girders piecemarker", 860, 850)
    {
        MinWidth = 720;
        this.workspace = workspace; this.commit = commit;openingSource=workspace.Project;
        selection = selectedIds.Where(id => workspace.Project.Joists.Any(j => j.Id == id) || workspace.Project.Supports.Any(s=>s.Id==id && s.Kind==SupportKind.JoistGirder)).Distinct().ToImmutableArray();
        Message(workspace.Project.AutomaticMarking is null?"Group identical pieces and preview their marks. Automatic re-marking can be enabled under Tools. Tie joists are identified explicitly in Joist Properties or Update Elements.":"Automatic re-marking is enabled for this project. This dialog can still renumber pieces explicitly; later edits maintain their new labels. Tie joists are identified explicitly.");
        var columns = new Grid(); columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
        var left = new StackPanel { Margin = new Thickness(0,0,12,0) };
        var right = new StackPanel(); Grid.SetColumn(right,1); columns.Children.Add(left); columns.Children.Add(right);
        Fields.Children.Add(columns);
        var kinds = new StackPanel { Orientation = Orientation.Horizontal };
        kinds.Children.Add(joists); kinds.Children.Add(girders); left.Children.Add(kinds);
        var marks = new StackPanel();
        marks.Children.Add(useDesign);
        var editDesign=new Button {Content="Design marks…",HorizontalAlignment=HorizontalAlignment.Left};marks.Children.Add(editDesign);
        editDesign.Click+=(_,_)=>{var editor=new DesignMarksDialog(designProject??workspace.Project){Owner=this};if(editor.ShowDialog()==true){designProject=editor.Result;InvalidatePreview();}};
        marks.Children.Add(continuous);
        var numbers = new Grid(); foreach (var width in new[] { 95d, 120d, 100d }) numbers.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
        for (var row = 0; row < 4; row++) numbers.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        void Cell(UIElement element,int row,int col) { Grid.SetRow(element,row); Grid.SetColumn(element,col); numbers.Children.Add(element); }
        Cell(new TextBlock { Text = "Prefix" },0,1); Cell(new TextBlock { Text = "Start number" },0,2);
        Cell(new TextBlock { Text = "Joists:" },1,0); Cell(prefix,1,1); Cell(start,1,2);
        Cell(new TextBlock { Text = "Girders:" },2,0); Cell(girderPrefix,2,1); Cell(girderStart,2,2);
        Cell(new TextBlock { Text = "Tie joists:" },3,0); Cell(tiePrefix,3,1); Cell(tieStart,3,2);
        marks.Children.Add(numbers); left.Children.Add(Group("Marks",marks));
        var general = new StackPanel(); general.Children.Add(new TextBlock { Text = "Plan:" });
        plan.ItemsSource = new[] { new PlanChoice(null,"All plans") }.Concat(DrawingPlans.Names(workspace.Project).Select(p => new PlanChoice(p,p))).ToArray(); plan.SelectedIndex = 0;
        general.Children.Add(plan);
        general.Children.Add(new TextBlock {Text="Division / sequence:"});
        division.ItemsSource=new[]{new PlanChoice(null,"[All]")}.Concat(workspace.Project.Joists.Select(j=>j.SequenceId).Concat(workspace.Project.Supports.Where(s=>s.Kind==SupportKind.JoistGirder).Select(s=>s.DivisionId)).Distinct().Order(StringComparer.Ordinal).Select(d=>new PlanChoice(d,d))).ToArray();
        division.SelectedIndex=0; general.Children.Add(division);
        selectedOnly.IsEnabled = selection.Length > 0;
        selectedOnly.Content = $"Selected items only ({selection.Length} members)";
        general.Children.Add(selectedOnly); general.Children.Add(replace); left.Children.Add(Group("General",general));
        var regroup = new StackPanel(); regroup.Children.Add(regroupSelected); regroup.Children.Add(regroupOthers);
        left.Children.Add(Group("Regroup with items already marked",regroup));
        var orientation = new StackPanel();
        orientation.Children.Add(new TextBlock {Text="Level"}); orientation.Children.Add(level);
        orientation.Children.Add(new TextBlock { Text = "2D orientation", Margin = new Thickness(0,0,0,6) });
        var corners = new UniformGrid { Columns = 2, Rows = 2 };
        foreach (var (value,label) in new[] { (MarkScanCorner.TopLeft,"↳\nTop left"), (MarkScanCorner.TopRight,"↲\nTop right"),
            (MarkScanCorner.BottomLeft,"↱\nBottom left"), (MarkScanCorner.BottomRight,"↰\nBottom right") })
        {
            var canvas=new Canvas {Width=75,Height=60,Background=System.Windows.Media.Brushes.DarkGray};
            bool isRight=value is MarkScanCorner.TopRight or MarkScanCorner.BottomRight,isTop=value is MarkScanCorner.TopRight or MarkScanCorner.TopLeft;
            double x=isRight?67:8,y=isTop?8:52,dx=isRight?-1:1,dy=isTop?1:-1;
            void Segment(double x1,double y1,double x2,double y2)=>canvas.Children.Add(new System.Windows.Shapes.Line {X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=System.Windows.Media.Brushes.Red,StrokeThickness=2});
            Segment(x,y,x+dx*15,y);Segment(x,y,x,y+dy*15);Segment(x+dx*15,y,x+dx*11,y-3);Segment(x+dx*15,y,x+dx*11,y+3);
            Segment(x,y+dy*15,x-3,y+dy*11);Segment(x,y+dy*15,x+3,y+dy*11);
            var button = new RadioButton { Content = new Border {Child=canvas,BorderBrush=System.Windows.Media.Brushes.Black,BorderThickness=new Thickness(1)},ToolTip=label.Replace("\n"," "), GroupName = "Corner", IsChecked = value == corner,
                Margin = new Thickness(3), Padding = new Thickness(4), MinHeight = 58 };
            button.Checked += (_,_) => { corner = value; InvalidatePreview(); }; corners.Children.Add(button);
        }
        orientation.Children.Add(corners); orientation.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap,
            Text = "Scan rows by midpoint Y, then X. Level order uses recorded plan elevations. Unknown elevations follow known levels, by name. Unplaced joists follow placed items.", Margin = new Thickness(0,8,0,4) });
        right.Children.Add(Group("Orientation",orientation));
        right.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap,
            Text = "Exact recorded dimensions, ends, slope, ordered notes and template revisions determine groups. Plan and sequence affect quantities, not piece equality.\n\nIssued labels are reserved; unchanged issued members keep their marks." });
        var refresh = new Button { Content = "Preview marks", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,6,0,4) };
        refresh.Click += (_,_) => RefreshPreview(); Fields.Children.Add(refresh);
        foreach (var (label,property,width) in new[] { ("Old","Before",65d),("New","After",65d),("Plan","Plan",80d),("Kind","Kind",70d),
            ("Designation","Designation",105d),("Reason","Reason",205d) })
            table.Columns.Add(new DataGridTextColumn { Header = label, Binding = new Binding(property), Width = width });
        Fields.Children.Add(table); Fields.Children.Add(summary);
        foreach (var text in new[] { prefix,tiePrefix,start,tieStart,girderPrefix,girderStart }) text.TextChanged += (_,_) => InvalidatePreview();
        foreach (var check in new[] { continuous,selectedOnly,replace,regroupSelected,regroupOthers,joists,girders,useDesign })
        { check.Checked += (_,_) => InvalidatePreview(); check.Unchecked += (_,_) => InvalidatePreview(); }
        foreach(var combo in new[]{plan,division,level}) combo.SelectionChanged += (_,_) => InvalidatePreview();
        Accept.Content = "Apply marks";
        Accept.Click += (_,_) => Commit(() => commit(preview ?? throw new InvalidOperationException("Preview the marks before applying.")));
        RefreshPreview();
    }
    private void InvalidatePreview()
    {
        preview = null; Accept.IsEnabled = false; table.ItemsSource = null;
        foreach(var field in new[]{prefix,tiePrefix,start,girderPrefix,girderStart})field.IsEnabled=useDesign.IsChecked!=true;
        continuous.IsEnabled=useDesign.IsChecked!=true;tieStart.IsEnabled = useDesign.IsChecked!=true && continuous.IsChecked != true; regroupSelected.IsEnabled = replace.IsChecked != true;
        summary.Text = "Options changed. Preview again before applying."; Error.Text = "";
    }
    internal void RefreshPreview()
    {
        InvalidatePreview();
        try
        {
            if(!workspace.IsCurrent(openingSource))throw new InvalidOperationException("The drawing changed. Reopen the piecemarker.");
            preview = CombinedPieceMarker.Preview(designProject??workspace.Project,new CombinedMarkingOptions
            {
                UseDesignMarks=useDesign.IsChecked==true,Joists=joists.IsChecked==true,Girders=girders.IsChecked==true,
                GirderPrefix=girderPrefix.Text.Trim(),GirderStart=girders.IsChecked==true && useDesign.IsChecked!=true?int.Parse(girderStart.Text,CultureInfo.InvariantCulture):1,
                Common=new PieceMarkingOptions {
                DivisionId=(division.SelectedItem as PlanChoice)?.Id,
                LevelOrder=level.SelectedIndex==0?MarkLevelOrder.BottomToTop:level.SelectedIndex==1?MarkLevelOrder.TopToBottom:MarkLevelOrder.PlanName,
                JoistPrefix = prefix.Text.Trim(), TiePrefix = tiePrefix.Text.Trim(),
                StartNumber = joists.IsChecked==true && useDesign.IsChecked!=true?int.Parse(start.Text,CultureInfo.InvariantCulture):1,
                TieStartNumber = useDesign.IsChecked==true || joists.IsChecked!=true || continuous.IsChecked == true ? 1 : int.Parse(tieStart.Text,CultureInfo.InvariantCulture),
                ContinuousTieNumbers = continuous.IsChecked == true, Corner = corner,
                PlanId = (plan.SelectedItem as PlanChoice)?.Id, SelectedOnly = selectedOnly.IsChecked == true, SelectedIds = selection,
                ReplaceExisting = replace.IsChecked == true, RegroupWithRetainedItems = regroupSelected.IsChecked == true,
                RegroupWithOtherItems = regroupOthers.IsChecked == true
                }
            });
            preview=preview with {Source=openingSource};
            table.ItemsSource = preview.Changes;
            summary.Text = $"{preview.Changes.Length} pieces in scope · {preview.Changes.Count(c => c.Before != c.After)} labels change · "
                + $"{preview.Changes.Select(c => c.After).Distinct(StringComparer.OrdinalIgnoreCase).Count()} marks in scope. "
                + (preview.RemainingReviewCount == 0 ? "No marks need re-marking after this operation."
                    : $"{preview.RemainingReviewCount} pieces still need re-marking after this operation.")+"\n"+string.Join("\n",preview.Warnings);
            Accept.IsEnabled = true;
        }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
    }
    private static GroupBox Group(string title,UIElement content) => new() { Header = title, Content = content };
    private static CheckBox Check(string label,bool value = false) => new() { Content = label, IsChecked = value, Margin = new Thickness(0,3,0,5) };
    private sealed record PlanChoice(string? Id,string Label) { public override string ToString() => Label; }
}
