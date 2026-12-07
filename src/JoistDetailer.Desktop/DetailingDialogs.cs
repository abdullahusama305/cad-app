using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public class DetailingOperationDialog : OperationDialog
{
    public DetailingOperationDialog(string title,double width=780,double height=750) : base(title,width,height) { }
    protected CheckBox Check(string text,bool value=false)
    { var c=new CheckBox { Content=text,IsChecked=value,Margin=new Thickness(0,6,0,6) }; Fields.Children.Add(c); return c; }
    protected void PreviewOperation(Func<DetailingPreview> prepare,Action<DetailingPreview> apply)
    {
        DetailingPreview? pending=null;
        var preview=new Button { Content="Preview changes",HorizontalAlignment=HorizontalAlignment.Left };
        Fields.Children.Add(preview); var summary=Message("Preview to review the affected members before applying.");
        var rows=new DataGrid { IsReadOnly=true,AutoGenerateColumns=true,Height=170 }; Fields.Children.Add(rows);
        Accept.IsEnabled=false;
        void Invalidate() { pending=null; Accept.IsEnabled=false; summary.Text="Inputs changed. Preview again."; rows.ItemsSource=null; }
        Fields.AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((_,_)=>Invalidate()));
        Fields.AddHandler(CheckBox.CheckedEvent,new RoutedEventHandler((_,_)=>Invalidate()));
        Fields.AddHandler(CheckBox.UncheckedEvent,new RoutedEventHandler((_,_)=>Invalidate()));
        Fields.AddHandler(System.Windows.Controls.Primitives.Selector.SelectionChangedEvent,new SelectionChangedEventHandler((_,e)=> { if (e.OriginalSource is ComboBox or ListBox) Invalidate(); }));
        preview.Click+=(_,_)=>
        {
            try
            {
                pending=prepare(); summary.Text=pending.Description; Error.Text="";
                var before=pending.Source; var after=pending.Result;
                rows.ItemsSource=after.Joists.Where(j=>!before.Joists.Contains(j) || j.Placement is not null && PlacementOperations.Resolve(j.Placement,before.Supports,j.PlanId) != PlacementOperations.Resolve(j.Placement,after.Supports,j.PlanId)).Select(j=>new {
                    Item=j.PieceMark,Kind="Joist",Before=before.Joists.FirstOrDefault(o=>o.Id==j.Id)?.Definition.HorizontalOverallLength.ToArchitecturalExact() ?? "New",
                    After=j.Definition.HorizontalOverallLength.ToArchitecturalExact(),Detail=$"{j.Definition.LeftTemplate} / {j.Definition.RightTemplate}" })
                    .Concat(after.Supports.Where(s=>!before.Supports.Contains(s)).Select(s=>new {
                    Item=s.Name,Kind=s.Kind.ToString(),Before=before.Supports.FirstOrDefault(o=>o.Id==s.Id) is {} old?old.GirderMark?.PieceMark ?? "Existing":"New",After=s.GirderDetail is not null?GirderDetailing.Label(s):$"({s.Start.X.ToArchitecturalExact()}, {s.Start.Y.ToArchitecturalExact()})",Detail=s.GirderDetail is {} gd?$"{s.Section}; {gd.Panels.Length} panel points; OAL {GirderDetailing.Overall(s).ToArchitecturalExact()}":$"End ({s.End.X.ToArchitecturalExact()}, {s.End.Y.ToArchitecturalExact()})" }))
                    .Concat(before.Joists.Where(j=>!after.Joists.Any(a=>a.Id==j.Id)).Select(j=>new {Item=j.PieceMark,Kind="Joist",Before=j.PlanId,After="Removed",Detail=j.Definition.Designation}))
                    .Concat(before.Supports.Where(s=>!after.Supports.Any(a=>a.Id==s.Id)).Select(s=>new {Item=s.Name,Kind=s.Kind.ToString(),Before=s.PlanId,After="Removed",Detail=s.Section ?? ""}))
                    .Concat(before.Annotations.Where(a=>!after.Annotations.Any(x=>x.Id==a.Id)).Select(a=>new {Item=a.Text,Kind=a.Kind.ToString(),Before=a.Plan,After="Removed",Detail="Linked annotation"}))
                    .Concat(after.Annotations.Where(a=>!before.Annotations.Contains(a)).Select(a=>new {Item=a.Text,Kind=a.Kind.ToString(),Before=before.Annotations.Any(x=>x.Id==a.Id)?"Existing":"New",After=a.Plan,Detail=$"Qty {a.Quantity}; {a.Members.Length} linked members; {string.Join(", ",a.BridgingStations.Select(d=>d.ToArchitecturalExact()))}"})).ToArray();
                Accept.IsEnabled=true;
            }
            catch(Exception ex) when(MainWindow.IsUserError(ex)) { pending=null; Accept.IsEnabled=false; Error.Text=ex.Message; }
        };
        Accept.Click+=(_,_)=>Commit(()=>apply(pending ?? throw new ArgumentException("Preview the operation first.")));
    }
}
public sealed class ModelTransformDialog : DetailingOperationDialog
{
    public ModelTransformDialog(ProjectWorkspace w,Guid[] ids,Action<ImmutableArray<Guid>> changed) : base("Move / copy / offset members")
    {
        Message($"{ids.Length} selected objects. Copies keep recorded properties and receive temporary marks. Joists must remain on bearings; select both supports to copy an entire bay. Dimensions and annotations are not copied with the members.");
        var mode=Choice("Operation",["Move","Copy / repeated offset"]);
        var x=TextField("X translation / spacing","0\""); var y=TextField("Y translation / spacing","12\"");
        var count=TextField("Number of copies (move uses one)","1");
        var contained=Check("Include joists whose two bearing supports are selected",true);
        PreviewOperation(()=>w.PreviewModelTransform(ids,new(Length.Parse(x.Text),Length.Parse(y.Text)),mode.SelectedIndex==1,
            mode.SelectedIndex==0?1:int.Parse(count.Text,CultureInfo.InvariantCulture),contained.IsChecked==true),p=> { w.ApplyDetailing(p); changed(p.NewIds); });
    }
}
public sealed class BeamConversionDialog : DetailingOperationDialog
{
    public BeamConversionDialog(ProjectWorkspace w,SupportElement beam,Action<ImmutableArray<Guid>> changed) : base("Create joist run from beam geometry",800,820)
    {
        Message($"Source {beam.Name}. Select the start and end bearings explicitly. Joist properties are copied from a prototype; its reference length is recalculated. Beam section/capacity is not converted into a joist designation.");
        var first=Choice("Start bearing",w.Supports.Where(s=>s.PlanId==beam.PlanId && s.Id!=beam.Id).Cast<object>().ToArray()); first.DisplayMemberPath=nameof(SupportElement.Name);
        var second=Choice("End bearing",w.Supports.Where(s=>s.PlanId==beam.PlanId && s.Id!=beam.Id).Cast<object>().ToArray(),1); second.DisplayMemberPath=nameof(SupportElement.Name);
        var prototype=Choice("Joist property prototype",w.Project.Joists.Cast<object>().ToArray()); prototype.DisplayMemberPath=nameof(JoistInstance.PieceMark);
        var x=TextField("Initial X offset","0\""); var y=TextField("Initial Y offset","0\"");
        var sx=TextField("Repeat X spacing","0\""); var sy=TextField("Repeat Y spacing","48\""); var count=TextField("Quantity","1");
        var remove=Check("Remove source beam (only when no other objects depend on it)");
        PreviewOperation(()=>w.PreviewBeamToJoists(beam.Id,(first.SelectedItem as SupportElement ?? throw new ArgumentException("Choose start bearing.")).Id,
            (second.SelectedItem as SupportElement ?? throw new ArgumentException("Choose end bearing.")).Id,
            (prototype.SelectedItem as JoistInstance ?? throw new ArgumentException("Add a joist with the required recorded properties first.")).Definition,
            new(Length.Parse(x.Text),Length.Parse(y.Text)),new(Length.Parse(sx.Text),Length.Parse(sy.Text)),int.Parse(count.Text,CultureInfo.InvariantCulture),remove.IsChecked==true),
            p=> { w.ApplyDetailing(p); changed(p.NewIds); });
    }
}
public sealed class SmartSectionAssignmentDialog : DetailingOperationDialog
{
    public SmartSectionAssignmentDialog(ProjectWorkspace w,ImmutableArray<Guid> ids,Action changed) : base("Assign Smart Sections",740,800)
    {
        Message($"{ids.Length} selected joists. Conditions and support filters are defined by your project templates. Add or revise picture-based sections in Libraries → Smart Sections; manual templates use the end-detail table.");
        var filter=TextField("Search name / condition / description","");
        var support=Choice("Support filter",new object[] { "All" }.Concat(Enum.GetValues<SupportKind>().Cast<object>()).ToArray());
        var side=Choice("Assign to",["Both ends","Left / start","Right / end"]);
        var applicable=Check("Only show templates applicable to every selected end",true);
        var list=new ListBox { Height=135,DisplayMemberPath=nameof(EndDetailTemplate.Name) }; Fields.Children.Add(list);
        var detail=Message(""); var diagram=new SmartSectionSketch { Height=166,Margin=new Thickness(0,4,0,8) }; Fields.Children.Add(diagram);
        var follow=Check("Follow future revisions of this template (fixed revision is the default)");
        var leftFace=TextField("Left centerline-to-support-face distance along joist (face reference only)","");
        var rightFace=TextField("Right centerline-to-support-face distance along joist (face reference only)","");
        void Populate()
        {
            var prior=list.SelectedItem as EndDetailTemplate;
            list.ItemsSource=w.EndDetailLibrary.Where(t=>t.IsCurrent && (support.SelectedItem is not SupportKind k || t.ApplicableSupports.IsEmpty || t.ApplicableSupports.Contains(k))
                && $"{t.Name} {t.ConditionCode} {t.Description}".Contains(filter.Text,StringComparison.OrdinalIgnoreCase)
                && (applicable.IsChecked!=true || ids.All(id=> { var j=w.Project.Joists.Single(j=>j.Id==id); return (side.SelectedIndex==2 || EndDetailUpdates.Applicable(w.Project,j,t,true)) && (side.SelectedIndex==1 || EndDetailUpdates.Applicable(w.Project,j,t,false)); }))).ToArray();
            if (prior is not null && list.Items.Contains(prior)) list.SelectedItem=prior; else list.SelectedIndex=0;
        }
        list.SelectionChanged+=(_,_)=>
        {
            var t=list.SelectedItem as EndDetailTemplate; diagram.Condition=SmartSections.Conditions.FirstOrDefault(c=>c.Code==t?.ConditionCode);
            leftFace.IsEnabled=rightFace.IsEnabled=t is not null && SmartSections.NeedsFace(t);
            if(!leftFace.IsEnabled){leftFace.Text="";rightFace.Text="";}
            detail.Text=t is null?"No matching current template. Add one in the template table.":$"{t.ConditionCode} — {t.Description}\nRevision {t.Revision}; supports: {(t.ApplicableSupports.IsEmpty?"Any":string.Join(", ",t.ApplicableSupports))}\nExtension {t.Detail.TopExtension.ToArchitecturalExact()}; clearance {t.Detail.Clearance?.ToArchitecturalExact() ?? "unspecified"}; bearing depth {t.Detail.BearingDepth?.ToArchitecturalExact() ?? "unspecified"}. Schematic only; recorded values control.";
        };
        filter.TextChanged+=(_,_)=>Populate(); support.SelectionChanged+=(_,_)=>Populate(); side.SelectionChanged+=(_,_)=>Populate(); applicable.Checked+=(_,_)=>Populate(); applicable.Unchecked+=(_,_)=>Populate(); Populate();
        Length? Face(TextBox box)=>string.IsNullOrWhiteSpace(box.Text)?null:Length.Parse(box.Text);
        PreviewOperation(()=>w.PreviewEndAssignment(ids,(list.SelectedItem as EndDetailTemplate ?? throw new ArgumentException("Choose a template.")).Id,side.SelectedIndex!=2,side.SelectedIndex!=1,follow.IsChecked==true,side.SelectedIndex!=2?Face(leftFace):null,side.SelectedIndex!=1?Face(rightFace):null),p=> { w.ApplyDetailing(p); changed(); });
    }
}
internal sealed class EndConditionSketch : FrameworkElement
{
    private EndDetailTemplate? template;
    public EndDetailTemplate? Template { get=>template; set { template=value; InvalidateVisual(); } }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.WhiteSmoke,null,new Rect(0,0,ActualWidth,ActualHeight)); if(template is null) return;
        var pen=new Pen(Brushes.SteelBlue,3); var x=Math.Max(220,ActualWidth-70);
        dc.DrawLine(pen,new(30,24),new(x,24)); dc.DrawLine(pen,new(30,70),new(x-35,70));
        for(var n=0;n<5;n++) { var a=30+(x-65)*n/5; var b=30+(x-65)*(n+1)/5; dc.DrawLine(new Pen(Brushes.Gray,1),new(a,24),new(b,70)); }
        dc.DrawLine(pen,new(x-35,24),new(x-35,44)); dc.DrawLine(pen,new(x-35,44),new(x+12,44));
        dc.DrawRectangle(Brushes.LightGray,new Pen(Brushes.DimGray,1),new Rect(x-12,46,40,42));
    }
}
public sealed class MemberLabelDialog : DetailingOperationDialog
{
    public MemberLabelDialog(ProjectWorkspace w,Guid[] ids,Action changed) : base("Member labels and display",620,660)
    {
        var value=ids.Length==1 ? w.Project.Joists.FirstOrDefault(j=>j.Id==ids[0])?.Label ?? w.Supports.FirstOrDefault(s=>s.Id==ids[0])?.Label ?? MemberLabel.Defaults : MemberLabel.Defaults;
        if(ids.Length==1 && w.Project.Joists.FirstOrDefault(j=>j.Id==ids[0]) is { } joist)
        { value=joist.Label ?? MemberLabel.Defaults with { ShowSection=false }; value=value with { Offset=new(value.Offset.X+joist.LabelOffset.X,value.Offset.Y+joist.LabelOffset.Y) }; }
        Message($"Apply explicit label settings to {ids.Length} selected members. Width uses the recorded support section width (or wall thickness). Use Tools → Drag member labels to move labels on the drawing.");
        var mark=Check("Show piece mark / support name",value.ShowMark); var section=Check("Show designation / section",value.ShowSection); var width=Check("Show recorded width and support edges",value.ShowWidth);
        var anchor=Choice("Anchor",Enum.GetValues<LabelAnchor>().Cast<object>().ToArray(),(int)value.Anchor);
        var rotation=TextField("Rotation (degrees)",value.RotationDegrees.ToString(CultureInfo.InvariantCulture));
        var x=TextField("X offset",value.Offset.X.ToArchitecturalExact()); var y=TextField("Y offset",value.Offset.Y.ToArchitecturalExact());
        Accept.Click+=(_,_)=>Commit(()=> { w.SetMemberLabels(ids,new((LabelAnchor)anchor.SelectedItem,mark.IsChecked==true,section.IsChecked==true,width.IsChecked==true,decimal.Parse(rotation.Text,CultureInfo.InvariantCulture),new(Length.Parse(x.Text),Length.Parse(y.Text)))); changed(); });
    }
}
public sealed class ColumnAttachmentDialog : DetailingOperationDialog
{
    public ColumnAttachmentDialog(ProjectWorkspace w,SupportElement s,Action changed) : base("Support endpoint to column",640,500)
    {
        Message($"{s.Name}: the endpoint follows the selected column plus the exact offsets. This replaces any grid link for that endpoint. Attached joist lengths recalculate; invalid geometry rejects the whole edit.");
        var end=Choice("Endpoint",["Start","End"]); var column=Choice("Column",w.Supports.Where(c=>c.Kind==SupportKind.Column && c.PlanId==s.PlanId).Cast<object>().ToArray()); column.DisplayMemberPath=nameof(SupportElement.Name);
        var x=TextField("X offset","0\""); var y=TextField("Y offset","0\""); var detach=Check("Detach endpoint and keep current coordinates");
        void Load() { var link=end.SelectedIndex==0?s.StartColumn:s.EndColumn; detach.IsChecked=false; if(link is null) return; column.SelectedItem=w.Supports.Single(c=>c.Id==link.ColumnId); x.Text=link.Offset.X.ToArchitecturalExact(); y.Text=link.Offset.Y.ToArchitecturalExact(); }
        end.SelectionChanged+=(_,_)=>Load(); Load();
        Accept.Click+=(_,_)=>Commit(()=> { w.AttachSupportToColumn(s.Id,end.SelectedIndex==0,detach.IsChecked==true?null:new((column.SelectedItem as SupportElement ?? throw new ArgumentException("Choose a column.")).Id,new(Length.Parse(x.Text),Length.Parse(y.Text)))); changed(); });
    }
}
