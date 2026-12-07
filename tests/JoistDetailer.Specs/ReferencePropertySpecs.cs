using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class ReferencePropertySpecs
{
    internal static void Run(Action<string,Action> test)
    {
        test("published detailing fractions retain their original values and provenance",()=>
        {
            var r=ApprovedDesignations.Lookup("W24x55","STEEL").Record!;
            Equal(7m,r.Properties.Single(p=>p.Name=="Flange width (detailing)").Value);
            Equal(23.625m,r.Properties.Single(p=>p.Name=="Depth (detailing)").Value);
            Equal(55m,r.Properties.Single(p=>p.Name=="Nominal weight").Value);
            True(r.NominalDepthInches is null);
            True(r.Properties.All(p=>p.SourceRecord.Contains("W24.aspx") && p.Origin.Contains("raw value")));
        });
        test("source assignment populates drawing width without inventing a manual override",()=>
        {
            var w=ProjectWorkspace.FromSample(ReviewImprovementSpecs.Demo());var b=w.Supports.First(s=>s.Kind==SupportKind.Beam);
            Equal(7m,b.DisplaySectionWidth!.Value.Inches);True(b.SectionWidth is null);
            w.AssignApprovedDesignation([b.Id],ApprovedDesignations.Lookup("W14x22","STEEL").Record!);
            Equal(5m,w.Supports.Single(s=>s.Id==b.Id).DisplaySectionWidth!.Value.Inches);
            w.Undo();Equal(7m,w.Supports.Single(s=>s.Id==b.Id).DisplaySectionWidth!.Value.Inches);
        });
        test("explicit HSS source context survives verify save and reopen",()=>
        {
            var w=ProjectWorkspace.FromSample(ReviewImprovementSpecs.Demo());var c=w.Supports.First(s=>s.Kind==SupportKind.Column);
            var candidates=ApprovedDesignations.Records.Where(r=>r.Designation=="HSS8x8x3/8").ToArray();True(candidates.Length==2);
            var selected=candidates.Single(r=>r.SourceRecord.Contains("1085"));w.AssignApprovedDesignation([c.Id],selected);
            w.VerifyProjectDesignations();var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project));
            var stored=reopened.Supports.Single(s=>s.Id==c.Id);Equal(selected.Id,stored.DesignationEvidence!.RecordId!);
            Equal(selected.SourceSha256,stored.DesignationEvidence.SourceSha256);Equal(8m,stored.DisplaySectionWidth!.Value.Inches);
            var oldEvidence=stored.DesignationEvidence with {SourceSha256="previous-snapshot"};
            Equal(selected.Id,ApprovedDesignations.CheckAssignment(stored.Section!,"STEEL",oldEvidence).RecordId!);
        });
        test("manual widths remain explicit and stale source widths become unknown",()=>
        {
            var b=ReviewImprovementSpecs.Demo().Supports.First(s=>s.Kind==SupportKind.Beam);
            var overridden=b with {SectionWidth=new(9)};Equal(9m,overridden.DisplaySectionWidth!.Value.Inches);
            var stale=b with {DesignationEvidence=b.DesignationEvidence! with {SourceSha256="old"}};
            True(stale.DisplaySectionWidth is null);Equal(9m,(stale with {SectionWidth=new(9)}).DisplaySectionWidth!.Value.Inches);
            var changed=b with {Section="W24x9999"};True(changed.DisplaySectionWidth is null);
        });
        test("AISC source snapshots contain published properties without generated capacities",()=>
        {
            var records=ApprovedDesignations.Records.Where(r=>r.Category.StartsWith("AISC ")).ToArray();Equal(1904,records.Length);
            True(records.All(r=>r.Properties.Any(p=>p.Name=="Area of section") && r.Properties.Any(p=>p.Name=="Nominal weight")));
            True(records.All(r=>r.Properties.All(p=>!p.Name.Contains("capacity",StringComparison.OrdinalIgnoreCase))));
        });
    }
    static void True(bool value){if(!value)throw new Exception("Expected true");}
    static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
}
