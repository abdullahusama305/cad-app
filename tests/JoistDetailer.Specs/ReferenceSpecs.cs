using System.Collections.Immutable;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class ReferenceSpecs
{
    private static EngineeringCatalog C=>BuiltInReferenceCatalog.Sji2020Asd;
    private static JoistDefinition D(decimal span=156)=>new("10K1",new(span),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[])
        {Loads=new(479,363),TableInputs=new(new(0),true,360,"Synthetic steel centerline reference")};
    private static ProjectWorkspace W()
    {
        var w=ProjectWorkspace.FromSample(PieceMarker.Preview(MarkingSpecs.Demo(),new()).Result); w.ImportCatalog(C);
        var ids=w.Project.Joists.Select(j=>j.Id).ToArray(); w.SetJoistLoads(ids,new(200,115)); w.SetTableInputs(ids,new(new(0),false,360,"Synthetic steel centerline reference; standard seats")); return w;
    }
    public static void Run(Action<string,Action> test)
    {
        test("bundled SJI source has 6158 validated rows and 228 designations",()=>
        {
            C.Validate(); Equal(6158,C.Rows.Length); Equal(228,C.Rows.Select(r=>r.Designation).Distinct().Count());
            Equal(2,C.SchemaVersion); Equal(false,C.DemonstrationOnly); Equal(64,C.SourceSha256!.Length);
            Equal(true,C.ReviewedBy.Contains("not engineer approval")); Equal(true,ReferenceEquals(C,BuiltInReferenceCatalog.Sji2020Asd));
        });
        test("published K and LH example cells retain their source values and units",()=>
        {
            var k=C.Rows.Single(r=>r.Designation=="10K1" && r.Span.Inches==156); Equal(479m,k.TotalCapacityPlf); Equal(363m,k.LiveCapacityPlf); Equal(5m,k.ApproximateWeightPlf); Equal("SJI 2020 ASD p.71",k.SourcePage);
            var lh=C.Rows.Single(r=>r.Designation=="18LH02" && r.Span.Inches==216); Equal(805m,lh.TotalCapacityPlf); Equal(805m,lh.LiveCapacityPlf); Equal(10m,lh.ApproximateWeightPlf); Equal(new Length(18),lh.NominalDepth);
        });
        test("SJI exact-boundary TL and LL pass and one-thousandth above fails",()=>
        {
            Equal(DesignationStatus.Valid,EngineeringChecks.Check(D(),C).Status);
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(D() with {Loads=new(479.001m,363)},C).Status);
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(D() with {Loads=new(479,363.001m)},C).Status);
        });
        test("SJI interpolation evaluates actual intermediate span without rounding upward",()=>
        {
            var e=SjiReferenceChecks.Evaluate(D(150) with {Loads=new(514.5m,409)},C);
            Equal(DesignationStatus.Valid,e.Check.Status); Equal(true,e.Interpolated); Equal(514.5m,e.Capacity!.TotalCapacityPlf); Equal(409m,e.AllowedLivePlf);
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(D(150) with {Loads=new(514.50001m,409)},C).Status);
        });
        test("SJI row gaps and extrapolation cannot produce a pass",()=>
        {
            var gap=C with {Rows=C.Rows.Where(r=>r.Designation!="10K1" || r.Span.Inches!=156).ToImmutableArray()};
            Equal(DesignationStatus.Unsupported,EngineeringChecks.Check(D(150),gap).Status);
            foreach(var span in new[] {119m,241m}) Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(D(span),C).Status);
        });
        test("SJI explicit span adjustment changes lookup without changing fabrication lengths",()=>
        {
            var d=D(152) with {TableInputs=D().TableInputs! with {SpanAdjustment=new(4)}};
            Equal(new Length(156),SjiReferenceChecks.Evaluate(d,C).TableSpan); Equal(new Length(152),d.HorizontalOverallLength);
            Equal(DesignationStatus.Valid,EngineeringChecks.Check(d,C).Status);
        });
        test("SJI self-weight adds to total only and is not counted twice",()=>
        {
            var d=D() with {Loads=new(474,363),TableInputs=D().TableInputs! with {TotalIncludesSelfWeight=false}};
            var e=SjiReferenceChecks.Evaluate(d,C); Equal(479m,e.CheckedTotalPlf); Equal(363m,e.AllowedLivePlf); Equal(DesignationStatus.Valid,e.Check.Status);
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(d with {Loads=new(474.01m,363)},C).Status);
            Equal(474m,SjiReferenceChecks.Evaluate(d with {TableInputs=d.TableInputs! with {TotalIncludesSelfWeight=true}},C).CheckedTotalPlf);
        });
        test("SJI deflection scaling uses L360 and caps relaxed live capacity at total",()=>
        {
            var relaxed=D() with {TableInputs=D().TableInputs! with {LiveDeflectionRatio=240}};
            Equal(479m,SjiReferenceChecks.Evaluate(relaxed,C).AllowedLivePlf);
            var strict=D() with {TableInputs=D().TableInputs! with {LiveDeflectionRatio=480},Loads=new(400,272.25m)};
            Equal(DesignationStatus.Valid,EngineeringChecks.Check(strict,C).Status); Equal(272.25m,SjiReferenceChecks.Evaluate(strict,C).AllowedLivePlf);
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(strict with {Loads=new(400,272.251m)},C).Status);
        });
        test("SJI missing inputs and unsupported conditions stay explicit",()=>
        {
            Equal(DesignationStatus.IncompleteInputs,EngineeringChecks.Check(D() with {TableInputs=null},C).Status);
            Equal(DesignationStatus.IncompleteInputs,EngineeringChecks.Check(D() with {Loads=null},C).Status);
            foreach(var d in new[] {D() with {Slope="1/12"},D() with {Designation="24KCS3"},D() with {Designation="100DLH20"}})
                Equal(DesignationStatus.Unsupported,EngineeringChecks.Check(d,C).Status);
            Equal(DesignationStatus.Unsupported,EngineeringChecks.Check(D(),C with {DemonstrationOnly=true}).Status);
        });
        test("SJI input validation rejects impossible spans ratios and blank assumptions",()=>
        {
            foreach(var input in new[] {new JoistTableInputs(new(-156),true,360,"x"),new(new(0),true,0,"x"),new(new(0),true,360," ")})
                Throws<ArgumentException>(()=>input.Validate(new(156)));
        });
        test("SJI candidates are depth filtered and weight ordered at an interpolated span",()=>
        {
            var rows=SjiReferenceChecks.Candidates(D(150) with {Loads=new(400,300)},C,"K",new(12),new(14));
            Equal(true,rows.Length>0); Equal(true,rows.All(r=>r.NominalDepth!.Value.Inches is >=12 and <=14 && r.Span.Inches==150));
            Equal(true,rows.Select(r=>r.ApproximateWeightPlf).SequenceEqual(rows.Select(r=>r.ApproximateWeightPlf).Order()));
            Equal(0,SjiReferenceChecks.Candidates(D(),C,"DLH").Length);
            Throws<ArgumentException>(()=>SjiReferenceChecks.Candidates(D(),C,"K",new(14),new(12)));
        });
        test("SJI stale single candidates are rejected after load changes",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; var row=EngineeringChecks.Candidates(j.Definition,C,"K").First(); w.SelectCandidate(j.Id,row);
            Equal(true,EngineeringChecks.IsCurrentSelection(w.Project.Joists[0],C)); w.SetJoistLoads([j.Id],new(10000,100));
            Throws<ArgumentException>(()=>w.SelectCandidate(j.Id,row)); Equal(false,EngineeringChecks.IsCurrentSelection(w.Project.Joists[0],C));
        });
        test("SJI batch preview is transactional scoped and one undo restores selection",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var ids=w.Project.Joists.Take(3).Select(j=>j.Id).ToArray();
            var preview=w.PreviewTableCandidates(ids,"K",new(24),new(24)); Equal(before,ProjectStorage.Serialize(w.Project));
            w.ApplyDetailing(preview); Equal(true,w.Project.Joists.Take(3).All(j=>EngineeringChecks.IsCurrentSelection(j,C)));
            Equal(true,w.Project.Joists.Skip(3).SequenceEqual(preview.Source.Joists.Skip(3))); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); w.Redo(); Equal(true,PieceIdentity.IsStale(w.Project.Joists[0]));
        });
        test("SJI batch failure and stale previews make no partial changes",()=>
        {
            var w=W(); var ids=w.Project.Joists.Take(2).Select(j=>j.Id).ToArray(); var preview=w.PreviewTableCandidates(ids,"K");
            w.SetJoistLoads([ids[1]],new(9999,100)); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.PreviewTableCandidates(ids,"K")); Throws<InvalidOperationException>(()=>w.ApplyDetailing(preview)); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("SJI table input edit is atomic and retained by joist property editor",()=>
        {
            var w=W(); var ids=w.Project.Joists.Select(j=>j.Id).ToArray(); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.SetTableInputs(ids,new(new(-1000),true,360,"x"))); Equal(before,ProjectStorage.Serialize(w.Project));
            var j=w.Project.Joists[0]; Equal(j.Definition.TableInputs,JoistDraft.From(j).ToInstance(j.Id).Definition.TableInputs);
            w.SetTableInputs([j.Id],null); Equal<JoistTableInputs?>(null,w.Project.Joists[0].Definition.TableInputs); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("SJI support edits recompute table span and expire prior selection",()=>
        {
            var w=W(); w.ApplyDetailing(w.PreviewTableCandidates([w.Project.Joists[0].Id],"K")); var s=w.Supports[1];
            w.ReplaceSupport(s with {Start=s.Start with {Y=new(486)},End=s.End with {Y=new(486)}});
            var j=w.Project.Joists[0]; Equal(new Length(486),SjiReferenceChecks.Evaluate(j.Definition,C).TableSpan); Equal(false,EngineeringChecks.IsCurrentSelection(j,C));
        });
        test("SJI schema eight round trip retains catalog inputs and provenance",()=>
        {
            var w=W(); w.ApplyDetailing(w.PreviewTableCandidates([w.Project.Joists[0].Id],"K")); var p=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project with {SchemaVersion=1}));
            Equal(11,p.SchemaVersion); Equal(C.Fingerprint(),p.Catalog!.Fingerprint()); Equal(w.Project.Joists[0].Definition.TableInputs,p.Joists[0].Definition.TableInputs); Equal(true,EngineeringChecks.IsCurrentSelection(p.Joists[0],p.Catalog));
        });
        test("SJI reference data change invalidates selection without cached old results",()=>
        {
            var changed=C with {Rows=C.Rows.SetItem(0,C.Rows[0] with {TotalCapacityPlf=549,LiveCapacityPlf=549})}; changed.Validate();
            Equal(false,C.Fingerprint()==changed.Fingerprint()); Equal(true,ReferenceEquals(C.Fingerprint(),C.Fingerprint()));
            Equal(DesignationStatus.OutsideLimits,EngineeringChecks.Check(D(120) with {Loads=new(550,550)},changed).Status);
        });
        test("SJI non-sloping end tables distinguish K LH lower and higher section groups",()=>
        {
            foreach(var (designation,depth,bearing,plate) in new[] {("24K4",2.5m,2.5m,7m),("18LH02",5m,2.5m,7m),("24LH10",5m,4m,9m),("48LH20",7.5m,6m,14m)})
            {var e=SjiStandardEnds.For(D() with {Designation=designation},C); Equal(new Length(depth),e.Depth); Equal(new Length(bearing),e.MinimumBearingOnSteel); Equal(new Length(plate),e.MinimumPlateWidth);}
            Throws<ArgumentException>(()=>SjiStandardEnds.For(D() with {Slope="1/12"},C));
        });
        test("SJI standard seat application preserves other end fields and supports undo",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; w.Replace(j with {Definition=j.Definition with {Designation="24K4",Left=j.Definition.Left with {BearingDepth=null},Right=j.Definition.Right with {BearingDepth=new(9)}}});
            var before=ProjectStorage.Serialize(w.Project); var original=w.Project.Joists[0]; w.ApplyDetailing(w.PreviewStandardSeats([j.Id],true,true,false));
            var d=w.Project.Joists[0].Definition; Equal(new Length(2.5m),d.Left.BearingDepth); Equal(new Length(9),d.Right.BearingDepth); Equal(original.Definition.Left with {BearingDepth=new(2.5m)},d.Left);
            w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); w.ApplyDetailing(w.PreviewStandardSeats([j.Id],false,true,true)); Equal(new Length(2.5m),w.Project.Joists[0].Definition.Right.BearingDepth);
        });
        test("SJI catalog validation rejects invalid profile metadata and K factored-load values",()=>
        {
            foreach(var invalid in new[] {C with {SourceSha256=""},C with {SchemaVersion=1},C with {Rows=[C.Rows[0] with {Series="DLH"}]},C with {Rows=[C.Rows[0] with {ApproximateWeightPlf=null}]},C with {Rows=[C.Rows[0] with {TotalCapacityPlf=825}]},C with {Rows=[C.Rows[0] with {Designation="10K999"}]}})
                Throws<ArgumentException>(()=>invalid.Validate());
        });
        test("SJI exported workbook records numeric checked loads and source hashes",()=>
        {
            var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xlsx");
            try
            {
                var p=Demo(); ExcelBomExporter.Save(path,p); using var zip=ZipFile.OpenRead(path); XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                using var sheetStream=zip.GetEntry("xl/worksheets/sheet10.xml")!.Open(); var sheet=XDocument.Load(sheetStream);
                var values=sheet.Descendants(ns+"c").ToDictionary(c=>(string)c.Attribute("r")!,c=>c.Value);
                Equal("Mark",values["A2"]); Equal("SJI Table Inputs",ReadWorkbookName(zip,9)); Equal(C.SourceSha256,values["U3"]); Equal("207.9",values["M3"]);
            }
            finally {File.Delete(path);}
        });
    }
    private static string ReadWorkbookName(ZipArchive zip,int index)
    {using var s=zip.GetEntry("xl/workbook.xml")!.Open(); XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"; return (string)XDocument.Load(s).Descendants(ns+"sheet").ElementAt(index).Attribute("name")!;}
    internal static ProjectSnapshot Demo()
    {
        var w=W(); var ids=w.Project.Joists.Select(j=>j.Id).ToArray();
        w.SetTableInputs(ids.Skip(12).Take(3),new(new(6),false,360,"Synthetic published bearing span = reference + 6 inches"));
        w.SetTableInputs(ids.Skip(15),new(new(0),true,480,"Synthetic steel centerline reference; stricter live deflection"));
        w.ApplyDetailing(w.PreviewTableCandidates(ids,"K",new(24),new(24)));
        w.ApplyDetailing(w.PreviewStandardSeats(ids,true,true,true));
        w.ApplyDetailing(w.PreviewTableCandidates(ids,"K",new(24),new(24))); w.ApplyMarks(w.PreviewMarks(new()));
        w.AddAnnotation(new(Guid.NewGuid(),"Demo",AnnotationKind.Note,new(new(-100),new(600)),new(new(0),new(0)),"SJI 2020 ASD table study - synthetic loads; review before use","",1,null,[]));
        return w.Project with {ProjectName="V19 SJI table screening demo - synthetic project"};
    }
    internal static void WriteDemo(string directory)
    {
        var p=Demo(); const string stem="reference-workflow-demo"; ProjectStorage.Save(Path.Combine(directory,stem+".joist.json"),p); ExcelBomExporter.Save(Path.Combine(directory,stem+".xlsx"),p);
        var path=Path.Combine(directory,"export-reports.json"); var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!;
        reports[stem]=DwgExporter.Save(Path.Combine(directory,stem+".dwg"),p,new("Demo",null)); File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Equal<T>(T expected,T actual) {if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action) where T:Exception {try{action();} catch(T){return;} throw new Exception("Expected "+typeof(T).Name);}
}
