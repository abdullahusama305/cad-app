using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class PlanManagerDialog : OperationDialog
{
    private sealed record Row(string Name,string Title,string Sheet,string Revision,string Elevation,int Joists,int Supports,string Scale);
    public PlanManagerDialog(ProjectWorkspace w,string? selected,Action<string?> changed) : base("Plans and drawing sheets",1000,700)
    {
        Message("Organize plans and their DWG sheets. Recorded elevation is header information only; it does not move geometry or calculate slope. Copying a plan also copies its linked grids independently.");
        var table=new DataGrid {IsReadOnly=true,AutoGenerateColumns=true,Height=280}; Fields.Children.Add(table);
        void Load(string? name)
        {
            table.ItemsSource=DrawingPlans.Names(w.Project).Select(n=> { var p=DrawingPlans.Find(w.Project,n); return new Row(n,p?.Title ?? "",p?.SheetNumber ?? "",p?.Revision ?? "",p?.Elevation?.ToArchitecturalExact() ?? "",w.Project.Joists.Count(j=>j.PlanId==n),w.Supports.Count(s=>s.PlanId==n),(p?.Settings(w.Settings) ?? w.Settings).DrawingScaleLabel); }).ToArray();
            table.SelectedItem=table.Items.Cast<Row>().FirstOrDefault(r=>r.Name==name) ?? table.Items.Cast<Row>().FirstOrDefault();
        }
        string Current()=> (table.SelectedItem as Row)?.Name ?? throw new ArgumentException("Select a plan.");
        void Updated(string? name) { changed(name); Load(name); }
        void Button(string text,Action action) { var b=new Button {Content=text,HorizontalAlignment=HorizontalAlignment.Left}; b.Click+=(_,_)=> {try {Error.Text=""; action();} catch(Exception ex) when(MainWindow.IsUserError(ex)) {Error.Text=ex.Message;} }; Fields.Children.Add(b); }
        Button("Add empty plan…",()=>new PlanSheetDialog(w,null,Updated) {Owner=this}.ShowDialog());
        Button("Sheet settings / recorded elevation…",()=>new PlanSheetDialog(w,Current(),Updated) {Owner=this}.ShowDialog());
        Button("Rename plan…",()=>new PlanOperationDialog(w,Current(),false,Updated) {Owner=this}.ShowDialog());
        Button("Copy complete plan…",()=>new PlanOperationDialog(w,Current(),true,Updated) {Owner=this}.ShowDialog());
        Button("Delete plan and contents…",()=>new DeletePlanDialog(w,Current(),()=>Updated(null)) {Owner=this}.ShowDialog());
        Accept.Content="Activate selected plan"; Accept.Click+=(_,_)=>Commit(()=>changed(Current())); Load(selected);
    }
}
public sealed class PlanSheetDialog : OperationDialog
{
    private sealed record Reference(Guid? Id,string Name) {public override string ToString()=>Name;}
    public PlanSheetDialog(ProjectWorkspace w,string? existing,Action<string?> changed) : base("Plan and sheet settings",660,780)
    {
        var p=existing is null?null:DrawingPlans.Find(w.Project,existing);
        Message("Blank scale/size uses project defaults. Sheet number must be unique when specified. Select the grids that belong on this plan's DWG.");
        var name=TextField("Plan name",existing ?? ""); name.IsReadOnly=existing is not null;
        var title=TextField("Drawing title",p?.Title ?? existing ?? ""); var sheet=TextField("Sheet number",p?.SheetNumber ?? ""); var revision=TextField("Drawing revision",p?.Revision ?? "");
        var elevation=TextField("Recorded elevation (optional)",p?.Elevation?.ToArchitecturalExact() ?? "");
        var scale=TextField("Scale denominator (blank = project default)",p?.ScaleDenominator?.ToString(CultureInfo.InvariantCulture) ?? "");
        var sizes=new object[] {"Project default"}.Concat(Enum.GetValues<SheetSize>().Cast<object>()).ToArray(); var size=Choice("Sheet size",sizes,p?.SheetSize is {} z?(int)z+1:0);
        var orientation=Choice("Orientation",new object[] {"Project default"}.Concat(Enum.GetValues<SheetOrientation>().Cast<object>()).ToArray(),p?.Orientation is {} o?(int)o+1:0);
        var refs=new[] {new Reference(null,"No grids")}.Concat(w.ReferenceSystems.Select(s=>new Reference(s.Id,s.Name))).ToArray(); var reference=Choice("DWG reference system",refs.Cast<object>().ToArray(),Math.Max(0,Array.FindIndex(refs,r=>r.Id==p?.ReferenceSystemId)));
        Accept.Click+=(_,_)=>Commit(()=> {w.SetPlan(new(p?.Id ?? Guid.NewGuid(),name.Text.Trim(),title.Text.Trim(),sheet.Text.Trim(),revision.Text.Trim()) {
            Elevation=string.IsNullOrWhiteSpace(elevation.Text)?null:Length.Parse(elevation.Text),ReferenceSystemId=(reference.SelectedItem as Reference)?.Id,
            ScaleDenominator=string.IsNullOrWhiteSpace(scale.Text)?null:int.Parse(scale.Text,CultureInfo.InvariantCulture),SheetSize=size.SelectedItem is SheetSize s?s:null,Orientation=orientation.SelectedItem is SheetOrientation o?o:null}); changed(name.Text.Trim());});
    }
}
public sealed class PlanOperationDialog : DetailingOperationDialog
{
    public PlanOperationDialog(ProjectWorkspace w,string source,bool copy,Action<string?> changed) : base(copy?"Copy complete plan":"Rename plan")
    {
        Message("Source: "+source); var name=TextField("New plan name",copy?source+" copy":source);
        PreviewOperation(()=>copy?w.PreviewCopyPlan(source,name.Text.Trim()):w.PreviewRenamePlan(source,name.Text.Trim()),p=> {w.ApplyDetailing(p); changed(name.Text.Trim());});
    }
}
public sealed class DeletePlanDialog : DetailingOperationDialog
{
    public DeletePlanDialog(ProjectWorkspace w,string plan,Action changed) : base("Delete plan and contents")
    {Message("Review the deletion before applying. Issued history and reference systems remain available; drafting Undo restores the plan."); PreviewOperation(()=>w.PreviewDeletePlan(plan),p=> {w.ApplyDetailing(p); changed();}); Accept.Content="Delete plan";}
}
public sealed class DeleteMembersDialog : DetailingOperationDialog
{
    public DeleteMembersDialog(ProjectWorkspace w,Guid[] ids,Action changed) : base("Delete selected members")
    {
        Message($"{ids.Length} selected objects. Linked supports/joists and member annotations can be removed together after preview. Free annotations and live schedules remain.");
        var dependencies=Check("Include dependent members and linked annotations");
        PreviewOperation(()=>w.PreviewDeleteMembers(ids,dependencies.IsChecked==true),p=> {w.ApplyDetailing(p); changed();}); Accept.Content="Delete reviewed objects";
    }
}
public sealed class DrawingScheduleDialog : OperationDialog
{
    public DrawingScheduleDialog(ProjectWorkspace w,string plan,DrawingAnnotation? original,Action changed,AnnotationKind initialKind=AnnotationKind.NoteSchedule) : base("Live drawing schedule",850,800)
    {
        Message("Schedules update from the current plan on every redraw/export. Notes retain assigned revisions; current typical notes are optional. Missing references are shown explicitly and block ordinary DWG handoff for that schedule.");
        var kinds=new[] {AnnotationKind.NoteSchedule,AnnotationKind.EndDetailSchedule,AnnotationKind.JoistSchedule,AnnotationKind.GirderSchedule};
        var kind=Choice("Schedule",kinds.Cast<object>().ToArray(),Math.Max(0,Array.IndexOf(kinds,original?.Kind ?? initialKind)));
        var planBox=Choice("Plan",DrawingPlans.Names(w.Project).Cast<object>().ToArray()); planBox.SelectedItem=original?.Plan ?? plan;
        var title=TextField("Heading",original?.Text ?? (initialKind==AnnotationKind.GirderSchedule?"GIRDER SCHEDULE":"JOIST NOTES")); var x=TextField("Top-left X",original?.Start.X.ToArchitecturalExact() ?? "95'"); var y=TextField("Top-left Y",original?.Start.Y.ToArchitecturalExact() ?? "40'");
        var width=TextField("Table width",original?.ScheduleWidth.ToArchitecturalExact() ?? "50'"); var height=TextField("Text height in model units",original?.ScheduleTextHeight.ToArchitecturalExact() ?? "6\"");
        var typical=new CheckBox {Content="Include current typical joist/girder notes when that member type is present",IsChecked=original?.IncludeTypicalNotes ?? true,Margin=new Thickness(0,5,0,8)}; Fields.Children.Add(typical);
        var preview=new Button {Content="Preview schedule rows",HorizontalAlignment=HorizontalAlignment.Left}; Fields.Children.Add(preview); var summary=Message("");
        var table=new DataGrid {IsReadOnly=true,AutoGenerateColumns=true,Height=160}; Fields.Children.Add(table);
        DrawingAnnotation Read()=>new(original?.Id ?? Guid.NewGuid(),planBox.SelectedItem as string ?? throw new ArgumentException("Choose a plan."),(AnnotationKind)kind.SelectedItem,new(Length.Parse(x.Text),Length.Parse(y.Text)),default,title.Text.Trim(),"",1,null,[]) {ScheduleWidth=Length.Parse(width.Text),ScheduleTextHeight=Length.Parse(height.Text),IncludeTypicalNotes=typical.IsChecked==true};
        preview.Click+=(_,_)=> {try {var a=Read(); var p=w.Project with {Annotations=original is null?w.Project.Annotations.Add(a):w.Project.Annotations.Replace(original,a)}; p.Validate(); var data=DrawingSchedules.Build(p,a); table.ItemsSource=data.Rows.Select(r=>new {Values=string.Join(" | ",r)}); summary.Text=string.Join(" | ",data.Headers)+"\n"+string.Join("\n",data.Warnings); Error.Text="";} catch(Exception ex) when(MainWindow.IsUserError(ex)) {Error.Text=ex.Message;} };
        Accept.Click+=(_,_)=>Commit(()=> {var a=Read(); if(original is null) w.AddAnnotation(a); else w.ReplaceAnnotation(a); changed();});
    }
}
