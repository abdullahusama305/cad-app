using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class DesignationCaseSpecs
{
    internal static void Run(Action<string,Action> test)
    {
        test("legacy casing displays canonically in group bars and detail summaries without editing source data",()=>
        {
            var p=TextBarSpecs.Demo();p=p with {Joists=p.Joists.Select(j=>j with {Definition=j.Definition with {Designation=j.Definition.Designation.ToLowerInvariant()}}).ToImmutableArray(),Supports=p.Supports.Select(s=>s with {Section=s.Section?.ToUpperInvariant()}).ToImmutableArray()};
            var before=ProjectStorage.Serialize(p);
            Eq(true,DesignationBars.Runs(p,p.Annotations[0]).All(r=>!r.Name.Contains("lh")&&!r.Name.Contains("k")));
            Eq(true,DesignationBars.Runs(p,p.Annotations[1]).All(r=>r.Name=="W8x18"));
            Eq(true,DetailMarkup.MemberSummary(p,p.Joists[0].Id).Contains("24LH09"));
            Eq(before,ProjectStorage.Serialize(p));
        });
        test("designation case aliases preserve exact reference identity across every supplied steel and joist family",()=>
        {
            foreach(var family in new[]{"AISC W","AISC S","AISC C","AISC MC","AISC HP","AISC L","AISC HSS","K","KCS","LH","DLH"})
            {
                var source=ApprovedDesignations.Records.First(r=>r.Category==family);var category=family.StartsWith("AISC ")?"STEEL":family;
                foreach(var name in new[]{source.Designation.ToLowerInvariant(),source.Designation.ToUpperInvariant(),"  "+source.Designation.ToLowerInvariant()+"  "})
                {var result=ApprovedDesignations.Lookup(name,category);Eq(ReferenceVerificationStatus.Verified,result.Status);Eq(source.Id,result.Record!.Id);Eq(source.Designation,ApprovedDesignations.Normalize(name,category));Eq(true,ApprovedDesignations.Current(ApprovedDesignations.Verify(source,category),name,category));}
            }
        });
        test("incomplete HSS aliases share display spelling without an invented thickness or approval",()=>
        {
            foreach(var value in new[]{"HSS6x6","HSS6X6","hss6x6","hSs6X6"}){Eq("HSS6x6",ApprovedDesignations.Normalize(value,"STEEL"));Eq(ReferenceVerificationStatus.NotFound,ApprovedDesignations.Lookup(value,"STEEL").Status);}
            Eq("HSS6x6x3/8",ApprovedDesignations.Normalize("hss6X6X3/8","STEEL"));Eq("W24x55 HIGH",ApprovedDesignations.Normalize("w24X55 HIGH","STEEL"));
            foreach(var name in new[]{"W24x55 HIGH","W24x550","HSS6x6x3/80","L4x4x1/4-extra"})Eq(ReferenceVerificationStatus.NotFound,ApprovedDesignations.Lookup(name,"STEEL").Status);
            Eq(ReferenceVerificationStatus.NotFound,ApprovedDesignations.Lookup("w24X55","K").Status);
        });
        test("load designation case normalization preserves every numeric value and requires explicit retention",()=>
        {
            foreach(var (input,display,category) in new[]{("24k300/200","24K300/200","K"),("48g12n7.9/3.2","48G12N7.9/3.2","GIRDER")})
            {Eq(display,ApprovedDesignations.Normalize(input,category));Eq(ReferenceVerificationStatus.EngineeringReviewRequired,ApprovedDesignations.Lookup(input,category).Status);Throws(()=>ApprovedDesignations.CheckAssignment(input,category,null));var retained=ApprovedDesignations.Retain(input,category,"Explicit case regression");Eq(display,retained.Designation);Eq(true,ApprovedDesignations.Current(retained,input,category));Eq(false,ApprovedDesignations.Current(retained,input+"1",category));}
            Eq("KCS",ApprovedDesignations.JoistCategory(" 24kcs1 "));Eq("DLH",ApprovedDesignations.JoistCategory("120dlh17"));
        });
        test("a case edit preserves selected HSS material context provenance and drawing width",()=>
        {
            var p=ReviewImprovementSpecs.Demo();var w=ProjectWorkspace.FromSample(p);var c=w.Supports.First(s=>s.Kind==SupportKind.Column);var record=ApprovedDesignations.Records.Single(r=>r.Designation=="HSS8x8x3/8"&&r.SourceRecord.Contains("1085"));
            w.AssignApprovedDesignation([c.Id],record);c=w.Supports.Single(s=>s.Id==c.Id);var before=ProjectStorage.Serialize(w.Project);
            w.ReplaceSupport(c with {Section="hss8X8X3/8",DesignationEvidence=null});c=w.Supports.Single(s=>s.Id==c.Id);
            Eq(record.Id,c.DesignationEvidence!.RecordId);Eq(record.SourceSha256,c.DesignationEvidence.SourceSha256);Eq(new Length(8),c.DisplaySectionWidth);Eq("HSS8x8x3/8",c.Section);
            w.VerifyProjectDesignations();Eq(record.Id,w.Supports.Single(s=>s.Id==c.Id).DesignationEvidence!.RecordId);
            var opened=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project));Eq(record.Id,opened.Supports.Single(s=>s.Id==c.Id).DesignationEvidence!.RecordId);
            w.Undo();w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("new and bulk edited members store library spelling while a numeric change still rejects atomically",()=>
        {
            var w=ProjectWorkspace.NewDrawing("Case input",ProjectSettings.VideoWorkspaceDefaults);var beam=w.AddBeamBetweenPoints("Roof",new(new(0),new(0)),new(new(240),new(0)),"w24X55");Eq("W24x55",beam.Section);
            w.BulkEdit([beam.Id],new(new(){Section=new("c12X20.7")},new()));Eq("C12x20.7",w.Supports.Single().Section);
            var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.BulkEdit([beam.Id],new(new(){Section=new("c12X20.71")},new())));Eq(before,ProjectStorage.Serialize(w.Project));
            w.Undo();Eq("W24x55",w.Supports.Single().Section);w.Redo();Eq("C12x20.7",ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)).Supports.Single().Section);
        });
        test("case-only joist edits preserve piece identity and automatic mark including legacy lowercase snapshots",()=>
        {
            foreach(var legacy in new[]{false,true})
            {
                var p=AutomaticMarkingSpecs.Demo();if(legacy){p=p with {Joists=p.Joists.Select(j=>j with {Definition=j.Definition with {Designation=j.Definition.Designation.ToLowerInvariant()},AutomaticMark=null}).ToImmutableArray()};p=PieceMarker.Preview(p,new(){ReplaceExisting=true}).Result;}
                var session=new ProjectSession(p);var j=p.Joists[0];var signature=PieceIdentity.Signature(j,p);session.Replace(j with {Definition=j.Definition with {Designation=legacy?j.Definition.Designation.ToUpperInvariant():j.Definition.Designation.ToLowerInvariant()}});
                Eq(j.Definition.Designation,session.Current.Joists[0].Definition.Designation);Eq(signature,PieceIdentity.Signature(session.Current.Joists[0],session.Current));Eq(j.PieceMark,session.Current.Joists[0].PieceMark);Eq(false,PieceIdentity.IsStale(session.Current.Joists[0],session.Current));
                Eq(ApprovedDesignations.Normalize(j.Definition.Designation),new MemberLabel(LabelAnchor.Midpoint,false,true,false,0,default).Text("",session.Current.Joists[0].Definition.Designation,null));
            }
        });
        test("draft normalization is cancellable and does not overwrite untouched stored records",()=>
        {
            var p=ReviewImprovementSpecs.Demo();var before=ProjectStorage.Serialize(p);var j=p.Joists[0];var jd=JoistDraft.From(j);jd.Designation="24k8";Eq("24K8",jd.ToInstance(j.Id).Definition.Designation);
            var b=p.Supports.First(s=>s.Kind==SupportKind.Beam);var sd=SupportDraft.From(b);sd.Section="w24X55";Eq("W24x55",sd.ToSupport(b.Id).Section);Eq(before,ProjectStorage.Serialize(p));
            var legacy=p with {Supports=p.Supports.Replace(b,b with {Section="w24X55"})};var session=new ProjectSession(legacy);session.ApplyEdit(legacy with {ProjectName="Unrelated edit"});Eq("w24X55",session.Current.Supports.Single(s=>s.Id==b.Id).Section);
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected invalid designation rejection.");}
}
