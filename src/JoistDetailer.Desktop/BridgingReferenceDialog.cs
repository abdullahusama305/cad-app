using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class BridgingReferenceDialog : DetailingOperationDialog
{
    public BridgingReferenceDialog(ProjectWorkspace w,ImmutableArray<Guid> ids,Action changed,DrawingAnnotation? existing=null):base("Bridging reference layout — SJI 2020",820,880)
    {
        var reference=existing?.BridgingReference;
        Message("Creates horizontal rows on both chords for a uniform, level bay through 60 ft. Select coextensive parallel joists of one designation. Material capacity, uplift and erection conditions remain separate checks.");
        if(existing is not null)Message(BridgingReferences.Status(w.Project,existing)+". Applying replaces the entire saved run in one Undo step.");
        var joist=w.Project.Joists.FirstOrDefault(j=>ids.Contains(j.Id));
        Message($"Selected: {ids.Length} joists; {joist?.Definition.Designation}; bearing reference length {joist?.Definition.ReferenceLength.ToArchitecturalExact()}. Both-chord quantity is two straight pieces per adjacent bay per row.");
        var ry=TextField("Joist top-chord r_y about vertical axis (inches)",reference?.Inputs.TopChordRy.ToArchitecturalExact()??"");
        var source=TextField("Source of this chord property (manufacturer / document / revision)",reference?.Inputs.PropertySource??"");
        var basis=TextField("Confirm why the bearing reference length equals the SJI span",reference?.Inputs.SpanBasis??"");
        var level=Check("I confirm this is a level bay with the SJI span equal to the recorded reference length",reference?.Inputs.ConfirmLevel??false);
        var tag=TextField("Row tag prefix",existing is null?"BR":existing.Text.Split('-')[0]);
        var material=TextField("Material / specification (entered; no automatic capacity selection)",existing?.Material??"");
        Message("Reference: SJI 100-2020, Tables 5.5-1/2 and equations 5.5-2a/3, pp.51–54. This is a pinned edition. Equal spacing and the 60 ft layout boundary are rebuild policies.");
        PreviewOperation(()=>w.PreviewReferenceBridging(ids,new(Length.Parse(ry.Text),source.Text.Trim(),basis.Text.Trim(),level.IsChecked==true),tag.Text,material.Text,reference?.RunId),p=>{w.ApplyDetailing(p);changed();});
    }
}
public sealed class BridgingReferenceReviewDialog : OperationDialog
{
    public BridgingReferenceReviewDialog(ProjectWorkspace w,Action changed):base("Bridging reference runs",950,650)
    {
        Message(BridgingReferences.Scope+" Select a saved run to inspect its inputs and regenerate all its rows.");
        var grid=new DataGrid{IsReadOnly=true,AutoGenerateColumns=true,Height=360,SelectionMode=DataGridSelectionMode.Single};Fields.Children.Add(grid);
        void Reload()=>grid.ItemsSource=w.Project.Annotations.Where(a=>a.BridgingReference is not null).GroupBy(a=>a.BridgingReference!.RunId).Select(g=>new Run(g.Key,g.First().Plan,g.First().Text,g.Count(),g.First().BridgingReference!.Inputs.TopChordRy.ToArchitecturalExact(),BridgingReferences.Status(w.Project,g.First()))).ToArray();
        Reload();Accept.Content="Review / regenerate…";Cancel.Content="Close";
        Accept.Click+=(_,_)=>{
            if(grid.SelectedItem is not Run selected){Error.Text="Select a saved run first.";return;}
            var row=w.Project.Annotations.First(a=>a.BridgingReference?.RunId==selected.Id);
            new BridgingReferenceDialog(w,row.Members,()=>{changed();Reload();},row){Owner=this}.ShowDialog();
        };
    }
    private sealed record Run(Guid Id,string Plan,string FirstTag,int Rows,string ChordRy,string Status);
}
