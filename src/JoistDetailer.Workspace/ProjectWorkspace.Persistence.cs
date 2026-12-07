using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public sealed partial class ProjectWorkspace
{
    public ProjectSaveOperation BeginSave(string path,string? applicationVersion=null)=>session.BeginSave(path,applicationVersion);
    public void CompleteSave(ProjectSaveOperation operation)
    {
        session.CompleteSave(operation);
        FilePath=operation.Path;
        saved=operation.Snapshot;
    }
    public void AbandonSave(ProjectSaveOperation operation)=>session.AbandonSave(operation);
}
