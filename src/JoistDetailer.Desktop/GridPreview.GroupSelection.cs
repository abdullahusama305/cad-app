using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private readonly HashSet<Guid> drawingGroup=[];
    public bool HasDrawingGroup=>drawingGroup.Count>0;
    public IReadOnlyCollection<Guid> SelectedDrawingIds=>drawingGroup.Concat(selectedObjects).Concat(GridSelection.Ids).Concat(new[]{SelectedAxisId,SelectedDimensionId,SelectedAnnotationId,SelectedConstructionId}.OfType<Guid>()).Distinct().ToArray();
    public void SelectDrawingItems(IEnumerable<Guid> ids)
    {
        ClearSelection();drawingGroup.UnionWith(ids);
        selectedObjects.UnionWith(modelSupports.Select(s=>s.Id).Concat(modelJoists.Select(j=>j.Id)).Where(drawingGroup.Contains));
        selectedObjectId=selectedObjects.Select(id=>(Guid?)id).FirstOrDefault();
        selectedObjectKind=selectedObjectId is null?CanvasObjectKind.None:modelSupports.Any(s=>s.Id==selectedObjectId)?CanvasObjectKind.Support:CanvasObjectKind.Joist;
        if(drawingGroup.Count==1)
        {
            var id=drawingGroup.Single();
            if(ReferenceSystem?.Axes.Any(a=>a.Id==id)==true)selectedAxisId=id;
            else if(Dimensions.Any(d=>d.Id==id))selectedDimensionId=id;
            else if(annotationProject?.Annotations.Any(a=>a.Id==id)==true)SelectedAnnotationId=id;
            else if(annotationProject?.ConstructionLines.Any(c=>c.Id==id)==true)SelectedConstructionId=id;
        }
        InvalidateVisual();Focus();
    }
}
