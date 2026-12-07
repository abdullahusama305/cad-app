using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class ConnectionSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static SeatConnection C(ConnectionHoleShape shape=ConnectionHoleShape.Round)=>new(new(8),new(6),new(.375m),new(4),
        new(2,2,new(2),new(1.5m),new(3),new(2),new(.75m),new(.8125m),new(shape==ConnectionHoleShape.Round?.8125m:1.5m),shape,"TEST GRADE",InstallationLocation.Field),
        new(new(.1875m),new(4),FilletWeldSides.Near,"TEST ELECTRODE",InstallationLocation.Shop),"SYNTHETIC ONLY","Entered test dimensions; not a design recommendation.");
    private static JoistDefinition D()=>new("24K4",new(480),ReferenceLengthBasis.GridCenterToCenter,new(Length.Zero),new(Length.Zero),null,[]) {SlopeGeometry=new(Length.Zero)};
    private static ProjectWorkspace W()
    {
        var a=new SupportElement(Guid.NewGuid(),"Connections","B1",SupportKind.Beam,P(0,0),P(300,0),"01","TEST",null,0);
        var b=a with {Id=Guid.NewGuid(),Name="B2",Start=P(0,480),End=P(300,480)};
        var g=a with {Id=Guid.NewGuid(),Name="G1",Kind=SupportKind.JoistGirder,Start=P(0,600),End=P(300,600),Section="TEST GIRDER",GirderDetail=new(new(36),new(Length.Zero),new(Length.Zero),[],[])};
        var w=ProjectWorkspace.FromSample(new(ProjectSnapshot.CurrentSchemaVersion,"Synthetic seat and connection study",[]) {Supports=[a,b,g],Catalog=BuiltInReferenceCatalog.Sji2020Asd});
        w.AddJoistRun(new(a.Id,b.Id,new(30),new(60),4,OffsetDirection.Positive,"01","P",D()));
        w.ApplyMarks(w.PreviewMarks(new())); w.ApplyGirderMarks(w.PreviewGirderMarks(new())); return w;
    }
    private static DrawingAnnotation Diagram(Guid id,bool left,int index)=>new(Guid.NewGuid(),"Connections",AnnotationKind.SeatConnectionDiagram,P(350,60-index*60),default,"","",1,null,[id]) {ConnectionAtStart=left,DetailTextHeight=new(1)};
    private static SeatDepthReference Depth(JoistDefinition d,bool left,SeatDepthRule rule=SeatDepthRule.SpecialReaction2020,decimal? rp=5)=>SeatDepthReferences.Evaluate(d,left,new(rule,rp is {} n?new(n):null,true),BuiltInReferenceCatalog.Sji2020Asd);
    internal static void Run(Action<string,Action> test)
    {
        test("connection pattern gives exact row-major centers and totals",()=> {var c=C();c.Validate(); Equal(P(5,3.5m),c.Bolts!.Centers()[3]); Equal(4,c.Bolts.Centers().Length); Equal(new Length(4),c.Weld!.TotalLength);});
        test("round and both slot directions have native arcs and straight sides",()=>
        {foreach(var shape in Enum.GetValues<ConnectionHoleShape>()) {var c=C(shape); var g=SeatConnections.Diagram(c,P(10,20),new(1),"test"); Equal(8,g.Arcs.Length); Equal(new Length(.40625m),g.Arcs[0].Radius); Equal(new Length(8),g.Dimensions[0].Measurement); Equal(new Length(6),g.Dimensions[1].Measurement); Equal(shape==ConnectionHoleShape.Round?15:23,g.Lines.Length);}});
        test("hole boundary contact and outside slots reject geometrically",()=>
        {foreach(var b in new[] {C().Bolts! with {FirstX=new(.40625m)},C().Bolts! with {FirstY=new(5)},C(ConnectionHoleShape.TransverseSlot).Bolts! with {FirstY=new(.5m)}}) Throws<ArgumentException>(()=>(C() with {Bolts=b}).Validate());});
        test("patterns reject overlap invalid counts and unused pitch",()=>
        {foreach(var b in new[] {C().Bolts! with {Rows=0},C().Bolts! with {Rows=20,Columns=20},C().Bolts! with {Pitch=new(.8m)},C().Bolts! with {Columns=1,Gauge=new(1)}}) Throws<ArgumentException>(()=>(C() with {Bolts=b}).Validate());});
        test("hole fit rejects oversize bolt unequal round dimensions and invalid enums",()=>
        {foreach(var b in new[] {C().Bolts! with {BoltDiameter=new(1)},C().Bolts! with {HoleLength=new(2)},C().Bolts! with {Shape=(ConnectionHoleShape)99},C().Bolts! with {BoltGrade=""}}) Throws<ArgumentException>(()=>(C() with {Bolts=b}).Validate());});
        test("weld bounds and unknown seat dimensions are explicit",()=>
        {var c=C() with {Thickness=null,BearingLength=null,Bolts=null,Weld=null};c.Validate();Equal(true,SeatConnections.Summary(c).Contains("unknown"));foreach(var w in new[] {C().Weld! with {Leg=Length.Zero},C().Weld! with {LengthPerSide=new(9)},C().Weld! with {Electrode=""}}) Throws<ArgumentException>(()=>(C() with {Weld=w}).Validate());});
        test("draft round trip keeps optional data and disabled fields are ignored",()=>
        {var c=C(ConnectionHoleShape.LongitudinalSlot); var d=SeatConnectionDraft.From(c); Equal(c,d.ToConnection()); d.HasBolts=false;d.Rows="invalid";Equal<SeatBoltPattern?>(null,d.ToConnection().Bolts);Equal(c,C(ConnectionHoleShape.LongitudinalSlot));});
        test("end property draft preserves connection but clears changed depth provenance",()=>
        {var r=Depth(D(),true);var e=D().Left with {BearingDepth=r.Depth,DepthReference=r,Connection=C()};var d=EndDraft.From(e);Equal(e,d.ToDetail());d.BearingDepth="5\"";Equal<SeatDepthReference?>(null,d.ToDetail().DepthReference);Equal(C(),d.ToDetail().Connection);});
        test("bulk connection editing handles joists and girders in one undo",()=>
        {var w=W();var before=ProjectStorage.Serialize(w.Project);var ids=new[] {w.Project.Joists[0].Id,w.Supports[2].Id};var p=w.PreviewConnections(ids,true,false,C());Equal(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(p);Equal(C(),w.Project.Joists[0].Definition.Left.Connection);Equal(C(),w.Supports[2].GirderDetail!.Left.Connection);Equal<SeatConnection?>(null,w.Project.Joists[0].Definition.Right.Connection);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();Equal(C(),w.Supports[2].GirderDetail!.Left.Connection);});
        test("invalid bulk connection cannot partially apply",()=>
        {var w=W();var before=ProjectStorage.Serialize(w.Project);Throws<ArgumentException>(()=>w.PreviewConnections([w.Project.Joists[0].Id,w.Supports[0].Id],true,true,C()));Throws<ArgumentException>(()=>w.PreviewConnections([w.Project.Joists[0].Id],true,true,C() with {Width=new(1)}));Equal(before,ProjectStorage.Serialize(w.Project));});
        test("stale connection preview cannot overwrite subsequent edits",()=>
        {var w=W();var id=w.Project.Joists[0].Id;var p=w.PreviewConnections([id],true,true,C());w.ApplyDetailing(w.PreviewConnections([id],true,false,C(ConnectionHoleShape.TransverseSlot)));Throws<InvalidOperationException>(()=>w.ApplyDetailing(p));});
        test("connections split pieces and require joist and girder remarking",()=>
        {var w=W();w.ApplyDetailing(w.PreviewConnections([w.Project.Joists[0].Id,w.Supports[2].Id],true,true,C()));Equal(true,PieceIdentity.IsStale(w.Project.Joists[0]));Equal(true,GirderDetailing.NeedsRemark(w.Project,w.Supports[2]));Equal(2,BomProjection.BuildDraft(w.Project).Length);w.ApplyMarks(w.PreviewMarks(new()));w.ApplyGirderMarks(w.PreviewGirderMarks(new()));Equal(false,PieceIdentity.IsStale(w.Project.Joists[0]));Equal(false,GirderDetailing.NeedsRemark(w.Project,w.Supports[2]));});
        test("template revisions propagate connections only to following ends",()=>
        {var w=W();var t=new EndDetailTemplate(Guid.NewGuid(),"Seat","Test","1",true,D().Left with {Connection=C()});w.AddEndDetailTemplate(t);var id=w.Project.Joists[0].Id;w.ApplyDetailing(w.PreviewEndAssignment([id],t.Id,true,true,true));w.ApplyDetailing(w.PreviewConnections([id],true,false,C(ConnectionHoleShape.TransverseSlot)));w.ApplyDetailing(w.PreviewEndRevision(t.Id,t with {Id=Guid.NewGuid(),Revision="2",Detail=t.Detail with {Connection=C(ConnectionHoleShape.LongitudinalSlot)}}));Equal(ConnectionHoleShape.TransverseSlot,w.Project.Joists[0].Definition.Left.Connection!.Bolts!.Shape);Equal(ConnectionHoleShape.LongitudinalSlot,w.Project.Joists[0].Definition.Right.Connection!.Bolts!.Shape);});
        test("reversing joist retains physical end of linked connection diagram",()=>
        {var w=W();var id=w.Project.Joists[0].Id;w.ApplyDetailing(w.PreviewConnections([id],true,false,C()));w.AddAnnotation(Diagram(id,true,0));w.ApplyDetailing(w.PreviewReverseJoistEnds([id]));Equal(C(),w.Project.Joists[0].Definition.Right.Connection);Equal(false,w.Project.Annotations[0].ConnectionAtStart);Equal(8,w.Project.Annotations[0].Geometry(w.Project).Arcs.Length);});
        test("mirror reflects hole gauge origin and swaps weld side twice to identity",()=>
        {var c=C();var m=SeatConnections.Mirrored(c)!;m.Validate();Equal(new Length(2.5m),m.Bolts!.FirstY);Equal(FilletWeldSides.Far,m.Weld!.Sides);Equal(c,SeatConnections.Mirrored(m));});
        test("assembly mirror updates connection handedness while rotation retains it",()=>
        {foreach(var op in new[] {AssemblyTransform.MirrorVertical,AssemblyTransform.Rotate90}) {var w=W();var id=w.Project.Joists[0].Id;w.ApplyDetailing(w.PreviewConnections([id],true,false,C()));w.ApplyDetailing(w.PreviewAssemblyTransform([id],new(op,default,default),false,true,false));Equal(op==AssemblyTransform.MirrorVertical?SeatConnections.Mirrored(C()):C(),w.Project.Joists[0].Definition.Left.Connection);}});
        test("linked connection cannot be cleared until its diagram is removed",()=>
        {var w=W();var id=w.Project.Joists[0].Id;w.ApplyDetailing(w.PreviewConnections([id],true,false,C()));w.AddAnnotation(Diagram(id,true,0));Throws<ArgumentException>(()=>w.PreviewConnections([id],true,false,null));});
        test("schema ten round trip preserves connections and marks",()=>
        {var w=W();w.ApplyDetailing(w.PreviewConnections([w.Project.Joists[0].Id],true,true,C()));w.ApplyMarks(w.PreviewMarks(new()));var p=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project with {SchemaVersion=1}));Equal(11,p.SchemaVersion);Equal(C(),p.Joists[0].Definition.Left.Connection);Equal(false,PieceIdentity.IsStale(p.Joists[0]));});
        test("special reaction depth evaluates K and standard baseline",()=>
        {Equal(new Length(4.5m),Depth(D(),true).Depth);Equal(new Length(2.5m),Depth(D(),true,rp:0).Depth);Throws<ArgumentException>(()=>Depth(D(),true,rp:-1));});
        test("reaction reference does not assume a combined skew detail",()=>Throws<ArgumentException>(()=>Depth(D() with {EndSkew=new(.1m,0)},true)));
        test("special reaction depth selects LH section group",()=>
        {foreach(var section in new[] {10,18}) {var row=BuiltInReferenceCatalog.Sji2020Asd.Rows.First(r=>r.Series=="LH" && r.Designation.EndsWith("LH"+section));var d=D() with {Designation=row.Designation};Equal(new Length(section==10?7.2m:9.7m),Depth(d,true,rp:8).Depth);}});
        test("special reaction reference excludes high end of positive and negative slope",()=>
        {foreach(var rise in new[] {20,-20}) {var d=D() with {SlopeGeometry=new(new(rise))};Throws<ArgumentException>(()=>Depth(d,rise<0));Equal(new Length(4.5m),Depth(d,rise>0).Depth);}});
        test("published K sloped-seat chart matches all tabulated high depths",()=>
        {var cases=new[] {(.375m,3.5m),(.5m,3.5m),(1m,3.5m),(1.5m,4m),(2m,4m),(2.5m,4m),(3m,4.5m),(3.5m,4.5m),(4m,4.5m),(4.5m,5m),(5m,5m),(5.5m,5.5m),(6m,5.5m)};foreach(var (slope,depth) in cases) {var d=D() with {SlopeGeometry=new(new(slope*40))};Equal(new Length(depth),Depth(d,false,SeatDepthRule.KSlopedStandard2020,null).Depth);Equal(new Length(2.5m),Depth(d,true,SeatDepthRule.KSlopedStandard2020,null).Depth);}});
        test("negative slope selects the opposite high end",()=>
        {var d=D() with {SlopeGeometry=new(new(-20))};Equal(new Length(3.5m),Depth(d,true,SeatDepthRule.KSlopedStandard2020,null).Depth);Equal(new Length(2.5m),Depth(d,false,SeatDepthRule.KSlopedStandard2020,null).Depth);});
        test("sloped reference refuses ambiguous out-of-domain or combined end conditions",()=>
        {var d=D() with {SlopeGeometry=new(new(20))};foreach(var bad in new[] {d with {SlopeGeometry=new(new(10))},d with {SlopeGeometry=new(new(241))},d with {Left=d.Left with {TopExtension=new(1)}},d with {EndSkew=new(.1m,0)},d with {Slope="1:12"}}) Throws<ArgumentException>(()=>Depth(bad,false,SeatDepthRule.KSlopedStandard2020,null));Throws<ArgumentException>(()=>Depth(d,false,SeatDepthRule.KSlopedStandard2020,1));Throws<ArgumentException>(()=>SeatDepthReferences.Evaluate(d,false,new(SeatDepthRule.KSlopedStandard2020,null,false),BuiltInReferenceCatalog.Sji2020Asd));});
        test("reference requires numeric rise and a supported published catalog",()=>
        {Throws<ArgumentException>(()=>Depth(D() with {SlopeGeometry=null},true));Throws<ArgumentException>(()=>Depth(D() with {Designation="TEST"},true));Throws<ArgumentException>(()=>SeatDepthReferences.Evaluate(D(),true,new(SeatDepthRule.SpecialReaction2020,new(5),false),null));});
        test("reference provenance expires on geometry changes but not connection entry",()=>
        {var d=D();var r=Depth(d,true);d=d with {Left=d.Left with {BearingDepth=r.Depth,DepthReference=r}};Equal(true,SeatDepthReferences.IsCurrent(d,true));Equal(true,SeatDepthReferences.IsCurrent(d with {Left=d.Left with {Connection=C()}},true));Equal(false,SeatDepthReferences.IsCurrent(d with {SlopeGeometry=new(new(1))},true));Equal(false,SeatDepthReferences.IsCurrent(d with {Left=d.Left with {BearingDepth=new(6)}},true));});
        test("reference provenance does not split identical fabrication pieces",()=>
        {var d=D();var r=Depth(d,true);d=d with {Left=d.Left with {BearingDepth=r.Depth}};var other=d with {Left=d.Left with {DepthReference=r}};var j=new JoistInstance(Guid.NewGuid(),"P","S","J",d);Equal(PieceIdentity.Signature(j),PieceIdentity.Signature(j with {Definition=other}));Equal(1,BomProjection.BuildDraft(new(ProjectSnapshot.CurrentSchemaVersion,"Audit grouping",[j,j with {Id=Guid.NewGuid(),Definition=other}])).Length);});
        test("bulk depth reference previews and applies atomically with undo",()=>
        {var w=W();var before=ProjectStorage.Serialize(w.Project);w.ApplyDetailing(w.PreviewSeatDepthReferences(w.Project.Joists.Select(j=>j.Id),true,true,new(SeatDepthRule.SpecialReaction2020,new(5),false),false));Equal(true,w.Project.Joists.All(j=>SeatDepthReferences.IsCurrent(j.Definition,true)));Throws<ArgumentException>(()=>w.PreviewSeatDepthReferences([w.Project.Joists[0].Id],true,true,new(SeatDepthRule.SpecialReaction2020,new(5),false),false));w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));});
        test("native connection DWG and Excel include diagrams quantities and sources",()=>
        {var folder=Path.Combine(Path.GetTempPath(),"joist-connection-"+Guid.NewGuid());Directory.CreateDirectory(folder);try {var p=Demo();ExcelBomExporter.Save(Path.Combine(folder,"a.xlsx"),p);using(var z=ZipFile.OpenRead(Path.Combine(folder,"a.xlsx"))) {using var r=new StreamReader(z.GetEntry("xl/workbook.xml")!.Open());var xml=r.ReadToEnd();Equal(true,xml.Contains("Bolt Holes"));Equal(true,xml.Contains("Connection Quantities"));Equal(true,xml.Contains("Seat Depth References"));}DwgExporter.Save(Path.Combine(folder,"a.dwg"),p,new("Connections",null));using var reader=new DwgReader(Path.Combine(folder,"a.dwg"));var doc=reader.Read();Equal(32,doc.Entities.OfType<Arc>().Count());Equal(4,doc.Entities.OfType<TextEntity>().Count(t=>t.Value.Contains("LOCAL SEAT PLAN")));}finally{Directory.Delete(folder,true);}});
    }
    internal static ProjectSnapshot Demo()
    {
        var w=W(); var ids=w.Project.Joists.Select(j=>j.Id).ToArray();
        for(var i=0;i<3;i++) w.ApplyDetailing(w.PreviewConnections([ids[i]],true,true,C((ConnectionHoleShape)i) with {Weld=i==0?C().Weld:i==1?C().Weld! with {Sides=FilletWeldSides.Both}:null,Thickness=i==2?null:C().Thickness}));
        var girder=w.Supports[2];w.ApplyDetailing(w.PreviewConnections([girder.Id],true,true,C(ConnectionHoleShape.TransverseSlot)));
        w.ApplyDetailing(w.PreviewSeatDepthReferences(ids.Take(3),true,true,new(SeatDepthRule.SpecialReaction2020,new(5),false),true));
        var sloped=w.Project.Joists[3];w.Replace(sloped with {Definition=sloped.Definition with {SlopeGeometry=new(new(20))}});
        w.ApplyDetailing(w.PreviewSeatDepthReferences([sloped.Id],true,true,new(SeatDepthRule.KSlopedStandard2020,null,true),true));
        w.ApplyMarks(w.PreviewMarks(new()));w.ApplyGirderMarks(w.PreviewGirderMarks(new()));
        for(var i=0;i<3;i++) w.AddAnnotation(Diagram(ids[i],true,i));w.AddAnnotation(Diagram(girder.Id,false,3));
        w.AddAnnotation(new(Guid.NewGuid(),"Connections",AnnotationKind.Note,P(0,660),default,"V21 SYNTHETIC SEAT / CONNECTION STUDY - ENTERED DETAILS, NO STRENGTH DESIGN","",1,null,[]));
        return w.Project;
    }
    internal static void WriteDemo(string directory)
    {
        var p=Demo();const string stem="connection-workflow-demo";ProjectStorage.Save(Path.Combine(directory,stem+".joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,stem+".xlsx"),p);
        var path=Path.Combine(directory,"export-reports.json");var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!;
        reports[stem]=DwgExporter.Save(Path.Combine(directory,stem+".dwg"),p,new("Connections",null));File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Equal<T>(T expected,T actual) {if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action) where T:Exception {try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
