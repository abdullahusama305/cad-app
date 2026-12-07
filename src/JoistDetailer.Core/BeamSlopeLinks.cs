using System.Collections.Immutable;
namespace JoistDetailer.Core;

/// <summary>Explicit vertical offsets from the interpolated beam datum to the joist bearing datum.</summary>
public sealed record BeamSlopeLink(Length LeftOffset,Length RightOffset);
public static class BeamSlopeLinks
{
    public static Length Elevation(ProjectSnapshot p,SupportAttachment attachment)
    {
        var s=p.Supports.SingleOrDefault(s=>s.Id==attachment.SupportId)??throw new ArgumentException("A slope link references a missing support.");
        if(s.Kind!=SupportKind.Beam)throw new ArgumentException("Following elevations requires a beam at each joist end.");
        var t=attachment.DistanceFromStart is {} distance?distance.Inches/CurvedSupports.Length(s).Inches:attachment.Position;
        if(t is <0 or >1)throw new ArgumentException("The bearing station lies outside its beam.");
        var left=BeamWorkflows.Elevation(p,s,true);var right=BeamWorkflows.Elevation(p,s,false);
        if(t==0 && left is {} a)return a;if(t==1 && right is {} b)return b;
        if(left is null || right is null)throw new ArgumentException($"Record both endpoint elevations of {s.Name} before following a station along it.");
        return new(JoistGeometry.Round(left.Value.Inches+(right.Value-left.Value).Inches*t));
    }
    public static (Length Left,Length Right) Bearings(ProjectSnapshot p,JoistInstance j)
    {
        var link=j.BeamSlopeLink??throw new ArgumentException("Choose a joist following beam elevations.");
        var placement=j.Placement??throw new ArgumentException("Place the joist on beams before linking its slope.");
        if(!string.IsNullOrWhiteSpace(j.Definition.Slope) && j.Definition.Slope.Trim()!="0")throw new ArgumentException("Clear the descriptive slope note before following beam elevations.");
        return (Elevation(p,placement.Start)+link.LeftOffset,Elevation(p,placement.End)+link.RightOffset);
    }
    public static JoistInstance Update(ProjectSnapshot p,JoistInstance j)
    {
        if(j.BeamSlopeLink is null)return j;
        var ends=Bearings(p,j);var g=j.Definition.SlopeGeometry??new(Length.Zero);
        return j with {Definition=j.Definition with {SlopeGeometry=g with {Rise=ends.Right-ends.Left}}};
    }
    public static ProjectSnapshot Update(ProjectSnapshot p)=>p with {Joists=p.Joists.Select(j=>Update(p,j)).ToImmutableArray()};
}
