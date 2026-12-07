using JoistDetailer.Core;
using System.Collections.Immutable;

namespace JoistDetailer.Workspace;

public sealed class EndDetailTemplateDraft
{
    public SmartSectionProfile? SmartSection {get;set;}
    public string ConditionCode { get; set; } = "";
    public ImmutableArray<SupportKind> ApplicableSupports { get; set; } = [];
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Revision { get; set; } = "r1";
    public EndDraft Detail { get; set; } = new();

    public static EndDetailTemplateDraft From(EndDetailTemplate template) => new()
    {
        SmartSection=template.SmartSection,ConditionCode = template.ConditionCode,ApplicableSupports = template.ApplicableSupports,Name = template.Name,
        Description = template.Description,
        Revision = template.Revision,
        Detail = EndDraft.From(template.Detail)
    };

    public EndDetailTemplate ToTemplate(Guid id, bool isCurrent = true) => new(
        id, Name.Trim(), Description.Trim(), Revision.Trim(), isCurrent, Detail.ToDetail()) { SmartSection=SmartSection,ConditionCode = ConditionCode.Trim(),ApplicableSupports = ApplicableSupports };
}
