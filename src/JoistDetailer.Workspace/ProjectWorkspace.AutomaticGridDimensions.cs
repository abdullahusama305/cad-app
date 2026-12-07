using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewAutomaticGridDimensions(Guid systemId,Length clearance,bool includeHidden=false)
    {
        if(clearance.Inches<=0)throw new ArgumentException("Dimension clearance must be positive.");
        var system=FindReferenceSystem(systemId);var added=ImmutableArray.CreateBuilder<GridDimension>();
        foreach(var group in system.Axes.Where(a=>includeHidden||a.State==GridAxisDisplayState.Visible).GroupBy(a=>(a.Family,a.Transform)))
        {
            var axes=group.OrderBy(a=>a.Coordinate.Inches).ToArray();if(axes.Length<2)continue;
            if(axes.Select(a=>a.Coordinate).Distinct().Count()!=axes.Length)throw new ArgumentException("Coincident axes require a manual dimension choice. Nothing changed.");
            var line=new Length(axes.Min(a=>a.Start.Inches))-clearance;
            foreach(var (first,last) in axes.Zip(axes.Skip(1)))
            {
                if(Project.GridDimensions.Any(d=>d.ReferenceSystemId==systemId && (d.FirstAxisId==first.Id && d.SecondAxisId==last.Id || d.FirstAxisId==last.Id && d.SecondAxisId==first.Id)))continue;
                added.Add(new(Guid.NewGuid(),systemId,first.Id,last.Id,line,Length.Zero));
            }
        }
        var result=Project with {GridDimensions=Project.GridDimensions.AddRange(added)};result.Validate();
        return new(Project,result,$"Add {added.Count} dimensions between adjacent {(includeHidden?"all":"visible")} axes. Existing pairs are preserved. Each parallel group is placed {clearance.ToArchitecturalExact()} before its first extension end. One Undo restores the operation.",added.Select(d=>d.Id).ToImmutableArray());
    }
}
