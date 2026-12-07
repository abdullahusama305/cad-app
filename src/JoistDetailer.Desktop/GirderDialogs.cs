using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class GirderDetailDialog : DetailingOperationDialog
{
    private sealed record NoteChoice(NoteDefinition Note)
    { public override string ToString()=>$"{Note.Code} / {Note.Revision} — {Note.Description}"; }
    public GirderDetailDialog(ProjectWorkspace w,Guid id,Action changed) : base("Girder detailing",900,900)
    {
        var source=w.Project;var s=w.Supports.Single(s=>s.Id==id); var d=s.GirderDetail;
        Message($"{s.PlanId} / {s.Name} — reference span {GirderDetailing.Span(s).ToArchitecturalExact()}. Left means the support start; right means its end. Enter the engineer's recorded values. Blank loads remain unknown.");
        var drawn=TextField("Drawn Length % (blank = 100)",s.DrawnLengthPercent?.ToString(CultureInfo.InvariantCulture)??"");RegisterName("GirderDrawnLength",drawn);
        var designation=TextField("Girder designation",s.Section ?? "");
        var retain=OptionalText("Retain designation UNVERIFIED",s.DesignationEvidence?.Reason ?? ""); var depth=TextField("Recorded depth",d?.Depth.ToArchitecturalExact() ?? "");
        var left=d is null?new EndDraft():EndDraft.From(d.Left); var right=d is null?new EndDraft():EndDraft.From(d.Right);
        Heading("End values — left / start");var leftEditor=new EndDetailEditor {DataContext=left};var leftSection=new GirderEndSectionPanel(source,s,true,left,leftEditor);Fields.Children.Add(leftSection);Fields.Children.Add(leftEditor);
        Heading("End values — right / end");var rightEditor=new EndDetailEditor {DataContext=right};var rightSection=new GirderEndSectionPanel(source,s,false,right,rightEditor);Fields.Children.Add(rightSection);Fields.Children.Add(rightEditor);
        var panels=TextField("Panel points: one line per point — Tag | station from start | total kips (optional) | live kips (optional)",PanelText(d?.Panels ?? []));
        panels.AcceptsReturn=true; panels.Height=130; panels.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        var bearings=new Button {Content="Read attached joist bearing stations",HorizontalAlignment=HorizontalAlignment.Left}; Fields.Children.Add(bearings);
        bearings.Click+=(_,_)=> {try {var current=ReadPanels(panels.Text); panels.Text=PanelText(w.GirderPanelsFromJoists(id).Select(p=>current.FirstOrDefault(o=>o.Station==p.Station) ?? p)); Error.Text="";} catch(Exception ex) when(MainWindow.IsUserError(ex)) {Error.Text=ex.Message;} };
        Message("Reading bearings proposes station locations only. Existing values at matching stations are retained; new loads stay blank. Preview before applying. No panel capacities or structural reactions are calculated.");
        var notes=TextField("Assigned notes: one line per note — Code | Revision",string.Join("\n",(d?.Notes ?? []).Select(n=>n.Code+" | "+n.ContentRevision)));
        notes.AcceptsReturn=true; notes.Height=65; notes.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        var library=Choice("Available girder note revisions",w.NoteLibrary.Where(n=>n.Type is ProjectNoteType.GirderOnly or ProjectNoteType.JoistAndGirder).Select(n=>(object)new NoteChoice(n)).ToArray());
        var add=new Button {Content="Append selected note revision",HorizontalAlignment=HorizontalAlignment.Left}; Fields.Children.Add(add);
        add.Click+=(_,_)=> {if(library.SelectedItem is NoteChoice item) notes.Text+=(string.IsNullOrWhiteSpace(notes.Text)?"":"\n")+item.Note.Code+" | "+item.Note.Revision;};
        PreviewOperation(()=>{
            if(!w.IsCurrent(source))throw new InvalidOperationException("The drawing changed. Reopen girder details.");
            var l=leftSection.Read();var r=rightSection.Read();
            return w.PreviewGirderDetails(id,designation.Text,new(Length.Parse(depth.Text),l.Detail,r.Detail,ReadPanels(panels.Text),ReadNotes(notes.Text)){LeftSection=l.Assignment,RightSection=r.Assignment},retain.Check.IsChecked==true?retain.Box.Text:null,MemberDrawing.Parse(drawn.Text)??100);
        },p=> {w.ApplyDetailing(p); changed();});
    }
    private static string PanelText(IEnumerable<GirderPanelPoint> panels)=>string.Join("\n",panels.Select(p=>$"{p.Tag} | {p.Station.ToArchitecturalExact()} | {p.TotalKips?.ToString(CultureInfo.InvariantCulture)} | {p.LiveKips?.ToString(CultureInfo.InvariantCulture)}"));
    private static string[][] Lines(string text)=>text.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Select(l=>l.Split('|',StringSplitOptions.TrimEntries)).ToArray();
    internal static ImmutableArray<GirderPanelPoint> ReadPanels(string text)=>Lines(text).Select(c=>
    {
        if(c.Length is <2 or >4) throw new ArgumentException("Each panel line needs Tag | station | optional total kips | optional live kips.");
        decimal? Load(int index)=>index>=c.Length || c[index].Length==0?null:decimal.Parse(c[index],NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture);
        return new GirderPanelPoint(c[0],Length.Parse(c[1]),Load(2),Load(3));
    }).ToImmutableArray();
    private static ImmutableArray<PieceNote> ReadNotes(string text)=>Lines(text).Select(c=>c.Length==2?new PieceNote(c[0],c[1]):throw new ArgumentException("Each note line needs Code | Revision.")).ToImmutableArray();
}

