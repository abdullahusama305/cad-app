using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class AssemblySpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static ProjectWorkspace W()=>ProjectWorkspace.FromSample(DetailingSpecs.Demo());
    private static void Targets(ProjectWorkspace w,OrthogonalTransform t)
    {
        foreach(var group in w.Supports.Where(s=>s.Kind==SupportKind.Column).GroupBy(s=>s.PlanId))
            TestReferenceData.GuidePoints(w,group.Key,group.SelectMany(s=>new[]{s.Start,t.Point(s.Start)}));
    }
    private static Guid[] All(ProjectWorkspace w)=>w.Supports.Select(s=>s.Id).Concat(w.Project.Joists.Select(j=>j.Id)).ToArray();
    private static void Bridge(ProjectWorkspace w,Length? station=null)=>w.ApplyDetailing(w.PreviewBridgingRows(w.Project.Joists.Select(j=>j.Id),AnnotationKind.HorizontalBridging,BridgingPlane.Top,"BR","TEST ANGLE","01",17,station??new(120),new(120),2));
    internal static void Run(Action<string,Action> test)
    {
        test("orthogonal transforms retain exact fractions with inverse rotations and mirrors",()=>
        {
            var p=P(.125m,-20.0625m); var pivot=P(7.5m,11.25m); var r=new OrthogonalTransform(AssemblyTransform.Rotate90,pivot,default); var q=p;
            for(var i=0;i<4;i++) q=r.Point(q); Equal(p,q);
            foreach(var op in new[] {AssemblyTransform.MirrorVertical,AssemblyTransform.MirrorHorizontal}) {var m=new OrthogonalTransform(op,pivot,default); Equal(p,m.Point(m.Point(p)));}
            Equal(P(0,1),new OrthogonalTransform(AssemblyTransform.Rotate90,default,default).Point(P(1,0)));
            Throws<ArgumentException>(()=>new OrthogonalTransform((AssemblyTransform)99,default,default).Point(p));
            Throws<OverflowException>(()=>new OrthogonalTransform(AssemblyTransform.Rotate90,default,P(decimal.MaxValue,0)).Point(P(0,-1)));
        });
        test("incomplete assembly selection and grid detachment require explicit choices",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var t=new OrthogonalTransform(AssemblyTransform.Rotate90,default,P(2000,0));
            Throws<ArgumentException>(()=>w.PreviewAssemblyTransform([w.Project.Joists[0].Id],t,true,false,true));
            Throws<ArgumentException>(()=>w.PreviewAssemblyTransform(All(w),t,true,true,false)); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("rotated copy remaps bearings columns dimensions and bridging without changing source",()=>
        {
            var w=W(); Bridge(w); var source=w.Project; var t=new OrthogonalTransform(AssemblyTransform.Rotate90,P(.125m,.25m),P(2000,0));
            Targets(w,t); source=w.Project; var preview=w.PreviewAssemblyTransform([source.Joists[0].Id],t,true,true,true); w.ApplyDetailing(preview);
            Equal(36,w.Project.Joists.Length); Equal(8,w.Supports.Length); Equal(true,source.Joists.All(j=>w.Project.Joists.Contains(j)));
            var added=w.Project.Joists.Skip(18).ToArray(); Equal(true,added.All(j=>j.IsTemporaryMark && j.AutomaticMark is null));
            for(var i=0;i<added.Length;i++) {var a=PlacementOperations.Resolve(source.Joists[i].Placement!,source.Supports,"Demo"); var b=PlacementOperations.Resolve(added[i].Placement!,w.Supports,"Demo"); Equal(t.Point(a.Start),b.Start); Equal(t.Point(a.End),b.End); Equal(source.Joists[i].Definition,added[i].Definition);}
            Equal(4,w.Project.Annotations.Count(a=>a.IsLinkedBridging)); Equal(true,w.Supports.Skip(4).All(s=>s.StartGrid is null && s.EndGrid is null));
            var copyBeam=w.Supports.Skip(4).First(s=>s.StartColumn is not null); Equal(true,w.Supports.Skip(4).Any(s=>s.Id==copyBeam.StartColumn!.ColumnId));
            w.Undo(); Equal(ProjectStorage.Serialize(source),ProjectStorage.Serialize(w.Project)); w.Redo(); Equal(36,w.Project.Joists.Length);
        });
        test("rotating in place preserves identity issued history and linked annotation measurements",()=>
        {
            var w=W(); Bridge(w); var source=w.Project; var t=new OrthogonalTransform(AssemblyTransform.Rotate270,default,P(1500,1500));
            Targets(w,t); source=w.Project; var p=w.PreviewAssemblyTransform(All(w),t,false,true,true); w.ApplyDetailing(p);
            foreach(var j in w.Project.Joists) Equal(PieceIdentity.Signature(source.Joists.Single(o=>o.Id==j.Id)),PieceIdentity.Signature(j));
            Equal(source.Issues[0],w.Project.Issues[0]); Equal(false,w.Bom.Any(r=>r.NeedsRemark));
            foreach(var a in source.Annotations.Where(a=>a.IsLinkedBridging))
                Equal(true,LinkedBridging.Points(source,a).Select(t.Point).ToHashSet().SetEquals(LinkedBridging.Points(w.Project,w.Project.Annotations.Single(o=>o.Id==a.Id))));
            Equal(true,source.Annotations.Where(a=>a.Members.IsEmpty).All(a=>w.Project.Annotations.Contains(a)));
            Throws<InvalidOperationException>(()=>w.ApplyDetailing(p));
        });
        test("mirror preserves physical end definitions label vectors and reversible geometry",()=>
        {
            var w=W(); var source=w.Project; var t=new OrthogonalTransform(AssemblyTransform.MirrorVertical,P(1000,0),default); Targets(w,t);
            w.ApplyDetailing(w.PreviewAssemblyTransform(All(w),t,false,true,true));
            var j=w.Project.Joists[0]; Equal(source.Joists[0].Definition,j.Definition); Equal(t.Vector(source.Joists[0].Label!.Offset),j.Label!.Offset);
            w.ApplyDetailing(w.PreviewAssemblyTransform(All(w),t,false,true,true));
            foreach(var s in source.Supports) Equal(s.Start,w.Supports.Single(o=>o.Id==s.Id).Start);
        });
        test("assembly collisions fail without adding members or history",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.PreviewAssemblyTransform(All(w),new(AssemblyTransform.MirrorHorizontal,P(0,240),default),true,true,true)); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("assembly operations reject mixed plans and unplaced joists",()=>
        {
            var w=W(); w.ApplyDetailing(w.PreviewCopyPlan("Demo","Other")); var t=new OrthogonalTransform(AssemblyTransform.Rotate90,default,default);
            Throws<ArgumentException>(()=>w.PreviewAssemblyTransform(All(w),t,true,true,true));
            var free=w.Project.Joists[0] with {Id=Guid.NewGuid(),PieceMark="P_FREE",Placement=null,FollowLeftTemplate=false,FollowRightTemplate=false,Definition=w.Project.Joists[0].Definition with {LeftTemplate=null,RightTemplate=null}}; w.Add(free);
            Throws<ArgumentException>(()=>w.PreviewAssemblyTransform([free.Id],t,true,true,true));
        });
        test("linked bridging repeats exact stations and derives all adjacent bay segments",()=>
        {
            var w=W(); Bridge(w,new(120.125m)); var rows=w.Project.Annotations.Where(a=>a.IsLinkedBridging).ToArray(); Equal(2,rows.Length);
            Equal(17,rows[0].Geometry(w.Project).Lines.Length); Equal(new Length(120.125m),LinkedBridging.Points(w.Project,rows[0])[0].Y);
            Equal(new Length(240.125m),LinkedBridging.Points(w.Project,rows[1])[0].Y); Equal(17,rows[0].Quantity); Equal(BridgingPlane.Top,rows[0].BridgingPlane);
            w.Undo(); Equal(0,w.Project.Annotations.Count(a=>a.IsLinkedBridging));
        });
        test("linked bridging follows support edits and rejects shortening past a row atomically",()=>
        {
            var w=W(); Bridge(w); var row=w.Project.Annotations.First(a=>a.IsLinkedBridging); var b=w.Supports.First(s=>s.Kind==SupportKind.Beam);
            w.ReplaceSupport(b with {End=P(1100,0),EndGrid=null}); Equal(18,LinkedBridging.Points(w.Project,row).Length);
            var column=w.Supports.First(s=>s.Kind==SupportKind.Column && s.Start.Y.Inches==480); var endBeam=w.Supports.First(s=>s.Kind==SupportKind.Beam && s.Start.Y.Inches==480);
            w.AttachSupportToColumn(endBeam.Id,true,null); w.AttachSupport(endBeam.Id,false,null); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.ReplaceSupport(w.Supports.Single(s=>s.Id==endBeam.Id) with {Start=P(0,200),End=P(1000,200)})); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("invalid bridging stations duplicate anchors and metadata reject transactionally",()=>
        {
            var w=W(); var ids=w.Project.Joists.Select(j=>j.Id); var before=ProjectStorage.Serialize(w.Project);
            foreach(var station in new[] {-1,481}) Throws<ArgumentException>(()=>w.PreviewBridgingRows(ids,AnnotationKind.CrossBridging,BridgingPlane.Bottom,"BR","ANGLE","",1,new(station),new(120),1));
            Throws<ArgumentException>(()=>w.PreviewBridgingRows(ids,AnnotationKind.Note,BridgingPlane.Top,"BR","ANGLE","",1,new(100),new(120),1));
            Throws<ArgumentException>(()=>w.PreviewBridgingRows(ids,AnnotationKind.CrossBridging,BridgingPlane.Top,"BR","","",1,new(100),new(120),1));
            Throws<ArgumentException>(()=>w.PreviewBridgingRows(ids,AnnotationKind.CrossBridging,BridgingPlane.Top,"BR","ANGLE","",1,new(100),new(0),2)); Equal(before,ProjectStorage.Serialize(w.Project));
            Bridge(w); Throws<ArgumentException>(()=>Bridge(w)); var a=w.Project.Annotations.First(a=>a.IsLinkedBridging);
            Throws<ArgumentException>(()=>w.ReplaceAnnotation(a with {BridgingStations=[new(10)]}));
            Throws<ArgumentException>(()=>w.ReplaceAnnotation(a with {BridgingStations=a.BridgingStations.SetItem(0,new(121))}));
        });
        test("bridging copy changes stations along members and blocks transverse copies",()=>
        {
            var w=W(); Bridge(w); var a=w.Project.Annotations.First(a=>a.IsLinkedBridging); var copy=w.CopyAnnotation(a.Id,P(0,12.125m));
            Equal(new Length(132.125m),copy.BridgingStations[0]); Equal(new Length(132.125m),LinkedBridging.Points(w.Project,copy)[0].Y);
            Throws<ArgumentException>(()=>w.CopyAnnotation(a.Id,P(1,0))); Throws<ArgumentException>(()=>w.CopyAnnotation(a.Id,P(0,500)));
        });
        test("new bridging rows handle opposite member directions and separate top bottom rows",()=>
        {
            var w=W(); var first=w.Project.Joists[0]; w.ApplyDetailing(w.PreviewReverseJoistEnds([first.Id]));
            Bridge(w); var row=w.Project.Annotations.First(a=>a.IsLinkedBridging); Equal(new Length(120),row.BridgingStations[0]); Equal(new Length(360),row.BridgingStations[1]);
            Equal(new Length(360),LinkedBridging.Points(w.Project,row)[0].Y);
            w.ApplyDetailing(w.PreviewBridgingRows(row.Members,AnnotationKind.HorizontalBridging,BridgingPlane.Bottom,"BOTTOM","TEST ANGLE","01",17,new(120),new(120),2)); Equal(4,w.Project.Annotations.Count(a=>a.IsLinkedBridging));
            var copied=w.CopyAnnotation(row.Id,P(0,12)); Equal(new Length(108),copied.BridgingStations[0]); Equal(new Length(372),copied.BridgingStations[1]);
        });
        test("bridging boundaries and large runs validate before committing",()=>
        {
            var w=W(); var ids=w.Project.Joists.Select(j=>j.Id); var preview=w.PreviewBridgingRows(ids,AnnotationKind.UpliftBridging,BridgingPlane.Both,"END","TEST","A",1,new(0),new(480),2);
            Equal(2,preview.Result.Annotations.Count(a=>a.IsLinkedBridging));
            Throws<ArgumentException>(()=>w.PreviewBridgingRows(ids,AnnotationKind.HorizontalBridging,BridgingPlane.Top,"B","TEST","A",1,new(0),new(.1m),1000));
        });
        test("detaching a linked row retains its current geometry and removes deletion dependencies",()=>
        {
            var w=W(); Bridge(w); var a=w.Project.Annotations.First(x=>x.IsLinkedBridging); var points=LinkedBridging.Points(w.Project,a);
            w.ReplaceAnnotation(a with {Members=[],BridgingStations=[],Start=points[0],End=points[^1]});
            var detached=w.Project.Annotations.Single(x=>x.Id==a.Id); Equal(points[0],detached.Geometry(w.Project).Lines[0].Start); Equal(points[^1],detached.Geometry(w.Project).Lines[0].End);
            w.ApplyDetailing(w.PreviewDeleteMembers([w.Project.Joists[0].Id],true)); Equal(true,w.Project.Annotations.Contains(detached));
        });
        test("reversing one joist keeps bridging positions end templates and label anchor physical",()=>
        {
            var w=W(); Bridge(w); var original=w.Project.Joists[0]; var d=original.Definition with {Right=new(new(3)),RightTemplate=null}; w.Replace(original with {Definition=d,FollowRightTemplate=false});
            w.ApplyMarks(w.PreviewMarks(new())); var source=w.Project; var a=source.Annotations.First(a=>a.IsLinkedBridging); var before=LinkedBridging.Points(source,a);
            w.ApplyDetailing(w.PreviewReverseJoistEnds([original.Id])); var j=w.Project.Joists.Single(j=>j.Id==original.Id);
            Equal(d.Right,j.Definition.Left); Equal(d.Left,j.Definition.Right); Equal(d.LeftTemplate,j.Definition.RightTemplate); Equal(true,j.FollowRightTemplate); Equal(false,j.FollowLeftTemplate);
            Equal(LabelAnchor.End,j.Label!.Anchor); Equal(true,PieceIdentity.IsStale(j));
            Equal(true,before.SequenceEqual(LinkedBridging.Points(w.Project,w.Project.Annotations.Single(x=>x.Id==a.Id)))); Equal(source.Issues[0],w.Project.Issues[0]);
            w.ApplyDetailing(w.PreviewReverseJoistEnds([original.Id])); Equal(ProjectStorage.Serialize(source),ProjectStorage.Serialize(w.Project));
        });
        test("deleting a bridged member requires reviewing the dependent rows",()=>
        {
            var w=W(); Bridge(w); var id=w.Project.Joists.Last().Id; Throws<ArgumentException>(()=>w.PreviewDeleteMembers([id],false));
            w.ApplyDetailing(w.PreviewDeleteMembers([id],true)); Equal(0,w.Project.Annotations.Count(a=>a.IsLinkedBridging)); w.Undo(); Equal(2,w.Project.Annotations.Count(a=>a.IsLinkedBridging));
        });
        test("plan copy remaps bridging anchors while retaining exact stations",()=>
        {
            var w=W(); Bridge(w); w.ApplyDetailing(w.PreviewCopyPlan("Demo","Copy"));
            foreach(var a in w.Project.Annotations.Where(a=>a.Plan=="Copy" && a.IsLinkedBridging)) {Equal(18,LinkedBridging.Points(w.Project,a).Length); Equal(true,a.Members.All(id=>w.Project.Joists.Any(j=>j.Id==id && j.PlanId=="Copy")));}
        });
        test("linked bridging persistence promotes old projects to schema five and rejects malformed anchors",()=>
        {
            var w=ProjectWorkspace.FromSample(DetailingSpecs.Demo() with {SchemaVersion=4}); Bridge(w); var p=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)); Equal(11,p.SchemaVersion);
            Equal(18,p.Annotations.First(a=>a.IsLinkedBridging).BridgingStations.Length);
            foreach(var version in new[] {1,2,3,4}) Equal(version,ProjectStorage.Deserialize($"{{\"SchemaVersion\":{version},\"ProjectName\":\"Old\",\"Joists\":[]}}").SchemaVersion);
            var a=p.Annotations.First(a=>a.IsLinkedBridging); Throws<ArgumentException>(()=>ProjectStorage.Serialize(p with {Annotations=p.Annotations.Replace(a,a with {Members=a.Members.SetItem(0,Guid.NewGuid())})}));
        });
        test("V15 native DWG includes transformed bridging bay geometry and exact workbook anchors",()=>WithFolder(folder=>
        {
            var p=Demo(); var report=DwgExporter.Save(Path.Combine(folder,"assembly.dwg"),p,new("Assembly study",p.ReferenceSystems[0].Id)); Equal(36,report.PlacedJoists);
            var read=DwgReader.Read(Path.Combine(folder,"assembly.dwg")); Equal(103,read.Entities.OfType<Line>().Count(l=>l.Layer.Name=="BRIDGING"));
            Equal(true,read.Entities.OfType<TextEntity>().Any(t=>t.Value.Contains("LINK-1"))); Equal(6,p.Annotations.Count(a=>a.IsLinkedBridging));
            ExcelBomExporter.Save(Path.Combine(folder,"assembly.xlsx"),p); using var zip=ZipFile.OpenRead(Path.Combine(folder,"assembly.xlsx")); using var stream=zip.GetEntry("xl/worksheets/sheet7.xml")!.Open(); var xml=XDocument.Load(stream).ToString();
            Equal(true,xml.Contains("Stations from start")); Equal(true,xml.Contains("LINK-3")); Equal(true,xml.Contains("3'-4\""));
        }));
        test("DWG summary metadata survives every page-boundary title length without losing user fields",()=>WithFolder(folder=>
        {
            var p=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"cad-interaction-demo.joist.json"));
            for(var n=0;n<128;n++)
            {
                var title="Unicode 工程 "+new string('x',n); var path=Path.Combine(folder,"metadata.dwg");
                DwgExporter.Save(path,p with {ProjectName=title},new(p.Supports[0].PlanId,p.ReferenceSystems[0].Id)); var info=DwgReader.Read(path).SummaryInfo;
                Equal(title,info.Title); Equal(p.Information.Detailer,info.Author);
                Equal(true,info.Properties["JoistDetailerWriter"].StartsWith("ACadSharp 3.8.0"));
                var size=66+2L*new[] {info.Title,info.Subject,info.Author,info.Keywords,info.Comments,info.LastSavedBy,info.RevisionNumber,info.HyperlinkBase}.Sum(s=>s.Length)+info.Properties.Sum(t=>8L+2L*(t.Key.Length+t.Value.Length));
                Equal(true,size%256==0 || size%256>=12);
            }
        }));
    }
    internal static ProjectSnapshot Demo()
    {
        var w=W(); w.ApplyDetailing(w.PreviewRenamePlan("Demo","Assembly study"));
        w.SetPlan(new(Guid.NewGuid(),"Assembly study","FRAMING AND LINKED BRIDGING STUDY","J-151","A") {ReferenceSystemId=w.ReferenceSystems[0].Id,ScaleDenominator=96});
        w.ApplyDetailing(w.PreviewBridgingRows(w.Project.Joists.Select(j=>j.Id),AnnotationKind.CrossBridging,BridgingPlane.Both,"LINK","TEST ANGLE — USER SPECIFIED","01",17,new(40),new(120),3));
        var first=w.Project.Joists[0]; w.Replace(first with {Definition=first.Definition with {Right=new(new(3)),RightTemplate=null},FollowRightTemplate=false});
        w.ApplyDetailing(w.PreviewReverseJoistEnds([first.Id]));
        Targets(w,new(AssemblyTransform.Rotate90,default,P(1800,0)));
        w.ApplyDetailing(w.PreviewAssemblyTransform(All(w),new(AssemblyTransform.Rotate90,default,P(1800,0)),true,true,true));
        w.ApplyMarks(w.PreviewMarks(new())); return w.Project with {ProjectName="V15 assembly and bridging demo — synthetic"};
    }
    internal static void WriteDemo(string directory)
    {
        var p=Demo(); Directory.CreateDirectory(directory); ProjectStorage.Save(Path.Combine(directory,"assembly-workflow-demo.joist.json"),p); ExcelBomExporter.Save(Path.Combine(directory,"assembly-workflow-demo.xlsx"),p);
        var path=Path.Combine(directory,"export-reports.json"); var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!;
        reports["assembly-workflow-demo"]=DwgExporter.Save(Path.Combine(directory,"assembly-workflow-demo.dwg"),p,new("Assembly study",p.ReferenceSystems[0].Id));
        File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
        var metadataFolder=Path.Combine(directory,"Metadata-Boundaries"); Directory.CreateDirectory(metadataFolder);
        var small=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"cad-interaction-demo.joist.json")); var boundaries=new Dictionary<string,DwgExportReport>();
        for(var n=0;n<128;n++)
        {
            var name=$"metadata-{n:D3}";
            boundaries[name]=DwgExporter.Save(Path.Combine(metadataFolder,name+".dwg"),small with {ProjectName="Unicode 工程 "+new string('x',n)},new(small.Supports[0].PlanId,small.ReferenceSystems[0].Id));
        }
        File.WriteAllText(Path.Combine(metadataFolder,"export-reports.json"),JsonSerializer.Serialize(boundaries,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Equal<T>(T expected,T actual) {if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action) where T:Exception {try {action();} catch(T) {return;} throw new Exception("Expected "+typeof(T).Name);}
    private static void WithFolder(Action<string> action) {var p=Path.Combine(Path.GetTempPath(),"jd-assembly-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(p); try {action(p);} finally {Directory.Delete(p,true);} }
}
