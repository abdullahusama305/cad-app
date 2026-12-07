using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static Sheet[] DesignationSheets(ProjectSnapshot p) =>
    [new("Designation Audit","Catalog existence and project suitability are separate; exact names are never shortened",
        ["Member ID","Plan","Mark","Category","Exact designation","Catalog status","Project suitability","Source","Edition","Source record","Source SHA256","Checked UTC","Retained unverified","Reason","Published properties","User-entered dimensions","Calculated geometry"],
        p.Joists.Select(j=>Audit(j.Id,j.PlanId,j.PieceMark,ApprovedDesignations.JoistCategory(j.Definition.Designation),j.Definition.Designation,j.Definition.DesignationEvidence,
            "Reference length "+L(j.Definition.ReferenceLength)+"; end values in Member Details", "Horizontal OAL "+L(j.Definition.HorizontalOverallLength)))
        .Concat(p.Supports.Where(s=>s.Kind!=SupportKind.ConcreteWall).Select(s=>Audit(s.Id,s.PlanId,s.Name,ApprovedDesignations.SupportCategory(s),s.Section??"",s.DesignationEvidence,
            "Section width override "+(s.SectionWidth is {} w?L(w):"none; published width "+(ApprovedDesignations.PublishedSectionWidth(s) is {} pw?L(pw):"unknown"))+"; coordinates in Support Schedule",s.Kind==SupportKind.Column?"Point support":"Plan length "+L(CurvedSupports.Length(s))))))];
    private static string[] Audit(Guid id,string plan,string mark,string category,string designation,DesignationEvidence? e,string user,string calculated)
    {
        var current=ApprovedDesignations.Current(e,designation,category);var r=current && e?.Status==ReferenceVerificationStatus.Verified && e.RecordId is {} key?ApprovedDesignations.Records.FirstOrDefault(r=>r.Id==key):null;
        return [id.ToString(),plan,mark,category,designation,ApprovedDesignations.Status(e,designation,category),"ENGINEERING REVIEW REQUIRED",
            current?e!.Source:"",current?e!.Edition:"",current?e!.SourceRecord:"",current?e!.SourceSha256:"",current?e!.CheckedAt.ToUniversalTime().ToString("O"):"",
            (current && e!.RetainedUnverified).ToString(),e?.Reason ?? "Not yet checked against the approved reference library",
            r is null || r.Properties.IsEmpty?"Unknown / unavailable in the exact-name index":string.Join("; ",r.Properties.Select(p=>$"{p.Name}={p.Value} {p.Unit} ({p.Origin})")),user,calculated];
    }
}
