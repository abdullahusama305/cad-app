using System.Collections.Immutable;
namespace JoistDetailer.Core;

/// <summary>V08@2:01/2:07 drawing interactions. Intersections of consecutive selected straight
/// elements define the captured perimeter. This does not imply structural member ownership.</summary>
public static class DeckZoneInteractions
{
    public static ImmutableArray<PlanPoint> Perimeter(IEnumerable<DimensionReferenceLine> selected)
    {
        var lines=selected.ToArray();
        if(lines.Length is <3 or >100||lines.Select(x=>x.Reference).Distinct().Count()!=lines.Length)
            throw new ArgumentException("Select 3–100 distinct perimeter elements in boundary order, then click the first again.");
        var points=lines.Select((line,i)=>GridGeometry.Intersection(lines[(i+lines.Length-1)%lines.Length].Start,lines[(i+lines.Length-1)%lines.Length].End,line.Start,line.End,false)
            ??throw new ArgumentException("Consecutive perimeter elements must intersect. Use node selection for split collinear edges.")).ToImmutableArray();
        // Layout validation remains authoritative; use valid temporary entered preferences only to check the boundary.
        DeckZones.ValidateData(new(points,0,new(36),new(){Supplier="Perimeter check",Product="Perimeter check"}));
        return points;
    }

    public static DeckZoneBundleValues Properties(DeckZoneData data,string bundleNumber)
    {
        var p=data.BundleAssignments.FirstOrDefault(x=>string.Equals(x.BundleNumber,bundleNumber,StringComparison.OrdinalIgnoreCase))?.Properties;
        var result=new DeckZoneBundleValues(p?.Supplier??data.Preferences.Supplier,p?.Product??data.Preferences.Product,p?.Division??data.Preferences.Division,p?.ShowGauge??data.ShowGauge,p?.Gauge??data.Gauge);
        foreach(var text in new[]{result.Supplier,result.Product,result.Division})if(string.IsNullOrWhiteSpace(text)||text.Length>200||text.Any(char.IsControl))throw new ArgumentException("Enter single-line supplier, deck type and division values for the bundle, or inherit the zone values.");
        if(result.Gauge.Length>100||result.Gauge.Any(char.IsControl)||result.ShowGauge&&string.IsNullOrWhiteSpace(result.Gauge))throw new ArgumentException("Enter a gage before displaying it in the bundle label.");
        return result;
    }

    public static DeckZoneData Assign(DeckZoneData data,IEnumerable<string> sheetKeys,string bundleNumber,bool showGauge,string gauge,DeckZoneBundleProperties? properties=null)
    {
        var layout=DeckZones.Layout(data);var keys=sheetKeys.ToHashSet();var number=bundleNumber.Trim();
        number=string.Equals(number,data.DefaultBundleNumber,StringComparison.OrdinalIgnoreCase)?data.DefaultBundleNumber:data.BundleAssignments.FirstOrDefault(g=>string.Equals(g.BundleNumber,number,StringComparison.OrdinalIgnoreCase))?.BundleNumber??number;
        if(keys.Count==0||keys.Except(layout.Sheets.Select(s=>s.Key)).Any())throw new ArgumentException("Select current deck sheets before assigning a bundle.");
        if(number.Length==0)throw new ArgumentException("Enter a bundle number.");
        var groups=data.BundleAssignments.Select(g=>g with {SheetKeys=g.SheetKeys.Where(k=>!keys.Contains(k)).ToImmutableArray()}).Where(g=>!g.SheetKeys.IsEmpty).ToList();
        var existing=groups.FindIndex(g=>string.Equals(g.BundleNumber,number,StringComparison.OrdinalIgnoreCase));
        var values=(properties??data.BundleAssignments.FirstOrDefault(g=>string.Equals(g.BundleNumber,number,StringComparison.OrdinalIgnoreCase))?.Properties??new()) with {ShowGauge=showGauge,Gauge=gauge.Trim()};
        if(existing<0)groups.Add(new(number,keys.Order(StringComparer.Ordinal).ToImmutableArray()){Properties=values});
        else groups[existing]=groups[existing] with {SheetKeys=groups[existing].SheetKeys.AddRange(keys.Order(StringComparer.Ordinal)),Properties=values};
        var result=data with {BundleAssignments=groups.ToImmutableArray()};
        _=DeckZones.Layout(result);return result;
    }

    public static bool Contains(DeckZoneSheet sheet,PlanPoint point)
    {
        var corners=sheet.Corners;var sign=Math.Sign(DeckZones.SignedArea(corners));
        return Enumerable.Range(0,corners.Length).All(i=>
            ((corners[(i+1)%corners.Length].X-corners[i].X).Inches*(point.Y-corners[i].Y).Inches-
             (corners[(i+1)%corners.Length].Y-corners[i].Y).Inches*(point.X-corners[i].X).Inches)*sign>=-.000001m);
    }

    public static ImmutableArray<string> InRectangle(DeckZoneData data,PlanPoint first,PlanPoint last,bool crossing)
    {
        var minX=decimal.Min(first.X.Inches,last.X.Inches);var maxX=decimal.Max(first.X.Inches,last.X.Inches);
        var minY=decimal.Min(first.Y.Inches,last.Y.Inches);var maxY=decimal.Max(first.Y.Inches,last.Y.Inches);
        bool Inside(PlanPoint p)=>p.X.Inches>=minX&&p.X.Inches<=maxX&&p.Y.Inches>=minY&&p.Y.Inches<=maxY;
        var box=new[]{new PlanPoint(new(minX),new(minY)),new(new(maxX),new(minY)),new(new(maxX),new(maxY)),new(new(minX),new(maxY))};
        return DeckZones.Layout(data).Sheets.Where(s=>crossing?
            s.Corners.Any(Inside)||box.Any(q=>Contains(s,q))||Enumerable.Range(0,4).Any(i=>Enumerable.Range(0,4).Any(j=>GridGeometry.Intersection(s.Corners[i],s.Corners[(i+1)%4],box[j],box[(j+1)%4]) is not null)):
            s.Corners.All(Inside)).Select(s=>s.Key).ToImmutableArray();
    }
}
