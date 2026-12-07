using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public void SetBridgingMaterialLibrary(BridgingMaterialLibrary library)
    {library.Validate();session.ApplyEdit(Project with {BridgingMaterialLibrary=library});}
}
