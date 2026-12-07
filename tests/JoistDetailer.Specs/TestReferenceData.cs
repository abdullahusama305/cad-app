using JoistDetailer.Core;
internal static class TestReferenceData
{
    internal static void GuidePoints(JoistDetailer.Workspace.ProjectWorkspace w,string plan,IEnumerable<PlanPoint> points)
    {
        // Synthetic target references explicitly establish permitted column locations.
        foreach(var p in points.Distinct())
        {
            var n=w.Project.ConstructionLines.Length+1;
            w.AddConstructionLine(new(Guid.NewGuid(),plan,"TEST H"+n,new(p.X-new Length(1),p.Y),new(p.X+new Length(1),p.Y)));
            w.AddConstructionLine(new(Guid.NewGuid(),plan,"TEST V"+n,new(p.X,p.Y-new Length(1)),new(p.X,p.Y+new Length(1))));
        }
    }

    // Synthetic and observed test fixtures are explicitly retained; they are never approved source records.
    private static DesignationEvidence Evidence(string name,string category)=>ApprovedDesignations.Retain(name,category,"Synthetic/observed regression fixture; explicitly unverified; not for construction") with {CheckedAt=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero)};
    internal static JoistDefinition Definition(JoistDefinition d)=>d with {DesignationEvidence=Evidence(d.Designation,ApprovedDesignations.JoistCategory(d.Designation))};
    internal static SupportElement Support(SupportElement s)=>s with {DesignationEvidence=string.IsNullOrWhiteSpace(s.Section)?null:Evidence(s.Section,ApprovedDesignations.SupportCategory(s))};
}
