using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class DeckZoneLifecycleSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(DeckZoneSpecs.Demo());var zone=w.Project.Annotations.Single(a=>a.DeckZone is not null);
        w.ReplaceAnnotation(zone with {DeckZone=zone.DeckZone! with {EdgeOffsets=[new(6),new(12),new(6),new(12)]}});
        w.AddAnnotation(DeckDrafting.CreateZoneEdge(w.Project,zone.Id,0,.25m));
        w.AddAnnotation(DeckDrafting.CreateZoneEdge(w.Project,zone.Id,1,.75m,true));
        return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("zone edge dimensions follow offsets and exact undo without adding material",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var zone=w.Project.Annotations.Single(a=>a.DeckZone is not null);
            var edge=w.Project.Annotations.First(a=>a.EdgeOfDeck is not null);var prior=edge.Geometry(w.Project).Dimensions.Single();
            Eq(P(60,0),prior.Start);Eq(P(60,-6),prior.End);
            var quantity=w.Project.DeckSchedule!.Pages.SelectMany(p=>p.Bundles).Sum(b=>b.Quantity);
            var preview=w.PreviewDeckZone(w.Project,zone with {DeckZone=zone.DeckZone! with {EdgeOffsets=zone.DeckZone.EdgeOffsets.SetItem(0,new(9))}});
            Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);
            Eq(new Length(9),edge.Geometry(w.Project).Dimensions.Single().Measurement);
            Eq(quantity,w.Project.DeckSchedule!.Pages.SelectMany(p=>p.Bundles).Sum(b=>b.Quantity));
            w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("zone clipboard closes dimension ownership and remaps all references in target",()=>
        {
            var source=Demo();var selected=source.Annotations.First(a=>a.EdgeOfDeck is not null);
            var packet=SelectionClipboard.Decode(SelectionClipboard.Encode(SelectionClipboard.Capture(source,[selected.Id],"Deck")));
            Eq(3,packet.Snapshot.Annotations.Length);
            var target=ProjectWorkspace.FromSample(new ProjectSnapshot(1,"Target",[]));
            target.ApplyDetailing(target.PreviewClipboardPaste(packet,"Copied",P(500,300)));
            var zone=target.Project.Annotations.Single(a=>a.DeckZone is not null);
            Eq(P(500,300),zone.DeckZone!.Boundary[0]);
            Eq(true,target.Project.Annotations.Where(a=>a.EdgeOfDeck is not null).All(a=>a.EdgeOfDeck!.ZoneEdge!.ZoneId==zone.Id&&a.Plan=="Copied"));
            var copiedEdge=target.Project.Annotations.First(a=>a.EdgeOfDeck is not null);
            Eq(P(560,300),copiedEdge.Geometry(target.Project).Dimensions.Single().Start);
            Eq(true,target.Project.DeckSchedule!.Pages.SelectMany(p=>p.Bundles).All(b=>b.SourceZoneId==zone.Id));
            target.Undo();Eq(0,target.Project.Annotations.Length);
        });
        test("single zone copy includes its edge dimensions and quantities in one undo",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var zone=w.Project.Annotations.Single(a=>a.DeckZone is not null);
            var copied=w.CopyAnnotation(zone.Id,P(500,400));
            Eq(6,w.Project.Annotations.Length);var edges=w.Project.Annotations.Where(a=>a.EdgeOfDeck?.ZoneEdge?.ZoneId==copied.Id).ToArray();Eq(2,edges.Length);
            Eq(P(560,400),edges[0].Geometry(w.Project).Dimensions.Single().Start);
            w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(6,w.Project.Annotations.Length);
        });
        test("plan copy connects zone dimensions only to copied deck zones",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var preview=w.PreviewCopyPlan("Deck","Other");preview.Result.Validate();
            var zone=preview.Result.Annotations.Single(a=>a.Plan=="Other"&&a.DeckZone is not null);
            Eq(2,preview.Result.Annotations.Count(a=>a.Plan=="Other"&&a.EdgeOfDeck?.ZoneEdge?.ZoneId==zone.Id));
            Eq(true,preview.Result.Annotations.Where(a=>a.Plan=="Deck"&&a.EdgeOfDeck is not null).All(a=>a.EdgeOfDeck!.ZoneEdge!.ZoneId!=zone.Id));
        });
        test("zone delete requires dependent acknowledgement and undo restores dimensions",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var zone=w.Project.Annotations.Single(a=>a.DeckZone is not null);
            Throws(()=>w.PreviewDeleteDrawingSelection([zone.Id],false));Eq(before,ProjectStorage.Serialize(w.Project));
            w.ApplyDetailing(w.PreviewDeleteDeckZone(zone.Id));Eq(0,w.Project.Annotations.Length);Eq(null,w.Project.DeckSchedule);
            w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
            w.RemoveAnnotation(zone.Id);Eq(0,w.Project.Annotations.Length);Eq(null,w.Project.DeckSchedule);
        });
        test("deleting only a zone edge dimension retains zone and its takeoff",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var schedule=w.Project.DeckSchedule;var edge=w.Project.Annotations.First(a=>a.EdgeOfDeck is not null);
            w.ApplyDetailing(w.PreviewDeleteDrawingSelection([edge.Id],false));Eq(2,w.Project.Annotations.Length);Eq(schedule,w.Project.DeckSchedule);
        });
        test("cut of a linked zone dimension preserves complete restorable zone group",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var edge=w.Project.Annotations.First(a=>a.EdgeOfDeck is not null);
            var cut=w.PreviewClipboardCut([edge.Id],"Deck");Eq(3,cut.Packet.DrawingIds.Length);w.ApplyDetailing(cut.Deletion);Eq(0,w.Project.Annotations.Length);
            w.ApplyDetailing(w.PreviewClipboardPaste(cut.Packet,"Deck",P(50,20)));Eq(3,w.Project.Annotations.Length);
            Eq(ProjectStorage.Serialize(w.Project),ProjectStorage.Serialize(ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project))));
        });
        test("splitting a perimeter edge retains edge dimension physical station",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var zone=w.Project.Annotations.Single(a=>a.DeckZone is not null);var before=ProjectStorage.Serialize(w.Project);
            var dimensions=w.Project.Annotations.Where(a=>a.EdgeOfDeck is not null).ToDictionary(a=>a.Id,a=>a.Geometry(w.Project).Dimensions.Single());
            w.ReplaceAnnotation(zone with {DeckZone=zone.DeckZone! with {Boundary=zone.DeckZone.Boundary.Insert(1,P(120,0)),EdgeOffsets=zone.DeckZone.EdgeOffsets.Insert(1,new(6))}});
            foreach(var pair in dimensions)Eq(pair.Value,w.Project.Annotations.Single(a=>a.Id==pair.Key).Geometry(w.Project).Dimensions.Single());
            Eq(2,w.Project.Annotations.Single(a=>a.EdgeOfDeck?.UseEos==true).EdgeOfDeck!.ZoneEdge!.EdgeIndex);
            w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("perimeter offset and new EOD dimension commit in one undo step",()=>
        {
            var w=ProjectWorkspace.FromSample(DeckZoneSpecs.Demo());var zone=w.Project.Annotations.Single(a=>a.DeckZone is not null);var before=ProjectStorage.Serialize(w.Project);
            var preview=w.PreviewDeckEdgeOffset(w.Project,zone.Id,0,new(12),new(2),true,.25m);Eq(before,ProjectStorage.Serialize(w.Project));
            w.ApplyDetailing(preview);var dimension=w.Project.Annotations.Single(a=>a.EdgeOfDeck is not null).Geometry(w.Project).Dimensions.Single();
            Eq(P(60,-12),dimension.End);Eq(new Length(12),dimension.Measurement);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected rejection.");}
}
