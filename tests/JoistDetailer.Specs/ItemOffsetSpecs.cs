using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class ItemOffsetSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var p=BeamWorkflowSpecs.Demo();var source=new SupportElement(Guid.NewGuid(),"Beam study","REF",SupportKind.Beam,P(10,0),P(10,360),"01","W14x22",null,0){DesignationEvidence=ApprovedDesignations.Verify("W14x22","STEEL")};
        return p with {Supports=p.Supports.Add(source)};
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();var beam=p.Supports[^1];var joist=p.Joists[1];
        test("Item Offset dispatch distinguishes joist beam construction axis and invalid selection",()=>{
            Eq(ItemOffsetRoute.Beam,MemberOffsets.Route(p,[beam.Id],null,null));Eq(ItemOffsetRoute.Joist,MemberOffsets.Route(p,[joist.Id],null,null));Eq(ItemOffsetRoute.None,MemberOffsets.Route(p,[beam.Id,joist.Id],null,null));
            var line=new ConstructionLine(Guid.NewGuid(),"Beam study","Guide",P(0,0),P(120,0));var q=p with {ConstructionLines=[line]};Eq(ItemOffsetRoute.Construction,MemberOffsets.Route(q,[],null,line.Id));
            var axis=new GridAxis(Guid.NewGuid(),"A",GridAxisFamily.X,new(0),new(0),new(500),GridBubblePlacement.Both,GridAxisDisplayState.Visible);var grid=p with {ReferenceSystems=[new(Guid.NewGuid(),"Grid",Length.Zero,Length.Zero,[axis])]};Eq(ItemOffsetRoute.Axis,MemberOffsets.Route(grid,[],axis.Id,null));Eq(ItemOffsetRoute.None,MemberOffsets.Route(p,[],Guid.NewGuid(),null));
        });
        test("member offset side and spacing are relative to its directed line",()=>{
            var r=new MemberOffsetRequest(beam.Id,2,new(20));Eq(P(-20,0),MemberOffsets.Step(p,r,OffsetDirection.Positive));Eq(P(20,0),MemberOffsets.Step(p,r,OffsetDirection.Negative));
            Eq(10m,MemberOffsets.SideDistance(p,beam.Id,P(0,100)));Eq(-10m,MemberOffsets.SideDistance(p,beam.Id,P(20,100)));
            var reversed=p with {Supports=p.Supports.Replace(beam,beam with {Start=beam.End,End=beam.Start})};Eq(P(20,0),MemberOffsets.Step(reversed,r,OffsetDirection.Positive));
        });
        test("member offset preview count excludes original and cancellation changes nothing",()=>{
            var w=ProjectWorkspace.FromSample(p);var saved=ProjectStorage.Serialize(w.Project);var request=new MemberOffsetRequest(beam.Id,2,new(20));
            var lines=MemberOffsets.PreviewLines(w.Project,request,OffsetDirection.Negative);Eq(2,lines.Length);Eq(new DraftSegment(P(30,0),P(30,360)),lines[0]);Eq(new DraftSegment(P(50,0),P(50,360)),lines[1]);
            _=w.PreviewMemberOffset(w.Project,request,OffsetDirection.Negative);Eq(saved,ProjectStorage.Serialize(w.Project));
        });
        test("beam offset delegates copy retains source properties and undoes atomically",()=>{
            var w=ProjectWorkspace.FromSample(p);var saved=ProjectStorage.Serialize(w.Project);var preview=w.PreviewMemberOffset(w.Project,new(beam.Id,2,new(20)),OffsetDirection.Negative);Eq(2,preview.NewIds.Length);w.ApplyDetailing(preview);
            Eq(beam,w.Supports.Single(s=>s.Id==beam.Id));Eq(2,w.Supports.Count(s=>preview.NewIds.Contains(s.Id) && s.Section==beam.Section));Eq(P(50,0),w.Supports.Single(s=>s.Id==preview.NewIds[1]).Start);w.Undo();Eq(saved,ProjectStorage.Serialize(w.Project));
        });
        test("beam to joist offset delegates bearing conversion at exact first and repeated positions",()=>{
            var w=ProjectWorkspace.FromSample(p);var request=new MemberOffsetRequest(beam.Id,2,new(20),true,p.Supports[0].Id,p.Supports[1].Id,p.Joists[0].Definition);
            var preview=w.PreviewMemberOffset(w.Project,request,OffsetDirection.Negative);Eq(2,preview.NewIds.Length);Eq(p.Supports.Length,preview.Result.Supports.Length);
            var added=preview.Result.Joists.Where(j=>preview.NewIds.Contains(j.Id)).ToArray();Eq(P(30,0),PlacementOperations.Resolve(added[0].Placement!,preview.Result.Supports,"Beam study").Start);Eq(P(50,360),PlacementOperations.Resolve(added[1].Placement!,preview.Result.Supports,"Beam study").End);Eq(new Length(360),added[1].Definition.ReferenceLength);
            var saved=ProjectStorage.Serialize(w.Project);w.ApplyDetailing(preview);w.Undo();Eq(saved,ProjectStorage.Serialize(w.Project));
        });
        test("joist offset preserves both bearing normal offsets and recorded definition",()=>{
            var changed=joist with {Placement=joist.Placement! with {Start=joist.Placement!.Start with {NormalOffset=new(4)},End=joist.Placement.End with {NormalOffset=new(-6)}}};changed=JoistGeometry.Recalculate(changed,p.Supports);
            var q=p with {Joists=p.Joists.Replace(joist,changed)};var w=ProjectWorkspace.FromSample(q);var preview=w.PreviewMemberOffset(w.Project,new(joist.Id,2,new(20),true),OffsetDirection.Positive);
            var added=preview.Result.Joists.Where(j=>preview.NewIds.Contains(j.Id)).ToArray();Eq(P(40,4),PlacementOperations.Resolve(added[0].Placement!,preview.Result.Supports,"Beam study").Start);Eq(P(20,354),PlacementOperations.Resolve(added[1].Placement!,preview.Result.Supports,"Beam study").End);Eq(new Length(4),added[0].Placement!.Start.NormalOffset);Eq(new Length(-6),added[0].Placement!.End.NormalOffset);Eq(changed.Definition,added[0].Definition);
        });
        test("invalid offset inputs and stale source reject before mutation",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);foreach(var request in new[]{new MemberOffsetRequest(beam.Id,0,new(20)),new(beam.Id,1001,new(20)),new(beam.Id,1,new(0)),new(beam.Id,1,new(20),true),new(Guid.NewGuid(),1,new(20))})Throws(()=>w.PreviewMemberOffset(w.Project,request,OffsetDirection.Negative));Eq(before,ProjectStorage.Serialize(w.Project));
            var old=w.Project;w.AddConstructionLine(new(Guid.NewGuid(),"Beam study","guide",P(0,10),P(120,10)));before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewMemberOffset(old,new(beam.Id,1,new(20)),OffsetDirection.Negative));Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("joist offset out of bounds and overlaps reject atomically",()=>{
            var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewMemberOffset(w.Project,new(joist.Id,1,new(60)),OffsetDirection.Positive));Throws(()=>w.PreviewMemberOffset(w.Project,new(joist.Id,2,new(50)),OffsetDirection.Positive));Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("repeat coordinate mode starts after selected member rather than previous run",()=>{
            var previous=new JoistRunDraft {FirstCoordinate="0\"",Spacing="10\"",Direction=OffsetDirection.Negative,Count="2"};var draft=JoistRepeatDraft.FromSelection(p,previous,joist);Eq("4'-2\"",draft.FirstCoordinate);Eq(joist.Id,draft.TemplateJoistId);Eq("0\"",previous.FirstCoordinate);
            var w=ProjectWorkspace.FromSample(p);var added=w.PreviewJoistRun(draft.ToRequest(w.Project));Eq(P(50,0),PlacementOperations.Resolve(added[0].Placement!,w.Supports,"Beam study").Start);Eq(P(40,0),PlacementOperations.Resolve(added[1].Placement!,w.Supports,"Beam study").Start);
        });
        test("repeat station mode advances separate selected stations and preserves opposite bearing directions",()=>{
            var end=p.Supports[1] with {Start=P(120,360),End=P(0,360)};var supports=p.Supports.Replace(p.Supports[1],end);
            var selected=JoistGeometry.Recalculate(joist with {Placement=new(new(p.Supports[0].Id,0){DistanceFromStart=new(20),NormalOffset=new(4)},new(end.Id,0){DistanceFromStart=new(70),NormalOffset=new(-6)})},supports);
            var q=p with {Supports=supports,Joists=[selected]};q.Validate();var w=ProjectWorkspace.FromSample(q);
            var previous=new JoistRunDraft {UseStations=true,StartStation="0\"",EndStation="0\"",StartStep="10\"",EndStep="-12\"",Spacing="unused invalid text",Count="2"};var draft=JoistRepeatDraft.FromSelection(w.Project,previous,selected);
            Eq("2'-6\"",draft.StartStation);Eq("4'-10\"",draft.EndStation);Eq("4\"",draft.StartNormalOffset);Eq("-6\"",draft.EndNormalOffset);Eq("0\"",previous.StartStation);
            var added=w.PreviewJoistRun(draft.ToRequest(w.Project));var a=PlacementOperations.Resolve(added[0].Placement!,w.Supports,"Beam study");var b=PlacementOperations.Resolve(added[1].Placement!,w.Supports,"Beam study");Eq(P(30,4),a.Start);Eq(P(62,366),a.End);Eq(P(40,4),b.Start);Eq(P(74,366),b.End);
            var before=ProjectStorage.Serialize(w.Project);w.AddJoistRun(draft.ToRequest(w.Project));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("repeat converts normalized percentage attachments to exact station inputs",()=>{
            var previous=new JoistRunDraft {UseStations=true,StartStep="10\"",EndStep="15\""};var draft=JoistRepeatDraft.FromSelection(p,previous,joist);Eq("5'-10\"",draft.StartStation);Eq("6'-3\"",draft.EndStation);
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException or NotSupportedException){return;}throw new Exception("Expected validation failure.");}
}
