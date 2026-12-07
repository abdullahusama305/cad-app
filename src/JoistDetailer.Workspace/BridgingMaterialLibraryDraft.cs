using System.Collections.ObjectModel;
using System.Collections.Immutable;
using System.Globalization;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed class BridgingMaterialDraft
{
    public string Mark {get;set;}="";
    public string Material {get;set;}="";
    public string Description {get;set;}="";
    public string StockLength {get;set;}="25'-0\"";
    public string ExtraPercent {get;set;}="4";
    public static BridgingMaterialDraft From(BridgingMaterialDefinition m)=>new(){Mark=m.Mark,Material=m.Material,Description=m.Description,StockLength=m.StockLength.ToArchitecturalExact(),ExtraPercent=m.ExtraPercent.ToString(CultureInfo.InvariantCulture)};
    public BridgingMaterialDefinition ToDefinition()=>new(Mark.Trim(),Material.Trim(),Description.Trim(),Length.Parse(StockLength),decimal.Parse(ExtraPercent,CultureInfo.InvariantCulture));
}
public sealed class BridgingMaterialLibraryDraft
{
    public ObservableCollection<BridgingMaterialDraft> Materials {get;}=[];
    public static BridgingMaterialLibraryDraft From(ProjectSnapshot p)
    {var d=new BridgingMaterialLibraryDraft();foreach(var m in BridgingMaterials.For(p).Materials)d.Materials.Add(BridgingMaterialDraft.From(m));return d;}
    public BridgingMaterialDraft Add(string material)
    {
        var observed=BridgingMaterials.ObservedDefaults.Materials.FirstOrDefault(m=>m.Material==material);
        var row=observed is null?new BridgingMaterialDraft{Material=material,Description=material}:BridgingMaterialDraft.From(observed);
        var mark=observed?.Mark??"H";var next=mark;var i=1;while(Materials.Any(m=>m.Mark.Equals(next,StringComparison.OrdinalIgnoreCase)))next=mark+"-"+i++;
        row.Mark=next;Materials.Add(row);return row;
    }
    public BridgingMaterialLibrary ToLibrary()
    {var library=new BridgingMaterialLibrary(Materials.Select(m=>m.ToDefinition()).ToImmutableArray());library.Validate();return library;}
}
