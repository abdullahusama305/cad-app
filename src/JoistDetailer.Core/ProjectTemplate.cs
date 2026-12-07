using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Immutable;

namespace JoistDetailer.Core;

public sealed record ProjectTemplate(int SchemaVersion, string TemplateName, ProjectSettings Settings)
{
    public const int CurrentSchemaVersion = 2;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public ProjectInformation? Information {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public AutomaticMarkingPolicy? AutomaticMarking {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public EngineeringCatalog? Catalog {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public ImmutableArray<NoteDefinition>? NoteLibrary {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public ImmutableArray<EndDetailTemplate>? EndDetailLibrary {get;init;}

    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public DimensionCreationPreferences? DimensionCreationPreferences {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public DeckCreationPreferences? DeckCreationPreferences {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public BridgingMaterialLibrary? BridgingMaterialLibrary {get;init;}

    public static ProjectTemplate Capture(ProjectSnapshot project,string name,bool includeProjectIdentity=false)
    {
        project.Validate();
        var info=includeProjectIdentity?project.Information:project.Information with
        {
            ProjectNumber="",Location="",Customer="",Architect="",Engineer="",
            StartingDate=null,CheckingDate=null,SentForUseDate=null,SentForApprovalDate=null
        };
        var template=new ProjectTemplate(CurrentSchemaVersion,name,project.Settings)
        {DimensionCreationPreferences=project.DimensionCreationPreferences,DeckCreationPreferences=project.DeckCreationPreferences,BridgingMaterialLibrary=project.BridgingMaterialLibrary,Information=info,AutomaticMarking=project.AutomaticMarking,Catalog=project.Catalog,NoteLibrary=project.NoteLibrary,EndDetailLibrary=project.EndDetailLibrary};
        template.Validate();return template;
    }

    public ProjectSnapshot CreateProject(string name)
    {
        Validate();var project=BuildProject(name);project.Validate();return project;
    }
    private ProjectSnapshot BuildProject(string name)=>new(ProjectSnapshot.CurrentSchemaVersion,name,[])
    {DimensionCreationPreferences=DimensionCreationPreferences,DeckCreationPreferences=DeckCreationPreferences,BridgingMaterialLibrary=BridgingMaterialLibrary,Settings=Settings,Information=Information??new(),AutomaticMarking=AutomaticMarking,Catalog=Catalog,
        NoteLibrary=NoteLibrary??[],EndDetailLibrary=EndDetailLibrary??[]};

    public void Validate()
    {
        if (SchemaVersion is <1 or >CurrentSchemaVersion)
            throw new NotSupportedException($"Unsupported project-template schema {SchemaVersion}.");
        ArgumentException.ThrowIfNullOrWhiteSpace(TemplateName);
        ArgumentNullException.ThrowIfNull(Settings);
        Settings.Validate();
        BuildProject(TemplateName).Validate();
    }
}

public static class ProjectTemplateStorage
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string Serialize(ProjectTemplate template)
    {
        template.Validate();
        if(template.DimensionCreationPreferences is not null || template.DeckCreationPreferences is not null || template.BridgingMaterialLibrary is not null || template.Information is not null || template.AutomaticMarking is not null || template.Catalog is not null
            || template.NoteLibrary is not null || template.EndDetailLibrary is not null)template=template with {SchemaVersion=2};
        return JsonSerializer.Serialize(template, Options);
    }

    public static ProjectTemplate Deserialize(string json)
    {
        var template = JsonSerializer.Deserialize<ProjectTemplate>(json, Options)
            ?? throw new FormatException("Project template is empty.");
        template.Validate();
        return template;
    }

    public static ProjectTemplate Load(string path) => Deserialize(File.ReadAllText(path));

    public static void Save(string path, ProjectTemplate template)
    {
        var json = Serialize(template);
        var absolute = Path.GetFullPath(path);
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
