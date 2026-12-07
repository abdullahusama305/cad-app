using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class EngineeringReviewSpecs
{
    private static EngineeringCatalog C=>BuiltInReferenceCatalog.Sji2020ExtendedAsd;
    private static ProjectWorkspace W()
    {
        var p=MarkingSpecs.Demo();
        var d=new JoistDefinition("24KCS3",new(480),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[])
        {Loads=new(300,100),TableInputs=new(new(0),true,360,"Synthetic full entered span, uniform service loads"),DesignationEvidence=ApprovedDesignations.Verify("24KCS3","KCS")};
        return ProjectWorkspace.FromSample(p with {Catalog=C,Joists=p.Joists.Take(2).Select(j=>j with {Definition=d}).ToImmutableArray()});
    }
    internal static void Run(Action<string,Action> test)
    {
        test("family depth requests parse only K KCS LH DLH and never complete designations",()=>
        {
            foreach(var (text,series,depth) in new[]{("24K","K",24m),("24kcs","KCS",24m),(" 24LH ","LH",24m),("52DLH","DLH",52m)})
            {var q=SjiCandidateRequest.Parse(text);Equal(series,q.Series);Equal(new Length(depth),q.NominalDepth);}
            foreach(var family in new[]{"K","KCS","LH","DLH"})Equal<Length?>(null,SjiCandidateRequest.Parse(family).NominalDepth);
            foreach(var invalid in new[]{"24K4","24DLH10","0K","-24K","24 K","K24","24","24Kx",""})Equal(false,SjiCandidateRequest.TryParse(invalid,out _));
        });
        test("all four family depth requests limit candidates to the requested depth and series",()=>
        {
            var d=W().Project.Joists[0].Definition with {Loads=new(100,30)};
            foreach(var (query,series,depth) in new[]{("24K","K",24m),("24KCS","KCS",24m),("24LH","LH",24m),("52DLH","DLH",52m)})
            {
                var rows=EngineeringChecks.Candidates(d,C,query);Equal(true,rows.Length>0);
                Equal(true,rows.All(r=>r.Series==series && r.NominalDepth?.Inches==depth));
                Equal(true,rows.Select(r=>r.ApproximateWeightPlf).SequenceEqual(rows.Select(r=>r.ApproximateWeightPlf).Order()));
                Equal(true,rows.SequenceEqual(SjiReferenceChecks.Candidates(d,C,series,new(depth),new(depth))));
            }
            Equal(0,SjiReferenceChecks.Candidates(d,C,"24K",new(26),new(28)).Length);
        });
        test("unsupported 24DLH gives an explicit no substitution result and an atomic batch refusal",()=>
        {
            var w=W();var d=w.Project.Joists[0].Definition;var before=ProjectStorage.Serialize(w.Project);
            Equal(0,EngineeringChecks.Candidates(d,C,"24DLH").Length);
            var reason=SjiCandidateRequest.Parse("24DLH").NoCandidateReason(d,C);
            Equal(true,reason.Contains("No published DLH") && reason.Contains("24 in") && reason.Contains("No designation has been substituted"));
            Throws<ArgumentException>(()=>w.PreviewTableCandidates(w.Project.Joists.Select(j=>j.Id),"24DLH"));
            Equal(before,ProjectStorage.Serialize(w.Project));Equal(false,w.CanUndo);
        });
        test("depth family candidate selection records a current source stamp and one batch undo",()=>
        {
            var w=W();var before=ProjectStorage.Serialize(w.Project);var ids=w.Project.Joists.Select(j=>j.Id).ToArray();
            var preview=w.PreviewTableCandidates(ids,"24KCS");Equal(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);
            Equal(true,w.Project.Joists.All(j=>j.Definition.Designation.StartsWith("24KCS",StringComparison.Ordinal) && EngineeringChecks.IsCurrentSelection(j,C)));
            w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("property editor selects a complete verified designation without mutating the drawing and rejects stale choices",()=>
        {
            var w=W();var original=w.Project.Joists[0];var before=ProjectStorage.Serialize(w.Project);var draft=JoistDraft.From(original);draft.Designation="24KCS";
            var row=EngineeringChecks.Candidates(draft.ToInstance(original.Id).Definition,C,"24KCS").First();draft.SelectReferenceCandidate(C,row);
            var selected=draft.ToInstance(original.Id);Equal(row.Designation,selected.Definition.Designation);Equal("VERIFIED",ApprovedDesignations.JoistStatus(selected.Definition));
            Equal(true,EngineeringChecks.IsCurrentSelection(selected,C));Equal(before,ProjectStorage.Serialize(w.Project));
            draft.TotalLoad="10000";Throws<ArgumentException>(()=>draft.SelectReferenceCandidate(C,row));Equal(false,EngineeringChecks.IsCurrentSelection(draft.ToInstance(original.Id),C));
        });
        test("support edits immediately expose valid to outside issues for every affected joist and undo restores status",()=>
        {
            var w=W();var before=ProjectStorage.Serialize(w.Project);var rows=w.EngineeringStatus;Equal(true,rows.All(r=>!r.NeedsAttention));var s=w.Supports[1];
            w.ReplaceSupport(s with {Start=s.Start with {Y=new(481)},End=s.End with {Y=new(481)}});
            Equal(2,EngineeringReview.ChangedIssues(rows,w.EngineeringStatus).Length);Equal(true,w.EngineeringStatus.All(r=>r.Check.Status==DesignationStatus.OutsideLimits));
            w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));Equal(true,w.EngineeringStatus.All(r=>!r.NeedsAttention));
        });
        test("grid edits recalculate linked supports and engineering warnings in one transaction",()=>
        {
            var w=W();var system=new ReferenceSystem(Guid.NewGuid(),"Demo",Length.Zero,Length.Zero,
                [new(Guid.NewGuid(),"A",GridAxisFamily.X,new(0),new(-100),new(600),GridBubblePlacement.Both,GridAxisDisplayState.Visible),
                 new(Guid.NewGuid(),"B",GridAxisFamily.X,new(1000),new(-100),new(600),GridBubblePlacement.Both,GridAxisDisplayState.Visible),
                 new(Guid.NewGuid(),"1",GridAxisFamily.Y,new(0),new(-100),new(1100),GridBubblePlacement.Both,GridAxisDisplayState.Visible),
                 new(Guid.NewGuid(),"2",GridAxisFamily.Y,new(480),new(-100),new(1100),GridBubblePlacement.Both,GridAxisDisplayState.Visible)]);
            w.AddReferenceSystem(system);
            for(var i=0;i<2;i++){w.AttachSupport(w.Supports[i].Id,true,new(system.Id,system.Axes[0].Id,system.Axes[i+2].Id,default));w.AttachSupport(w.Supports[i].Id,false,new(system.Id,system.Axes[1].Id,system.Axes[i+2].Id,default));}
            var before=ProjectStorage.Serialize(w.Project);var rows=w.EngineeringStatus;w.ReplaceAxis(system.Id,system.Axes[3] with {Coordinate=new(481)});
            Equal(new Length(481),w.Project.Joists[0].Definition.ReferenceLength);Equal(2,EngineeringReview.ChangedIssues(rows,w.EngineeringStatus).Length);
            w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));Equal(true,w.EngineeringStatus.All(r=>!r.NeedsAttention));
        });
        test("bulk designation and load edits expose failed checks and undo clears changed issues",()=>
        {
            var w=W();var rows=w.EngineeringStatus;var before=ProjectStorage.Serialize(w.Project);var ids=w.Project.Joists.Select(j=>j.Id).ToArray();
            w.BulkEdit(ids,new(new(),new(){Designation=new("24KCS2")}));Equal(2,EngineeringReview.ChangedIssues(rows,w.EngineeringStatus).Length);
            Equal(true,w.EngineeringStatus.All(r=>r.Check.Status==DesignationStatus.OutsideLimits));w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
            w.SetJoistLoads(ids,new(301,100));Equal(2,EngineeringReview.ChangedIssues(rows,w.EngineeringStatus).Length);
            w.Undo();Equal(0,EngineeringReview.ChangedIssues(rows,w.EngineeringStatus).Length);
        });
        test("missing inputs and missing catalog remain visible and cannot be retained as engineering exceptions",()=>
        {
            var w=W();var rows=w.EngineeringStatus;var ids=w.Project.Joists.Select(j=>j.Id).ToArray();w.SetTableInputs(ids,null);
            Equal(2,EngineeringReview.ChangedIssues(rows,w.EngineeringStatus).Length);Equal(true,w.EngineeringStatus.All(r=>r.Check.Status==DesignationStatus.IncompleteInputs));
            var before=ProjectStorage.Serialize(w.Project);Throws<ArgumentException>(()=>w.RetainEngineeringIssues(ids,"Tester","No data"));Equal(before,ProjectStorage.Serialize(w.Project));
            var missing=EngineeringReview.Build(w.Project with {Catalog=null});Equal(true,missing.All(r=>r.NeedsLoadReview && r.Check.Status==DesignationStatus.ReferenceDataUnavailable));
        });
        test("batch exception retention is atomic preserves failure status and expires after a new edit",()=>
        {
            var w=W();var ids=w.Project.Joists.Select(j=>j.Id).ToArray();w.SetJoistLoads(ids,new(301,100));var failed=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.RetainEngineeringIssues(ids,"","Reason"));Equal(failed,ProjectStorage.Serialize(w.Project));
            w.RetainEngineeringIssues(ids,"Test engineer","Synthetic exception, not project approval");var retained=w.EngineeringStatus;
            Equal(true,retained.All(r=>r.RetainedNonstandard && !r.NeedsLoadReview && r.Check.Status==DesignationStatus.OutsideLimits));
            var acknowledged=ProjectStorage.Serialize(w.Project);w.SetJoistLoads([ids[0]],new(302,100));
            Equal(1,EngineeringReview.ChangedIssues(retained,w.EngineeringStatus).Length);Equal(true,w.EngineeringStatus[0].ExpiredAcknowledgement);Equal(false,w.EngineeringStatus[0].RetainedNonstandard);
            w.Undo();Equal(acknowledged,ProjectStorage.Serialize(w.Project));Equal(true,w.EngineeringStatus.All(r=>r.RetainedNonstandard));
            w.Undo();Equal(failed,ProjectStorage.Serialize(w.Project));Equal(true,w.EngineeringStatus.All(r=>r.NeedsLoadReview));
        });
        test("mixed pass and failure batch retention changes neither member nor undo history",()=>
        {
            var w=W();var ids=w.Project.Joists.Select(j=>j.Id).ToArray();var initial=ProjectStorage.Serialize(w.Project);w.SetJoistLoads([ids[0]],new(301,100));var failed=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.RetainEngineeringIssues(ids,"Tester","Mixed selection"));Equal(failed,ProjectStorage.Serialize(w.Project));
            w.Undo();Equal(initial,ProjectStorage.Serialize(w.Project));Equal(false,w.CanUndo);
        });
        test("a table pass never conceals unverified designation evidence or a stale candidate selection",()=>
        {
            var w=W();var j=w.Project.Joists[0];w.SelectCandidate(j.Id,EngineeringChecks.Candidates(j.Definition,C,"24KCS").Single(r=>r.Designation=="24KCS3"));
            w.SetJoistLoads([j.Id],new(299,100));Equal(true,w.EngineeringStatus[0].ExpiredSelection);Equal(DesignationStatus.Valid,w.EngineeringStatus[0].Check.Status);
            var p=w.Project with {Joists=w.Project.Joists.SetItem(0,w.Project.Joists[0] with {Definition=TestReferenceData.Definition(w.Project.Joists[0].Definition)})};
            var row=EngineeringReview.Build(p)[0];Equal(true,row.NeedsNameReview && row.NeedsAttention);Equal(false,row.NeedsLoadReview);
        });
        test("DWG template reports preserve failed and retained engineering checks without changing export availability",()=>
        {
            var folder=Path.Combine(Path.GetTempPath(),"engineering-review-"+Guid.NewGuid());Directory.CreateDirectory(folder);
            try
            {
                var template=Path.Combine(folder,"title.dwg");CombinedTransferSpecs.Template(template);
                var w=W();var ids=w.Project.Joists.Select(j=>j.Id).ToArray();w.SetJoistLoads(ids,new(301,100));w.ApplyMarks(w.PreviewMarks(new()));
                var options=new DwgExportOptions("Demo",null){Template=new(template,"StudyTitle")};
                var report=DwgExporter.Save(Path.Combine(folder,"failed-review.dwg"),w.Project,options);
                Equal(true,report.CanExport);Equal(1,report.Warnings.Count(s=>s.Contains("24KCS3 (2 members): ENGINEERING CHECK OutsideLimits")));
                Equal(false,report.Warnings.Any(s=>s.Contains("Retained nonstandard")));
                w.RetainEngineeringIssues(ids,"Test engineer","Synthetic exception");var retained=DwgExporter.Preview(w.Project,options);
                Equal(true,retained.CanExport);Equal(1,retained.Warnings.Count(s=>s.Contains("24KCS3 (2 members): ENGINEERING CHECK OutsideLimits") && s.Contains("Retained nonstandard")));
                w.SetJoistLoads([ids[0]],new(302,100));w.ApplyMarks(w.PreviewMarks(new()));var expired=DwgExporter.Preview(w.Project,options);
                Equal(true,expired.CanExport);Equal(1,expired.Warnings.Count(s=>s.Contains("acknowledgement has expired")));
                var blank=DwgExporter.Preview(w.Project,new(null,null){AdditionalTitleBox=true,Template=new(template,"StudyTitle")});
                Equal(false,blank.Warnings.Any(s=>s.Contains("ENGINEERING CHECK")));
            }
            finally{Directory.Delete(folder,true);}
        });
        test("DWG engineering warnings remain plan scoped and disclose missing inputs",()=>
        {
            var w=W();var ids=w.Project.Joists.Select(j=>j.Id).ToArray();w.SetTableInputs(ids,null);w.ApplyMarks(w.PreviewMarks(new()));
            var p=w.Project;var other=p.Joists[0] with {Id=Guid.NewGuid(),PieceMark="OTHER-PLAN",PlanId="Other",Placement=null};p=p with {Joists=p.Joists.Add(other)};
            var report=DwgExporter.Preview(p,new("Demo",null));Equal(true,report.CanExport);
            Equal(1,report.Warnings.Count(s=>s.Contains("24KCS3 (2 members): ENGINEERING CHECK IncompleteInputs")));Equal(false,report.Warnings.Any(s=>s.Contains("OTHER-PLAN")));
        });
    }
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action a)where T:Exception{try{a();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
