using System.Collections.Immutable;

namespace JoistDetailer.Core;
public enum LabelAnchor { Start, Midpoint, End }
public sealed record MemberLabel(LabelAnchor Anchor,bool ShowMark,bool ShowSection,bool ShowWidth,decimal RotationDegrees,PlanPoint Offset)
{
    public static MemberLabel Defaults { get; } = new(LabelAnchor.Midpoint,true,true,false,0,default);
    internal void Validate()
    { if (!Enum.IsDefined(Anchor) || RotationDegrees is < -360 or > 360) throw new ArgumentException("Invalid member label anchor or rotation."); }
    public PlanPoint Position(PlanPoint start,PlanPoint end,PlanPoint extra = default)
    {
        var at = Anchor switch { LabelAnchor.Start => start,LabelAnchor.End => end,_ => new(start.X*.5m+end.X*.5m,start.Y*.5m+end.Y*.5m) };
        return new(at.X+Offset.X+extra.X,at.Y+Offset.Y+extra.Y);
    }
    public string Text(string mark,string? section,Length? width,bool pending = false) => string.Join("  ",
        new[] { ShowMark ? mark+(pending ? " *" : "") : "",ShowSection && section is not null ? ApprovedDesignations.Normalize(section) : "",ShowWidth && width is { } w ? "W="+w.ToArchitecturalExact() : "" }.Where(v => v.Length>0));
}

public sealed record ColumnLink(Guid ColumnId,PlanPoint Offset)
{
    public PlanPoint Resolve(ImmutableArray<SupportElement> supports,string plan)
    {
        var column = supports.SingleOrDefault(s => s.Id == ColumnId && s.PlanId == plan && s.Kind == SupportKind.Column)
            ?? throw new ArgumentException("Linked column is missing, belongs to another plan or is no longer a column. Detach the endpoint first.");
        return new(column.Start.X+Offset.X,column.Start.Y+Offset.Y);
    }
}

public static class EndDetailUpdates
{
    public static bool Applicable(ProjectSnapshot project,JoistInstance joist,EndDetailTemplate template,bool left)
    {
        if(SmartSections.IsGirder(template))return false;
        if(template.SmartSection is not null && SmartSections.Family(joist.Definition.Designation) is null)return false;
        if (template.ApplicableSupports.IsEmpty) return true;
        if (joist.Placement is null) return false;
        var id = left ? joist.Placement.Start.SupportId : joist.Placement.End.SupportId;
        return project.Supports.Any(s => s.Id == id && template.ApplicableSupports.Contains(s.Kind));
    }
    public static ProjectSnapshot Apply(ProjectSnapshot project)
    {
        if (!project.Joists.Any(j => j.FollowLeftTemplate || j.FollowRightTemplate) && !project.EndDetailLibrary.Any(t=>t.SmartSection is not null)) return project;
        return GirderSections.Update(project with { Joists = project.Joists.Select(j =>
        {
            var d = j.Definition;
            foreach (var left in new[] { true,false })
            {
                var follow=left ? j.FollowLeftTemplate : j.FollowRightTemplate;
                var reference = left ? d.LeftTemplate : d.RightTemplate;
                if(reference is null){if(follow)throw new ArgumentException("A following end must have an assigned template.");continue;}
                var current = project.EndDetailLibrary.SingleOrDefault(t => (follow?t.IsCurrent:t.Revision==reference.Revision) && string.Equals(t.Name,reference.Name,StringComparison.OrdinalIgnoreCase));
                if(!follow && current?.SmartSection is null)continue;
                if(current is null)throw new ArgumentException("A following end requires a current library template.");
                if (!Applicable(project,j,current,left)) throw new ArgumentException($"Current template {current.Name} is not applicable to {j.PieceMark}'s {(left ? "left" : "right")} support.");
                var next = reference with {Name=current.Name,Revision=current.Revision};
                var resolved=SmartSections.Resolve(current,d.Designation,next.FaceDistance);
                d = left ? d with { Left = resolved,LeftTemplate = next } : d with { Right = resolved,RightTemplate = next };
            }
            return j with { Definition = d };
        }).ToImmutableArray() });
    }
}
