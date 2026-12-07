using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{public void SetDimensionCreationPreferences(DimensionCreationPreferences preferences)=>session.ApplyEdit(Project with {DimensionCreationPreferences=preferences});}
