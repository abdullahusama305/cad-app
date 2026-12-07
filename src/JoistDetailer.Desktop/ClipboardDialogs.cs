using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public sealed class ClipboardPasteDialog:DetailingOperationDialog
{
    public ClipboardPasteDialog(ProjectWorkspace w,SelectionClipboardPacket packet,string plan,Action<DetailingPreview> changed):base("Paste drawing selection",780,680)
    {
        Message(packet.Summary);
        Message("Paste uses a new independent copy of all required references. Displacements are measured from the copied coordinates. Existing overlapping framing or conflicting library revisions must be resolved before applying.");
        var plans=DrawingPlans.Names(w.Project).Append(plan).Distinct().Cast<object>().ToArray();var destination=Choice("Destination plan",plans,Array.IndexOf(plans,plan));
        var dx=TextField("X displacement","0\"");var dy=TextField("Y displacement","0\"");
        RegisterName("ClipboardDeltaX",dx);RegisterName("ClipboardDeltaY",dy);
        PreviewOperation(()=>w.PreviewClipboardPaste(packet,(string)destination.SelectedItem,new(Length.Parse(dx.Text),Length.Parse(dy.Text))),p=>{w.ApplyDetailing(p);changed(p);});
    }
}
public sealed class ClipboardCutDialog:OperationDialog
{
    public ClipboardCutDialog(ClipboardCutPreview preview,Action apply):base("Cut drawing selection",680,440)
    {
        Message(preview.Deletion.Description);
        Message("Review the expanded count before cutting. Required bearings/grids and their dependent members are included so no links break. Cancel keeps the drawing and the clipboard unchanged. The clipboard must be written successfully before any drawing item is removed.");
        Accept.Content="Cut entire listed group";Accept.Click+=(_,_)=>Commit(apply);
    }
}
