using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed partial class ProjectWorkspace
{
    public static ProjectWorkspace FromTemplate(ProjectTemplate template,string projectName,string? applicationVersion=null,DateOnly? startingDate=null)
    {
        var project=template.CreateProject(projectName);
        return new(project with {DocumentHistory=ProjectDocumentHistory.Created(applicationVersion),Information=project.Information with {StartingDate=startingDate}},null,true);
    }
}
