using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using Microsoft.Win32;

namespace JoistDetailer.Desktop;
public sealed class IssueHistoryDialog : OperationDialog
{
    public IssueHistoryDialog(ProjectWorkspace w,Action changed) : base("Drawing issues and changes",1000,760)
    {
        Message("Record a review issue after marking. Archived definitions and labels remain available after edits and undo. This records drafting history; it does not certify engineering adequacy.");
        var issue = Choice("Recorded issues",w.Project.Issues.Cast<object>().ToArray(),Math.Max(0,w.Project.Issues.Length-1)); issue.DisplayMemberPath = nameof(DrawingIssue.Revision);
        var grid = new DataGrid { IsReadOnly = true,AutoGenerateColumns = true,Height = 240 }; Fields.Children.Add(grid);
        void ShowChanges() { grid.ItemsSource = issue.SelectedItem is DrawingIssue old ? IssueHistory.Compare(w.Project,old) : null; }
        issue.SelectionChanged += (_,_) => ShowChanges(); ShowChanges();
        var archive = new Button { Content = "Save selected issue as a separate project…",HorizontalAlignment = HorizontalAlignment.Left };
        archive.Click += (_,_) =>
        {
            try
            {
                if (issue.SelectedItem is not DrawingIssue old) throw new ArgumentException("Select a recorded issue.");
                var file = new SaveFileDialog { Filter = "Joist project (*.joist.json)|*.joist.json",FileName = "archived-issue.joist.json" };
                if (file.ShowDialog(this) == true) ProjectStorage.Save(file.FileName,IssueHistory.ReadSnapshot(old));
            }
            catch(Exception ex) when(MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
        };
        Fields.Children.Add(archive);
        var revision = TextField("New revision label",""); var reviewer = TextField("Recorded by",""); var purpose = TextField("Purpose","Coordination review");
        Accept.Content = "Record issue";
        Accept.Click += (_,_) => Commit(() => { w.RecordIssue(revision.Text,reviewer.Text,purpose.Text); changed(); });
    }
}
public sealed class AnnotationDialog : OperationDialog
{
    public AnnotationDialog(ProjectWorkspace w,string plan,ImmutableArray<Guid> selected,DrawingAnnotation? original,Action changed,AnnotationKind initialKind = AnnotationKind.Note)
        : base(original is null ? "Add drawing annotation" : "Edit drawing annotation",710,800)
    {
        Message("Equipment and bridging are manually specified drafting/schedule data. They do not generate loads, select bridging, or check structural adequacy. Member dimensions/group bars follow selected joists; support dimensions follow selected beams, walls or girders.");
        var kind = Choice("Type",Enum.GetValues<AnnotationKind>().Where(k=>k<=AnnotationKind.SupportDimensions).Cast<object>().ToArray(),(int)(original?.Kind ?? initialKind));
        var planBox = TextField("Plan",original?.Plan ?? plan);
        var x = TextField("Start / label X",original?.Start.X.ToArchitecturalExact() ?? "0\"");
        var y = TextField("Start / dimension line Y",original?.Start.Y.ToArchitecturalExact() ?? "0\"");
        var ex = TextField("End X (rectangle or bridging)",original?.End.X.ToArchitecturalExact() ?? "120\"");
        var ey = TextField("End Y (rectangle or bridging)",original?.End.Y.ToArchitecturalExact() ?? "120\"");
        var rotation = TextField("Text rotation (degrees)",(original?.TextRotationDegrees ?? 0).ToString(CultureInfo.InvariantCulture));
        var groupSpacing=new CheckBox {Content="Group consecutive equal spacings (for example 4 @ 3'–0\")",IsChecked=original?.GroupEqualSpacing==true};Fields.Children.Add(groupSpacing);
        var arcSpan = TextField("Revision cloud arc span",(original?.CloudArcSpan ?? new Length(24)).ToArchitecturalExact());
        var text = TextField("Text / tag",original?.Text ?? ""); var material = TextField("Bridging material / specification",original?.Material ?? "");
        var plane = Choice("Bridging plane",Enum.GetValues<BridgingPlane>().Cast<object>().ToArray(),(int)(original?.BridgingPlane ?? BridgingPlane.Unspecified));
        var division = TextField("Bridging division",original?.Division ?? "");
        var qty = TextField("Scheduled quantity",(original?.Quantity ?? 1).ToString(CultureInfo.InvariantCulture));
        var weight = TextField("Equipment weight (lb, optional)",original?.WeightPounds?.ToString(CultureInfo.InvariantCulture) ?? "");
        Message($"Member annotations reference {(original?.Members ?? selected).Length} selected model objects. For horizontal members, Start X sets the dimension/bar line; for vertical joists, Start Y does.");
        Accept.Click += (_,_) => Commit(() =>
        {
            var type = (AnnotationKind)kind.SelectedItem;
            var item = new DrawingAnnotation(original?.Id ?? Guid.NewGuid(),planBox.Text.Trim(),type,
                new(Length.Parse(x.Text),Length.Parse(y.Text)),new(Length.Parse(ex.Text),Length.Parse(ey.Text)),text.Text.Trim(),material.Text.Trim(),
                int.Parse(qty.Text,CultureInfo.InvariantCulture),string.IsNullOrWhiteSpace(weight.Text) ? null : decimal.Parse(weight.Text,CultureInfo.InvariantCulture),
                type is AnnotationKind.MemberDimensions or AnnotationKind.GroupMark or AnnotationKind.SupportDimensions ? (original?.Members ?? selected).Where(id => w.Supports.Any(s => s.Id == id && s.Kind != SupportKind.Column) || w.Project.Joists.Any(j => j.Id == id)).ToImmutableArray() : [])
                { GroupEqualSpacing=type is AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions && groupSpacing.IsChecked==true,TextStyle=type is AnnotationKind.Note or AnnotationKind.GroupMark?original?.TextStyle:null,UseDesignationBars=type==AnnotationKind.GroupMark && original?.UseDesignationBars==true,UseNumericDepth=type==AnnotationKind.GroupMark && original?.UseNumericDepth==true,TextRotationDegrees = decimal.Parse(rotation.Text,CultureInfo.InvariantCulture),CloudArcSpan = Length.Parse(arcSpan.Text),
                  BridgingPlane = type is AnnotationKind.HorizontalBridging or AnnotationKind.CrossBridging or AnnotationKind.UpliftBridging ? (BridgingPlane)plane.SelectedItem : BridgingPlane.Unspecified,Division = division.Text.Trim() };
            if (original is null) w.AddAnnotation(item); else w.ReplaceAnnotation(item); changed();
        });
    }
}
public sealed class AnnotationManager : OperationDialog
{
    public AnnotationManager(ProjectWorkspace w,string plan,ImmutableArray<Guid> selected,Action changed) : base("Drawing annotations and bridging schedule",1100,620)
    {
        var grid = new DataGrid { IsReadOnly = true,AutoGenerateColumns = true,Height = 360,ItemsSource = w.Project.Annotations }; Fields.Children.Add(grid);
        void Reload() { changed(); grid.ItemsSource = w.Project.Annotations; }
        void AddButton(string title,Action action)
        {
            var button = new Button { Content = title,HorizontalAlignment = HorizontalAlignment.Left };
            button.Click += (_,_) => { try { Error.Text = ""; action(); } catch(Exception ex) when(MainWindow.IsUserError(ex)) { Error.Text = ex.Message; } }; Fields.Children.Add(button);
        }
        AddButton("Add live schedule…",() => new DrawingScheduleDialog(w,plan,null,Reload) {Owner=this}.ShowDialog());
        AddButton("Add leader note…",()=>new DetailMarkupDialog(w,plan,selected.ToArray(),null,AnnotationKind.LeaderNote,Reload) {Owner=this}.ShowDialog());
        AddButton("Detach selected detail links…",()=> {if(grid.SelectedItem is DrawingAnnotation a) new DetachMarkupDialog(w,a.Id,Reload) {Owner=this}.ShowDialog();});
        AddButton("Add annotation…",() => new AnnotationDialog(w,plan,selected,null,Reload) { Owner = this }.ShowDialog());
        AddButton("Edit selected…",() => { if (grid.SelectedItem is DrawingAnnotation a) { if(a.Kind==AnnotationKind.Note || a.IsLeaderPath) {var editor=new DrawingTextDialog(w.Project,a){Owner=this};if(editor.ShowDialog()==true && editor.Result is {} result){w.ReplaceAnnotation(result);Reload();}} else if(a.Kind==AnnotationKind.GroupMark) new DesignationBarDialog(w,a,Reload){Owner=this}.ShowDialog(); else if(a.Kind==AnnotationKind.PersonalizedOffset){var source=w.Project;var editor=new PersonalizedDimensionDialog(source,a){Owner=this};if(editor.ShowDialog()==true && editor.Result is {} result){w.ApplyDetailing(w.PreviewCanvasDetail(source,result));Reload();}} else if(a.Kind==AnnotationKind.ManualDeckLabel){var editor=new ManualDeckLabelDialog(w.Project,a.Plan,a.Start,a){Owner=this};if(editor.ShowDialog()==true && editor.Result is {} result){w.ReplaceAnnotation(result);Reload();}} else if(a.IsLinkedDimension)new LinkedDimensionDialog(w,a,Reload){Owner=this}.ShowDialog(); else if(a.IsDetailMarkup) new DetailMarkupDialog(w,a.Plan,selected.ToArray(),a,a.Kind,Reload) {Owner=this}.ShowDialog(); else if(a.Kind==AnnotationKind.GirderElevation) new GirderDiagramDialog(w,a.Members.Single(),a,Reload) {Owner=this}.ShowDialog(); else if(a.IsBridging) {var source=w.Project;var dialog=new BridgingCreationDialog(source,a,true){Owner=this};if(dialog.ShowDialog()==true && dialog.Result is {} row){w.ApplyDetailing(w.PreviewBridgingDrawing(source,row));Reload();}} else if(a.IsSchedule) new DrawingScheduleDialog(w,plan,a,Reload) {Owner=this}.ShowDialog(); else new AnnotationDialog(w,plan,selected,a,Reload) { Owner = this }.ShowDialog(); } });
        AddButton("Edit linked stations…",()=>{if(grid.SelectedItem is DrawingAnnotation {IsLinkedBridging:true} row)new LinkedBridgingDialog(w,row,Reload){Owner=this}.ShowDialog();});
        AddButton("Add linked bridging rows…",()=>new BridgingRowsDialog(w,selected,Reload) {Owner=this}.ShowDialog());
        AddButton("Copy selected with offset…",() => { if (grid.SelectedItem is DrawingAnnotation a) new AnnotationCopyDialog(w,a.Id,Reload) { Owner = this }.ShowDialog(); });
        AddButton("Delete selected",() => { if (grid.SelectedItem is DrawingAnnotation a) { w.RemoveAnnotation(a.Id); Reload(); } });
        Accept.Content = "Close"; Accept.Click += (_,_) => DialogResult = true;
    }
}
public sealed class LabelOffsetDialog : OperationDialog
{
    public LabelOffsetDialog(Action<PlanPoint> apply) : base("Move selected joist labels",500,330)
    {
        Message("Offsets are relative to each member's midpoint, in model inches. Positive X moves right; positive Y moves up. Zero resets the label.");
        var x = TextField("X offset","0\""); var y = TextField("Y offset","0\"");
        Accept.Click += (_,_) => Commit(() => apply(new(Length.Parse(x.Text),Length.Parse(y.Text))));
    }
}
public sealed class GridAttachmentDialog : OperationDialog
{
    public GridAttachmentDialog(ProjectWorkspace w,SupportElement support,Action changed) : base("Support grid attachment",620,640)
    {
        Message($"{support.Name}: selected endpoint follows an X/Y intersection plus exact offsets. Its attached joists then recalculate. An edit that would create unsupported/skew geometry is rejected as a whole.");
        var endpoint = Choice("Endpoint",support.Kind == SupportKind.Column ? new object[] { "Column point" } : new object[] { "Start","End" });
        var system = Choice("Reference system",w.ReferenceSystems.Cast<object>().ToArray()); system.DisplayMemberPath = nameof(ReferenceSystem.Name);
        var x = Choice("X axis",[]); var y = Choice("Y axis",[]); x.DisplayMemberPath = y.DisplayMemberPath = nameof(GridAxis.Name);
        var crossing=Choice("Intersection crossing (actual coordinates)",[]);
        void Crossings(){try{var points=x.SelectedItem is GridAxis ax && y.SelectedItem is GridAxis ay?GridGeometry.Intersections(ax,ay,false):[];crossing.ItemsSource=points.Select((p,i)=>$"{i+1}: X {p.X.ToArchitecturalExact()} / Y {p.Y.ToArchitecturalExact()}").ToArray();crossing.SelectedIndex=points.IsEmpty?-1:0;crossing.IsEnabled=points.Length>1;}catch(ArgumentException){crossing.ItemsSource=Array.Empty<string>();crossing.SelectedIndex=-1;}}
        x.SelectionChanged+=(_,_)=>Crossings();y.SelectionChanged+=(_,_)=>Crossings();
        void Populate() { var s = system.SelectedItem as ReferenceSystem; x.ItemsSource = s?.Axes.Where(a => a.Family == GridAxisFamily.X); y.ItemsSource = s?.Axes.Where(a => a.Family == GridAxisFamily.Y); x.SelectedIndex = y.SelectedIndex = 0; }
        system.SelectionChanged += (_,_) => Populate(); Populate();
        var ox = TextField("X offset from intersection","0\""); var oy = TextField("Y offset from intersection","0\"");
        var detach = new CheckBox { Content = "Detach selected endpoint; keep current coordinates",Margin = new Thickness(0,8,0,8) }; Fields.Children.Add(detach);
        void LoadEndpoint()
        {
            var current = endpoint.SelectedIndex == 0 ? support.StartGrid : support.EndGrid;
            detach.IsChecked = false;
            ox.Text = current?.Offset.X.ToArchitecturalExact() ?? "0\""; oy.Text = current?.Offset.Y.ToArchitecturalExact() ?? "0\"";
            if (current is null) return;
            system.SelectedItem = w.ReferenceSystems.Single(s => s.Id == current.ReferenceSystemId); Populate();
            x.SelectedItem = ((ReferenceSystem)system.SelectedItem).Axes.Single(a => a.Id == current.XAxisId);
            y.SelectedItem = ((ReferenceSystem)system.SelectedItem).Axes.Single(a => a.Id == current.YAxisId);
            Crossings();crossing.SelectedIndex=current.IntersectionIndex;
        }
        endpoint.SelectionChanged += (_,_) => LoadEndpoint(); LoadEndpoint();
        Accept.Click += (_,_) => Commit(() =>
        {
            GridAttachment? attachment = null;
            if (detach.IsChecked != true)
            {
                if (system.SelectedItem is not ReferenceSystem s || x.SelectedItem is not GridAxis ax || y.SelectedItem is not GridAxis ay) throw new ArgumentException("Select an X and Y axis.");
                if(crossing.SelectedIndex<0)throw new ArgumentException("Choose axes with an existing intersection and select its crossing.");
                attachment = new(s.Id,ax.Id,ay.Id,new(Length.Parse(ox.Text),Length.Parse(oy.Text))){IntersectionIndex=crossing.SelectedIndex};
            }
            w.AttachSupport(support.Id,endpoint.SelectedIndex == 0,attachment); changed();
        });
    }
}
public sealed class SteelSectionDialog : OperationDialog
{
    public SteelSectionDialog(ProjectWorkspace w,Guid? supportId,Action changed) : base("Steel section catalog",800,600)
    {
        Message("Descriptive section assignment from the imported reviewed catalog. Dimensions are shown for reference; no beam/girder capacity is checked.");
        var filter = TextField("Filter designation","");
        var grid = new DataGrid { IsReadOnly = true,AutoGenerateColumns = true,Height = 300 }; Fields.Children.Add(grid);
        void Populate() => grid.ItemsSource = w.Project.Catalog?.Shapes.Where(s => s.Designation.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)).ToArray();
        filter.TextChanged += (_,_) => Populate(); Populate();
        if (w.Project.Catalog is null) Message("Import reference data through Libraries → Engineering reference catalog first.");
        Accept.Content = supportId is null ? "Close" : "Assign selected section";
        Accept.Click += (_,_) => Commit(() => { if (supportId is { } id) { w.AssignSteelShape(id,grid.SelectedItem as SteelShape ?? throw new ArgumentException("Select a shape.")); changed(); } });
    }
}

