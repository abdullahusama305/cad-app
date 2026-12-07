using System.Globalization;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class AutomaticMarkingDialog : DetailingOperationDialog
{
    public AutomaticMarkingDialog(ProjectWorkspace w,Action changed):base("Automatic re-marking after edits",780,780)
    {
        var policy=w.Project.AutomaticMarking??new();
        Message("Automatically maintain numbered joist, tie-joist and girder marks after property, note, support or linked-bridging changes. Unchanged members keep their labels; changed pieces can join an identical retained group. Issued labels remain protected. This is an optional project setting.");
        var enabled=Check("Automatically re-mark after edits",w.Project.AutomaticMarking is not null);
        var joist=TextField("Joist prefix",policy.JoistPrefix);var tie=TextField("Tie-joist prefix",policy.TiePrefix);var girder=TextField("Girder prefix",policy.GirderPrefix);
        var start=TextField("First allowed number",policy.StartNumber.ToString(CultureInfo.InvariantCulture));var continuous=Check("Use continuous numbering for joists and tie joists",policy.ContinuousTieNumbers);
        PreviewOperation(()=>w.PreviewAutomaticMarking(enabled.IsChecked==true?new(joist.Text.Trim(),tie.Text.Trim(),girder.Text.Trim(),int.Parse(start.Text,CultureInfo.InvariantCulture),continuous.IsChecked==true):null),p=>{w.ApplyDetailing(p);changed();});
    }
}