public sealed class GirderMarkDialog : DetailingOperationDialog
{
    public GirderMarkDialog(ProjectWorkspace w,string plan,Guid[] selected,Action changed) : base("Mark / re-mark girders",900,650)
    {
        Message("Girders with identical recorded properties share a mark. Issued marks are reserved, unchanged issued girders keep their marks, and changed properties receive new marks. Joist and girder labels use one reserved namespace.");
        var scope=Choice("Scope",new object[] {"All detailed girders","Current plan","Selected detailed girders"},selected.Length>0?2:0);
        var prefix=TextField("Prefix","G"); var start=TextField("Starting number","1"); var reuse=Check("Regroup with matching retained girders",true);
        PreviewOperation(()=>
        {
            if(scope.SelectedIndex==2 && selected.Length==0) throw new ArgumentException("Select detailed girders in the drawing or girder table first.");
            var p=w.PreviewGirderMarks(new(prefix.Text.Trim(),int.Parse(start.Text,CultureInfo.InvariantCulture),scope.SelectedIndex==1?plan:null,scope.SelectedIndex==2?selected.ToImmutableArray():[],reuse.IsChecked==true));
            return new(p.Source,p.Result,$"{p.Changes.Length} girders reviewed; {p.Changes.Select(c=>c.After).Distinct().Count()} marks. Review each before / after label below.",[]);
        },p=> {w.ApplyDetailing(p); changed();});
    }
}
public sealed class GirderDiagramDialog : OperationDialog
{
    public GirderDiagramDialog(ProjectWorkspace w,Guid id,DrawingAnnotation? original,Action changed) : base("Girder reference diagram",650,430)
    {
        Message("Places a live span / depth rectangle with recorded panel stations. This is a reference diagram; it does not define chord or web fabrication geometry.");
        var x=TextField("Diagram left X",original?.Start.X.ToArchitecturalExact() ?? "0\""); var y=TextField("Diagram top Y",original?.Start.Y.ToArchitecturalExact() ?? "-10'");
        Accept.Click+=(_,_)=>Commit(()=> {var point=new PlanPoint(Length.Parse(x.Text),Length.Parse(y.Text)); if(original is null) w.AddGirderDiagram(id,point); else w.ReplaceAnnotation(original with {Start=point,End=point}); changed();});
    }
}
public sealed class GirderManager : OperationDialog
{
    private sealed record Row(Guid Id,string Plan,string Support,string Mark,string Designation,string Depth,int Panels,string Status);
    public GirderManager(ProjectWorkspace w,string plan,Action changed) : base("Girder detailing and marks",1050,700)
    {
        Message("Add girder support geometry using the Support tool, then enter its recorded details here. Legacy girders remain geometry only until you add details.");
        var grid=new DataGrid {IsReadOnly=true,AutoGenerateColumns=true,Height=330,SelectionMode=DataGridSelectionMode.Extended}; Fields.Children.Add(grid);
        grid.AutoGeneratingColumn+=(_,e)=> {if(e.PropertyName=="Id") e.Cancel=true;};
        void Reload() {changed(); grid.ItemsSource=w.Supports.Where(s=>s.Kind==SupportKind.JoistGirder).Select(s=>new Row(s.Id,s.PlanId,s.Name,s.GirderMark?.PieceMark ?? "",s.Section ?? "",s.GirderDetail?.Depth.ToArchitecturalExact() ?? "",s.GirderDetail?.Panels.Length ?? 0,s.GirderDetail is null?"Geometry only":GirderDetailing.NeedsRemark(w.Project,s)?"Needs marking":"Marked")).ToArray();}
        Guid Selected()=>grid.SelectedItem is Row r?r.Id:throw new ArgumentException("Choose a girder in the table.");
        void Button(string label,Action action) {var b=new Button {Content=label,HorizontalAlignment=HorizontalAlignment.Left}; b.Click+=(_,_)=> {try {Error.Text=""; action();} catch(Exception ex) when(MainWindow.IsUserError(ex)) {Error.Text=ex.Message;}}; Fields.Children.Add(b);}
        Button("Add / edit selected girder details…",()=>new GirderDetailDialog(w,Selected(),Reload) {Owner=this}.ShowDialog());
        Button("Assign named girder sections…",()=>new GirderSectionAssignmentDialog(w,grid.SelectedItems.Cast<Row>().Select(r=>r.Id).ToArray(),Reload){Owner=this}.ShowDialog());
        Button("Mark / re-mark girders…",()=>new GirderMarkDialog(w,plan,grid.SelectedItems.Cast<Row>().Select(r=>r.Id).ToArray(),Reload) {Owner=this}.ShowDialog());
        Button("Place selected girder reference diagram…",()=> {var id=Selected(); if(w.Supports.Single(s=>s.Id==id).GirderDetail is null) throw new ArgumentException("Add girder details first."); new GirderDiagramDialog(w,id,null,Reload) {Owner=this}.ShowDialog();});
        Button("Place a live girder schedule…",()=>new DrawingScheduleDialog(w,plan,null,Reload,AnnotationKind.GirderSchedule) {Owner=this}.ShowDialog());
        Accept.Content="Close"; Accept.Click+=(_,_)=>DialogResult=true; Reload();
    }
}
