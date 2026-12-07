using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed class DeckSymbolDialog:OperationDialog
{
    public DrawingAnnotation? Result{get;private set;}
    public DeckSymbolDialog(ProjectSnapshot p,DrawingAnnotation item):base(item.Kind==AnnotationKind.StartDeck?"Start Deck":"Edge of Deck",470,480)
    {
        var height=TextField("Text height",item.DetailTextHeight.ToArchitecturalExact());
        Func<DrawingAnnotation> read;
        if(item.StartDeck is {} start)
        {
            var orientation=Choice("Text orientation",new object[]{"Left - right","Bottom - top"},start.BottomToTop?1:0);var rotation=TextField("Rotation",start.RotationDegrees.ToString(CultureInfo.InvariantCulture));
            read=()=>item with {DetailTextHeight=Length.Parse(height.Text),StartDeck=new(orientation.SelectedIndex==1,decimal.Parse(rotation.Text,CultureInfo.InvariantCulture))};
        }
        else
        {
            var edge=item.EdgeOfDeck!;var linked=edge.ZoneEdge is not null;var length=TextField("Length",(linked?DeckDrafting.ZoneEdge(p,item).Length:edge.Length).ToArchitecturalExact());length.IsReadOnly=linked;var side=Choice("Side",new object[]{"Left","Right"},edge.Right?1:0);side.IsEnabled=!linked;var eos=new CheckBox{Content="Use EOS instead of EOD",IsChecked=edge.UseEos,Margin=new Thickness(0,6,0,6)};Fields.Children.Add(eos);var station=TextField(linked?"Position along zone edge (%)":"Position along member (%)",(edge.StationFraction*100).ToString(CultureInfo.InvariantCulture));Message(linked?"Length and outward side follow the deck zone's current edge extension. Edit that zone edge offset to change the dimension.":"Left/right follow the member's start-to-end direction. The entered dimension is measured normal to its centerline.");read=()=>item with {DetailTextHeight=Length.Parse(height.Text),EdgeOfDeck=edge with {Length=Length.Parse(length.Text),Right=side.SelectedIndex==1,UseEos=eos.IsChecked==true,StationFraction=decimal.Parse(station.Text,CultureInfo.InvariantCulture)/100}};
        }
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{var a=read();DeckDrafting.Validate(p,a);Result=a;});
    }
}
public sealed partial class GridPreview
{
    public void BeginDeckMemberPoint(Action<Guid,decimal> picked)=>BeginArcPoint(point=>
    {
        var at=Map(World(point));var supports=ModelSupports().Where(s=>s.Kind!=SupportKind.Column).Select(s=>(Id:s.Id,Distance:SupportScreenDistance(s,at),Start:s.Start,End:s.End,Curve:s.Curve));
        var joists=ModelJoists().Select(j=>{var ends=PlacementOperations.Resolve(j.Placement!,modelSupports,j.PlanId);return(Id:j.Id,Distance:DistanceToSegment(at,Map(World(ends.Start)),Map(World(ends.End))),Start:ends.Start,End:ends.End,Curve:(CircularArc?)null);});
        var hit=supports.Concat(joists).Where(x=>x.Distance<=12).OrderBy(x=>x.Distance).FirstOrDefault();if(hit.Id==Guid.Empty){Report("Choose a placed joist, girder, beam or wall.");BeginDeckMemberPoint(picked);return;}
        decimal fraction;if(hit.Curve is {} curve)fraction=curve.Fraction(point,true);else{var(x,y)=DimensionGeometry.Unit(hit.Start,hit.End);fraction=decimal.Clamp(((point.X-hit.Start.X).Inches*x+(point.Y-hit.Start.Y).Inches*y)/JoistGeometry.Distance(hit.Start,hit.End).Inches,0,1);}picked(hit.Id,fraction);
    },"Edge of Deck: click a member at the required station. Esc cancels.");
}
public partial class MainWindow
{
    private void EditDeckSymbol(DrawingAnnotation item)=>TryAction(()=>{var source=workspace.Project;var dialog=new DeckSymbolDialog(source,item){Owner=this};if(dialog.ShowDialog()!=true||dialog.Result is not {} result)return;if(!workspace.IsCurrent(source))throw new ArgumentException("The project changed; reopen the symbol.");if(source.Annotations.Any(a=>a.Id==item.Id))workspace.ReplaceAnnotation(result);else workspace.AddAnnotation(result);Refresh("Deck symbol saved.");});
    private void StartDeckSymbol(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginArcPoint(point=>EditDeckSymbol(DeckDrafting.CreateStart(CanvasPlanPicker.SelectedItem as string??"plan_1",point,new())),"Start Deck: click the symbol position. Esc cancels.");});
    private void StartEdgeOfDeck(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginDeckMemberPoint((id,fraction)=>EditDeckSymbol(DeckDrafting.CreateEdge(workspace.Project,CanvasPlanPicker.SelectedItem as string??"plan_1",id,new(new(12),StationFraction:fraction))));});
}
