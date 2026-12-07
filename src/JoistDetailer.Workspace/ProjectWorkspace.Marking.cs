using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed partial class ProjectWorkspace
{
    public CombinedMarkingPreview PreviewCombinedMarks(CombinedMarkingOptions options) => CombinedPieceMarker.Preview(Project,options);
    public void ApplyCombinedMarks(CombinedMarkingPreview preview)
    {
        ArgumentNullException.ThrowIfNull(preview);
        if(!IsCurrent(preview.Source)) throw new InvalidOperationException("The project changed. Preview combined marks again.");
        var result=CurrentPreview(preview.Source,preview.Result);result.Validate();
        if(ProjectStorage.Serialize(result)!=ProjectStorage.Serialize(Project)) session.ApplyEdit(result);
    }
    public PieceMarkingPreview PreviewMarks(PieceMarkingOptions options) => PieceMarker.Preview(Project, options);

    public void ApplyMarks(PieceMarkingPreview preview)
    {
        ArgumentNullException.ThrowIfNull(preview);
        if (!IsCurrent(preview.Source))
            throw new InvalidOperationException("The project changed after this preview. Preview the marks again.");
        var result=CurrentPreview(preview.Source,preview.Result);result.Validate();
        if (ProjectStorage.Serialize(result) == ProjectStorage.Serialize(Project)) return;
        session.ApplyEdit(result);
    }
}
