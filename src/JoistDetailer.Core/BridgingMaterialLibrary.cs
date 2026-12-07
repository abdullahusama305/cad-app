using System.Collections.Immutable;
namespace JoistDetailer.Core;

public sealed record BridgingMaterialDefinition(string Mark,string Material,string Description,Length StockLength,decimal ExtraPercent);
public sealed record BridgingMaterialLibrary(ImmutableArray<BridgingMaterialDefinition> Materials)
{
    public void Validate()
    {
        if(Materials.IsDefault || Materials.Length>2000)throw new ArgumentException("Initialize a bridging library with at most 2,000 materials.");var marks=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var item in Materials)
        {
            if(item is null)throw new ArgumentException("Bridging materials cannot be empty.");
            foreach(var value in new[]{item.Mark,item.Material,item.Description})if(string.IsNullOrWhiteSpace(value) || value!=value.Trim() || value.Length>250 || value.Any(char.IsControl))throw new ArgumentException("Material mark, name and description require 1–250 characters without surrounding whitespace or line breaks.");
            if(!marks.Add(item.Mark))throw new ArgumentException($"Bridging material mark {item.Mark} is duplicated.");
            if(item.StockLength.Inches<=0 || item.ExtraPercent is <0 or >100)throw new ArgumentException("Bridging stock length must be positive; extra percentage must be from 0 through 100.");
        }
    }
}
public static class BridgingMaterials
{
    public const string Source="Observed project material list, V07-intro 4:43–4:49. Length/extra are entered stock defaults, not material capacities or automatic joist selection.";
    public static BridgingMaterialLibrary ObservedDefaults {get;}=new([
        new("H2","L 1.25 x .109","L 1 1/4 x 0.109",new(300),4),new("H3","L 1.50 x .109","L 1 1/2 x 0.109",new(300),4),
        new("H4","L 1.75 x .143","L 1 3/4 x 0.143",new(300),4),new("H6","L 2.50 x .188","L 2 1/2 x 0.188",new(300),4),new("H5","L 2.00 x .125","L 2 x 0.125",new(300),4)]);
    public static BridgingMaterialLibrary For(ProjectSnapshot p)=>p.BridgingMaterialLibrary??ObservedDefaults;
    public static ImmutableArray<string> PlantMaterials=>ObservedDefaults.Materials.Select(m=>m.Material).Concat(ApprovedDesignations.Records.Where(r=>r.Category=="AISC L").Select(r=>r.Designation)).Distinct().ToImmutableArray();
    public static DrawingAnnotation Apply(DrawingAnnotation row,BridgingMaterialDefinition material)
    {
        new BridgingMaterialLibrary([material]).Validate();if(!row.IsBridging)throw new ArgumentException("Choose a bridging row.");
        return row with {Material=material.Description,BridgingDetail=(row.BridgingDetail??new()) with {MaterialLibraryMark=material.Mark,MaterialLibrarySection=material.Material,MaterialLength=material.StockLength,ExtraPercent=material.ExtraPercent}};
    }
}
