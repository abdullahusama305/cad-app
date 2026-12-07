using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;

public sealed class DeckBundleDialog:OperationDialog
{
    public DeckZoneData? Result {get;private set;}
    public bool AddSheetsRequested {get;private set;}
    public DeckBundleDialog(ProjectSnapshot project,DrawingAnnotation zone,ImmutableArray<string> keys,DeckZoneData? pending=null):base("Deck bundle",520,650)
    {
        var data=pending??zone.DeckZone!;var sheets=DeckZones.Layout(data).Sheets.Where(s=>keys.Contains(s.Key)).ToArray();
        var initial=sheets.Select(s=>s.BundleNumber).Distinct().Count()==1?sheets[0].BundleNumber:data.DefaultBundleNumber;
        var values=DeckZoneInteractions.Properties(data,initial);
        var inherited=data.BundleAssignments.FirstOrDefault(g=>string.Equals(g.BundleNumber,initial,StringComparison.OrdinalIgnoreCase))?.Properties;
        var number=TextField("Bundle number",initial);var division=TextField("Division",values.Division);var product=TextField("Deck Type",values.Product);
        var show=new CheckBox{Content="Show gage in deck label",IsChecked=values.ShowGauge};Fields.Children.Add(show);var gauge=TextField("Gage (entered)",values.Gauge);
        var table=new DataGrid{IsReadOnly=true,AutoGenerateColumns=true,Height=180,ItemsSource=sheets.GroupBy(s=>s.CutLength).Select(g=>new{Mark=(project.DeckSchedule?.Pages??[]).SelectMany(p=>p.Bundles).FirstOrDefault(b=>b.SourceZoneId==zone.Id&&b.BundleNumber==initial&&b.Length==g.Key)?.Mark??"",Qty=g.Count(),TotalL=g.Key.ToArchitecturalExact()})};Fields.Children.Add(table);
        var supplier=TextField("Supplier",values.Supplier);Message(data.WeightPsf is {} weight?$"Weight: {sheets.Sum(s=>s.CutLength.Inches*data.SheetWidth.Inches/144m*weight):0.###} lb (entered sheet weight)":"Weight: unknown (no entered sheet weight).");
        Message("Blank supplier, type or division inherits this zone's values. Selected sheets move into this bundle; all other sheet quantities remain unchanged.");
        string? Override(string entered,string resolved,string? previous)=>Blank(entered) is not {} value?null:previous is null&&value==resolved?null:value;
        DeckZoneData Read()=>DeckZoneInteractions.Assign(data,keys,number.Text,show.IsChecked==true,gauge.Text,new(Override(supplier.Text,values.Supplier,inherited?.Supplier),Override(product.Text,values.Product,inherited?.Product),Override(division.Text,values.Division,inherited?.Division)));
        var add=new Button{Content="Add sheets",MinWidth=95};Buttons.Children.Insert(0,add);add.Click+=(_,_)=>Commit(()=>{Result=Read();AddSheetsRequested=true;});
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>Result=Read());
    }
    private static string? Blank(string value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
}

public sealed class DeckEdgeOffsetDialog:OperationDialog
{
    public Length Offset {get;private set;}
    public Length Step {get;private set;}
    public bool CreateDimension {get;private set;}
    public DeckEdgeOffsetDialog(Length offset,Length step):base("Zone offset",460,420)
    {
        var stepBox=TextField("Offset step",step.ToArchitecturalExact());var current=TextField("Current offset",offset.ToArchitecturalExact());current.IsReadOnly=true;
        var next=TextField("New offset",offset.ToArchitecturalExact());var dimension=Choice("Edge of deck creation",new object[]{"No","Yes"});
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{Offset=Length.Parse(next.Text);Step=Length.Parse(stepBox.Text);if(Step.Inches<=0)throw new ArgumentException("Offset step must be positive.");CreateDimension=dimension.SelectedIndex==1;});
    }
}
