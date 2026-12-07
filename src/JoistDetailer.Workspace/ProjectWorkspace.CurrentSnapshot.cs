using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public sealed partial class ProjectWorkspace
{
    /// <summary>A successful background save may replace only format/save metadata while a command is pending.
    /// All immutable drawing fields, issue history and creation provenance still have to match.</summary>
    public bool IsCurrent(ProjectSnapshot source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if(ReferenceEquals(source,Project))return true;
        if(source.DocumentHistory?.CreatedApplicationVersion!=Project.DocumentHistory?.CreatedApplicationVersion)return false;
        return (source with {SchemaVersion=Project.SchemaVersion,DocumentHistory=Project.DocumentHistory})==Project;
    }

    private ProjectSnapshot CurrentPreview(ProjectSnapshot source,ProjectSnapshot result)
    {
        if(!IsCurrent(source))throw new InvalidOperationException("The drawing changed. Preview this operation again.");
        if(result.DocumentHistory!=source.DocumentHistory)throw new InvalidOperationException("Document creation/save history cannot be changed by a drafting preview.");
        return result with {DocumentHistory=Project.DocumentHistory,SchemaVersion=Math.Max(result.SchemaVersion,Project.SchemaVersion)};
    }
}
