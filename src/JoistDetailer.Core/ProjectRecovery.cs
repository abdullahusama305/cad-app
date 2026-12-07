using System.Text.Json;

namespace JoistDetailer.Core;

public sealed record ProjectRecovery(
    int SchemaVersion,
    DateTimeOffset SavedAtUtc,
    string? OriginalProjectPath,
    ProjectSnapshot Project)
{
    public const int CurrentSchemaVersion = 1;

    public void Validate()
    {
        if (SchemaVersion != CurrentSchemaVersion)
            throw new NotSupportedException($"Unsupported recovery schema {SchemaVersion}.");
        if (SavedAtUtc == default) throw new ArgumentException("Recovery timestamp is missing.");
        ArgumentNullException.ThrowIfNull(Project);
        Project.Validate();
        if (OriginalProjectPath is not null && !Path.IsPathFullyQualified(OriginalProjectPath))
            throw new ArgumentException("Recovery original project path must be absolute when present.");
    }
}

public static class ProjectRecoveryStorage
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string Serialize(ProjectRecovery recovery)
    {
        recovery.Validate();
        // Recovery folders are shared across installed versions. Persist the same
        // minimum project schema as Save, so older readers reject newer features.
        var stored=recovery with {Project=ProjectStorage.PrepareForStorage(recovery.Project)};
        return JsonSerializer.Serialize(stored, Options);
    }

    public static ProjectRecovery Deserialize(string json)
    {
        var recovery = JsonSerializer.Deserialize<ProjectRecovery>(json, Options)
            ?? throw new FormatException("Recovery document is empty.");
        recovery.Validate();
        return recovery;
    }

    public static ProjectRecovery Load(string path) => Deserialize(File.ReadAllText(path));

    public static void Save(string path, ProjectRecovery recovery)
    {
        var json = Serialize(recovery);
        var absolute = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);
        var temporary = absolute + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(stream, leaveOpen: true)) writer.Write(json);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, absolute, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
