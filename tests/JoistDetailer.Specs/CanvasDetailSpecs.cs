using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;

internal static class CanvasDetailSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static DrawingAnchor Free(decimal x,decimal y)=>new(null,LabelAnchor.Start,P(x,y));
    private static ProjectWorkspace W()=>ProjectWorkspace.FromSample(PieceMarker.Preview(MarkingSpecs.Demo(),new()).Result);
    private static CanvasDetailOptions Options(AnnotationKind kind=AnnotationKind.LeaderNote)=>new(kind) {Text="First note\nSecond note"};
    private static DrawingAnnotation Place(ProjectWorkspace w,string plan,CanvasDetailOptions options,params DrawingAnchor[] picks)
    {
        var session=new CanvasDetailSession(w.Project,plan,options); DrawingAnnotation? result=null;
        foreach(var point in picks) result=session.Pick(point);
        if(result is null) throw new Exception("Placement unfinished");
        w.ApplyDetailing(w.PreviewCanvasDetail(session.Source,result)); return result;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("canvas snaps retain exact member endpoints and midpoints and exclude other plans",()=>
        {
            var w=W(); var snaps=CanvasDetailing.Snaps(w.Project,"Demo").ToArray(); Equal((w.Supports.Length+w.Project.Joists.Length)*3,snaps.Length);
            var j=w.Project.Joists[0]; Equal(P(50,240),snaps.Single(s=>s.Anchor.MemberId==j.Id && s.Anchor.Location==LabelAnchor.Midpoint).Point);
            Equal(0,CanvasDetailing.Snaps(w.Project,"Absent").Count()); w.Replace(j with {Placement=null}); Equal(0,CanvasDetailing.Snaps(w.Project,"Demo").Count(s=>s.Anchor.MemberId==j.Id));
        });
        test("canvas options reject unsupported types and malformed content before activation",()=>
        {
            foreach(var bad in new[] {Options(AnnotationKind.Equipment),Options() with {TextHeight=new(0)},Options() with {Text="",ShowMemberSummary=false},Options(AnnotationKind.DetailCallout) with {SheetReference="\n"},Options() with {Direction=(DimensionDirection)9}})
                Throws<ArgumentException>(()=>new CanvasDetailSession(W().Project,"Demo",bad));
        });
        test("canvas hovering and partial picks never mutate the source or undo history",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var session=new CanvasDetailSession(w.Project,"Demo",Options());
            Equal<DrawingAnnotation?>(null,session.Preview(Free(1,2))); Equal<DrawingAnnotation?>(null,session.Pick(Free(1,2)));
            Equal(true,session.PickingLocation); var preview=session.Preview(Free(100,200))!; Equal(P(100,200),preview.Start);
            Equal(before,ProjectStorage.Serialize(w.Project)); Equal(false,w.CanUndo); Equal(false,session.Completed);
        });
        test("canvas final click creates exactly one undoable linked annotation",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var j=w.Project.Joists[0];
            var a=Place(w,"Demo",Options(),new(j.Id,LabelAnchor.End,default),Free(-100,600));
            Equal(j.Id,a.Members.Single()); Equal(1,w.Project.Annotations.Length); w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); w.Redo(); Equal(a.Id,w.Project.Annotations.Single().Id);
        });
        test("canvas cancel discards pending references and cannot be committed",()=>
        {
            var s=new CanvasDetailSession(W().Project,"Demo",Options()); s.Pick(Free(1,2)); s.Cancel(); Equal(0,s.Picks.Length);
            Throws<InvalidOperationException>(()=>s.Pick(Free(20,50))); Throws<InvalidOperationException>(()=>s.Preview(Free(20,50)));
        });
        test("completed canvas sessions cannot create duplicate annotations",()=>
        {
            var w=W(); var s=new CanvasDetailSession(w.Project,"Demo",Options()); s.Pick(Free(1,2)); var a=s.Pick(Free(20,50))!;
            Equal(true,s.Completed); Throws<InvalidOperationException>(()=>s.Pick(Free(20,50))); w.ApplyDetailing(w.PreviewCanvasDetail(s.Source,a)); Throws<InvalidOperationException>(()=>w.PreviewCanvasDetail(s.Source,a));
        });
        test("canvas dimension requires three clicks and rejects zero projection without advancing",()=>
        {
            var w=W(); var s=new CanvasDetailSession(w.Project,"Demo",Options(AnnotationKind.PointDimension)); s.Pick(Free(.125m,20));
            Throws<ArgumentException>(()=>s.Pick(Free(.125m,100))); Equal(1,s.Picks.Length);
            Equal<DrawingAnnotation?>(null,s.Pick(Free(100.25m,40))); var a=s.Pick(Free(0,90))!;
            Equal(new Length(100.125m),a.Geometry(w.Project).Dimensions[0].Measurement); Equal(P(.125m,20),a.Geometry(w.Project).Dimensions[0].FirstOrigin);
        });
        test("invalid final callout location retains points for a corrected final click",()=>
        {
            var s=new CanvasDetailSession(W().Project,"Demo",Options(AnnotationKind.DetailCallout)); s.Pick(Free(10,10));
            Throws<ArgumentException>(()=>s.Pick(Free(10,10))); Equal(false,s.Completed); Equal(true,s.PickingLocation); Equal(P(200,200),s.Pick(Free(200,200))!.Start);
        });
        test("canvas joist diagram requires a placed joist and records no point anchors",()=>
        {
            var w=W(); var s=new CanvasDetailSession(w.Project,"Demo",Options(AnnotationKind.JoistEndDiagram));
            Throws<ArgumentException>(()=>s.Pick(Free(0,0))); Throws<ArgumentException>(()=>s.Pick(new(w.Supports[0].Id,LabelAnchor.Start,default)));
            s.Pick(new(w.Project.Joists[0].Id,LabelAnchor.Midpoint,default)); var a=s.Pick(Free(1100,0))!; Equal(0,a.DetailAnchors.Length); Equal(w.Project.Joists[0].Id,a.Members.Single());
        });
        test("canvas member links follow support edits while free points retain coordinates",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; var linked=Place(w,"Demo",Options(),new(j.Id,LabelAnchor.End,default),Free(-100,600));
            var free=Place(w,"Demo",Options(),Free(50,480),Free(-100,700)); var support=w.Supports[1]; w.ReplaceSupport(support with {Start=P(0,600),End=P(1000,600)});
            Equal(P(50,600),linked.DetailAnchors[0].Resolve(w.Project,"Demo")); Equal(P(50,480),free.DetailAnchors[0].Resolve(w.Project,"Demo"));
        });
        test("label grip moves only presentation preserving free and linked reference coordinates",()=>
        {
            var w=W(); var a=Place(w,"Demo",Options(AnnotationKind.PointDimension),Free(1,20),new(w.Supports[0].Id,LabelAnchor.End,default),Free(10,90));
            var b=CanvasDetailing.MoveLabel(a,P(200,300)); w.ApplyDetailing(w.PreviewCanvasDetail(w.Project,b));
            Equal(true,a.DetailAnchors.SequenceEqual(b.DetailAnchors)); Equal(a.Geometry(w.Project).Dimensions[0].Measurement,b.Geometry(w.Project).Dimensions[0].Measurement); Equal(P(200,300),b.Start);
        });
        test("point grip relinking deduplicates members and supports explicit free conversion",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; var a=Place(w,"Demo",Options(AnnotationKind.PointDimension) with {Direction=DimensionDirection.Vertical},new(j.Id,LabelAnchor.Start,default),new(j.Id,LabelAnchor.End,default),Free(-100,0));
            Equal(1,a.Members.Length); var b=CanvasDetailing.Reanchor(a,0,Free(10,20)); Equal(1,b.Members.Length);
            b=CanvasDetailing.Reanchor(b,1,Free(30,200)); Equal(0,b.Members.Length); w.ApplyDetailing(w.PreviewCanvasDetail(w.Project,b)); Equal(new Length(180),b.Geometry(w.Project).Dimensions[0].Measurement);
        });
        test("invalid grip edits fail atomically including missing cross-plan and zero dimensions",()=>
        {
            var w=W(); var a=Place(w,"Demo",Options(AnnotationKind.PointDimension),Free(1,20),Free(100,40),Free(10,90)); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>CanvasDetailing.Reanchor(a,2,Free(1,20)));
            foreach(var anchor in new[] {Free(1,50),new DrawingAnchor(Guid.NewGuid(),LabelAnchor.Start,default)})
                Throws<ArgumentException>(()=>w.PreviewCanvasDetail(w.Project,CanvasDetailing.Reanchor(a,1,anchor)));
            Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("canvas commit rejects project changes since the command began",()=>
        {
            var w=W(); var s=new CanvasDetailSession(w.Project,"Demo",Options()); s.Pick(Free(1,2)); var a=s.Pick(Free(200,200))!;
            w.ReplaceSettings(w.Settings with {ObjectSnapEnabled=!w.Settings.ObjectSnapEnabled}); Throws<InvalidOperationException>(()=>w.PreviewCanvasDetail(s.Source,a)); Equal(0,w.Project.Annotations.Length);
        });
        test("grip edits preserve issued snapshots and member marking identity through undo",()=>
        {
            var w=W(); var a=Place(w,"Demo",Options(),new(w.Project.Joists[0].Id,LabelAnchor.Start,default),Free(-100,600)); w.RecordIssue("A","Test","Synthetic");
            var marks=w.Project.Joists.Select(PieceIdentity.Signature).ToArray(); var before=ProjectStorage.Serialize(w.Project);
            w.ApplyDetailing(w.PreviewCanvasDetail(w.Project,CanvasDetailing.MoveLabel(a,P(-200,650))));
            Equal(a.Start,IssueHistory.ReadSnapshot(w.Project.Issues.Single()).Annotations.Single().Start); Equal(true,marks.SequenceEqual(w.Project.Joists.Select(PieceIdentity.Signature)));
            w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); var saved=ProjectStorage.Deserialize(before); Equal(a.DetailAnchors[0],saved.Annotations[0].DetailAnchors[0]);
        });
    }
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(GirderSpecs.Demo()); w.ApplyDetailing(w.PreviewRenamePlan("Girder study","Canvas details"));
        w.SetPlan(w.Project.Plans.Single() with {Title="CANVAS DETAILS — SYNTHETIC STUDY",SheetNumber="J-181"}); var j=w.Project.Joists[0]; const string plan="Canvas details";
        var leader=Place(w,plan,Options(),new(j.Id,LabelAnchor.Midpoint,default),Free(-250,650));
        w.ApplyDetailing(w.PreviewCanvasDetail(w.Project,CanvasDetailing.MoveLabel(leader,P(-300,680))));
        Place(w,plan,Options(AnnotationKind.DetailCallout),new(w.Supports[0].Id,LabelAnchor.Start,default),Free(-150,150));
        Place(w,plan,Options(AnnotationKind.PointDimension) with {Direction=DimensionDirection.Vertical,Text="Linked bearing separation"},new(w.Supports[0].Id,LabelAnchor.Start,default),new(w.Supports[1].Id,LabelAnchor.Start,default),Free(-100,580));
        var dim=Place(w,plan,Options(AnnotationKind.PointDimension) with {Text="Free reference offset"},Free(100.125m,480),Free(350.25m,400),Free(100,620));
        w.ApplyDetailing(w.PreviewCanvasDetail(w.Project,CanvasDetailing.Reanchor(dim,1,Free(375.375m,400))));
        Place(w,plan,Options(AnnotationKind.JoistEndDiagram),new(j.Id,LabelAnchor.Midpoint,default),Free(1150,-380));
        w.RecordIssue("C","Software demo","Created with canvas placement and grip operations; synthetic values");
        return w.Project with {ProjectName="V18 canvas detailing demo — synthetic"};
    }
    internal static void WriteDemo(string directory)
    {
        var p=Demo(); const string stem="canvas-detail-workflow-demo"; ProjectStorage.Save(Path.Combine(directory,stem+".joist.json"),p); ExcelBomExporter.Save(Path.Combine(directory,stem+".xlsx"),p);
        var path=Path.Combine(directory,"export-reports.json"); var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!;
        reports[stem]=DwgExporter.Save(Path.Combine(directory,stem+".dwg"),p,new("Canvas details",null)); File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true}));
    }
    private static void Equal<T>(T expected,T actual) {if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action) where T:Exception {try{action();} catch(T){return;} throw new Exception("Expected "+typeof(T).Name);}
}
