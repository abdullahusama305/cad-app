using System.Collections.Immutable;
namespace JoistDetailer.Core;

public enum DeckSlopeOrientation {SheetLength,SheetWidth}
public sealed record DeckCreationPreferences
{
    public Length ZoneOffset {get;init;}
    public Length OffsetStep {get;init;}=new(1);
    public string Supplier {get;init;}="";
    public string Product {get;init;}="";
    public string Division {get;init;}="01";
    public Length SheetLengthRounding {get;init;}=new(1);
    public bool UseAtAbbreviation {get;init;}
    public DeckVentilation Ventilation {get;init;}
    public bool DomesticMaterial {get;init;}
    public bool UnderwritersLaboratories {get;init;}
    public bool FactoryMutual {get;init;}
    public Length EndLap {get;init;}=new(2);
    public Length? SlopeRise {get;init;}
    public Length? SlopeRun {get;init;}
    public DeckSlopeOrientation SlopeOrientation {get;init;}
    public void Validate(bool requireProduct=false)
    {
        foreach(var text in new[]{Supplier,Product,Division})if(text is null || text.Length>200 || text.Any(char.IsControl))throw new ArgumentException("Enter single-line deck supplier/product/division values of at most 200 characters.");
        if(requireProduct && (string.IsNullOrWhiteSpace(Supplier)||string.IsNullOrWhiteSpace(Product)||string.IsNullOrWhiteSpace(Division)))throw new ArgumentException("Enter the zone deck supplier, product and division.");
        if(decimal.Abs(ZoneOffset.Inches)>100000 || OffsetStep.Inches is <=0 or >100000 || SheetLengthRounding.Inches is <=0 or >100000 || EndLap.Inches is <0 or >100000 || !Enum.IsDefined(Ventilation)||!Enum.IsDefined(SlopeOrientation))throw new ArgumentException("Deck offset step and rounding must be positive; end lap must be nonnegative; use dimensions within 100,000 inches.");
        if((SlopeRise is null)!=(SlopeRun is null) || SlopeRun is {Inches:<=0 or >100000} || SlopeRise is {} r&&decimal.Abs(r.Inches)>100000)throw new ArgumentException("Enter both slope rise and a positive run within 100,000 inches, or leave both unknown/flat.");
    }
    public decimal SlopeFactor=>SlopeRise is {} rise && SlopeRun is {} run?JoistGeometry.Sqrt(1+rise.Inches/run.Inches*(rise.Inches/run.Inches)):1;
}
public sealed record DeckZoneBundleProperties(string? Supplier=null,string? Product=null,string? Division=null,bool? ShowGauge=null,string? Gauge=null);
public sealed record DeckZoneBundleValues(string Supplier,string Product,string Division,bool ShowGauge,string Gauge);
public sealed record DeckZoneBundleAssignment(string BundleNumber,ImmutableArray<string> SheetKeys)
{
    public DeckZoneBundleProperties? Properties {get;init;}
}
public sealed record DeckZoneData(ImmutableArray<PlanPoint> Boundary,decimal SheetDirectionDegrees,Length SheetWidth,DeckCreationPreferences Preferences)
{
    public int StartingNode {get;init;}
    public ImmutableArray<Length> EdgeOffsets {get;init;}=[];
    public ImmutableArray<Length> ForcedEndStations {get;init;}=[];
    public ImmutableArray<DeckZoneBundleAssignment> BundleAssignments {get;init;}=[];
    public Length? MaximumSheetLength {get;init;}
    public decimal? WeightPsf {get;init;}
    public string MarkPrefix {get;init;}="D";
    public string DefaultBundleNumber {get;init;}="1";
    public bool ShowGridLines {get;init;}=true;
    public bool ShowLabels {get;init;}=true;
    public bool ShowGauge {get;init;}
    public string Gauge {get;init;}="";
    // Creation provenance only. The captured perimeter remains independent of later member edits.
    public ImmutableArray<DrawingLineReference> BoundarySources {get;init;}=[];
}
public sealed record DeckZoneSheet(string Key,int Strip,int Segment,PlanPoint Start,PlanPoint End,Length ProjectedWidth,Length CutLength,ImmutableArray<PlanPoint> Corners,string BundleNumber);
public sealed record DeckZoneLayout(ImmutableArray<PlanPoint> Outline,ImmutableArray<DeckZoneSheet> Sheets)
{
    public ImmutableArray<DraftSegment> Edges {get;init;}=[];
    public decimal ProjectedAreaSquareFeet=>decimal.Abs(DeckZones.SignedArea(Outline))/144m;
}
/// <summary>Entered geometric takeoff, not a capacity check. Convex zones are covered by full-width strips; lengths round upward and internal joints include entered overlap.</summary>
public static class DeckZones
{
    public static decimal SignedArea(ImmutableArray<PlanPoint> points)=>points.Select((p,i)=>p.X.Inches*points[(i+1)%points.Length].Y.Inches-p.Y.Inches*points[(i+1)%points.Length].X.Inches).Sum()/2;
    public static void ValidateData(DeckZoneData data)
    {
        ArgumentNullException.ThrowIfNull(data);ArgumentNullException.ThrowIfNull(data.Preferences);data.Preferences.Validate(true);
        if(data.Boundary.IsDefault || data.Boundary.Length is <3 or >100 || data.Boundary.Distinct().Count()!=data.Boundary.Length || data.StartingNode<0 || data.StartingNode>=data.Boundary.Length)throw new ArgumentException("A deck zone needs 3–100 distinct perimeter nodes and a valid starting node.");
        if(data.SheetWidth.Inches is <=0 or >1000 || data.SheetDirectionDegrees is <-360 or >360 || data.MaximumSheetLength is {Inches:<=0 or >100000} || data.WeightPsf is <0 or >1000)throw new ArgumentException("Enter positive sheet width (up to 1,000 inches), an optional positive maximum length, and known weight or leave it blank.");
        if(data.EdgeOffsets.IsDefault || !data.EdgeOffsets.IsEmpty && data.EdgeOffsets.Length!=data.Boundary.Length || data.EdgeOffsets.Any(x=>decimal.Abs(x.Inches)>100000) || data.ForcedEndStations.IsDefault || data.ForcedEndStations.Distinct().Count()!=data.ForcedEndStations.Length || data.BundleAssignments.IsDefault)throw new ArgumentException("Enter one offset per boundary edge and distinct forced-end stations.");
        foreach(var s in new[]{data.MarkPrefix,data.DefaultBundleNumber})if(string.IsNullOrWhiteSpace(s)||s.Length>100||s.Any(char.IsControl))throw new ArgumentException("Enter a deck mark prefix and default bundle number.");
        if(data.DefaultBundleNumber!=data.DefaultBundleNumber.Trim()||data.BundleAssignments.Any(g=>g.BundleNumber is null||g.BundleNumber!=g.BundleNumber.Trim()))throw new ArgumentException("Remove leading or trailing spaces from deck bundle numbers.");
        if(data.Gauge is null||data.Gauge.Length>100||data.Gauge.Any(char.IsControl)||data.ShowGauge&&string.IsNullOrWhiteSpace(data.Gauge))throw new ArgumentException("Enter the gage to show in deck labels; it is not inferred from the product name.");
        if(data.BoundarySources.IsDefault||data.BoundarySources.Any(r=>r.ElementId==Guid.Empty||r.SegmentIndex<0))throw new ArgumentException("Invalid deck perimeter source provenance.");
        var area=SignedArea(data.Boundary);if(area==0)throw new ArgumentException("A deck zone must enclose area.");var sign=Math.Sign(area);
        for(var i=0;i<data.Boundary.Length;i++){var a=data.Boundary[i];var b=data.Boundary[(i+1)%data.Boundary.Length];var c=data.Boundary[(i+2)%data.Boundary.Length];var cross=(b.X.Inches-a.X.Inches)*(c.Y.Inches-b.Y.Inches)-(b.Y.Inches-a.Y.Inches)*(c.X.Inches-b.X.Inches);if(cross*sign<0||cross==0&&(b.X.Inches-a.X.Inches)*(c.X.Inches-b.X.Inches)+(b.Y.Inches-a.Y.Inches)*(c.Y.Inches-b.Y.Inches)<=0)throw new ArgumentException("Use a convex deck perimeter with forward collinear split nodes. Split a concave roof into separate zones.");}
        for(var i=0;i<data.Boundary.Length;i++)for(var j=i+2;j<data.Boundary.Length;j++)if((j+1)%data.Boundary.Length!=i&&GridGeometry.Intersection(data.Boundary[i],data.Boundary[(i+1)%data.Boundary.Length],data.Boundary[j],data.Boundary[(j+1)%data.Boundary.Length]) is not null)throw new ArgumentException("A deck zone perimeter cannot cross itself.");
        var keys=new HashSet<string>();var numbers=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var group in data.BundleAssignments){if(string.IsNullOrWhiteSpace(group.BundleNumber)||group.BundleNumber.Length>100||group.BundleNumber.Any(char.IsControl)||!numbers.Add(group.BundleNumber)||group.SheetKeys.IsDefaultOrEmpty||group.SheetKeys.Any(k=>string.IsNullOrWhiteSpace(k)||!keys.Add(k)))throw new ArgumentException("Bundle groups need unique numbers and nonoverlapping sheet selections.");_=DeckZoneInteractions.Properties(data,group.BundleNumber);}
    }
    public static DeckZoneLayout Layout(DeckZoneData data)
    {
        ValidateData(data);var p=data.Boundary;var sign=Math.Sign(SignedArea(p));var shifted=new (PlanPoint Start,PlanPoint End)[p.Length];
        for(var i=0;i<p.Length;i++)
        {
            var a=p[i];var b=p[(i+1)%p.Length];var(ux,uy)=DimensionGeometry.Unit(a,b);var d=(data.EdgeOffsets.IsEmpty?data.Preferences.ZoneOffset:data.EdgeOffsets[i]).Inches; // positive extends outward
            PlanPoint Shift(PlanPoint q)=>GridGeometry.Round(new(new(q.X.Inches+uy*d*sign),new(q.Y.Inches-ux*d*sign)));shifted[i]=(Shift(a),Shift(b));
        }
        var joins=Enumerable.Range(0,p.Length).Select(i=>{var a=shifted[(i+p.Length-1)%p.Length];var b=shifted[i];var cross=(a.End.X.Inches-a.Start.X.Inches)*(b.End.Y.Inches-b.Start.Y.Inches)-(a.End.Y.Inches-a.Start.Y.Inches)*(b.End.X.Inches-b.Start.X.Inches);return cross==0?(a.End==b.Start?new[]{b.Start}:new[]{a.End,b.Start}):new[]{GridGeometry.Intersection(a.Start,a.End,b.Start,b.End,false)??throw new ArgumentException("The entered deck edge offsets do not form a closed zone.")};}).ToArray();
        var outline=joins.SelectMany(x=>x).ToImmutableArray();
        for(var i=0;i<p.Length;i++){var a=joins[i][^1];var b=joins[(i+1)%p.Length][0];if((b.X.Inches-a.X.Inches)*(p[(i+1)%p.Length].X.Inches-p[i].X.Inches)+(b.Y.Inches-a.Y.Inches)*(p[(i+1)%p.Length].Y.Inches-p[i].Y.Inches)<=0)throw new ArgumentException("The entered edge offsets collapse or reverse the deck zone.");}
        if(SignedArea(outline)*sign<=0)throw new ArgumentException("The entered offsets collapse the deck zone.");
        for(var i=0;i<outline.Length;i++)for(var j=i+2;j<outline.Length;j++)if((j+1)%outline.Length!=i&&GridGeometry.Intersection(outline[i],outline[(i+1)%outline.Length],outline[j],outline[(j+1)%outline.Length]) is not null)throw new ArgumentException("The entered edge offsets make the perimeter cross itself. Reduce the offsets or split the zone.");
        var(u,v)=PlanTransform.Trig(data.SheetDirectionDegrees);var start=p[data.StartingNode];
        PlanPoint Local(PlanPoint q)=>new(new((q.X.Inches-start.X.Inches)*u+(q.Y.Inches-start.Y.Inches)*v),new(-(q.X.Inches-start.X.Inches)*v+(q.Y.Inches-start.Y.Inches)*u));
        PlanPoint World(decimal x,decimal y)=>GridGeometry.Round(new(new(start.X.Inches+u*x-v*y),new(start.Y.Inches+v*x+u*y)));
        var local=outline.Select(Local).ToImmutableArray();var factor=data.Preferences.SlopeFactor;var lengthFactor=data.Preferences.SlopeOrientation==DeckSlopeOrientation.SheetLength?factor:1;var widthFactor=data.Preferences.SlopeOrientation==DeckSlopeOrientation.SheetWidth?factor:1;
        var width=data.SheetWidth.Inches/widthFactor;var low=local.Min(q=>q.Y.Inches);var high=local.Max(q=>q.Y.Inches);var firstValue=decimal.Floor(low/width);var lastValue=decimal.Ceiling(high/width)-1;
        if(lastValue-firstValue+1>10000||firstValue<int.MinValue||lastValue>=int.MaxValue)throw new ArgumentException("Limit a zone to 10,000 sheets; split this zone or increase the entered sheet width.");var first=(int)firstValue;var last=(int)lastValue;
        var sheets=ImmutableArray.CreateBuilder<DeckZoneSheet>();var increment=data.Preferences.SheetLengthRounding.Inches;var overlap=data.Preferences.EndLap.Inches;
        var maximum=data.MaximumSheetLength is {} max?decimal.Floor(max.Inches/increment)*increment:100000m;
        if(maximum<=overlap || maximum<=0)throw new ArgumentException("Rounded maximum sheet length must exceed the entered end lap.");
        for(var strip=first;strip<=last;strip++)
        {
            var left=strip*width;var clipped=Clip(Clip(local,left,true),left+width,false);if(clipped.Length<3 || decimal.Abs(SignedArea(clipped))<.000001m)continue;
            var from=clipped.Min(q=>q.X.Inches);var to=clipped.Max(q=>q.X.Inches);var cuts=new[]{from}.Concat(data.ForcedEndStations.Select(x=>x.Inches).Where(x=>x>from && x<to).Order()).Append(to).ToArray();var segment=0;
            for(var interval=0;interval<cuts.Length-1;interval++)
            {
                var begin=cuts[interval]-(interval>0?overlap/2/lengthFactor:0);var finish=cuts[interval+1]+(interval<cuts.Length-2?overlap/2/lengthFactor:0);var remaining=(finish-begin)*lengthFactor;
                while(remaining>.000001m)
                {
                    var piece=decimal.Min(maximum,remaining);var cut=decimal.Ceiling(piece/increment)*increment;if(cut>100000)throw new ArgumentException("Generated sheet length exceeds 100,000 inches. Enter a smaller maximum sheet length.");
                    var end=begin+cut/lengthFactor;var key=strip+":"+segment;var bundle=data.BundleAssignments.FirstOrDefault(g=>g.SheetKeys.Contains(key))?.BundleNumber??data.DefaultBundleNumber;
                    if(string.Equals(bundle,data.DefaultBundleNumber,StringComparison.OrdinalIgnoreCase))bundle=data.DefaultBundleNumber;
                    sheets.Add(new(key,strip,segment++,World(begin,left),World(end,left),new(JoistGeometry.Round(width)),new(cut),[World(begin,left),World(end,left),World(end,left+width),World(begin,left+width)],bundle));
                    if(sheets.Count>10000)throw new ArgumentException("Limit a zone to 10,000 generated sheets.");
                    if(remaining<=maximum)break;begin+=(maximum-overlap)/lengthFactor;remaining=(finish-begin)*lengthFactor;
                }
            }
        }
        if(sheets.Count==0)throw new ArgumentException("No sheets fit the entered zone.");
        if(data.BundleAssignments.SelectMany(g=>g.SheetKeys).Except(sheets.Select(s=>s.Key)).Any())throw new ArgumentException("The zone geometry changed a selected sheet key. Clear or revise bundle sheet selections before regenerating.");
        return new(outline,sheets.ToImmutable()){Edges=Enumerable.Range(0,p.Length).Select(i=>new DraftSegment(joins[i][^1],joins[(i+1)%p.Length][0])).ToImmutableArray()};
    }
    private static ImmutableArray<PlanPoint> Clip(ImmutableArray<PlanPoint> polygon,decimal bound,bool above)
    {
        if(polygon.IsEmpty)return [];var result=ImmutableArray.CreateBuilder<PlanPoint>();var previous=polygon[^1];bool Inside(PlanPoint p)=>above?p.Y.Inches>=bound:p.Y.Inches<=bound;var previousInside=Inside(previous);
        foreach(var current in polygon){var inside=Inside(current);if(inside!=previousInside){var fraction=(bound-previous.Y.Inches)/(current.Y.Inches-previous.Y.Inches);result.Add(new(new(previous.X.Inches+(current.X.Inches-previous.X.Inches)*fraction),new(bound)));}if(inside)result.Add(current);previous=current;previousInside=inside;}return result.Distinct().ToImmutableArray();
    }
    public static DrawingAnnotation Create(string plan,string name,DeckZoneData data)
    {var layout=Layout(data);return new(Guid.NewGuid(),plan,AnnotationKind.DeckZone,layout.Outline[0],layout.Outline[1],name,"",1,null,[]){DeckZone=data};}
    public static DeckZoneData ForceEndAt(DeckZoneData data,PlanPoint referenceStart,PlanPoint referenceEnd,bool remove=false)
    {
        var layout=Layout(data);var(x,y)=DimensionGeometry.Unit(referenceStart,referenceEnd);var(u,v)=PlanTransform.Trig(data.SheetDirectionDegrees);
        if(decimal.Abs(x*u+y*v)>.00000001m)throw new ArgumentException("Choose a straight element perpendicular to the sheet direction.");
        var origin=data.Boundary[data.StartingNode];decimal Station(PlanPoint q)=>(q.X.Inches-origin.X.Inches)*u+(q.Y.Inches-origin.Y.Inches)*v;var station=new Length(JoistGeometry.Round(Station(referenceStart)));
        if(station.Inches<=layout.Outline.Min(Station)+.000001m||station.Inches>=layout.Outline.Max(Station)-.000001m)throw new ArgumentException("Choose an interior forced end within the zone's length.");
        var ends=data.ForcedEndStations.Where(s=>decimal.Abs(s.Inches-station.Inches)>.000001m).ToImmutableArray();return data with {ForcedEndStations=remove?ends:ends.Add(station).OrderBy(s=>s.Inches).ToImmutableArray()};
    }
    public static DeckZoneData Translate(DeckZoneData data,PlanPoint delta)=>data with {Boundary=data.Boundary.Select(p=>new PlanPoint(p.X+delta.X,p.Y+delta.Y)).ToImmutableArray()};
    public static DeckZoneData Transform(DeckZoneData data,OrthogonalTransform transform)=>data with {Boundary=data.Boundary.Select(transform.Point).ToImmutableArray(),SheetDirectionDegrees=transform.Angle(data.SheetDirectionDegrees),BundleAssignments=transform.Operation is AssemblyTransform.MirrorHorizontal or AssemblyTransform.MirrorVertical?data.BundleAssignments.Select(g=>g with {SheetKeys=g.SheetKeys.Select(k=>{var parts=k.Split(':');return (-int.Parse(parts[0],System.Globalization.CultureInfo.InvariantCulture)-1)+":"+parts[1];}).ToImmutableArray()}).ToImmutableArray():data.BundleAssignments};
    public static void Validate(ProjectSnapshot p,DrawingAnnotation item)
    {
        var data=item.DeckZone??throw new ArgumentException("A deck zone needs its entered perimeter and sheet settings.");if(!item.Members.IsEmpty||item.DetailAnchors.IsDefault||!item.DetailAnchors.IsEmpty||!item.DimensionLineReferences.IsEmpty||item.Quantity!=1||item.WeightPounds is not null||item.DetailTextHeight.Inches is <1 or >120||item.DeckLabel is not null||item.StartDeck is not null||item.EdgeOfDeck is not null||!item.DraftIntermediatePoints.IsEmpty||!item.BridgingStations.IsEmpty)throw new ArgumentException("Deck zones derive sheet quantities from their perimeter; no structural load or member links are inferred. Use 1–120 inch label text.");
        var layout=Layout(data);var expected=layout.Sheets.GroupBy(s=>(s.BundleNumber,s.CutLength)).ToDictionary(g=>g.Key,g=>g.Count());var actual=(p.DeckSchedule?.Pages??[]).SelectMany(page=>page.Bundles.Where(b=>b.SourceZoneId==item.Id).Select(b=>(Page:page,Bundle:b))).ToArray();
        bool Same(string a,string b)=>string.Equals(a.Trim(),b.Trim(),StringComparison.OrdinalIgnoreCase);
        if(actual.Length!=expected.Count || actual.Select(x=>(x.Bundle.BundleNumber,x.Bundle.Length)).Distinct().Count()!=actual.Length || actual.Any(x=>{var values=DeckZoneInteractions.Properties(data,x.Bundle.BundleNumber);return !expected.TryGetValue((x.Bundle.BundleNumber,x.Bundle.Length),out var count)||count!=x.Bundle.Quantity||!Same(x.Page.Product,values.Product)||!Same(x.Page.Supplier,values.Supplier)||!Same(x.Page.Division,values.Division)||x.Page.Width!=data.SheetWidth||x.Page.WeightPsf!=data.WeightPsf||x.Page.Ventilation!=data.Preferences.Ventilation||x.Page.DomesticMaterial!=data.Preferences.DomesticMaterial||x.Page.UnderwritersLaboratories!=data.Preferences.UnderwritersLaboratories||x.Page.FactoryMutual!=data.Preferences.FactoryMutual;}))throw new ArgumentException("Deck zone sheets and generated schedule rows disagree. Apply the zone through its takeoff preview to regenerate its own bundles.");
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation item)
    {
        var data=item.DeckZone??throw new ArgumentException("Missing deck zone geometry.");var layout=Layout(data);var lines=ImmutableArray.CreateBuilder<DraftSegment>();for(var i=0;i<layout.Outline.Length;i++)lines.Add(new(layout.Outline[i],layout.Outline[(i+1)%layout.Outline.Length]));
        if(data.ShowGridLines)foreach(var sheet in layout.Sheets)for(var i=0;i<4;i++)lines.Add(new(sheet.Corners[i],sheet.Corners[(i+1)%4]){StyleLayer="DECK_RIBS"});
        var labels=ImmutableArray.CreateBuilder<DraftLabel>();if(data.ShowLabels)foreach(var group in layout.Sheets.GroupBy(s=>(s.BundleNumber,s.CutLength))){var sheet=group.First();var row=(p.DeckSchedule?.Pages??[]).SelectMany(page=>page.Bundles).FirstOrDefault(b=>b.SourceZoneId==item.Id && b.BundleNumber==group.Key.BundleNumber && b.Length==group.Key.CutLength);var values=DeckZoneInteractions.Properties(data,group.Key.BundleNumber);labels.Add(new(new((sheet.Start.X+sheet.End.X)*.5m,(sheet.Start.Y+sheet.End.Y)*.5m),$"{group.Count()} {(data.Preferences.UseAtAbbreviation?"@":"PCS")} {group.Key.CutLength.ToArchitecturalExact()} / {row?.Mark??group.Key.BundleNumber}"+(values.ShowGauge?" / "+values.Gauge+" GA":"")){TextHeight=item.DetailTextHeight,RotationDegrees=data.SheetDirectionDegrees,Style=new(){Height=item.DetailTextHeight,Layer="DECK"}});}
        return new(lines.Distinct().ToImmutableArray(),labels.ToImmutable(),[]);
    }
}
