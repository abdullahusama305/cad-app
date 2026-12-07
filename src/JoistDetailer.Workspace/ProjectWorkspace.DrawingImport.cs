using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewDrawingImport(ImmutableArray<DrawingAnnotation> annotations)
    {
        if(annotations.IsDefaultOrEmpty||annotations.Length>20000)throw new ArgumentException("Import from 1 to 20,000 supported drafting objects.");
        if(annotations.Any(a=>!a.IsDraftPrimitive&&a.Kind!=AnnotationKind.Note))throw new ArgumentException("Drawing import accepts independent drafting primitives and text only.");
        var result=Project with {Annotations=Project.Annotations.AddRange(annotations)};result.Validate();
        return new(Project,result,$"Import {annotations.Length} editable drafting objects; no structural members are inferred.",annotations.Select(a=>a.Id).ToImmutableArray());
    }
}
