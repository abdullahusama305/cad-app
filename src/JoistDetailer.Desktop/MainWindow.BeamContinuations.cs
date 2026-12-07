using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void EditBeamContinuation(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var beam=SelectedBeam();if(beam.Kind!=SupportKind.Beam || beam.Curve is not null)throw new ArgumentException("Select one straight beam.");
        new BeamContinuationDialog(workspace,beam,()=>Refresh("Beam attachment and connected geometry updated.",selectedSupport:beam.Id)){Owner=this}.ShowDialog();
    });
    private void UpdateBeamCantilevers(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var ids=workspace.Supports.Where(s=>s.Kind==SupportKind.Beam && GridPreview.SelectedObjectIds.Contains(s.Id)).Select(s=>s.Id).ToArray();
        if(ids.Length==0){var beam=SelectedBeam();if(beam.Kind!=SupportKind.Beam)throw new ArgumentException("Select beams to update their cantilevers.");ids=[beam.Id];}
        new BeamCantileverGroupDialog(workspace,ids,()=>Refresh("Selected beam cantilevers updated; adjoining ends follow.")){Owner=this}.ShowDialog();
    });
}
