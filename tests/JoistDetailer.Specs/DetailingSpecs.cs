using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class DetailingSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Fixture()
    {
        var supports=new[] { new SupportElement(Guid.NewGuid(),"Demo","B1",SupportKind.Beam,P(0,0),P(1000,0),"01","TEST BEAM",null,0),
            new SupportElement(Guid.NewGuid(),"Demo","B2",SupportKind.Beam,P(0,480),P(1000,480),"01","TEST BEAM",null,0) }.ToImmutableArray();
        var d=TestReferenceData.Definition(new JoistDefinition("TEST JOIST",new(480),ReferenceLengthBasis.GridCenterToCenter,new(new(1)),new(new(1)),null,[]));
        var joists=new[] { 100,300 }.Select((x,i)=>new JoistInstance(Guid.NewGuid(),"Demo","01","P"+(i+1),d) { IsTemporaryMark=true,
            Placement=new(PlacementOperations.AtCoordinate(supports[0],new(x)),PlacementOperations.AtCoordinate(supports[1],new(x))) }).ToImmutableArray();
        return new(ProjectSnapshot.CurrentSchemaVersion,"Synthetic detailing fixture",joists) { Supports=supports.Select(TestReferenceData.Support).ToImmutableArray() };
    }
    private static ProjectWorkspace W()=>ProjectWorkspace.FromSample(Fixture());
    private static ProjectWorkspace Linked()
    {
        var w=W();
        foreach(var s in w.Supports.ToArray()) foreach(var start in new[] {true,false})
        {
            var at=start?s.Start:s.End; var column=new SupportElement(Guid.NewGuid(),s.PlanId,"C"+(w.Supports.Length-1),SupportKind.Column,at,at,"01","TEST COLUMN",null,0);
            w=ProjectWorkspace.FromSample(w.Project with {Supports=w.Supports.Add(TestReferenceData.Support(column))}); w.AttachSupportToColumn(s.Id,start,new(column.Id,default));
        }
        TestReferenceData.GuidePoints(w,"Demo",new[]{P(0,504),P(1000,504),P(1200,0),P(2200,0),P(1200,480),P(2200,480)});
        return ProjectWorkspace.FromSample(w.Project);
    }
    private static EndDetailTemplate Template()=>new(Guid.NewGuid(),"TEST CONDITION","Synthetic recorded values","r1",true,new(new(2),"TEST",new(.5m),new(2.5m)))
        { ConditionCode="TEST-BEAM",ApplicableSupports=[SupportKind.Beam] };
    internal static void Run(Action<string,Action> test)
    {
        test("assembly copies remap bearings and retain exact values with one undo",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var preview=w.PreviewModelTransform(w.Supports.Select(s=>s.Id),P(1200.125m,0),true,2,true);
            Equal(before,ProjectStorage.Serialize(w.Project)); Equal(8,preview.NewIds.Length); w.ApplyDetailing(preview);
            Equal(6,w.Supports.Length); Equal(6,w.Project.Joists.Length);
            var copy=w.Project.Joists[2]; var points=PlacementOperations.Resolve(copy.Placement!,w.Supports,"Demo"); Equal(P(1300.125m,0),points.Start);
            Equal(false,copy.Placement!.Start.SupportId==w.Project.Joists[0].Placement!.Start.SupportId); Equal(true,copy.IsTemporaryMark); Equal(null,copy.AutomaticMark);
            w.Undo(); Equal(before,ProjectStorage.Serialize(w.Project)); w.Redo(); Equal(6,w.Project.Joists.Length);
        });
        test("joist offset along existing bearings moves exactly and rejects stale preview",()=>
        {
            var w=W(); var j=w.Project.Joists[0]; var p=w.PreviewModelTransform([j.Id],P(10.125m,0),false,1,false); w.ApplyDetailing(p);
            Equal(P(110.125m,0),PlacementOperations.Resolve(w.Project.Joists[0].Placement!,w.Supports,"Demo").Start);
            Throws<InvalidOperationException>(()=>w.ApplyDetailing(p)); w.Undo(); Equal(j,w.Project.Joists[0]);
        });
        test("invalid offset geometry count and collisions reject atomically",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project); var j=w.Project.Joists[0];
            Throws<ArgumentException>(()=>w.PreviewModelTransform([j.Id],P(0,1),true,1,false));
            Throws<ArgumentException>(()=>w.PreviewModelTransform([j.Id],P(200,0),true,1,false));
            Throws<ArgumentException>(()=>w.PreviewModelTransform([j.Id],P(1000,0),true,1,false));
            Throws<ArgumentException>(()=>w.PreviewModelTransform([j.Id],P(1,0),true,1001,false));
            Throws<ArgumentException>(()=>w.PreviewModelTransform([j.Id],default,false,1,false));
            Equal(before,ProjectStorage.Serialize(w.Project)); Equal(false,w.CanUndo);
        });
        test("moving supports also follows unselected joists and reports affected members",()=>
        {
            var w=W(); var p=w.PreviewModelTransform(w.Supports.Select(s=>s.Id),P(10,0),false,1,false); w.ApplyDetailing(p);
            Equal(P(110,0),PlacementOperations.Resolve(w.Project.Joists[0].Placement!,w.Supports,"Demo").Start);
            Equal(true,p.Description.Contains("2 existing joists"));
        });
        test("column motion propagates through beams and attached joists",()=>
        {
            var w=Linked(); var columns=w.Supports.Where(s=>s.Kind==SupportKind.Column && s.Start.Y==new Length(480)).Select(s=>s.Id);
            w.ApplyDetailing(w.PreviewModelTransform(columns,P(0,24),false,1,false)); Equal(new Length(504),w.Project.Joists[0].Definition.ReferenceLength);
            Equal(new Length(504),w.Supports[1].Start.Y); w.Undo(); Equal(new Length(480),w.Project.Joists[0].Definition.ReferenceLength);
        });
        test("column attachment rejects missing cross-plan and cyclic links without mutation",()=>
        {
            var w=Linked(); var before=ProjectStorage.Serialize(w.Project); var column=w.Supports.First(s=>s.Kind==SupportKind.Column);
            Throws<ArgumentException>(()=>w.AttachSupportToColumn(w.Supports[0].Id,true,new(Guid.NewGuid(),default)));
            Throws<ArgumentException>(()=>w.AttachSupportToColumn(column.Id,true,new(column.Id,default)));
            Throws<ArgumentException>(()=>w.RemoveSupport(column.Id));
            Throws<ArgumentException>(()=>w.ReplaceSupport(column with {PlanId="Other"}));
            Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("linked assembly copies use copied columns and detach omitted anchors",()=>
        {
            var w=Linked(); w.ApplyDetailing(w.PreviewModelTransform(w.Supports.Select(s=>s.Id),P(1200,0),true,1,true));
            var beam=w.Supports[6]; Equal(false,beam.StartColumn!.ColumnId==w.Supports[0].StartColumn!.ColumnId);
            Equal(P(1200,0),beam.Start); Equal(P(1200,0),w.Supports.Single(s=>s.Id==beam.StartColumn.ColumnId).Start);
            var other=Linked(); other.ApplyDetailing(other.PreviewModelTransform(other.Supports.Take(2).Select(s=>s.Id),P(1200,0),true,1,true));
            Equal(null,other.Supports[6].StartColumn);
        });
        test("grid-linked copies detach grids while original grid-column-beam cascade stays live",()=>
        {
            var w=Linked(); var system=new ReferenceSystem(Guid.NewGuid(),"Test grid",new(0),new(0),[
                new(Guid.NewGuid(),"A",GridAxisFamily.X,new(0),new(-50),new(500),GridBubblePlacement.Both,GridAxisDisplayState.Visible),
                new(Guid.NewGuid(),"1",GridAxisFamily.Y,new(0),new(-20),new(1100),GridBubblePlacement.Both,GridAxisDisplayState.Visible)]);
            system=system with {Axes=system.Axes.Add(system.Axes[0] with {Id=Guid.NewGuid(),Name="B",Coordinate=new(1000)})};
            w.AddReferenceSystem(system); var columns=w.Supports.Where(s=>s.Kind==SupportKind.Column && s.Start.Y==Length.Zero).ToArray();
            foreach(var c in columns) w.AttachSupport(c.Id,true,new(system.Id,system.Axes[c.Start.X.Inches==0?0:2].Id,system.Axes[1].Id,default));
            var p=w.PreviewModelTransform(w.Supports.Select(s=>s.Id),P(1200,0),true,1,true); w.ApplyDetailing(p);
            Equal(true,w.Supports.Skip(6).All(s=>s.StartGrid is null && s.EndGrid is null));
            w.ReplaceAxis(system.Id,system.Axes[1] with { Coordinate=new(-24) }); Equal(new Length(504),w.Project.Joists[0].Definition.ReferenceLength); Equal(new Length(480),w.Project.Joists[2].Definition.ReferenceLength);
        });
        test("beam conversion uses explicit prototype bearings and temporary marks",()=>
        {
            var w=W(); var beam=new SupportElement(Guid.NewGuid(),"Demo","B3",SupportKind.Beam,P(500,0),P(500,480),"01","UNRELATED SECTION",null,0); w.AddSupport(TestReferenceData.Support(beam));
            var d=w.Project.Joists[0].Definition; var p=w.PreviewBeamToJoists(beam.Id,w.Supports[0].Id,w.Supports[1].Id,d,default,P(50,0),3,true); w.ApplyDetailing(p);
            Equal(2,w.Supports.Length); Equal(5,w.Project.Joists.Length); Equal(d,w.Project.Joists[2].Definition); Equal(true,w.Project.Joists.Skip(2).All(j=>j.IsTemporaryMark));
            Equal(P(600,0),PlacementOperations.Resolve(w.Project.Joists[^1].Placement!,w.Supports,"Demo").Start); w.Undo(); Equal(3,w.Supports.Length); Equal(2,w.Project.Joists.Length);
        });
        test("beam conversion overlap and dependent source deletion fail atomically",()=>
        {
            var w=W(); var beam=new SupportElement(Guid.NewGuid(),"Demo","B3",SupportKind.Beam,P(100,0),P(100,480),"01",null,null,0); w.AddSupport(TestReferenceData.Support(beam)); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.PreviewBeamToJoists(beam.Id,w.Supports[0].Id,w.Supports[1].Id,w.Project.Joists[0].Definition,default,default,1,true)); Equal(before,ProjectStorage.Serialize(w.Project));
            var peer=beam with {Id=Guid.NewGuid(),Name="B4",Start=P(800,0),End=P(800,480)}; w.AddSupport(peer);
            w.AddAnnotation(new(Guid.NewGuid(),"Demo",AnnotationKind.SupportDimensions,P(0,600),default,"","",1,null,[beam.Id,peer.Id]));
            before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.PreviewBeamToJoists(beam.Id,w.Supports[0].Id,w.Supports[1].Id,w.Project.Joists[0].Definition,P(50,0),default,1,true)); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("condition applicability rejects incompatible and unplaced assignments atomically",()=>
        {
            var w=W(); var t=Template(); w.AddEndDetailTemplate(t); var ids=w.Project.Joists.Select(j=>j.Id).ToArray();
            w.ApplyDetailing(w.PreviewEndAssignment(ids,t.Id,true,true,false)); Equal("r1",w.Project.Joists[0].Definition.LeftTemplate!.Revision);
            var bad=t with {Id=Guid.NewGuid(),Name="Column only",ApplicableSupports=[SupportKind.Column]}; w.AddEndDetailTemplate(bad); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.PreviewEndAssignment(ids,bad.Id,true,true,false)); Equal(before,ProjectStorage.Serialize(w.Project));
            var free=w.Project.Joists[0] with {Id=Guid.NewGuid(),PieceMark="P99",Placement=null,Definition=w.Project.Joists[0].Definition with {LeftTemplate=null,RightTemplate=null}}; w.Add(free);
            Throws<ArgumentException>(()=>w.PreviewEndAssignment([free.Id],t.Id,true,false,false));
        });
        test("following revisions change only opted-in ends and preserve issued snapshots",()=>
        {
            var w=W(); var t=Template(); w.AddEndDetailTemplate(t); var a=w.Project.Joists[0].Id; var b=w.Project.Joists[1].Id;
            w.ApplyDetailing(w.PreviewEndAssignment([a],t.Id,true,true,true)); w.ApplyDetailing(w.PreviewEndAssignment([b],t.Id,true,true,false));
            w.ApplyMarks(w.PreviewMarks(new())); w.RecordIssue("A","Test","Snapshot"); var archive=w.Project.Issues[0].SnapshotJson;
            var p=w.PreviewEndRevision(t.Id,t with {Id=Guid.NewGuid(),Revision="r2",Detail=t.Detail with {TopExtension=new(3)}}); Equal(true,p.Description.Contains("1 following members")); w.ApplyDetailing(p);
            Equal(new Length(486),w.Project.Joists[0].Definition.HorizontalOverallLength); Equal(new Length(484),w.Project.Joists[1].Definition.HorizontalOverallLength);
            Equal(archive,w.Project.Issues[0].SnapshotJson); Equal("r1",IssueHistory.ReadSnapshot(w.Project.Issues[0]).Joists[0].Definition.LeftTemplate!.Revision);
            Equal(true,w.Bom.Any(r=>r.NeedsRemark)); w.Undo(); Equal("r1",w.Project.Joists[0].Definition.LeftTemplate!.Revision); w.Redo(); Equal("r2",w.Project.Joists[0].Definition.LeftTemplate!.Revision);
        });
        test("incompatible follow revision rejects before library or members mutate",()=>
        {
            var w=W(); var t=Template(); w.AddEndDetailTemplate(t); w.ApplyDetailing(w.PreviewEndAssignment([w.Project.Joists[0].Id],t.Id,true,true,true)); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.PreviewEndRevision(t.Id,t with {Id=Guid.NewGuid(),Revision="r2",ApplicableSupports=[SupportKind.Column]})); Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("manual end edits detach following policy only at changed end",()=>
        {
            var w=W(); var t=Template(); w.AddEndDetailTemplate(t); w.ApplyDetailing(w.PreviewEndAssignment([w.Project.Joists[0].Id],t.Id,true,true,true));
            var j=w.Project.Joists[0]; var draft=JoistDraft.From(j); draft.Left.TopExtension="3\""; var edited=draft.ToInstance(j.Id) with {Placement=j.Placement}; w.Replace(edited);
            Equal(false,w.Project.Joists[0].FollowLeftTemplate); Equal(true,w.Project.Joists[0].FollowRightTemplate); Equal(null,w.Project.Joists[0].Definition.LeftTemplate);
        });
        test("labels persist through editing without changing piece identity or geometry",()=>
        {
            var w=ProjectWorkspace.FromSample(PieceMarker.Preview(Fixture(),new()).Result); var j=w.Project.Joists[0]; var signature=PieceIdentity.Signature(j);
            var label=new MemberLabel(LabelAnchor.End,true,true,true,90,P(12.125m,-24)); w.SetMemberLabels([j.Id,w.Supports[0].Id],label);
            w.MoveMemberLabel(j.Id,P(.125m,1)); var current=w.Project.Joists[0]; Equal(signature,PieceIdentity.Signature(current)); Equal(j.Placement,current.Placement); Equal(false,w.Bom.Any(r=>r.NeedsRemark));
            Equal(label,JoistDraft.From(current).ToInstance(current.Id).Label); Equal(label,SupportDraft.From(w.Supports[0]).ToSupport(w.Supports[0].Id).Label);
            Equal(P(112.25m,457),label.Position(P(100,0),P(100,480),current.LabelOffset));
            var opened=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)); Equal(label,opened.Joists[0].Label); Equal(ProjectSnapshot.CurrentSchemaVersion,opened.SchemaVersion);
        });
        test("labels validate angles and section widths transactionally",()=>
        {
            var w=W(); var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.SetMemberLabels([w.Project.Joists[0].Id],MemberLabel.Defaults with {RotationDegrees=361}));
            Throws<ArgumentException>(()=>w.ReplaceSupport(w.Supports[0] with {SectionWidth=new(-1)})); Equal(before,ProjectStorage.Serialize(w.Project));
            w.ReplaceSupport(w.Supports[0] with {SectionWidth=new(6)}); Equal(new Length(6),SupportDraft.From(w.Supports[0]).ToSupport(w.Supports[0].Id).SectionWidth);
        });
        test("beam dimension chains follow movement and prevent dangling references",()=>
        {
            var w=W(); var annotation=new DrawingAnnotation(Guid.NewGuid(),"Demo",AnnotationKind.SupportDimensions,P(-24,0),default,"","",1,null,w.Supports.Select(s=>s.Id).ToImmutableArray()); w.AddAnnotation(annotation);
            Equal(new Length(480),annotation.Geometry(w.Project).Dimensions[0].Measurement);
            w.ReplaceSupport(w.Supports[1] with {Start=P(0,500),End=P(1000,500)}); Equal(new Length(500),annotation.Geometry(w.Project).Dimensions[0].Measurement);
            w.Remove(w.Project.Joists[0].Id); w.Remove(w.Project.Joists[0].Id); Throws<ArgumentException>(()=>w.RemoveSupport(w.Supports[0].Id));
        });
        test("schema one and two upgrade only when new detailing fields need storage",()=>
        {
            foreach(var version in new[] {1,2})
            { var p=Fixture() with {SchemaVersion=version,Joists=Fixture().Joists.Select(j=>j with {Placement=null,Definition=j.Definition with {DesignationEvidence=null}}).ToImmutableArray(),Supports=[]}; var w=ProjectWorkspace.FromSample(p); Equal(version,ProjectStorage.Deserialize(ProjectStorage.Serialize(p)).SchemaVersion); w.SetMemberLabels([p.Joists[0].Id],MemberLabel.Defaults); Equal(3,ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)).SchemaVersion); }
        });
        test("all assignment entry points reject support-restricted templates on unplaced members",()=>
        {
            var w=W(); var t=Template(); w.AddEndDetailTemplate(t); var j=w.Project.Joists[0]; w.Replace(j with {Placement=null});
            var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.Replace(w.Project.Joists[0] with {Definition=j.Definition with {Left=t.Detail,LeftTemplate=new(t.Name,t.Revision)}}));
            Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("unselected column-linked beams cannot be moved onto existing supports",()=>
        {
            var w=Linked(); var copied=w.PreviewModelTransform(w.Supports.Select(s=>s.Id),P(1200,0),true,1,true); w.ApplyDetailing(copied);
            var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.PreviewModelTransform(w.Supports.Take(6).Where(s=>s.Kind==SupportKind.Column).Select(s=>s.Id),P(1200,0),false,1,false));
            Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("DWG respects hidden marks and explicit support width edges",()=>WithFolder(folder=>
        {
            var w=ProjectWorkspace.FromSample(Demo()); var j=w.Project.Joists[0];
            w.SetMemberLabels([j.Id],new(LabelAnchor.Midpoint,false,false,false,0,default));
            var path=Path.Combine(folder,"hidden.dwg"); DwgExporter.Save(path,w.Project,new("Demo",w.ReferenceSystems[0].Id)); var read=DwgReader.Read(path);
            Equal(6,read.Entities.OfType<Line>().Count(l=>l.Layer.Name=="BEAMS"));
            Equal(false,read.Entities.Select(t=>t switch {TextEntity plain=>plain.Value,MText formatted=>formatted.PlainText,_=>""}).Any(text=>text==j.PieceMark || text.StartsWith(j.PieceMark+"  ")));
        }));
        test("detailing DWG and Excel retain labels rotation beam dimensions and bridging metadata",()=>WithFolder(folder=>
        {
            var p=Demo(); var path=Path.Combine(folder,"drawing.dwg"); var report=DwgExporter.Save(path,p,new("Demo",p.ReferenceSystems[0].Id)); var read=DwgReader.Read(path);
            Equal(3,report.Dimensions); Equal(true,read.Entities.OfType<TextEntity>().Any(t=>t.Value.Contains("W=6\"")));
            Equal(true,read.Entities.Any(t=>t switch {TextEntity plain=>Math.Abs(plain.Rotation-Math.PI/2)<1e-8,MText formatted=>Math.Abs(Math.Atan2(formatted.AlignmentPoint.Y,formatted.AlignmentPoint.X)-Math.PI/2)<1e-8,_=>false})); Equal(true,read.Entities.OfType<TextEntity>().Any(t=>t.Value.Contains("Both | Div 01")));
            ExcelBomExporter.Save(Path.Combine(folder,"bom.xlsx"),p); using var zip=ZipFile.OpenRead(Path.Combine(folder,"bom.xlsx"));
            foreach(var entry in zip.Entries.Where(e=>e.FullName.EndsWith(".xml"))) { using var stream=entry.Open(); _=XDocument.Load(stream); }
            using var bridge=zip.GetEntry("xl/worksheets/sheet7.xml")!.Open(); var xml=XDocument.Load(bridge).ToString(); Equal(true,xml.Contains("Both")); Equal(true,xml.Contains("Division"));
            using var support=zip.GetEntry("xl/worksheets/sheet4.xml")!.Open(); Equal(true,XDocument.Load(support).ToString().Contains("Start column"));
        }));
    }
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(CompletionSpecs.Demo());
        foreach(var s in w.Supports.ToArray())
        {
            w.ReplaceSupport(s with {SectionWidth=new(6),Label=MemberLabel.Defaults with {ShowWidth=true,Offset=P(0,s==w.Supports[0]?-25:25)}});
            var column=new SupportElement(Guid.NewGuid(),s.PlanId,"C"+(w.Supports.Length-1),SupportKind.Column,s.Start,s.Start,"01","TEST COLUMN",null,0);
            w=ProjectWorkspace.FromSample(w.Project with {Supports=w.Supports.Add(TestReferenceData.Support(column))}); w.AttachSupportToColumn(s.Id,true,new(column.Id,default));
        }
        var t=Template(); w.AddEndDetailTemplate(t); w.ApplyDetailing(w.PreviewEndAssignment(w.Project.Joists.Take(3).Select(j=>j.Id),t.Id,true,true,true));
        w.SetMemberLabels([w.Project.Joists[0].Id],new(LabelAnchor.Start,true,true,false,90,P(10,65)));
        w.AddAnnotation(new(Guid.NewGuid(),"Demo",AnnotationKind.SupportDimensions,P(-70,0),default,"","",1,null,w.Supports.Where(s=>s.Kind==SupportKind.Beam).Select(s=>s.Id).ToImmutableArray()));
        var bridge=w.Project.Annotations.First(a=>a.IsBridging); w.ReplaceAnnotation(bridge with {BridgingPlane=BridgingPlane.Both,Division="01"});
        w.ApplyMarks(w.PreviewMarks(new())); return w.Project;
    }
    internal static void WriteDemo(string directory)
    {
        Directory.CreateDirectory(directory); var p=Demo(); ProjectStorage.Save(Path.Combine(directory,"detailing-workflow-demo.joist.json"),p);
        var report=DwgExporter.Save(Path.Combine(directory,"detailing-workflow-demo.dwg"),p,new("Demo",p.ReferenceSystems[0].Id));
        var path=Path.Combine(directory,"export-reports.json"); var reports=JsonSerializer.Deserialize<Dictionary<string,DwgExportReport>>(File.ReadAllText(path))!; reports["detailing-workflow-demo"]=report;
        File.WriteAllText(path,JsonSerializer.Serialize(reports,new JsonSerializerOptions {WriteIndented=true})); ExcelBomExporter.Save(Path.Combine(directory,"detailing-workflow-demo.xlsx"),p);
    }
    private static void Equal<T>(T expected,T actual) { if(!EqualityComparer<T>.Default.Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}"); }
    private static void Throws<T>(Action action) where T:Exception { try {action();} catch(T) {return;} throw new Exception("Expected "+typeof(T).Name); }
    private static void WithFolder(Action<string> action) { var p=Path.Combine(Path.GetTempPath(),"jd-detailing-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(p); try {action(p);} finally {Directory.Delete(p,true);} }
}
