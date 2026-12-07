using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed class ManualDeckLabelDialog:OperationDialog
{
    public DrawingAnnotation? Result {get;private set;}
    private sealed record BundleChoice(Guid? Id,string Name){public override string ToString()=>Name;}
    public ManualDeckLabelDialog(ProjectSnapshot p,string plan,PlanPoint at,DrawingAnnotation? original=null):base("Manual deck label",470,730)
    {
        var stored=original?.DeckLabel??new DeckLabelData("",new(120),1,"","");var d=DeckLabels.Resolve(p,stored);
        var bundles=new[]{new BundleChoice(null,"Manual entered label")}.Concat((p.DeckSchedule?.Pages??[]).SelectMany(page=>page.Bundles.Select(b=>new BundleChoice(b.Id,$"{page.Product} / {b.BundleNumber} / {b.Mark}")))).ToArray();
        var link=Choice("Bundle link (optional)",bundles.Cast<object>().ToArray());link.SelectedItem=bundles.FirstOrDefault(b=>b.Id==stored.BundleId)??bundles[0];
        var type=Choice("Deck type",(p.DeckSchedule?.Pages??[]).Select(page=>(object)page.Product).Distinct().ToArray());type.IsEditable=true;type.Text=d.DeckType;
        var length=TextField("Length",d.Length.ToArchitecturalExact());var qty=TextField("Quantity",d.Quantity.ToString(CultureInfo.InvariantCulture));var rotation=TextField("Rotation",(original?.TextRotationDegrees??0).ToString(CultureInfo.InvariantCulture));
        var bundle=TextField("Bundle number",d.BundleNumber);var mark=TextField("Mark",d.Mark);var abbreviation=Choice("Abbreviation",new object[]{"PCS","@"},d.UseAtAbbreviation?1:0);
        var show=new CheckBox {Content="Show gage",IsChecked=d.ShowGauge};Fields.Children.Add(show);var gauge=TextField("Gage (entered)",d.Gauge);var visible=new CheckBox{Content="Visible",IsChecked=d.Visible,IsEnabled=original is not null};Fields.Children.Add(visible);
        var height=TextField("Text height",(original?.DetailTextHeight??new Length(6)).ToArchitecturalExact());
        Message("Entered drafting label. Bundle links follow the list; labels do not add quantities to it. The displayed text arrangement is a rebuild policy.");
        void UpdateLink()
        {
            var id=((BundleChoice)link.SelectedItem).Id;var linked=id is not null;type.IsEnabled=length.IsEnabled=qty.IsEnabled=bundle.IsEnabled=mark.IsEnabled=!linked;
            if(id is {} value && DeckSchedules.FindBundle(p,value) is {} pair){type.Text=pair.Page.Product;length.Text=pair.Bundle.Length.ToArchitecturalExact();qty.Text=pair.Bundle.Quantity.ToString(CultureInfo.InvariantCulture);bundle.Text=pair.Bundle.BundleNumber;mark.Text=pair.Bundle.Mark;}
        }
        link.SelectionChanged+=(_,_)=>UpdateLink();UpdateLink();
        Accept.Click+=(_,_)=>Commit(()=>
        {
            var data=new DeckLabelData(type.Text.Trim(),Length.Parse(length.Text),int.Parse(qty.Text,CultureInfo.InvariantCulture),bundle.Text.Trim(),mark.Text.Trim()){BundleId=((BundleChoice)link.SelectedItem).Id,UseAtAbbreviation=abbreviation.SelectedIndex==1,ShowGauge=show.IsChecked==true,Gauge=gauge.Text.Trim(),Visible=visible.IsChecked==true};
            var a=original??new DrawingAnnotation(Guid.NewGuid(),plan,AnnotationKind.ManualDeckLabel,at,default,"","",1,null,[]);a=a with {DeckLabel=data,TextRotationDegrees=decimal.Parse(rotation.Text,CultureInfo.InvariantCulture),DetailTextHeight=Length.Parse(height.Text)};
            var old=p.Annotations.FirstOrDefault(x=>x.Id==a.Id);(p with {Annotations=old is null?p.Annotations.Add(a):p.Annotations.Replace(old,a)}).Validate();Result=a;
        });
    }
}
public partial class MainWindow
{
    private void StartManualDeckLabel(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginManualDeckLabel(PlaceManualDeckLabel);});
    private void PlaceManualDeckLabel(PlanPoint point)
    {
        var plan=CanvasPlanPicker.SelectedItem as string??"plan_1";var source=workspace.Project;var dialog=new ManualDeckLabelDialog(source,plan,point){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} item)TryAction(()=>{workspace.ApplyDetailing(workspace.PreviewCanvasDetail(source,item));Refresh("Manual deck label placed. Undo removes this label.");GridPreview.SelectDetail(item.Id);});
    }
    private void EditManualDeckLabel(DrawingAnnotation item)
    {
        var source=workspace.Project;var dialog=new ManualDeckLabelDialog(source,item.Plan,item.Start,item){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} result)TryAction(()=>{workspace.ApplyDetailing(workspace.PreviewCanvasDetail(source,result));Refresh("Manual deck label updated.");GridPreview.SelectDetail(item.Id);});
    }
}
public sealed partial class GridPreview
{
    private Action<PlanPoint>? deckLabelPick;
    public void BeginManualDeckLabel(Action<PlanPoint> picked)
    {if(annotationProject is null || modelPlan is null)throw new ArgumentException("Choose a drawing plan first.");CancelTransientInteraction();ClearSelection();deckLabelPick=picked;InteractionMode=GridViewportMode.ManualDeckLabel;Cursor=System.Windows.Input.Cursors.Cross;Report("Manual deck label: click its location. Esc cancels.");Focus();}
    private void PickManualDeckLabel(Point at)
    {var callback=deckLabelPick;var point=PickDrawingPoint(at);CancelTransientInteraction();callback?.Invoke(point);}
}
