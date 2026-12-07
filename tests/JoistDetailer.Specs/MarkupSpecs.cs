using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class MarkupSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static ProjectWorkspace W()=>ProjectWorkspace.FromSample(PieceMarker.Preview(MarkingSpecs.Demo(),new()).Result);
    private static DrawingAnnotation A(ProjectWorkspace w,AnnotationKind kind=AnnotationKind.LeaderNote)=>new(Guid.NewGuid(),"Demo",kind,P(-120,600),default,"Review recorded end condition","",1,null,[w.Project.Joists[0].Id])
    {DetailAnchors=[new(w.Project.Joists[0].Id,LabelAnchor.Midpoint,P(.125m,.0625m))],DetailNumber="1",SheetReference="S1"};
    private static DrawingAnnotation Dim(ProjectWorkspace w)=>A(w,AnnotationKind.PointDimension) with {Text="",Members=[],DetailAnchors=[new(null,LabelAnchor.Start,P(.125m,7)),new(null,LabelAnchor.Start,P(100.25m,20))],Start=P(200,40)};
    private static void Add(ProjectWorkspace w,DrawingAnnotation a)=>w.ApplyDetailing(w.PreviewDetailMarkup(a));
    internal static void Run(Action<string,Action> test)
    {
        test("detail anchor resolves exact member start midpoint end and free coordinates",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; Equal(P(50.125m,.0625m),new DrawingAnchor(j.Id,LabelAnchor.Start,P(.125m,.0625m)).Resolve(w.Project,"Demo"));
            Equal(P(50,240),new DrawingAnchor(j.Id,LabelAnchor.Midpoint,default).Resolve(w.Project,"Demo")); Equal(P(50,480),new DrawingAnchor(j.Id,LabelAnchor.End,default).Resolve(w.Project,"Demo"));
            Equal(P(.0001m,-.125m),new DrawingAnchor(null,LabelAnchor.Start,P(.0001m,-.125m)).Resolve(w.Project,"Demo"));
            Equal(P(1000,0),new DrawingAnchor(w.Supports[0].Id,LabelAnchor.End,default).Resolve(w.Project,"Demo"));
        });
        test("leader follows support movement and live mark changes without mutating joist properties",()=>
        {
            var w=W(); var a=A(w); var before=w.Project.Joists[0].Definition; Add(w,a); Equal(before,w.Project.Joists[0].Definition);
            var old=a.DetailAnchors[0].Resolve(w.Project,"Demo"); var s=w.Supports[1]; w.ReplaceSupport(s with {Start=P(0,500),End=P(1000,500)});
            Equal(old.Y+new Length(10),a.DetailAnchors[0].Resolve(w.Project,"Demo").Y); Equal(true,a.Geometry(w.Project).Labels[0].Text.Contains("*"));
            w.ApplyMarks(w.PreviewMarks(new() {JoistPrefix="NEW"})); Equal(true,a.Geometry(w.Project).Labels[0].Text.StartsWith("NEW1"));
        });
        test("multiline leader text becomes separate upright labels with exact spacing",()=>
        {
            var w=W(); var a=A(w) with {Text="First line\r\nSecond line",ShowMemberSummary=false,DetailTextHeight=new(4)}; Add(w,a);
            var labels=a.Geometry(w.Project).Labels; Equal(2,labels.Length); Equal("First line",labels[0].Text); Equal(new Length(7.2m),labels[0].At.Y-labels[1].At.Y); Equal(new Length(4),labels[0].TextHeight);
            var dimension=Dim(w) with {Text="First caption\r\nSecond caption",DetailTextHeight=new(4)}; Add(w,dimension);
            var captions=dimension.Geometry(w.Project).Labels; Equal(2,captions.Length); Equal("Second caption",captions[1].Text); Equal(new Length(7.2m),captions[0].At.Y-captions[1].At.Y); Equal(dimension.Start.Y+new Length(12),captions[1].At.Y);
        });
        test("horizontal and vertical dimensions measure projections with source extension origins",()=>
        {
            var w=W(); var a=Dim(w); Add(w,a); var d=a.Geometry(w.Project).Dimensions.Single(); Equal(new Length(100.125m),d.Measurement); Equal(P(.125m,40),d.Start); Equal(P(.125m,7),d.FirstOrigin);
            a=a with {Id=Guid.NewGuid(),DimensionDirection=DimensionDirection.Vertical}; Add(w,a); d=a.Geometry(w.Project).Dimensions.Single(); Equal(new Length(13),d.Measurement); Equal(P(200,7),d.Start); Equal(P(100.25m,20),d.SecondOrigin);
        });
        test("both dimension anchors can reference opposite ends of the same member",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; var a=Dim(w) with {Members=[j.Id],DimensionDirection=DimensionDirection.Vertical,DetailAnchors=[new(j.Id,LabelAnchor.Start,default),new(j.Id,LabelAnchor.End,default)]}; Add(w,a);
            Equal(new Length(480),a.Geometry(w.Project).Dimensions.Single().Measurement);
            var s=w.Supports[1]; w.ReplaceSupport(s with {Start=P(0,500),End=P(1000,500)}); Equal(new Length(500),a.Geometry(w.Project).Dimensions.Single().Measurement);
        });
        test("detail markup rejects missing cross-plan unplaced and inconsistent references atomically",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var a=A(w);
            foreach(var bad in new[] {a with {Plan="Other"},a with {Members=[]},a with {DetailAnchors=[]},a with {DetailAnchors=default},a with {DetailTextHeight=new(0)},a with {TextRotationDegrees=90},a with {Members=[Guid.NewGuid()]},a with {DetailAnchors=[new(Guid.Empty,LabelAnchor.Start,default)]},a with {Text=new string('x',5001)},a with {BridgingStations=default}})
                Throws<ArgumentException>(()=>w.PreviewDetailMarkup(bad));
            Equal(before,ProjectStorage.Serialize(w.Project)); var j=w.Project.Joists[0]; w.Replace(j with {Placement=null}); Throws<ArgumentException>(()=>w.PreviewDetailMarkup(a));
        });
        test("zero projected dimensions and coincident leaders reject before creating objects",()=>
        {
            var w=W(); var a=Dim(w) with {DetailAnchors=[new(null,LabelAnchor.Start,P(0,1)),new(null,LabelAnchor.Start,P(0,2))]}; Throws<ArgumentException>(()=>w.PreviewDetailMarkup(a));
            var leader=A(w) with {Start=A(w).DetailAnchors[0].Resolve(w.Project,"Demo")}; Throws<ArgumentException>(()=>w.PreviewDetailMarkup(leader)); Equal(0,w.Project.Annotations.Length);
        });
        test("callout bubbles retain references and route leaders outside both horizontal and vertical landings",()=>
        {
            var w=W(); var a=A(w,AnnotationKind.DetailCallout); Add(w,a); var g=a.Geometry(w.Project); Equal(2,g.Arcs.Length); Equal("1,S1",string.Join(',',g.Labels.Select(l=>l.Text)));
            var tip=a.DetailAnchors[0].Resolve(w.Project,"Demo"); var b=a with {Id=Guid.NewGuid(),Start=P(200,tip.Y.Inches+1)}; Add(w,b);
            var v=b.Geometry(w.Project); var r=v.Arcs[0].Radius; Equal(true,v.Lines.Any(l=>l.End==new PlanPoint(b.Start.X-r,b.Start.Y)));
            Throws<ArgumentException>(()=>w.PreviewDetailMarkup(a with {DetailNumber=""})); Throws<ArgumentException>(()=>w.PreviewDetailMarkup(a with {SheetReference="bad\nref"}));
        });
        test("markup preview stale guard and undo restore the exact source",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var preview=w.PreviewDetailMarkup(A(w)); Equal(before,ProjectStorage.Serialize(w.Project));
            w.ApplyDetailing(preview); Throws<InvalidOperationException>(()=>w.ApplyDetailing(preview)); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); w.Redo(); Equal(1,w.Project.Annotations.Length);
        });
        test("free annotation copy translates points while linked copy relocates only label",()=>
        {
            var w=W(); var free=Dim(w); Add(w,free); var a=w.CopyAnnotation(free.Id,P(12,.125m)); Equal(P(12.125m,7.125m),a.DetailAnchors[0].Resolve(w.Project,"Demo")); Equal(free.Geometry(w.Project).Dimensions[0].Measurement,a.Geometry(w.Project).Dimensions[0].Measurement);
            var linked=A(w); Add(w,linked); var b=w.CopyAnnotation(linked.Id,P(12,24)); Equal(linked.DetailAnchors[0],b.DetailAnchors[0]); Equal(linked.Start.X+new Length(12),b.Start.X);
        });
        test("detach freezes leader geometry and rendered member text through later changes",()=>
        {
            var w=W(); var a=A(w); Add(w,a); var old=a.Geometry(w.Project); w.ApplyDetailing(w.PreviewDetachMarkup(a.Id)); var detached=w.Project.Annotations.Single();
            Equal(0,detached.Members.Length); Equal(true,old.Lines.SequenceEqual(detached.Geometry(w.Project).Lines)); Equal(true,old.Labels.Select(l=>l.Text).SequenceEqual(detached.Geometry(w.Project).Labels.Select(l=>l.Text)));
            w.ApplyMarks(w.PreviewMarks(new() {JoistPrefix="NEW"})); Equal(true,detached.Geometry(w.Project).Labels[0].Text.StartsWith("J1"));
        });
        test("dependent deletion includes linked details while detached annotations survive",()=>
        {
            var w=W(); var a=A(w); Add(w,a); var copy=w.CopyAnnotation(a.Id,P(100,0)); w.ApplyDetailing(w.PreviewDetachMarkup(copy.Id));
            Throws<ArgumentException>(()=>w.PreviewDeleteMembers(a.Members,false)); w.ApplyDetailing(w.PreviewDeleteMembers(a.Members,true)); Equal(copy.Id,w.Project.Annotations.Single().Id);
        });
        test("plan copies remap anchor ids and rename follows annotation plans",()=>
        {
            var w=W(); var a=A(w); Add(w,a); w.ApplyDetailing(w.PreviewCopyPlan("Demo","Upper")); var copy=w.Project.Annotations.Single(a=>a.Plan=="Upper");
            Equal(false,copy.DetailAnchors[0].MemberId==a.DetailAnchors[0].MemberId); Equal(true,copy.Members.Contains(copy.DetailAnchors[0].MemberId!.Value)); Equal(a.DetailAnchors[0].Resolve(w.Project,"Demo"),copy.DetailAnchors[0].Resolve(w.Project,"Upper"));
            w.ApplyDetailing(w.PreviewRenamePlan("Upper","Renamed")); Equal("Renamed",w.Project.Annotations.Single(t=>t.Id==copy.Id).Plan);
        });
        test("assembly rotations transform linked offsets free anchors and dimension direction",()=>
        {
            var w=W(); var a=Dim(w) with {Members=[w.Supports[0].Id],DetailAnchors=[new(w.Supports[0].Id,LabelAnchor.Start,P(.125m,.25m)),new(null,LabelAnchor.Start,P(900,100))]}; Add(w,a);
            var transform=new OrthogonalTransform(AssemblyTransform.Rotate90,default,P(2500,0)); w.ApplyDetailing(w.PreviewAssemblyTransform([w.Supports[0].Id],transform,true,true,true));
            var copy=w.Project.Annotations.Single(t=>t.Id!=a.Id); Equal(DimensionDirection.Vertical,copy.DimensionDirection);
            for(var i=0;i<2;i++) Equal(transform.Point(a.DetailAnchors[i].Resolve(w.Project,"Demo")),copy.DetailAnchors[i].Resolve(w.Project,"Demo"));
            Equal(a.Geometry(w.Project).Dimensions[0].Measurement,copy.Geometry(w.Project).Dimensions[0].Measurement);
        });
        test("reversed joist ends retain physical leader and dimension anchor positions",()=>
        {
            var w=W(); var a=A(w) with {DetailAnchors=[new(w.Project.Joists[0].Id,LabelAnchor.Start,P(.125m,1))]}; Add(w,a); var at=a.DetailAnchors[0].Resolve(w.Project,"Demo");
            w.ApplyDetailing(w.PreviewReverseJoistEnds(a.Members)); var next=w.Project.Annotations.Single(); Equal(LabelAnchor.End,next.DetailAnchors[0].Location); Equal(at,next.DetailAnchors[0].Resolve(w.Project,"Demo"));
        });
        test("joist end diagram shows exact signed end values and live reference and OAL",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; w.Replace(j with {Definition=j.Definition with {Left=new(new(-2.125m)),Right=new(new(5))}});
            var a=A(w,AnnotationKind.JoistEndDiagram) with {DetailAnchors=[]}; Add(w,a); var g=a.Geometry(w.Project); Equal(new Length(480),g.Dimensions[0].Measurement); Equal(new Length(482.875m),g.Dimensions[1].Measurement);
            Equal(true,g.Labels.Any(t=>t.Text.Contains("-2 1/8\""))); Equal(true,g.Labels.Any(t=>t.Text.Contains("RECORDED END DETAILS"))); Equal(true,g.Labels[0].Text.Contains("*"));
        });
        test("markup persistence upgrades schema six while older snapshots remain readable",()=>
        {
            var w=W(); Add(w,A(w)); var loaded=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project with {SchemaVersion=6})); Equal(11,loaded.SchemaVersion);
            Equal(w.Project.Annotations[0].DetailAnchors[0],loaded.Annotations[0].DetailAnchors[0]);
            var old=ProjectStorage.Deserialize(ProjectStorage.Serialize(MarkingSpecs.Demo() with {SchemaVersion=6})); Equal(11,old.SchemaVersion); Equal(0,old.Annotations.Length);
        });
        test("issued detail annotations keep archived coordinates after editing and undo",()=>
        {
            var w=W(); var a=A(w); Add(w,a); w.RecordIssue("A","Test","Synthetic"); var issue=w.Project.Issues.Single();
            w.ReplaceAnnotation(a with {Start=P(-200,650)}); Equal(a.Start,IssueHistory.ReadSnapshot(issue).Annotations.Single().Start); Equal(true,IssueHistory.Compare(w.Project,issue).Any(d=>d.ObjectType=="Annotation"));
            w.Undo(); Equal(a.Start,w.Project.Annotations.Single().Start); Equal(issue,w.Project.Issues.Single());
        });
        test("native point dimensions retain real origins projected measurements and editable callout arcs",()=>WithFolder(folder=>
        {
            var w=W(); var a=Dim(w); Add(w,a); Add(w,A(w,AnnotationKind.DetailCallout));
            var path=Path.Combine(folder,"detail.dwg"); var report=DwgExporter.Save(path,w.Project,new("Demo",null)); Equal(1,report.Dimensions);
            var doc=DwgReader.Read(path); var d=doc.Entities.OfType<DimensionLinear>().Single(); Near(100.125,d.Measurement); Near(7,d.FirstPoint.Y); Near(20,d.SecondPoint.Y); Near(40,d.DefinitionPoint.Y);
            Equal(2,doc.Entities.OfType<Arc>().Count());
        }));
        test("detail workbook reconciles linked coordinates labels measurements and saved references",()=>WithFolder(folder=>
        {
            var p=Demo(); var path=Path.Combine(folder,"detail.xlsx"); ExcelBomExporter.Save(path,p); using var zip=ZipFile.OpenRead(path); using var stream=zip.GetEntry("xl/worksheets/sheet12.xml")!.Open(); var xml=XDocument.Load(stream).ToString();
            Equal(true,xml.Contains("Anchor location")); Equal(true,xml.Contains("DetailCallout")); Equal(true,xml.Contains("JoistEndDiagram")); Equal(true,xml.Contains("Detail study"));
            Equal(true,DeliverablePackage.Preview(p).CanExport);
        }));
        test("DWG dimension blocks use readable plot-scaled text and explicit extension visibility",()=>WithFolder(folder=>
        {
            var w=W(); Add(w,Dim(w)); Add(w,Dim(w) with {Id=Guid.NewGuid(),DimensionDirection=DimensionDirection.Vertical}); w.AddAnnotation(new(Guid.NewGuid(),"Demo",AnnotationKind.SupportDimensions,P(-100,0),default,"","",1,null,w.Supports.Select(s=>s.Id).ToImmutableArray()));
            var path=Path.Combine(folder,"dimensions.dwg"); DwgExporter.Save(path,w.Project,new("Demo",null)); var doc=DwgReader.Read(path);
            foreach(var d in doc.Entities.OfType<DimensionLinear>())
            {
                var text=d.Block.Entities.OfType<MText>().Single(); Near(1,d.Style.ScaleFactor); Near(.1*w.Settings.DrawingScaleDenominator,text.Height); Near(d.Rotation,text.Rotation);
                var clearance=d.Rotation==0?text.InsertPoint.Y-d.DefinitionPoint.Y:d.DefinitionPoint.X-text.InsertPoint.X;
                Near(d.Style.DimensionLineGap+text.Height*.5,clearance); Equal(true,d.IsTextUserDefinedLocation);
            }
            foreach(var detail in doc.Entities.OfType<DimensionLinear>().Where(d=>d.Style.Name=="JD_DETAIL")) {Equal(false,detail.Style.SuppressFirstExtensionLine); Equal(false,detail.Style.SuppressSecondExtensionLine); Equal(true,detail.Block.Entities.OfType<Line>().Count()>=3);}
            Equal(true,doc.Entities.OfType<DimensionLinear>().All(d=>!d.Style.SuppressFirstExtensionLine && !d.Style.SuppressSecondExtensionLine));
        }));
    }
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(GirderSpecs.Demo()); w.ApplyDetailing(w.PreviewRenamePlan("Girder study","Detail study"));
        var plan=w.Project.Plans.Single(); w.SetPlan(plan with {Title="DETAIL ANNOTATIONS — SYNTHETIC STUDY",SheetNumber="J-171"}); var j=w.Project.Joists[0];
        var leader=new DrawingAnnotation(Guid.NewGuid(),"Detail study",AnnotationKind.LeaderNote,P(-250,650),default,"Check recorded end condition\nSynthetic coordination note","",1,null,[j.Id]) {DetailAnchors=[new(j.Id,LabelAnchor.Midpoint,P(.125m,.0625m))]}; Add(w,leader);
        Add(w,leader with {Id=Guid.NewGuid(),Kind=AnnotationKind.DetailCallout,Start=P(-150,150),Text="",DetailNumber="1",SheetReference="S-2",DetailAnchors=[new(w.Supports[0].Id,LabelAnchor.Start,default)],Members=[w.Supports[0].Id]});
        Add(w,leader with {Id=Guid.NewGuid(),Kind=AnnotationKind.PointDimension,Start=P(-100,580),Text="Support reference distance",Members=w.Supports.Select(s=>s.Id).ToImmutableArray(),DetailAnchors=w.Supports.Select(s=>new DrawingAnchor(s.Id,LabelAnchor.Start,default)).ToImmutableArray(),DimensionDirection=DimensionDirection.Vertical});
        Add(w,leader with {Id=Guid.NewGuid(),Kind=AnnotationKind.PointDimension,Start=P(100,620),Text="Free reference offset",Members=[],DetailAnchors=[new(null,LabelAnchor.Start,P(100.125m,480)),new(null,LabelAnchor.Start,P(350.25m,400))]});
        Add(w,leader with {Id=Guid.NewGuid(),Kind=AnnotationKind.JoistEndDiagram,Start=P(1150,-380),Text="",Members=[j.Id],DetailAnchors=[]});
        w.RecordIssue("B","Software demo","Detail annotation study; synthetic values");
        return w.Project with {ProjectName="V17 detail annotation demo — synthetic"};
    }
    internal static void WriteDemo(string directory)
    {
        var p=Demo(); Directory.CreateDirectory(directory); ProjectStorage.Save(Path.Combine(directory,"markup-workflow-demo.joist.json"),p); ExcelBomExporter.Save(Path.Combine(directory,"markup-workflow-demo.xlsx"),p);
        var path=Path.Combine(directory,"export-reports.json"); var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!;
        reports["markup-workflow-demo"]=DwgExporter.Save(Path.Combine(directory,"markup-workflow-demo.dwg"),p,new("Detail study",null)); File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Equal<T>(T expected,T actual) {if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Near(double expected,double actual) {if(Math.Abs(expected-actual)>1e-8) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action) where T:Exception {try {action();} catch(T) {return;} throw new Exception("Expected "+typeof(T).Name);}
    private static void WithFolder(Action<string> action) {var p=Path.Combine(Path.GetTempPath(),"jd-markup-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(p); try {action(p);} finally {Directory.Delete(p,true);} }
}
