using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class SelectionClipboardSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static ProjectWorkspace Empty()=>ProjectWorkspace.FromSample(new(25,"Clipboard target",[]));
    internal static void Run(Action<string,Action> test)
    {
        test("clipboard captures linked annotation dependencies as an immutable value snapshot",()=>
        {
            var source=VideoDetailingSpecs.Demo();var packet=SelectionClipboard.Capture(source,[source.Annotations[0].Id],"Demo");
            Eq(1,packet.RequestedIds.Length);Eq(6,packet.DrawingIds.Length);Eq(3,packet.Snapshot.Joists.Length);Eq(2,packet.Snapshot.Supports.Length);
            var encoded=SelectionClipboard.Encode(packet);var w=ProjectWorkspace.FromSample(source);var s=w.Supports[1];w.ReplaceSupport(s with {Start=s.Start with {Y=new(516)},End=s.End with {Y=new(516)}});
            var decoded=SelectionClipboard.Decode(encoded);Eq(new Length(480),decoded.Snapshot.Joists[0].Definition.ReferenceLength);Eq(new Length(516),w.Project.Joists[0].Definition.ReferenceLength);
            Eq(0,decoded.Snapshot.Issues.Length);Eq("",decoded.Snapshot.Information.Customer);
        });
        test("clipboard paste remaps members and bridging while preserving manual detailing values",()=>
        {
            var source=VideoDetailingSpecs.Demo();var packet=SelectionClipboard.Capture(source,[source.Annotations[0].Id],"Demo");var w=Empty();var preview=w.PreviewClipboardPaste(packet,"Imported",P(1200,24));
            Eq(false,w.CanUndo);Eq(0,w.Project.Joists.Length);var q=preview.Result;q.Validate();
            Eq(3,q.Joists.Length);Eq(2,q.Supports.Length);Eq(0,q.Joists.Select(j=>j.Id).Intersect(source.Joists.Select(j=>j.Id)).Count());Eq(true,q.Annotations[0].Members.All(id=>q.Joists.Any(j=>j.Id==id)));
            Eq(P(1200,24),q.Supports[0].Start);Eq(P(1250,184),q.Annotations[0].Geometry(q).Lines[0].Start);Eq("Project coating",q.Annotations[0].BridgingDetail!.SpecialPaint);
            Eq(true,q.Joists.All(j=>j.IsTemporaryMark && j.AutomaticMark is null && j.NonStandardAcceptance is null && j.ReferenceSelection is null));
        });
        test("clipboard paste is atomic and preserves exact snapshot through undo redo",()=>
        {
            var source=VideoDetailingSpecs.Demo();var w=ProjectWorkspace.FromSample(source);var before=ProjectStorage.Serialize(w.Project);var packet=SelectionClipboard.Capture(source,[source.Annotations[0].Id],"Demo");
            var preview=w.PreviewClipboardPaste(packet,"Demo",P(1200,0));Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);var after=ProjectStorage.Serialize(w.Project);
            Eq(6,w.Project.Joists.Length);Eq(true,w.CanUndo);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(after,ProjectStorage.Serialize(w.Project));
        });
        test("clipboard collision rejection and stale preview do not overwrite an intervening edit",()=>
        {
            var source=VideoDetailingSpecs.Demo();var w=ProjectWorkspace.FromSample(source);var packet=SelectionClipboard.Capture(source,[source.Joists[0].Id],"Demo");var before=ProjectStorage.Serialize(w.Project);
            Throws(()=>w.PreviewClipboardPaste(packet,"Demo",default));Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);
            var preview=w.PreviewClipboardPaste(packet,"Demo",P(1200,0));w.Replace(w.Project.Joists[0] with {DesignMark="CHANGED"});var changed=ProjectStorage.Serialize(w.Project);Throws(()=>w.ApplyDetailing(preview));Eq(changed,ProjectStorage.Serialize(w.Project));
        });
        test("clipboard grid dimensions bring both axes and retain rotated dimension geometry",()=>
        {
            var p=AlignmentDraftingSpecs.Demo();var d=p.GridDimensions[0];var r=p.ReferenceSystems.Single(s=>s.Id==d.ReferenceSystemId);
            p=p with {ReferenceSystems=p.ReferenceSystems.Replace(r,r with {Axes=r.Axes.Select(a=>a with {Transform=new(17.5m,P(20,30))}).ToImmutableArray()})};p.Validate();
            var geometry=GridGeometry.Dimension(p.ReferenceSystems.Single(s=>s.Id==d.ReferenceSystemId),d);var packet=SelectionClipboard.Capture(p,[d.Id],"Drafting");Eq(3,packet.DrawingIds.Length);
            var q=Empty().PreviewClipboardPaste(packet,"New plan",P(1000,200)).Result;var next=q.GridDimensions[0];var nr=q.ReferenceSystems.Single(s=>s.Id==next.ReferenceSystemId);var moved=GridGeometry.Dimension(nr,next);
            Eq(GridGeometry.Round(P(geometry.Start.X.Inches+1000,geometry.Start.Y.Inches+200)),moved.Start);Eq(GridGeometry.Round(P(geometry.Label.X.Inches+1000,geometry.Label.Y.Inches+200)),moved.Label);
            Eq(d.TextOverride,next.TextOverride);Eq(d.LabelNormalOffset,next.LabelNormalOffset);Eq(nr.Id,q.Plans.Single(x=>x.Name=="New plan").ReferenceSystemId);Eq(2,nr.Axes.Length);
        });
        test("clipboard column intersections retain independent construction references after paste",()=>
        {
            var a=new ConstructionLine(Guid.NewGuid(),"Column","X",P(50,0),P(50,200));var b=new ConstructionLine(Guid.NewGuid(),"Column","Y",P(0,60),P(200,60));
            var column=new SupportElement(Guid.NewGuid(),"Column","C1",SupportKind.Column,P(50,60),P(50,60),"01",null,null,0){Intersection=new(a.Id,b.Id)};
            var source=new ProjectSnapshot(25,"Column source",[]){ConstructionLines=[a,b],Supports=[column]};source.Validate();var packet=SelectionClipboard.Capture(source,[column.Id],"Column");Eq(3,packet.DrawingIds.Length);
            var q=Empty().PreviewClipboardPaste(packet,"Pasted",P(300,400)).Result;var c=q.Supports[0];Eq(P(350,460),c.Start);Eq(c.Start,c.Intersection!.Resolve(q,"Pasted"));Eq(false,c.Intersection.FirstId==a.Id);Eq(2,q.ConstructionLines.Length);
        });
        test("clipboard external beam levels freeze to recorded elevations without importing source plans",()=>
        {
            var p=BeamWorkflowSpecs.Demo();var packet=SelectionClipboard.Capture(p,[p.Joists[0].Id],"Beam study");var w=Empty();w.ApplyDetailing(w.PreviewClipboardPaste(packet,"Imported",default));
            var b=w.Supports.Single(s=>s.Section=="W14x22");Eq(new Length(144),b.BeamDetail!.LeftLevel);Eq(new Length(174),b.BeamDetail.RightLevel);Eq<BeamLevelReference?>(null,b.BeamDetail.LeftLevelReference);Eq<BeamLevelReference?>(null,b.BeamDetail.RightLevelReference);
            Eq(false,w.Project.Plans.Any(x=>x.Name=="High level"));w.SetPlan(w.Project.Plans[0] with {Elevation=new(1000)});Eq(new Length(144),BeamWorkflows.Elevation(w.Project,b,true));
        });
        test("clipboard library conflict is rejected and compatible note revision import remains fixed",()=>
        {
            var p=MarkingSpecs.Demo();var j=p.Joists.First(x=>!x.Definition.Notes.IsEmpty);var assigned=j.Definition.Notes[0];var n=p.NoteLibrary.Single(x=>x.Code==assigned.Code);var packet=SelectionClipboard.Capture(p,[j.Id],"Demo");
            var conflict=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Conflict",[]){NoteLibrary=[n with {Id=Guid.NewGuid(),Description="Different meaning"}]});var before=ProjectStorage.Serialize(conflict.Project);
            Throws(()=>conflict.PreviewClipboardPaste(packet,"Copied",default));Eq(before,ProjectStorage.Serialize(conflict.Project));Eq(false,conflict.CanUndo);
            var w=ProjectWorkspace.FromSample(new ProjectSnapshot(25,"Revision",[]){NoteLibrary=[n with {Id=Guid.NewGuid(),Revision="other"}]});var q=w.PreviewClipboardPaste(packet,"Copied",default).Result;
            Eq(2,q.NoteLibrary.Length);Eq(false,q.NoteLibrary.Single(x=>x.Revision==n.Revision).IsCurrent);Eq(NoteAssignmentStatus.Resolved,NoteLibraryOperations.Status(q.Joists[0].Definition.Notes[0],q.NoteLibrary));
        });
        test("clipboard free detail anchors and every closed-line vertex translate exactly once",()=>
        {
            var line=DraftPrimitives.Create("Details",AnnotationKind.DraftLine,P(10,20),P(30,40)) with {DraftIntermediatePoints=[P(50,20)],DraftClosed=true};
            var dimension=new DrawingAnnotation(Guid.NewGuid(),"Details",AnnotationKind.PointDimension,P(10,60),default,"","",1,null,[]){DetailAnchors=[new(null,LabelAnchor.Start,P(10,20)),new(null,LabelAnchor.Start,P(30,40))]};
            var p=new ProjectSnapshot(25,"Detail source",[]){Annotations=[line,dimension]};p.Validate();var packet=SelectionClipboard.Capture(p,p.Annotations.Select(x=>x.Id),"Details");var q=Empty().PreviewClipboardPaste(packet,"Pasted",P(100,200)).Result;
            var a=q.Annotations.Single(x=>x.IsDraftPrimitive);Eq(P(150,220),a.DraftIntermediatePoints[0]);Eq(true,a.DraftClosed);Eq(P(110,220),a.Start);var d=q.Annotations.Single(x=>x.Kind==AnnotationKind.PointDimension);Eq(P(110,220),d.DetailAnchors[0].Position);Eq(P(110,260),d.Start);
        });
        test("clipboard cut explicitly expands full dependency group and undo restores original IDs",()=>
        {
            var p=VideoDetailingSpecs.Demo();var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);var cut=w.PreviewClipboardCut([p.Joists[0].Id],"Demo");
            Eq(1,cut.Packet.RequestedIds.Length);Eq(6,cut.Packet.DrawingIds.Length);Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);
            w.ApplyDetailing(cut.Deletion);Eq(0,w.Project.Joists.Length);Eq(0,w.Supports.Length);Eq(0,w.Project.Annotations.Length);
            var encoded=SelectionClipboard.Encode(cut.Packet);w.ApplyDetailing(w.PreviewClipboardPaste(SelectionClipboard.Decode(encoded),"Demo",default));Eq(3,w.Project.Joists.Length);Eq(false,w.Project.Joists.Any(j=>p.Joists.Any(old=>old.Id==j.Id)));
            w.Undo();Eq(0,w.Project.Joists.Length);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("clipboard rejects malformed packets and cross-plan selections",()=>
        {
            var p=VideoDetailingSpecs.Demo();var packet=SelectionClipboard.Capture(p,[p.Joists[0].Id],"Demo");Throws(()=>SelectionClipboard.Encode(packet with {Version=99}));Throws(()=>SelectionClipboard.Encode(packet with {RequestedIds=[Guid.NewGuid()]}));
            Throws(()=>SelectionClipboard.Capture(p,[],"Demo"));Throws(()=>SelectionClipboard.Capture(p,[p.Joists[0].Id],"Other"));Throws(()=>SelectionClipboard.Decode("{}"));
        });
        test("repeated clipboard pastes allocate fresh IDs marks and reference names",()=>
        {
            var p=VideoDetailingSpecs.Demo();var packet=SelectionClipboard.Capture(p,[p.Joists[0].Id],"Demo");var w=Empty();w.ApplyDetailing(w.PreviewClipboardPaste(packet,"Copies",default));w.ApplyDetailing(w.PreviewClipboardPaste(packet,"Copies",P(1200,0)));
            Eq(2,w.Project.Joists.Length);Eq(2,w.Project.Joists.Select(x=>x.Id).Distinct().Count());Eq(2,w.Project.Joists.Select(x=>x.PieceMark).Distinct().Count());Eq(4,w.Supports.Select(x=>x.Name).Distinct().Count());
        });
        test("clipboard linked deck labels freeze displayed values without importing quantities",()=>
        {
            var p=ManualDeckLabelSpecs.Demo();var label=p.Annotations.Single(a=>a.DeckLabel!.BundleId is not null);var displayed=DeckLabels.Text(p,label.DeckLabel!);
            var packet=SelectionClipboard.Decode(SelectionClipboard.Encode(SelectionClipboard.Capture(p,[label.Id],"Deck labels")));Eq<DeckSchedule?>(null,packet.Snapshot.DeckSchedule);Eq<Guid?>(null,packet.Snapshot.Annotations[0].DeckLabel!.BundleId);
            var target=Empty();var before=ProjectStorage.Serialize(target.Project);var preview=target.PreviewClipboardPaste(packet,"Copied",P(100,200));var copied=preview.Result.Annotations.Single();Eq<Guid?>(null,copied.DeckLabel!.BundleId);Eq(displayed,DeckLabels.Text(preview.Result,copied.DeckLabel));Eq<DeckSchedule?>(null,preview.Result.DeckSchedule);Eq(0,preview.Result.Joists.Length);
            target.ApplyDetailing(preview);target.Undo();Eq(before,ProjectStorage.Serialize(target.Project));Eq(5,p.DeckSchedule!.Pages[0].Bundles[0].Quantity);
        });
        test("clipboard independent deck label supports click paste while live unresolved bundle rejects",()=>
        {
            var p=ManualDeckLabelSpecs.Demo();var linked=p.Annotations[1];Eq(false,DrawingClipboard.CanCopy(linked));Throws(()=>DrawingClipboard.Encode(linked));
            var independent=linked with {DeckLabel=DeckLabels.Resolve(p,linked.DeckLabel!) with {BundleId=null}};var decoded=DrawingClipboard.Decode(DrawingClipboard.Encode(independent));
            var target=Empty().Project;var session=new DrawingPasteSession(target,"Other",decoded);var next=session.Preview(P(50,60));Eq(P(50,60),next.Start);Eq(DeckLabels.Text(p,linked.DeckLabel!),DeckLabels.Text(target,next.DeckLabel!));
        });
        test("clipboard visibility remaps only copied items and source level suppression",()=>
        {
            var p=AlignmentDraftingSpecs.Demo();var axis=p.ReferenceSystems[0].Axes[0];var unrelated=p.ConstructionLines[0];p=DrawingVisibility.SetHidden(p,axis.Id,["Drafting"]);p=DrawingVisibility.SetHidden(p,unrelated.Id,["Drafting"]);
            var packet=SelectionClipboard.Capture(p,[axis.Id],"Drafting");Eq(1,packet.Snapshot.ElementVisibility.Length);var q=Empty().PreviewClipboardPaste(packet,"Copied",P(1000,0)).Result;
            Eq(1,q.ElementVisibility.Length);Eq(false,q.ElementVisibility[0].ElementId==axis.Id);Eq("Copied",q.ElementVisibility[0].HiddenPlans.Single());Eq(false,DrawingVisibility.Visible(q,q.ReferenceSystems[0].Axes[0].Id,"Copied"));
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or System.Text.Json.JsonException or FormatException){return;}throw new Exception("Expected validation failure.");}
}
