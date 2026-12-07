using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class WorkflowPerformanceSpecs
{
    private static ProjectSnapshot Duplicates()
    {
        var p=MarkingSpecs.Demo();var j=p.Joists[0];var copy=j with {Id=Guid.NewGuid(),PieceMark="P999"};
        return p with {Joists=[j,copy]};
    }
    internal static void Run(Action<string,Action> test)
    {
        test("pending copy and canvas commands survive save-only metadata completion",()=>Temp(folder=>
        {
            var w=ProjectWorkspace.FromSample(MixedModelStudy.Create(5,1));var source=w.Project;
            var preview=w.PreviewModelTransform([source.Joists[0].Id],MixedModelStudy.Point(6,0),true,1,false);
            var save=w.BeginSave(Path.Combine(folder,"pending.joist.json"),"0.42.0");save.Write();w.CompleteSave(save);
            Eq(false,ReferenceEquals(source,w.Project));Eq(true,w.IsCurrent(source));Eq(false,w.IsDirty);
            w.ApplyDetailing(preview);Eq(6,w.Project.Joists.Length);Eq("0.42.0",w.Project.DocumentHistory!.LastSavedApplicationVersion);Eq(true,w.IsDirty);
            w.Undo();Eq(false,w.IsDirty);Eq(5,w.Project.Joists.Length);
            var line=new DraftPrimitiveSession(w.Project,"Mixed roof",AnnotationKind.DraftLine);line.Pick(MixedModelStudy.Point(0,-200));var beforeSave=w.Project;
            save=w.BeginSave(Path.Combine(folder,"pending.joist.json"),"0.42.1");save.Write();w.CompleteSave(save);var item=line.Pick(MixedModelStudy.Point(120,-200))!;
            w.ApplyDraftPrimitive(beforeSave,item);Eq("0.42.1",w.Project.DocumentHistory!.LastSavedApplicationVersion);Eq(true,w.Project.Annotations.Any(a=>a.Id==item.Id));
        }));
        test("pending marks retain completed save provenance and actual edits remain stale",()=>Temp(folder=>
        {
            var w=ProjectWorkspace.FromSample(MarkingSpecs.Demo());var source=w.Project;var marks=w.PreviewMarks(new());var save=w.BeginSave(Path.Combine(folder,"marks.joist.json"),"0.42.0");save.Write();w.CompleteSave(save);
            w.ApplyMarks(marks);Eq("0.42.0",w.Project.DocumentHistory!.LastSavedApplicationVersion);Eq(false,w.Bom.Any(r=>r.NeedsRemark));
            var copy=w.PreviewModelTransform([w.Project.Joists[0].Id],MixedModelStudy.Point(6,0),true,1,false);w.Replace(w.Project.Joists[0] with {DesignMark="EDITED"});Eq(false,w.IsCurrent(copy.Source));Throws(()=>w.ApplyDetailing(copy));
            var valid=w.PreviewModelTransform([w.Project.Joists[0].Id],MixedModelStudy.Point(6,0),true,1,false);var before=ProjectStorage.Serialize(w.Project);
            Throws(()=>w.ApplyDetailing(valid with {Result=valid.Result with {DocumentHistory=new("99.0","99.0")}}));Eq(before,ProjectStorage.Serialize(w.Project));
            Eq(false,w.IsCurrent(w.Project with {DocumentHistory=new("88.0","0.42.0")}));
        }));
        test("draft primitive snaps follow each assigned layer independently of OTHER",()=>
        {
            var defaultLine=DraftPrimitives.Create("Roof",AnnotationKind.DraftLine,new(new(0),new(0)),new(new(12),new(0)));
            var custom=DraftPrimitives.Create("Roof",AnnotationKind.DraftLine,new(new(24),new(0)),new(new(36),new(0))) with {DraftLayer="BEAMS"};
            var otherPlan=custom with {Id=Guid.NewGuid(),Plan="Other",Start=new(new(48),new(0)),End=new(new(60),new(0))};
            var p=new ProjectSnapshot(ProjectSnapshot.CurrentSchemaVersion,"Primitive visibility",[]){Annotations=[defaultLine,custom,otherPlan]};
            Eq(6,DraftPrimitives.Snaps(p,"Roof").Count());
            var onlyCustom=DraftPrimitives.Snaps(p with {HiddenDrawingLayers=["OTHER"]},"Roof").ToArray();Eq(3,onlyCustom.Length);Eq(true,onlyCustom.All(s=>s.Point.X.Inches>=24&&s.Point.X.Inches<=36));
            var onlyDefault=DraftPrimitives.Snaps(p with {HiddenDrawingLayers=["BEAMS"]},"Roof").ToArray();Eq(3,onlyDefault.Length);Eq(true,onlyDefault.All(s=>s.Point.X.Inches<=12));
            Eq(0,DraftPrimitives.Snaps(p with {HiddenDrawingLayers=["OTHER","BEAMS"]},"Roof").Count());
        });
        test("duplicate detector scopes exact geometry to plan and member kind not fabrication marks",()=>
        {
            var p=Duplicates();Eq(1,DrawingDuplicates.Find(p).Length);var j=p.Joists[1];var support=p.Supports[0];
            var crossPlan=p with {Supports=p.Supports.AddRange(p.Supports.Select(s=>s with {Id=Guid.NewGuid(),PlanId="Other"})),Joists=p.Joists.Remove(j)};
            Eq(0,DrawingDuplicates.Find(crossPlan).Length);
            var moved=j with {Placement=new(j.Placement!.Start with {DistanceFromStart=new(51)},j.Placement.End with {DistanceFromStart=new(51)})};
            Eq(0,DrawingDuplicates.Find(p with {Joists=p.Joists.SetItem(1,moved)}).Length);
            var reverse=support with {Id=Guid.NewGuid(),Name="B99",Start=support.End,End=support.Start};
            Eq(1,DrawingDuplicates.Find(p with {Joists=[],Supports=p.Supports.Add(reverse)}).Length);
        });
        test("duplicate joist cleanup remaps linked dimensions preserves geometry and exact undo redo",()=>
        {
            var p=Duplicates();var survivor=p.Joists[0];var remove=p.Joists[1];
            var annotation=new DrawingAnnotation(Guid.NewGuid(),remove.PlanId,AnnotationKind.PointDimension,new(new(-24),new(0)),default,"","",1,null,[remove.Id]){DimensionDirection=DimensionDirection.Aligned,DetailAnchors=[new(remove.Id,LabelAnchor.Start,default),new(remove.Id,LabelAnchor.End,default)]};
            var w=ProjectWorkspace.FromSample(p with {Annotations=[annotation]});var before=ProjectStorage.Serialize(w.Project);var geometry=annotation.Geometry(w.Project).Dimensions[0].Measurement;
            var preview=w.PreviewRemoveDuplicates([new(remove.Id,survivor.Id)]);Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);
            Eq(1,w.Project.Joists.Length);Eq(survivor.Id,w.Project.Annotations[0].Members[0]);Eq(geometry,w.Project.Annotations[0].Geometry(w.Project).Dimensions[0].Measurement);
            var after=ProjectStorage.Serialize(w.Project);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(after,ProjectStorage.Serialize(w.Project));
            Eq(after,ProjectStorage.Serialize(ProjectStorage.Deserialize(after)));Throws(()=>w.ApplyDetailing(preview));
        });
        test("duplicate bearing cleanup preserves exact joist positions normal offsets and support anchors",()=>
        {
            var p=Duplicates();var s=p.Supports[0];var copy=s with {Id=Guid.NewGuid(),Name="B99"};var j=p.Joists[0] with {Placement=p.Joists[0].Placement! with {Start=p.Joists[0].Placement!.Start with {SupportId=copy.Id,NormalOffset=new(2)}}};
            p=JoistGeometry.Recalculate(p with {Supports=p.Supports.Add(copy),Joists=[j]});var w=ProjectWorkspace.FromSample(p);var before=PlacementOperations.Resolve(j.Placement!,p.Supports,j.PlanId);
            w.ApplyDetailing(w.PreviewRemoveDuplicates([new(copy.Id,s.Id)]));Eq(before,PlacementOperations.Resolve(w.Project.Joists[0].Placement!,w.Supports,j.PlanId));Eq(new Length(2),w.Project.Joists[0].Placement!.Start.NormalOffset);Eq(s.Id,w.Project.Joists[0].Placement!.Start.SupportId);
        });
        test("duplicate column cleanup remaps dependent beam ends without deleting beams",()=>
        {
            var p=BeamSplitSpecs.Demo();var c=p.Supports[0];var copy=c with {Id=Guid.NewGuid(),Name="C99"};var b=p.Supports.Single(s=>s.Name=="B1");
            p=p with {Supports=p.Supports.Replace(b,b with {StartColumn=new(copy.Id,default)}).Add(copy)};var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewRemoveDuplicates([new(copy.Id,c.Id)]));
            Eq(p.Supports.Length-1,w.Supports.Length);Eq(c.Id,w.Supports.Single(s=>s.Id==b.Id).StartColumn!.ColumnId);Eq(b.Start,w.Supports.Single(s=>s.Id==b.Id).Start);
        });
        test("duplicate cleanup rejects semantic differences reversed bearings and annotation anchor collapse atomically",()=>
        {
            var p=Duplicates();var first=p.Joists[0];var second=p.Joists[1];
            foreach(var altered in new[]{second with {SequenceId="02"},second with {DesignMark="OTHER"},second with {Definition=second.Definition with {Left=second.Definition.Left with {TopExtension=new(99)}}},second with {Placement=new(second.Placement!.End,second.Placement.Start)}})
            {var w=ProjectWorkspace.FromSample(p with {Joists=[first,altered]});var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewRemoveDuplicates([new(second.Id,first.Id)]));Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);}
            var annotation=new DrawingAnnotation(Guid.NewGuid(),first.PlanId,AnnotationKind.PointDimension,new(new(-24),new(0)),default,"","",1,null,[first.Id,second.Id]){DimensionDirection=DimensionDirection.Aligned,DetailAnchors=[new(first.Id,LabelAnchor.Start,default),new(second.Id,LabelAnchor.End,default)]};var other=ProjectWorkspace.FromSample(p with {Annotations=[annotation]});Throws(()=>other.PreviewRemoveDuplicates([new(second.Id,first.Id)]));Eq(false,other.CanUndo);
        });
        test("duplicate cleanup protects issued identities and allows retaining issued survivor",()=>
        {
            var w=ProjectWorkspace.FromSample(Duplicates() with {Joists=[Duplicates().Joists[0]]});w.ApplyMarks(w.PreviewMarks(new()));var p=w.Project;var issue=IssueHistory.Record(p,"A","Test reviewer","Regression fixture");var first=p.Joists[0];var second=first with {Id=Guid.NewGuid()};
            var review=ProjectWorkspace.FromSample(p with {Joists=p.Joists.Add(second),Issues=[issue]});Throws(()=>review.PreviewRemoveDuplicates([new(first.Id,second.Id)]));review.ApplyDetailing(review.PreviewRemoveDuplicates([new(second.Id,first.Id)]));Eq(first.Id,review.Project.Joists.Single().Id);Eq(issue,review.Project.Issues.Single());
        });
        test("duplicate review detects named grid aliases without silently renumbering",()=>
        {
            var p=MixedModelStudy.Create(2,1);var r=p.ReferenceSystems[0];var a=r.Axes[0];p=p with {ReferenceSystems=[r with {Axes=r.Axes.Add(a with {Id=Guid.NewGuid(),Name="Alias"})}]};
            var w=ProjectWorkspace.FromSample(p);var review=w.DuplicateReview().Single();Eq(DrawingCategory.Axes,review.Group.Category);Eq(0,review.RemovableIds.Length);Eq(1,review.Blockers.Length);Eq(false,w.CanUndo);
        });
        test("BOM and engineering projections cache only the current immutable snapshot",()=>
        {
            var w=ProjectWorkspace.FromSample(MixedModelStudy.Create(5,2));var bom=w.Bom;var status=w.EngineeringStatus;Eq(true,bom==w.Bom);Eq(true,status==w.EngineeringStatus);
            var j=w.Project.Joists[0];w.BulkEdit([j.Id],new(new(),new(){LeftExtension=new(new(3))}));Eq(false,bom==w.Bom);Eq(false,status==w.EngineeringStatus);Eq(10,w.Bom.Sum(r=>r.Quantity));Eq(false,w.Bom.Any(r=>r.NeedsRemark));w.Undo();Eq(10,w.Bom.Sum(r=>r.Quantity));Eq(true,w.Bom.All(r=>r.Definition.Left.TopExtension.Inches==0));w.Redo();Eq(true,w.Bom.Any(r=>r.Definition.Left.TopExtension.Inches==3));
        });
        test("bulk no-op note assignments preserve snapshot and undo while changes remain atomic",()=>
        {
            var p=MarkingSpecs.Demo();var w=ProjectWorkspace.FromSample(p);var old=w.Project;Eq(0,w.BulkEdit(p.Joists.Select(j=>j.Id),new(new(),new())));Eq(true,ReferenceEquals(old,w.Project));Eq(false,w.CanUndo);
            var j=p.Joists.First(j=>j.Definition.Notes.Length>0);var n=p.NoteLibrary.Single(n=>n.Code==j.Definition.Notes[0].Code);Eq(0,w.BulkEdit([j.Id],new(new(),new(){NoteAction=BatchNoteAction.AssignCurrent,NoteId=n.Id})));Eq(true,ReferenceEquals(old,w.Project));
            Throws(()=>w.BulkEdit([j.Id],new(new(),new(){Sequence=new("")})));Eq(true,ReferenceEquals(old,w.Project));
        });
        test("500 joist mixed fixture retains linked bridging labels and marks after translation",()=>
        {
            var w=ProjectWorkspace.FromSample(MixedModelStudy.Create());Eq(500,w.Project.Joists.Length);Eq(5,w.Supports.Count(s=>s.Kind==SupportKind.JoistGirder));Eq(22,w.Supports.Count(s=>s.Kind==SupportKind.Column));Eq(20,w.Project.Annotations.Count(a=>a.IsLinkedBridging));Eq(10,w.Project.Annotations.Count(a=>a.DeckZone is not null));Eq(0,DrawingDuplicates.Find(w.Project).Length);
            var selected=w.Project.Joists.Take(50).ToArray();var before=ProjectStorage.Serialize(w.Project);var labels=selected.Select(j=>j.Label).ToArray();var row=w.Project.Annotations.First(a=>a.IsLinkedBridging);var old=LinkedBridging.Points(w.Project,row);
            w.ApplyDetailing(w.PreviewModelTransform(selected.Select(j=>j.Id),MixedModelStudy.Point(6,0),false,1,false));
            Eq(true,selected.All(j=>w.Project.Joists.Single(x=>x.Id==j.Id).PieceMark==j.PieceMark));Eq(true,labels.SequenceEqual(w.Project.Joists.Take(50).Select(j=>j.Label)));var moved=LinkedBridging.Points(w.Project,w.Project.Annotations.Single(a=>a.Id==row.Id));Eq(true,old.Zip(moved).All(pair=>pair.Second==MixedModelStudy.Point(pair.First.X.Inches+6,pair.First.Y.Inches)));Eq(500,w.Bom.Sum(r=>r.Quantity));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("multiple joist copies get new IDs and correct shared fabrication grouping",()=>
        {
            var w=ProjectWorkspace.FromSample(MixedModelStudy.Create(5,1));var source=w.Project.Joists[0];w.ApplyDetailing(w.PreviewModelTransform([source.Id],MixedModelStudy.Point(6,0),true,2,false));Eq(7,w.Project.Joists.Length);Eq(7,w.Project.Joists.Select(j=>j.Id).Distinct().Count());Eq(false,w.Bom.Any(r=>r.NeedsRemark));Eq(7,w.Bom.Sum(r=>r.Quantity));Eq(0,DrawingDuplicates.Find(w.Project).Length);
            var copy=w.Project.Joists.Last();w.BulkEdit([copy.Id],new(new(),new(){LeftExtension=new(new(4))}));Eq(false,w.Project.Joists.Single(j=>j.Id==source.Id).PieceMark==w.Project.Joists.Single(j=>j.Id==copy.Id).PieceMark);Eq(false,w.Bom.Any(r=>r.NeedsRemark));
        });
    }
    private static void Temp(Action<string> action){var folder=Path.Combine(Path.GetTempPath(),"workflow-save-spec-"+Guid.NewGuid());Directory.CreateDirectory(folder);try{action(folder);}finally{Directory.Delete(folder,true);}}
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
}
