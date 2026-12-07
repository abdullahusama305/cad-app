namespace JoistDetailer.Core;

/// <summary>Versions actually observed by this application; absent legacy history stays unknown.</summary>
public sealed record ProjectDocumentHistory(string? CreatedApplicationVersion=null,string? LastSavedApplicationVersion=null)
{
    public void Validate()
    {
        if(CreatedApplicationVersion is null && LastSavedApplicationVersion is null)throw new ArgumentException("Document history must contain an observed creation or save version.");
        foreach(var value in new[]{CreatedApplicationVersion,LastSavedApplicationVersion})
            if(value is not null && (value.Length>80 || value!=value.Trim() || !Version.TryParse(value,out _)))throw new ArgumentException("Document application versions must be valid numeric versions.");
    }
    public static ProjectDocumentHistory? Created(string? applicationVersion)
    {
        if(applicationVersion is null)return null;
        var history=new ProjectDocumentHistory(CreatedApplicationVersion:applicationVersion);history.Validate();return history;
    }
    public static ProjectDocumentHistory Saved(ProjectDocumentHistory? previous,string applicationVersion)
    {
        var history=(previous??new()) with {LastSavedApplicationVersion=applicationVersion};history.Validate();return history;
    }
}
