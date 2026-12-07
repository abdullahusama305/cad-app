using System.Globalization;
using System.Text;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public static class ProjectDocumentTrace
{
    public static string EmailUri(ProjectSnapshot project,string version,string message,string recipient="")
    {
        var address=recipient.Trim();
        if(address.Length>254||address.Any(char.IsControl))throw new ArgumentException("Enter one email address, or leave the recipient blank.");
        if(address.Length>0)
        {
            if(!System.Net.Mail.MailAddress.TryCreate(address,out var parsed)||!string.Equals(parsed.Address,address,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Enter one plain email address, or leave the recipient blank.");
        }
        return "mailto:"+Uri.EscapeDataString(address).Replace("%40","@",StringComparison.Ordinal)+"?subject="+Uri.EscapeDataString("Joist Detailer diagnostic trace")+"&body="+Uri.EscapeDataString(Create(project,version,message));
    }
    /// <summary>Explicit local diagnostic text; no project geometry, customer names or automatic transmission.</summary>
    public static string Create(ProjectSnapshot project,string applicationVersion,string message)
    {
        ArgumentNullException.ThrowIfNull(project);ArgumentNullException.ThrowIfNull(message);
        if(message.Length>20000)throw new ArgumentException("Trace message must be 20,000 characters or fewer.");
        var text=new StringBuilder();text.AppendLine("Joist Detailer document trace");
        text.AppendLine("Generated UTC: "+DateTimeOffset.UtcNow.ToString("O",CultureInfo.InvariantCulture));text.AppendLine("Application version: "+applicationVersion);
        text.AppendLine("Project schema: "+project.SchemaVersion);text.AppendLine("Creation application version: "+(project.DocumentHistory?.CreatedApplicationVersion??"Unknown (not recorded at creation)"));text.AppendLine("Last saved application version: "+(project.DocumentHistory?.LastSavedApplicationVersion??"Unknown (not recorded by a user save)"));
        text.AppendLine($"Objects: {project.Joists.Length} joists; {project.Supports.Length} supports; {project.Annotations.Length} annotations; {project.ReferenceSystems.Length} reference systems; {project.Issues.Length} archived issues.");
        text.AppendLine("Engineering review: "+EngineeringReview.Summary(EngineeringReview.Build(project)));text.AppendLine();text.AppendLine("User message:");text.AppendLine(message);return text.ToString();
    }
}
