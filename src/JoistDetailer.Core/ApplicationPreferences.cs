using System.Text.Json;
using System.Collections.Immutable;

namespace JoistDetailer.Core;

public enum PreferredCadVersion { AutoCad2013, AutoCad2018 }
public enum PositionCoordinates { Global, ReferenceSystem }

public sealed record ApplicationPreferences(
    int SchemaVersion,
    bool AutoSaveEnabled,
    bool ConfirmAutoSave,
    int AutoSaveMinutes)
{
    public const int CurrentSchemaVersion = 3;
    public ImmutableArray<FunctionKeyBinding> FunctionKeyBindings { get; init; } = FunctionKeys.Defaults;
    public PreferredCadVersion CadVersion {get;init;}
    public PositionCoordinates Positions {get;init;}
    public ImmutableArray<string> RecentProjects {get;init;}=[];
    public static ApplicationPreferences Defaults => new(CurrentSchemaVersion, true, false, 3);

    public void Validate()
    {
        if (SchemaVersion is < 1 or > CurrentSchemaVersion)
            throw new NotSupportedException($"Unsupported application-preferences schema {SchemaVersion}.");
        if (AutoSaveMinutes is < 1 or > 120)
            throw new ArgumentOutOfRangeException(nameof(AutoSaveMinutes), "Autosave interval must be from 1 to 120 minutes.");
        FunctionKeys.Validate(FunctionKeyBindings);
        if(!Enum.IsDefined(CadVersion)||!Enum.IsDefined(Positions))throw new ArgumentException("Unknown CAD version or coordinate-position preference.");
        RecentProjectHistory.Validate(RecentProjects);
    }
}

public static class RecentProjectHistory
{
    public const int MaximumCount=10;
    public static void Validate(ImmutableArray<string> paths)
    {
        if(paths.IsDefault||paths.Length>MaximumCount||paths.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=paths.Length)throw new ArgumentException("Recent projects must contain at most ten distinct file paths.");
        foreach(var path in paths)
            if(string.IsNullOrWhiteSpace(path)||path.Length>32767||path.Any(char.IsControl)||!Absolute(path))throw new ArgumentException("A recent project needs an absolute local or network file path.");
    }
    private static bool Absolute(string path)=>Path.IsPathFullyQualified(path)||(path.Length>=3&&char.IsAsciiLetter(path[0])&&path[1]==':'&&path[2] is '\\' or '/')||path.StartsWith("\\\\",StringComparison.Ordinal);
    public static ApplicationPreferences Remember(ApplicationPreferences preferences,string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var absolute=Path.GetFullPath(path);
        var result=preferences with {RecentProjects=new[]{absolute}.Concat(preferences.RecentProjects.Where(p=>!string.Equals(p,absolute,StringComparison.OrdinalIgnoreCase))).Take(MaximumCount).ToImmutableArray()};
        result.Validate();return result;
    }
    public static ApplicationPreferences Remove(ApplicationPreferences preferences,string path)=>preferences with {RecentProjects=preferences.RecentProjects.Where(p=>!string.Equals(p,path,StringComparison.OrdinalIgnoreCase)).ToImmutableArray()};
}

/// <summary>Origin-relative entry in world X/Y, consistent with grid running coordinates.
/// Individual rotated axes do not establish a single rotated reference-system frame.</summary>
public static class PositionEntry
{
    public static PlanPoint ToWorld(PlanPoint entered,PositionCoordinates mode,ReferenceSystem? reference)
    {
        if(!Enum.IsDefined(mode))throw new ArgumentException("Unknown position coordinate system.");
        if(mode==PositionCoordinates.Global)return entered;
        if(reference is null)throw new ArgumentException("Choose a reference system for origin-relative position entry.");
        return new(entered.X+reference.OriginX,entered.Y+reference.OriginY);
    }
    public static PlanPoint FromWorld(PlanPoint world,PositionCoordinates mode,ReferenceSystem? reference)
    {
        var origin=ToWorld(default,mode,reference);return new(world.X-origin.X,world.Y-origin.Y);
    }
}

public static class ApplicationPreferencesStorage
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static ApplicationPreferences LoadOrDefault(string path)
    {
        if (!File.Exists(path)) return ApplicationPreferences.Defaults;
        var preferences = JsonSerializer.Deserialize<ApplicationPreferences>(File.ReadAllText(path), Options)
            ?? throw new FormatException("Application preferences are empty.");
        preferences.Validate();
        return preferences;
    }

    public static void Save(string path, ApplicationPreferences preferences)
    {
        preferences.Validate();
        preferences = preferences with { SchemaVersion = ApplicationPreferences.CurrentSchemaVersion };
        var json = JsonSerializer.Serialize(preferences, Options);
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
