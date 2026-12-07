using System.Windows;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private SupportElement SelectedBeam()
    {
        var id=GridPreview.SelectedObjectId??(SupportsGrid.SelectedItem as SupportDisplay)?.Id;
        return workspace.Supports.FirstOrDefault(s=>s.Id==id&&s.Kind is SupportKind.Beam or SupportKind.ConcreteWall)??throw new ArgumentException("Select one beam or concrete wall first.");
    }
    private void ConvertSelectedBeamToArc(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var beam=SelectedBeam();var dialog=new BeamToArcDialog(workspace.Project,beam,preferences.Positions==PositionCoordinates.ReferenceSystem?SelectedReferenceSystem?.Id:null){Owner=this};
        if(dialog.ShowDialog()!=true||dialog.Result is not {} result)return;
        var preview=workspace.PreviewCurvedSupport(result);
        if(MessageBox.Show(this,"Convert "+beam.Name+" to the entered arc?\n\nArc length: "+CurvedSupports.Length(result).ToArchitecturalExact()+"\nAttached joists follow their recorded stations; changed lengths can require re-marking. One Undo restores the complete edit.","Convert To Arc",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
        workspace.ApplyDetailing(preview);Refresh("Support converted to an arc; attached geometry updated.",selectedSupport:beam.Id);
    });
    private void ConvertSelectedBeamToLine(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var beam=SelectedBeam();if(beam.Curve is null)throw new ArgumentException("This support is already straight.");var result=CurvedSupports.ToLine(beam);var preview=workspace.PreviewCurvedSupport(result);
        if(MessageBox.Show(this,"Convert "+beam.Name+" to the straight chord between its retained ends?\n\nAttached joists follow their recorded stations; stations beyond the new chord length will reject the operation. One Undo restores the curve and attached geometry.","Convert To Line",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
        workspace.ApplyDetailing(preview);Refresh("Arched support converted to a straight chord.",selectedSupport:beam.Id);
    });
    internal void OpenCurvedBeamCreation(CircularArc curve,string plan,ColumnLink? startColumn=null,ColumnLink? endColumn=null)
    {
        TryAction(()=>
        {
            var name=Enumerable.Range(1,100000).Select(n=>"B"+n).First(n=>workspace.Supports.All(s=>s.PlanId!=plan||!string.Equals(s.Name,n,StringComparison.OrdinalIgnoreCase)));
            var beam=CurvedSupports.SetArc(new SupportElement(Guid.NewGuid(),plan,name,SupportKind.Beam,curve.Start,curve.End,"1",null,null,0),curve) with {StartColumn=startColumn,EndColumn=endColumn};
            var dialog=new BeamPropertiesDialog(workspace,beam,()=>Refresh("Arched beam created from entered curve geometry.",selectedSupport:beam.Id),isNew:true,coordinateReference:preferences.Positions==PositionCoordinates.ReferenceSystem?SelectedReferenceSystem?.Id:null){Owner=this};dialog.ShowDialog();
        });
    }
    internal void OpenCurvedWallCreation(CircularArc curve,string plan)
    {
        TryAction(()=>
        {
            var name=Enumerable.Range(1,100000).Select(n=>"W"+n).First(n=>workspace.Supports.All(s=>s.PlanId!=plan||!string.Equals(s.Name,n,StringComparison.OrdinalIgnoreCase)));
            var wall=CurvedSupports.SetArc(new SupportElement(Guid.NewGuid(),plan,name,SupportKind.ConcreteWall,curve.Start,curve.End,"1",null,new(8),0),curve);
            new WallPropertiesDialog(workspace,wall,()=>Refresh("Arched concrete wall created.",selectedSupport:wall.Id),isNew:true,coordinateReference:preferences.Positions==PositionCoordinates.ReferenceSystem?SelectedReferenceSystem?.Id:null){Owner=this}.ShowDialog();
        });
    }
}
