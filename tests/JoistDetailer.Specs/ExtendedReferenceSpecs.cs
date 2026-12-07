using System.Collections.Immutable;
using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class ExtendedReferenceSpecs
{
    private static EngineeringCatalog C=>BuiltInReferenceCatalog.Sji2020ExtendedAsd;
    private static JoistDefinition D(string designation="24KCS3",decimal span=480,decimal total=300,decimal live=100)=>
        new(designation,new(span),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[])
        {Loads=new(total,live),TableInputs=new(new(0),true,360,"Synthetic published table span; level simply supported uniform service load only")};
    internal static void Run(Action<string,Action> test)
    {
        test("extended SJI catalog retains legacy fingerprint inputs and adds sourced KCS DLH records",()=>
        {
            C.Validate();Equal(3,C.SchemaVersion);Equal(7364,C.Rows.Length);Equal(40,C.KcsRows!.Value.Length);Equal(78,C.DlhRules!.Value.Length);
            Equal(78,C.Rows.Where(r=>r.Series=="DLH").Select(r=>r.Designation).Distinct().Count());Equal(64,C.SourceSha256!.Length);
            var old=BuiltInReferenceCatalog.Sji2020Asd;Equal(6158,old.Rows.Length);Equal(2,old.SchemaVersion);Equal(true,old.KcsRows is null && old.DlhRules is null);
            var json=JsonSerializer.Serialize(old);Equal(false,json.Contains("KcsRows") || json.Contains("DlhRules") || json.Contains("NextPublishedSpan"));
        });
        test("KCS published moment shear inertia and bridging metadata preserve units",()=>
        {
            var r=C.KcsRows!.Value.Single(x=>x.Designation=="24KCS3");Equal(720m,r.MomentCapacityKipInches);Equal(7200m,r.ShearCapacityPounds);
            Equal(301m,r.GrossInertiaIn4);Equal(12.5m,r.ApproximateWeightPlf);Equal(new Length(528),r.ErectionBridgeAfter);Equal(9,r.BridgingSection);
            var e=SjiReferenceChecks.Evaluate(D(),C);Equal(DesignationStatus.Valid,e.Check.Status);Equal(720m,e.Kcs!.MomentDemandKipInches);Equal(6000m,e.Kcs.ShearDemandPounds);Equal(300m,e.Capacity!.TotalCapacityPlf);
            Equal(1.15m,e.Kcs.ShearDeflectionFactor);Equal(true,e.Kcs.SpanAssumption.Contains("Full entered"));
        });
        test("KCS moment shear and 550 plf boundaries fail independently above the published limits",()=>
        {
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(D(total:300.001m),C).Check.Status);
            var shear=D("10KCS1",120,400,0);Equal(DesignationStatus.Valid,SjiReferenceChecks.Evaluate(shear,C).Check.Status);
            Equal(2000m,SjiReferenceChecks.Evaluate(shear,C).Kcs!.ShearDemandPounds);Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(shear with {Loads=new(400.001m,0)},C).Check.Status);
            var cap=D("30KCS5",120,550,0);Equal(DesignationStatus.Valid,SjiReferenceChecks.Evaluate(cap,C).Check.Status);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(cap with {Loads=new(550.001m,0)},C).Check.Status);
        });
        test("KCS live deflection uses published gross inertia with 15 percent shear adjustment",()=>
        {
            var d=D(total:300,live:0);var e=SjiReferenceChecks.Evaluate(d,C);var ll=e.AllowedLivePlf!.Value;
            var boundary=SjiReferenceChecks.Evaluate(d with {Loads=new(300,ll)},C);Equal(DesignationStatus.Valid,boundary.Check.Status);
            Near(480m/360m,boundary.Kcs!.LiveDeflectionInches,.00000000000000000001m);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(d with {Loads=new(300,ll+.001m)},C).Check.Status);
            Near(ll*.75m,SjiReferenceChecks.Evaluate(d with {TableInputs=d.TableInputs! with {LiveDeflectionRatio=480}},C).AllowedLivePlf!.Value,.00000000000000000001m);
        });
        test("KCS self weight and actual span edits cannot reuse a favorable old capacity",()=>
        {
            var d=D(total:287.5m) with {TableInputs=D().TableInputs! with {TotalIncludesSelfWeight=false}};
            Equal(300m,SjiReferenceChecks.Evaluate(d,C).CheckedTotalPlf);Equal(DesignationStatus.Valid,SjiReferenceChecks.Evaluate(d,C).Check.Status);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(d with {Loads=new(287.501m,100)},C).Check.Status);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(D() with {TableInputs=D().TableInputs! with {SpanAdjustment=new(1)}},C).Check.Status);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(D("10KCS1",240.001m,1,0),C).Check.Status);
            Equal(DesignationStatus.Valid,SjiReferenceChecks.Evaluate(D("10KCS1",240,1,0),C).Check.Status);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(D("30KCS5",720.001m,1,0),C).Check.Status);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(D("30KCS5",119.999m,1,0),C).Check.Status);
        });
        test("DLH printed examples preserve total and L360 loads including final 240 ft column",()=>
        {
            var a=C.Rows.Single(r=>r.Designation=="52DLH10" && r.Span.Inches==1080);Equal(298m,a.TotalCapacityPlf);Equal(171m,a.LiveCapacityPlf);Equal(25m,a.ApproximateWeightPlf);Equal("SJI 2020 ASD p.157",a.SourcePage);
            var last=C.Rows.Single(r=>r.Designation=="120DLH25" && r.Span.Inches==2880);Equal(628m,last.TotalCapacityPlf);Equal(302m,last.LiveCapacityPlf);Equal<Length?>(null,last.NextPublishedSpan);
            Equal(DesignationStatus.Valid,SjiReferenceChecks.Evaluate(D("52DLH10",1080,298,171),C).Check.Status);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(D("52DLH10",1080,298.001m,171),C).Check.Status);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(D("120DLH25",2880.001m,1,0),C).Check.Status);
        });
        test("DLH interpolation uses adjacent three and five foot columns and rejects a removed cell",()=>
        {
            var e=SjiReferenceChecks.Evaluate(D("80DLH15",1362,454,308.5m),C);Equal(true,e.Interpolated);Equal(454m,e.Capacity!.TotalCapacityPlf);Equal(308.5m,e.Capacity.LiveCapacityPlf);Equal(DesignationStatus.Valid,e.Check.Status);
            var five=SjiReferenceChecks.Evaluate(D("120DLH25",2850,1,0),C);Equal(true,five.Interpolated);
            var lo=C.Rows.Single(r=>r.Designation=="120DLH25" && r.Span.Inches==2820);var hi=C.Rows.Single(r=>r.Designation=="120DLH25" && r.Span.Inches==2880);
            Equal((lo.TotalCapacityPlf+hi.TotalCapacityPlf)/2m,five.Capacity!.TotalCapacityPlf);
            var gap=C with {Rows=C.Rows.Where(r=>r.Designation!="80DLH15" || r.Span.Inches!=1380).ToImmutableArray()};gap.Validate();
            Equal(DesignationStatus.Unsupported,SjiReferenceChecks.Evaluate(D("80DLH15",1362,1,0),gap).Check.Status);
        });
        test("DLH short-span maximum and safe-load pounds are converted without conflating units",()=>
        {
            var maximum=SjiReferenceChecks.Evaluate(D("52DLH10",720,432,200),C);Equal(true,maximum.ShortSpanCalculated);Equal(432m,maximum.Capacity!.TotalCapacityPlf);
            var safe=SjiReferenceChecks.Evaluate(D("52DLH10",960,335,200),C);Equal(335m,safe.Capacity!.TotalCapacityPlf);
            Near(171m*(89.67m/79.67m)*(89.67m/79.67m),safe.Capacity.LiveCapacityPlf,.00000000000000000001m);
            Equal(DesignationStatus.Valid,safe.Check.Status);Equal(false,safe.Interpolated);Equal(true,safe.Capacity.SourcePage.Contains("SAFE LOAD (lb)"));
            var threshold=SjiReferenceChecks.Evaluate(D("52DLH10",744,1,0),C);Equal(26800m/62m,threshold.Capacity!.TotalCapacityPlf);
            Equal(DesignationStatus.OutsideLimits,SjiReferenceChecks.Evaluate(D("52DLH10",119.999m,1,0),C).Check.Status);
        });
        test("DLH split shading columns retain MAX LOAD through 104 feet and actual 121 foot safe-load start",()=>
        {
            Equal(733m,SjiReferenceChecks.Evaluate(D("104DLH18",1248,1,0),C).Capacity!.TotalCapacityPlf);
            Equal(76980m/105m,SjiReferenceChecks.Evaluate(D("104DLH18",1260,1,0),C).Capacity!.TotalCapacityPlf);
            Equal(819m,SjiReferenceChecks.Evaluate(D("120DLH20",1440,1,0),C).Capacity!.TotalCapacityPlf);
            Equal(99100m/122m,SjiReferenceChecks.Evaluate(D("120DLH20",1464,1,0),C).Capacity!.TotalCapacityPlf);
            Equal(new Length(1020),C.DlhRules!.Value.Single(r=>r.Designation=="72DLH14").SafeLoadStartsAt);
        });
        test("all DLH rows and short-span rules evaluate their own exact load boundaries",()=>
        {
            foreach(var r in C.Rows.Where(r=>r.Series=="DLH"))
                Equal(DesignationStatus.Valid,SjiReferenceChecks.Evaluate(D(r.Designation,r.Span.Inches,r.TotalCapacityPlf,r.LiveCapacityPlf),C).Check.Status);
            foreach(var r in C.DlhRules!.Value)
            {
                var d=D(r.Designation,r.SafeLoadStartsAt.Inches,1,0);var e=SjiReferenceChecks.Evaluate(d,C);
                Equal(DesignationStatus.Valid,SjiReferenceChecks.Evaluate(d with {Loads=new(e.Capacity!.TotalCapacityPlf,e.AllowedLivePlf!.Value)},C).Check.Status);
            }
        });
        test("KCS DLH candidates remain series and depth scoped with deterministic weight ordering",()=>
        {
            var k=SjiReferenceChecks.Candidates(D(total:100,live:50),C,"KCS",new(24),new(26));Equal(true,k.Length>0);Equal(true,k.All(r=>r.Series=="KCS" && r.NominalDepth!.Value.Inches is >=24 and <=26));
            var d=SjiReferenceChecks.Candidates(D("52DLH10",1080,200,100),C,"DLH",new(52),new(56));Equal(true,d.Length>0);Equal(true,d.All(r=>r.Series=="DLH"));
            Equal(true,d.Select(r=>r.ApproximateWeightPlf).SequenceEqual(d.Select(r=>r.ApproximateWeightPlf).Order()));
            Equal(DesignationStatus.Unsupported,SjiReferenceChecks.Evaluate(D() with {Slope="1/12"},C).Check.Status);
            Equal(DesignationStatus.Unsupported,SjiReferenceChecks.Evaluate(D("52DLH10",1080,1,0) with {Slope="1/12"},C).Check.Status);
        });
        test("extended catalog JSON roundtrip includes rules in fingerprint and rejects malformed unit metadata",()=>
        {
            var again=JsonSerializer.Deserialize<EngineeringCatalog>(JsonSerializer.Serialize(C))!;again.Validate();Equal(C.Fingerprint(),again.Fingerprint());
            var changed=C with {KcsRows=C.KcsRows!.Value.SetItem(0,C.KcsRows.Value[0] with {MomentCapacityKipInches=173})};changed.Validate();Equal(false,C.Fingerprint()==changed.Fingerprint());
            Throws<ArgumentException>(()=>(C with {SchemaVersion=2}).Validate());
            Throws<ArgumentException>(()=>(C with {KcsRows=[C.KcsRows!.Value[0] with {GrossInertiaIn4=0}]}).Validate());
            Throws<ArgumentException>(()=>(C with {DlhRules=[C.DlhRules!.Value[0] with {FirstTableLivePlf=999}]}).Validate());
            var row=C.Rows.First(r=>r.Series=="DLH");Throws<ArgumentException>(()=>(C with {Rows=[row with {NextPublishedSpan=row.Span}],DlhRules=null}).Validate());
        });
        test("KCS and DLH standard seat references use K and LH DLH groups",()=>
        {
            foreach(var (name,depth,bearing,plate) in new[]{("24KCS3",2.5m,2.5m,7m),("52DLH10",5m,4m,9m),("120DLH25",7.5m,6m,14m)})
            {var e=SjiStandardEnds.For(D(name),C);Equal(new Length(depth),e.Depth);Equal(new Length(bearing),e.MinimumBearingOnSteel);Equal(new Length(plate),e.MinimumPlateWidth);}
        });
        test("extended candidates roundtrip with current stamps and load edits expire selections",()=>
        {
            var p=Demo();var saved=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Equal(24,saved.SchemaVersion);Equal(C.Fingerprint(),saved.Catalog!.Fingerprint());
            Equal(true,saved.Joists.All(j=>EngineeringChecks.IsCurrentSelection(j,saved.Catalog)));var w=ProjectWorkspace.FromSample(saved);var j=w.Project.Joists[0];
            w.SetJoistLoads([j.Id],new(301,100));Equal(false,EngineeringChecks.IsCurrentSelection(w.Project.Joists[0],w.Project.Catalog));
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(w.Project.Joists[0].Definition,w.Project.Catalog).Status);
            w.Undo();Equal(true,EngineeringChecks.IsCurrentSelection(w.Project.Joists[0],w.Project.Catalog));
        });
    }
    private static Guid Id(int n)=>Guid.Parse($"38000000-0000-0000-0000-{n:000000000000}");
    internal static ProjectSnapshot Demo()
    {
        var defs=new[]{D(),D("52DLH10",1080,298,171),D("80DLH15",1362,454,308.5m),D("104DLH18",1200,733,400),D("120DLH20",1464,800,500)};
        var supports=ImmutableArray.CreateBuilder<SupportElement>();var joists=ImmutableArray.CreateBuilder<JoistInstance>();
        for(var i=0;i<defs.Length;i++)
        {
            var x=i*200m;var left=new SupportElement(Id(100+i*2),"Demo","B"+(i*2+1),SupportKind.Beam,new(new(x),new(0)),new(new(x+120),new(0)),"01","W12X26",new(6.49m),0);
            var right=left with {Id=Id(101+i*2),Name="B"+(i*2+2),Start=new(new(x),defs[i].ReferenceLength),End=new(new(x+120),defs[i].ReferenceLength)};
            supports.Add(left);supports.Add(right);
            joists.Add(new(Id(i+1),"Demo","01","P"+(i+1),TestReferenceData.Definition(defs[i])) {IsTemporaryMark=true,
                Placement=new(PlacementOperations.AtCoordinate(left,new(x+60)),PlacementOperations.AtCoordinate(right,new(x+60)))});
        }
        var p=MarkingSpecs.Demo() with {ProjectName="V38 KCS and DLH screening — synthetic reference study",Joists=joists.ToImmutable(),Supports=supports.ToImmutable()};
        var w=ProjectWorkspace.FromSample(p);w.ImportCatalog(C);
        foreach(var j in w.Project.Joists.ToArray())w.SelectCandidate(j.Id,EngineeringChecks.Candidates(j.Definition,C,j.Definition.Designation.Contains("KCS",StringComparison.Ordinal)?"KCS":"DLH").Single(r=>r.Designation==j.Definition.Designation));
        w.ApplyDetailing(w.PreviewStandardSeats(w.Project.Joists.Select(j=>j.Id),true,true,true));
        // Seat changes invalidate selections; confirm the same numeric checks against the final details.
        foreach(var j in w.Project.Joists.ToArray())w.SelectCandidate(j.Id,EngineeringChecks.Candidates(j.Definition,C,j.Definition.Designation.Contains("KCS",StringComparison.Ordinal)?"KCS":"DLH").Single(r=>r.Designation==j.Definition.Designation));
        w.ApplyMarks(w.PreviewMarks(new()));return w.Project;
    }
    internal static void WriteDemo(string directory)
    {
        Directory.CreateDirectory(directory);var p=Demo();const string stem="extended-reference-demo";ProjectStorage.Save(Path.Combine(directory,stem+".joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,stem+".xlsx"),p);
        var report=DwgExporter.Save(Path.Combine(directory,stem+".dwg"),p,new("Demo",null));var path=Path.Combine(directory,"export-reports.json");
        var reports=File.Exists(path)?JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!:new Dictionary<string,DwgExportReport>();reports[stem]=report;
        File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
        var checks=p.Joists.Select(j=>new{j.PieceMark,j.Definition.Designation,Evaluation=SjiReferenceChecks.Evaluate(j.Definition,p.Catalog!)});
        File.WriteAllText(Path.Combine(directory,"extended-reference-checks.json"),JsonSerializer.Serialize(checks,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Near(decimal expected,decimal actual,decimal tolerance){if(Math.Abs(expected-actual)>tolerance)throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action a)where T:Exception{try{a();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
