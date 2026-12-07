using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class SlopeSkewSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static JoistDefinition D()=>new("24K4",new(480),ReferenceLengthBasis.GridCenterToCenter,new(new(3)),new(new(6)),null,[])
    {SlopeGeometry=new(new(20),new(4),new(6),new(6),new(8))};
    private static ProjectWorkspace W()
    {
        var a=new SupportElement(Guid.NewGuid(),"Slope skew","B1",SupportKind.Beam,P(0,0),P(600,0),"01","W12",null,0);
        var b=a with {Id=Guid.NewGuid(),Name="B2",Start=P(120,480),End=P(720,480)};
        return ProjectWorkspace.FromSample(new(ProjectSnapshot.CurrentSchemaVersion,"Slope skew study",[]) {Supports=[a,b]});
    }
    private static JoistRunRequest Request(ProjectWorkspace w)=>new(w.Supports[0].Id,w.Supports[1].Id,new(0),new(1),4,OffsetDirection.Positive,"01","P",D())
    {Stations=new(new(30),new(30),new(100),new(100))};
    private static ProjectWorkspace Placed()
    {var w=W(); w.AddJoistRun(Request(w)); w.ApplyMarks(w.PreviewMarks(new())); return w;}
    private static DrawingAnnotation Diagram(JoistInstance j)=>new(Guid.NewGuid(),j.PlanId,AnnotationKind.JoistEndDiagram,P(900,400),default,"","",1,null,[j.Id]) {DetailTextHeight=new(4)};
    internal static void Run(Action<string,Action> test)
    {
        test("geometry hypot preserves axis dimensions and Pythagorean triples",()=>
        {
            Equal(new Length(5),JoistGeometry.Hypot(new(3),new(4)));
            Equal(new Length(0.00000001m),JoistGeometry.Hypot(new(0),new(-0.00000001m)));
            Equal(new Length(1.414214m),JoistGeometry.Hypot(new(-1),new(1)));
            Equal(new Length(5000000000),JoistGeometry.Hypot(new(3000000000),new(4000000000)));
        });
        test("geometry rounding is explicit symmetric and independent of display fractions",()=>
        {
            Equal(.000001m,JoistGeometry.Round(.0000005m)); Equal(-.000001m,JoistGeometry.Round(-.0000005m));
            var d=D(); var g=JoistGeometry.Calculate(d); _=g.SlopedOverall!.Value.Format(16,MidpointRounding.AwayFromZero);
            Equal(g,JoistGeometry.Calculate(d)); Equal(new Length(489),g.PlanOverall);
        });
        test("slope follows signed rise at bearings and planar top extensions",()=>
        {
            var g=JoistGeometry.Calculate(D());
            Equal(new Length(480.416486m),g.SlopedReference); Equal(new Length(489.424295m),g.SlopedOverall);
            Equal(.5m,g.SlopePerFoot); Equal(new Length(-.125m),g.StartTipElevation); Equal(new Length(20.25m),g.EndTipElevation);
            Equal(new Length(.166667m),g.LeftSeatFall); Equal(new Length(.25m),g.RightSeatFall);
        });
        test("negative rise reverses elevation and seat fall without changing true lengths",()=>
        {
            var up=JoistGeometry.Calculate(D()); var down=JoistGeometry.Calculate(D() with {SlopeGeometry=D().SlopeGeometry! with {Rise=new(-20)}});
            Equal(up.SlopedReference,down.SlopedReference); Equal(up.SlopedOverall,down.SlopedOverall);
            Equal(new Length(.125m),down.StartTipElevation); Equal(new Length(-20.25m),down.EndTipElevation); Equal(new Length(-.25m),down.RightSeatFall);
        });
        test("unknown rise remains unknown and descriptive text is never parsed",()=>
        {
            var d=D() with {SlopeGeometry=null,Slope="1/12 as noted"}; var g=JoistGeometry.Calculate(d);
            Equal<Length?>(null,g.SlopedReference); Equal<Length?>(null,g.Rise); Equal<Length?>(null,g.LeftSeatFall);
            Equal("1/12 as noted",JoistDraft.From(new(Guid.NewGuid(),"A","1","P",d)).ToInstance(Guid.NewGuid()).Definition.Slope);
        });
        test("confirmed level returns projected lengths and zero seat fall",()=>
        {
            var g=JoistGeometry.Calculate(D() with {SlopeGeometry=D().SlopeGeometry! with {Rise=Length.Zero}});
            Equal(g.PlanOverall,g.SlopedOverall); Equal(g.PlanReference,g.SlopedReference); Equal(Length.Zero,g.LeftSeatFall);
        });
        test("invalid seat dimensions fail before bulk edit creates an undo entry",()=>
        {
            var w=Placed(); var before=ProjectStorage.Serialize(w.Project);
            foreach(var size in new[] {0m,-1m}) Throws<ArgumentException>(()=>w.BulkEdit(w.Project.Joists.Select(j=>j.Id),new(new(),new() {SlopeGeometry=new(new(new(1),new(size)))})));
            Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("angled support stations resolve endpoints reversed direction and bounds",()=>
        {
            var a=W().Supports[0] with {Start=P(10,-10),End=P(310,390)};
            Equal(P(160,190),PlacementOperations.AttachmentPoint(a,new(a.Id,0) {DistanceFromStart=new(250)}));
            Equal(a.End,PlacementOperations.AttachmentPoint(a,new(a.Id,0) {DistanceFromStart=new(500)}));
            Equal(P(160,190),PlacementOperations.AttachmentPoint(a with {Start=a.End,End=a.Start},new(a.Id,0) {DistanceFromStart=new(250)}));
            Throws<ArgumentException>(()=>PlacementOperations.AttachmentPoint(a,new(a.Id,0) {DistanceFromStart=new(500.000001m)}));
        });
        test("diagonal station transforms commute with exact orthogonal assembly transforms",()=>
        {
            var a=P(.125m,-.25m); var b=P(97.125m,222.75m); var at=JoistGeometry.AtStation(a,b,new(77));
            foreach(var kind in Enum.GetValues<AssemblyTransform>())
            {var t=new OrthogonalTransform(kind,P(10,20),P(30,40)); Equal(t.Point(at),JoistGeometry.AtStation(t.Point(a),t.Point(b),new(77)));}
        });
        test("end skew uses bearing direction and is invariant under support reversal",()=>
        {
            var s=W().Supports[0]; Equal(-.25m,JoistGeometry.Skew(P(0,0),P(120,480),s));
            Equal(-.25m,JoistGeometry.Skew(P(0,0),P(120,480),s with {Start=s.End,End=s.Start}));
            Equal(0m,JoistGeometry.Skew(P(0,0),P(0,480),s));
        });
        test("parallel bearing segments are rejected and column skew is unknown",()=>
        {
            var s=W().Supports[0]; Throws<ArgumentException>(()=>JoistGeometry.Skew(P(0,0),P(480,0),s));
            Equal<decimal?>(null,JoistGeometry.Skew(P(0,0),P(0,480),s with {Kind=SupportKind.Column,End=s.Start}));
        });
        test("skew offsets use entered transverse widths and retain signed values",()=>
        {
            var g=JoistGeometry.Calculate(D() with {EndSkew=new(-.25m,.5m)});
            Equal(new Length(-1.5m),g.LeftSkewOffset); Equal(new Length(4),g.RightSkewOffset);
            Equal<Length?>(null,JoistGeometry.Calculate(D()).LeftSkewOffset);
        });
        test("station runs support skew unequal steps and atomic undo redo",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var request=Request(w) with {Stations=new(new(30),new(40),new(80),new(100))};
            var preview=w.PreviewJoistRun(request); Equal(before,ProjectStorage.Serialize(w.Project)); Equal(4,preview.Length);
            Equal(true,preview[0].Definition.ReferenceLength!=preview[^1].Definition.ReferenceLength);
            w.AddJoistRun(request); w.Project.Validate(); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); w.Redo(); Equal(4,w.Project.Joists.Length);
        });
        test("station run failure on last member leaves no partially placed members",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.AddJoistRun(Request(w) with {Stations=new(new(0),new(500),new(100),new(100))}));
            Throws<ArgumentException>(()=>w.AddJoistRun(Request(w) with {Stations=new(new(0),new(0),new(0),new(0))}));
            Equal(before,ProjectStorage.Serialize(w.Project)); Equal(false,w.CanUndo);
        });
        test("station runs reject duplicate existing geometry",()=>
        {var w=Placed(); var before=ProjectStorage.Serialize(w.Project); Throws<ArgumentException>(()=>w.AddJoistRun(Request(w))); Equal(before,ProjectStorage.Serialize(w.Project));});
        test("separate station runs work on angled bearing beams",()=>
        {
            var w=W(); var a=w.Supports[0]; var b=w.Supports[1];
            w.ReplaceSupport(a with {End=P(360,480)}); w.ReplaceSupport(b with {Start=P(480,0),End=P(840,480)});
            w.AddJoistRun(Request(w)); w.Project.Validate();
            Equal(true,w.Project.Joists.All(j=>j.Definition.ReferenceLength==new Length(480) && j.Definition.EndSkew!.LeftRatio==.75m));
        });
        test("property editor derives square-end metadata before acknowledging numeric slope",()=>
        {
            var w=W(); var request=Request(w) with {Count=1,Stations=null,FirstCoordinate=new(150),Spacing=new(50),Definition=D() with {SlopeGeometry=null}};
            w.AddJoistRun(request); w.ImportCatalog(BuiltInReferenceCatalog.Sji2020Asd);
            var j=w.Project.Joists[0]; var draft=JoistDraft.From(j); draft.BearingRise="12\""; draft.TotalLoad="100"; draft.LiveLoad="50";
            w.SetTableInputs([j.Id],new(new(0),true,360,"synthetic reference")); j=w.Project.Joists[0]; draft=JoistDraft.From(j);
            draft.BearingRise="12\""; draft.TotalLoad="100"; draft.LiveLoad="50"; draft.RefreshEndSkew(j.Placement,w.Supports);
            draft.AcknowledgeNonStandard(w.Project.Catalog,"Tester","Slope needs manufacturer design");
            w.Replace(draft.ToInstance(j.Id) with {Placement=j.Placement});
            Equal(true,EngineeringChecks.IsCurrentAcceptance(w.Project.Joists[0],w.Project.Catalog));
        });
        test("station draft uses active fields and preserves slope from a template",()=>
        {
            var w=Placed(); var draft=new JoistRunDraft {UseStations=true,FirstCoordinate="unused",Spacing="unused",StartSupportId=w.Supports[0].Id,EndSupportId=w.Supports[1].Id,TemplateJoistId=w.Project.Joists[0].Id};
            var request=draft.ToRequest(w.Project); Equal(true,request.Stations is not null); Equal(D().SlopeGeometry,request.Definition.SlopeGeometry);
        });
        test("slope property draft round trips unknown sizes and validates a missing rise",()=>
        {
            var j=Placed().Project.Joists[0]; var d=JoistDraft.From(j); Equal(j.Definition.SlopeGeometry,d.ToInstance(j.Id).Definition.SlopeGeometry);
            d.BearingRise=""; Throws<ArgumentException>(()=>d.ToInstance(j.Id));
            d.LeftSeatRun=d.RightSeatRun=d.LeftSeatWidth=d.RightSeatWidth=""; Equal<JoistSlopeGeometry?>(null,d.ToInstance(j.Id).Definition.SlopeGeometry);
        });
        test("bulk geometry changes split piece identity and one undo restores all members",()=>
        {
            var w=Placed(); var before=ProjectStorage.Serialize(w.Project); var j=w.Project.Joists[0];
            w.BulkEdit([j.Id],new(new(),new() {SlopeGeometry=new(D().SlopeGeometry! with {Rise=new(-30)})}));
            Equal(true,PieceIdentity.IsStale(w.Project.Joists[0])); Equal(2,BomProjection.BuildDraft(w.Project).Length);
            Throws<InvalidOperationException>(()=>BomProjection.Build(w.Project)); w.ApplyMarks(w.PreviewMarks(new())); Equal(2,BomProjection.Build(w.Project).Length);
            w.Undo(); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("reverse swaps seat sizes and skew ends and negates the rise",()=>
        {
            var w=Placed(); var before=ProjectStorage.Serialize(w.Project); var j=w.Project.Joists[0]; var old=JoistGeometry.Calculate(j.Definition);
            w.ApplyDetailing(w.PreviewReverseJoistEnds([j.Id])); var next=w.Project.Joists[0];
            Equal(new Length(-20),next.Definition.SlopeGeometry!.Rise); Equal(new Length(8),next.Definition.SlopeGeometry.LeftSeatWidth);
            Equal(old.SlopedOverall,JoistGeometry.Calculate(next.Definition).SlopedOverall); Equal(j.Definition.EndSkew!.RightRatio,next.Definition.EndSkew!.LeftRatio);
            w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("mirror flips skew handedness and retains bearing rise",()=>
        {
            var w=Placed(); var before=ProjectStorage.Serialize(w.Project);
            w.ApplyDetailing(w.PreviewAssemblyTransform([w.Project.Joists[0].Id],new(AssemblyTransform.MirrorVertical,P(0,0),P(0,0)),false,true,false));
            Equal(.25m,w.Project.Joists[0].Definition.EndSkew!.LeftRatio); Equal(new Length(20),w.Project.Joists[0].Definition.SlopeGeometry!.Rise);
            Equal(true,PieceIdentity.IsStale(w.Project.Joists[0])); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("bearing direction changes expire marks even when reference length is unchanged",()=>
        {
            var w=W(); w.AddJoistRun(Request(w) with {Count=1,Stations=new(new(0),new(0),new(1),new(1))}); w.ApplyMarks(w.PreviewMarks(new()));
            var before=ProjectStorage.Serialize(w.Project); var old=w.Project.Joists[0]; var b=w.Supports[1];
            w.ReplaceSupport(b with {End=P(720,600)}); Equal(old.Definition.ReferenceLength,w.Project.Joists[0].Definition.ReferenceLength);
            Equal(true,PieceIdentity.IsStale(w.Project.Joists[0])); Equal(true,old.Definition.EndSkew!=w.Project.Joists[0].Definition.EndSkew);
            w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("placed geometry validation detects stale skew before writing a project",()=>
        {
            var p=Placed().Project; var j=p.Joists[0];
            Throws<ArgumentException>(()=>ProjectStorage.Serialize(p with {Joists=p.Joists.SetItem(0,j with {Definition=j.Definition with {EndSkew=null}})}));
        });
        test("schema nine round trip retains slope geometry skew and automatic signatures",()=>
        {
            var p=Placed().Project; var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(p with {SchemaVersion=1}));
            Equal(11,reopened.SchemaVersion); Equal(p.Joists[0].Definition.SlopeGeometry,reopened.Joists[0].Definition.SlopeGeometry); Equal(p.Joists[0].Definition.EndSkew,reopened.Joists[0].Definition.EndSkew);
            Equal(false,PieceIdentity.IsStale(reopened.Joists[0]));
        });
        test("sloped and skew geometry cannot inherit a horizontal table pass or flat seat defaults",()=>
        {
            var flat=D() with {ReferenceLength=new(480),SlopeGeometry=null,Loads=new(100,50),TableInputs=new(new(0),true,360,"steel centers")};
            var catalog=BuiltInReferenceCatalog.Sji2020Asd;
            Equal(DesignationStatus.Valid,EngineeringChecks.Check(flat,catalog).Status);
            foreach(var d in new[] {flat with {SlopeGeometry=D().SlopeGeometry},flat with {EndSkew=new(.1m,0)}})
            {Equal(DesignationStatus.Unsupported,EngineeringChecks.Check(d,catalog).Status); Throws<ArgumentException>(()=>SjiStandardEnds.For(d,catalog));}
        });
        test("straight-line end diagram depicts rise and keeps plan dimensions separate",()=>
        {
            var w=Placed(); var j=w.Project.Joists[0]; var a=Diagram(j); w.AddAnnotation(a); var geometry=a.Geometry(w.Project);
            Equal(new Length(20.363804m),geometry.Lines[0].End.Y-geometry.Lines[0].Start.Y);
            Equal(j.Definition.ReferenceLength,geometry.Dimensions[0].Measurement); Equal(j.Definition.HorizontalOverallLength,geometry.Dimensions[1].Measurement);
            Equal(true,geometry.Labels.Any(l=>l.Text.Contains("Sloped REF"))); Equal(true,geometry.Labels.Any(l=>l.Text.Contains("bearing line in local plan")));
        });
        test("slope and skew workbook and native DWG retain geometry labels and numeric lengths",()=>
        {
            var folder=Path.Combine(Path.GetTempPath(),"joist-slope-"+Guid.NewGuid()); Directory.CreateDirectory(folder);
            try
            {
                var p=Demo(); ExcelBomExporter.Save(Path.Combine(folder,"test.xlsx"),p);
                using(var zip=ZipFile.OpenRead(Path.Combine(folder,"test.xlsx")))
                {using var r=new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open()); Equal(true,r.ReadToEnd().Contains("Slope and Skew"));}
                DwgExporter.Save(Path.Combine(folder,"test.dwg"),p,new("Slope skew",null)); using var reader=new DwgReader(Path.Combine(folder,"test.dwg")); var doc=reader.Read();
                Equal(true,doc.Entities.OfType<TextEntity>().Any(t=>t.Value.Contains("Sloped REF")));
                Equal(8,doc.Entities.OfType<TextEntity>().Count(t=>t.Value.StartsWith("RISE ")));
            }
            finally {Directory.Delete(folder,true);}
        });
    }
    internal static ProjectSnapshot Demo()
    {
        var w=Placed(); var request=Request(w);
        w.AddJoistRun(request with {Count=4,Stations=new(new(60),new(90),new(100),new(110)),Definition=D() with {SlopeGeometry=D().SlopeGeometry! with {Rise=new(-36),LeftSeatRun=null}}});
        w.ApplyMarks(w.PreviewMarks(new()));
        var first=w.Project.Joists[0]; var second=w.Project.Joists[4];
        w.AddAnnotation(Diagram(first)); w.AddAnnotation(Diagram(second) with {Start=P(900,-100)});
        w.AddAnnotation(new(Guid.NewGuid(),"Slope skew",AnnotationKind.Note,P(0,650),default,"V20 SYNTHETIC SLOPE / SKEW STUDY - GEOMETRY ONLY","",1,null,[]));
        return w.Project;
    }
    internal static void WriteDemo(string directory)
    {
        var p=Demo(); const string stem="slope-skew-workflow-demo";
        ProjectStorage.Save(Path.Combine(directory,stem+".joist.json"),p); ExcelBomExporter.Save(Path.Combine(directory,stem+".xlsx"),p);
        var path=Path.Combine(directory,"export-reports.json"); var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!;
        reports[stem]=DwgExporter.Save(Path.Combine(directory,stem+".dwg"),p,new("Slope skew",null)); File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Equal<T>(T expected,T actual) {if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action) where T:Exception {try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
