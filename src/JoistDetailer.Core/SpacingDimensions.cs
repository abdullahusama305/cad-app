using System.Collections.Immutable;
namespace JoistDetailer.Core;

/// <summary>V13-intro@3:44: combine consecutive equal intervals between the same element type.</summary>
public static class SpacingDimensions
{
    public static ImmutableArray<DraftDimension> Geometry(ProjectSnapshot p,DrawingAnnotation a,(PlanPoint Start,PlanPoint End)[] pairs)
    {
        var layout=DimensionGeometry.Parallel(pairs,a.Start);var stations=layout.Stations;
        var (ux,uy)=DimensionGeometry.Unit(pairs[0].Start,pairs[0].End);var nx=uy;var ny=-ux;if(nx<0 || nx==0 && ny<0){nx=-nx;ny=-ny;}
        var types=a.Members.Select((id,i)=>(Station:JoistGeometry.Round(pairs[i].Start.X.Inches*nx+pairs[i].Start.Y.Inches*ny),Type:p.Supports.FirstOrDefault(s=>s.Id==id)?.Kind.ToString()??"Joist")).ToDictionary(x=>x.Station,x=>x.Type);
        var result=ImmutableArray.CreateBuilder<DraftDimension>();
        for(var i=0;i<stations.Length-1;)
        {
            var last=i+1;var gap=stations[last]-stations[i];var type=types[stations[i].Inches];
            if(a.GroupEqualSpacing && types[stations[last].Inches]==type)
                while(last+1<stations.Length && stations[last+1]-stations[last]==gap && types[stations[last+1].Inches]==type)last++;
            var prefs=a.DimensionPreferences;if(prefs is not null && last-i+1<prefs.EquidistantThreshold)last=i+1;
            result.Add(new(layout.At(stations[i]),layout.At(stations[last]),stations[last]-stations[i]){
                FirstOrigin=layout.Origin(stations[i]),SecondOrigin=layout.Origin(stations[last]),TextOverride=last-i>1?(prefs is null?$"{last-i} @ {gap.ToArchitecturalExact()}":(prefs.ShowQuantity?$"{last-i} @ ":"")+prefs.Format(gap)):null});
            i=last;
        }
        return result.ToImmutable();
    }
}