public sealed class AnnotationCopyDialog : OperationDialog
{
    public AnnotationCopyDialog(ProjectWorkspace w,Guid id,Action changed) : base("Copy annotation",500,350)
    {
        Message("The copy retains its text, properties and member links. Linked dimensions/bars move their annotation line. Linked bridging copies move along their joists; a perpendicular translation is rejected.");
        var x = TextField("X offset","12\""); var y = TextField("Y offset","0\"");
        Accept.Click += (_,_) => Commit(() => { w.CopyAnnotation(id,new(Length.Parse(x.Text),Length.Parse(y.Text))); changed(); });
    }
}
public sealed class GridAlignmentDialog : OperationDialog
{
    private sealed record Row(Guid Id,string Name,string Family,string Start,string End);
    public GridAlignmentDialog(ProjectWorkspace w,Action changed) : base("Align grid ends or dimensions",900,670)
    {
        Message("Select rows to change and an explicit reference. Coordinates, dimension measurements and label offsets stay unchanged. Different systems or axis families cannot be mixed.");
        var mode = Choice("Align",["Axis ends","Dimension lines"]);
        var system = Choice("Reference system",w.ReferenceSystems.Cast<object>().ToArray()); system.DisplayMemberPath = nameof(ReferenceSystem.Name);
        var grid = new DataGrid { IsReadOnly = true,AutoGenerateColumns = true,Height = 230,SelectionMode = DataGridSelectionMode.Extended }; Fields.Children.Add(grid);
        var reference = Choice("Align to",[]); reference.DisplayMemberPath = nameof(Row.Name);
        var start = new CheckBox { Content = "Align start",IsChecked = true }; var end = new CheckBox { Content = "Align end",IsChecked = true };
        Fields.Children.Add(start); Fields.Children.Add(end);
        void Populate()
        {
            var s = system.SelectedItem as ReferenceSystem;
            var rows = s is null ? [] : mode.SelectedIndex == 0
                ? s.Axes.Select(a => new Row(a.Id,a.Name,a.Family.ToString(),a.Start.ToArchitecturalExact(),a.End.ToArchitecturalExact())).ToArray()
                : w.Project.GridDimensions.Where(d => d.ReferenceSystemId == s.Id).Select(d => new Row(d.Id,
                    s.Axes.Single(a => a.Id == d.FirstAxisId).Name+" – "+s.Axes.Single(a => a.Id == d.SecondAxisId).Name,
                    s.Axes.Single(a => a.Id == d.FirstAxisId).Family.ToString(),d.LineCoordinate.ToArchitecturalExact(),"")).ToArray();
            grid.ItemsSource = rows; reference.ItemsSource = rows; reference.SelectedIndex = rows.Length == 0 ? -1 : 0;
            start.IsEnabled = end.IsEnabled = mode.SelectedIndex == 0;
        }
        system.SelectionChanged += (_,_) => Populate(); mode.SelectionChanged += (_,_) => Populate(); Populate();
        Accept.Click += (_,_) => Commit(() =>
        {
            var target = reference.SelectedItem as Row ?? throw new ArgumentException("Select a reference row.");
            var ids = grid.SelectedItems.Cast<Row>().Select(r => r.Id);
            if (mode.SelectedIndex == 0) w.AlignGridEnds(((ReferenceSystem)system.SelectedItem).Id,ids,target.Id,start.IsChecked == true,end.IsChecked == true);
            else w.AlignGridDimensions(ids,target.Id);
            changed();
        });
    }
}
