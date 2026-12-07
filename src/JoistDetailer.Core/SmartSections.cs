using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace JoistDetailer.Core;

public sealed record SmartSectionCondition(string Code,string Description,SupportKind Bearing,bool HasShoeHole,bool ExtendedChord,bool BottomAtColumn=false,bool Paired=false,bool TallSupport=false,bool RequiresBasis=false,bool Special=false,bool Girder=false,bool HasEdge=false,bool BottomBearing=false,bool SidePlate=false)
{
    public bool FaceReferenced=>Code is "606" or "606a" or "607" or "607a";
}
public static class SmartSections
{
    // Picture/field families observed in S2V19@1:45 and S2V23@0:20; no structural defaults.
    public static ImmutableArray<SmartSectionCondition> Conditions {get;}=[
        new("600","Beam bearing with shoe hole",SupportKind.Beam,true,false),
        new("600a","Extended top chord with shoe hole",SupportKind.Beam,true,true),
        new("600b","Beam bearing without shoe hole",SupportKind.Beam,false,false),
        new("600c","Extended top chord without shoe hole",SupportKind.Beam,false,true),
        new("600d","Beam above column; bottom chord at column",SupportKind.Beam,true,false,true),
        new("600e","Extended chord; bottom chord at column",SupportKind.Beam,true,true,true),
        new("601","Opposed joists on a beam",SupportKind.Beam,true,false,Paired:true),
        new("601a","Opposed joists on a beam without shoe holes",SupportKind.Beam,false,false,Paired:true),
        new("601c","Opposed joists on beam above column",SupportKind.Beam,true,false,true,true),
        new("602","Opposed joists on a joist girder without shoe holes",SupportKind.JoistGirder,false,false,Paired:true),
        new("602a","Opposed joists on a joist girder",SupportKind.JoistGirder,true,false,Paired:true),
        new("603","Joist on a joist girder without shoe hole",SupportKind.JoistGirder,false,false),
        new("603a","Extended joist on a joist girder without shoe hole",SupportKind.JoistGirder,false,true),
        new("603b","Joist on a joist girder with shoe hole",SupportKind.JoistGirder,true,false),
        new("604a","Joist at wall pocket / seat",SupportKind.ConcreteWall,false,false,TallSupport:true,RequiresBasis:true),
        new("604b","Extended joist on top of wall",SupportKind.ConcreteWall,false,true,RequiresBasis:true),
        new("604c","Joist at wall pocket",SupportKind.ConcreteWall,false,false,TallSupport:true,RequiresBasis:true),
        new("605","Opposed joists on wall",SupportKind.ConcreteWall,false,false,Paired:true,RequiresBasis:true),
        new("605a","Opposed extended joists on wall",SupportKind.ConcreteWall,false,true,Paired:true,RequiresBasis:true),
        new("605b","Opposed joists on column top without shoe holes",SupportKind.Column,false,false,Paired:true,RequiresBasis:true),
        new("605c","Opposed joists on column top",SupportKind.Column,true,false,Paired:true,RequiresBasis:true),
        new("606","Opposed joists at column faces",SupportKind.Column,true,false,Paired:true,TallSupport:true),
        new("606a","Opposed joists at terminating column faces",SupportKind.Column,true,false,Paired:true),
        new("607","Column face on an angle seat",SupportKind.Column,true,false,TallSupport:true),
        new("607a","Column face on an angle seat at column top",SupportKind.Column,true,false),
        new("608","Opposed edge bearing at column top",SupportKind.Column,true,false,Paired:true,RequiresBasis:true,HasEdge:true),
        new("608a","Opposed extended edge bearing",SupportKind.Column,true,true,Paired:true,RequiresBasis:true,HasEdge:true),
        new("609","Single edge bearing at column top",SupportKind.Column,true,false,RequiresBasis:true,HasEdge:true),
        new("609a","Extended edge bearing at column top",SupportKind.Column,true,true,RequiresBasis:true,HasEdge:true),
        new("609b","Single edge bearing on terminating column",SupportKind.Column,true,false,RequiresBasis:true,HasEdge:true),
        new("609c","Extended edge bearing on terminating column",SupportKind.Column,true,true,RequiresBasis:true,HasEdge:true),
        new("610","Opposed beam-over-column bearing",SupportKind.Beam,true,false,true,true,RequiresBasis:true),
        new("611","Single beam-over-column bearing",SupportKind.Beam,true,false,true,RequiresBasis:true),
        new("611a","Extended beam-over-column bearing",SupportKind.Beam,true,true,true,RequiresBasis:true),
        new("612","Opposed joist seats at I-column",SupportKind.Column,true,false,Paired:true,TallSupport:true,RequiresBasis:true),
        new("613","Single joist seat at I-column",SupportKind.Column,true,false,TallSupport:true,RequiresBasis:true),
        new("614","Bottom-chord bearing on beam",SupportKind.Beam,true,false,RequiresBasis:true,BottomBearing:true),
        new("614a","Continuous bottom-chord bearing on beam",SupportKind.Beam,true,true,RequiresBasis:true,BottomBearing:true),
        new("615","Bottom-chord bearing on wall",SupportKind.ConcreteWall,false,false,RequiresBasis:true,BottomBearing:true),
        new("615a","Continuous bottom-chord bearing on wall",SupportKind.ConcreteWall,false,true,RequiresBasis:true,BottomBearing:true),
        new("616","Bearing at beam lower flange",SupportKind.Beam,false,false,RequiresBasis:true),
        new("SP-JOIST","SP Joist Section — entered values",SupportKind.Beam,true,false,RequiresBasis:true,Special:true),
        new("700","Girder at wall top",SupportKind.ConcreteWall,false,false,RequiresBasis:true,Girder:true),
        new("700a","Girder at wall pocket",SupportKind.ConcreteWall,false,false,TallSupport:true,RequiresBasis:true,Girder:true),
        new("700b","Girder at wall face seat",SupportKind.ConcreteWall,true,false,TallSupport:true,RequiresBasis:true,Girder:true),
        new("701","Girder at wall edge seat",SupportKind.ConcreteWall,true,false,RequiresBasis:true,Girder:true,HasEdge:true),
        new("702","Girder side connection variant 702",SupportKind.Column,false,false,RequiresBasis:true,Girder:true,SidePlate:true),
        new("702a","Girder side connection variant 702a",SupportKind.Column,false,false,RequiresBasis:true,Girder:true,SidePlate:true),
        new("702b","Girder side connection variant 702b",SupportKind.Column,false,false,RequiresBasis:true,Girder:true,SidePlate:true),
        new("702c","Girder side connection variant 702c",SupportKind.Column,false,false,RequiresBasis:true,Girder:true,SidePlate:true),
        new("703","Girder top connection variant 703",SupportKind.Column,false,false,RequiresBasis:true,Girder:true,SidePlate:true),
        new("703a","Girder top connection variant 703a",SupportKind.Column,false,false,RequiresBasis:true,Girder:true,SidePlate:true),
        new("704","Opposed girder face seats",SupportKind.Column,true,false,Paired:true,TallSupport:true,RequiresBasis:true,Girder:true),
        new("704a","Opposed terminating girder face seats",SupportKind.Column,true,false,Paired:true,RequiresBasis:true,Girder:true),
        new("705","Single girder face seat",SupportKind.Column,true,false,TallSupport:true,RequiresBasis:true,Girder:true),
        new("705a","Single terminating girder face seat",SupportKind.Column,true,false,RequiresBasis:true,Girder:true),
        new("706","Opposed girder edge seats",SupportKind.Column,true,false,Paired:true,RequiresBasis:true,Girder:true,HasEdge:true),
        new("706a","Opposed extended girder edge seats",SupportKind.Column,true,true,Paired:true,RequiresBasis:true,Girder:true,HasEdge:true),
        new("707","Single girder edge seat",SupportKind.Column,true,false,RequiresBasis:true,Girder:true,HasEdge:true),
        new("707a","Extended girder edge seat",SupportKind.Column,true,true,RequiresBasis:true,Girder:true,HasEdge:true),
        new("707b","Terminating girder edge seat",SupportKind.Column,true,false,RequiresBasis:true,Girder:true,HasEdge:true),
        new("708a","Opposed girder seats at I-column",SupportKind.Column,true,false,Paired:true,TallSupport:true,RequiresBasis:true,Girder:true),
        new("709a","Single girder seat at I-column",SupportKind.Column,true,false,TallSupport:true,RequiresBasis:true,Girder:true),
        new("710","Girder on beam with bottom connection",SupportKind.Beam,true,false,BottomAtColumn:true,RequiresBasis:true,Girder:true),
        new("710a","Girder at column top with bottom connection",SupportKind.Column,true,false,RequiresBasis:true,Girder:true),
        new("SP-GIRDER","SP Girder Section — entered values",SupportKind.Column,true,false,RequiresBasis:true,Special:true,Girder:true)];
    public static bool IsGirder(EndDetailTemplate t)=>t.SmartSection is not null && Conditions.Any(c=>c.Code==t.ConditionCode && c.Girder);
    public static EndDetailTemplate ChangePicture(EndDetailTemplate template,string code)
    {
        var condition=Conditions.SingleOrDefault(c=>c.Code==code)??throw new ArgumentException("Choose a supported picture.");
        var profile=template.SmartSection??throw new ArgumentException("Choose a smart section.");
        var k=profile.K;var lh=condition.Girder?profile.K:profile.LH;
        if(!condition.HasShoeHole){k=k with {SeatHole=null};lh=lh with {SeatHole=null};}
        return template with {ConditionCode=code,Description=condition.Description,ApplicableSupports=[condition.Special?template.ApplicableSupports[0]:condition.Bearing],Detail=k,SmartSection=new(k,lh){Notes=profile.Notes}};
    }
    public static EndDetailTemplate Duplicate(EndDetailTemplate template,string name)
    {ArgumentException.ThrowIfNullOrWhiteSpace(name);return template with {Id=Guid.NewGuid(),Name=name.Trim(),Revision="r1",IsCurrent=true};}
    public static string[] SeatTypes=>["F","S","R","C","F/S",..Enumerable.Range(1,12).Select(i=>"S"+i),..Enumerable.Range(1,12).Select(i=>"R"+i)];
    public static string? Family(string designation)
    {var m=Regex.Match(designation.Trim(),@"^\d+(?:\.\d+)?(LH|KCS|K)(?=\d)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);return !m.Success?null:m.Groups[1].Value.Equals("LH",StringComparison.OrdinalIgnoreCase)?"LH":"K";}
    public static ImmutableArray<DraftLabel> Labels(ProjectSnapshot p,JoistInstance j)
    {
        if(j.Placement is null)return [];
        var ends=PlacementOperations.Resolve(j.Placement,p.Supports,j.PlanId);var (x,y)=DimensionGeometry.Unit(ends.Start,ends.End);
        var angle=(decimal)(Math.Atan2((double)y,(double)x)*180/Math.PI);if(angle>90)angle-=180;if(angle<-90)angle+=180;
        var inset=decimal.Min(18,j.Definition.ReferenceLength.Inches/4);var result=ImmutableArray.CreateBuilder<DraftLabel>();
        foreach(var left in new[]{true,false})
        {
            var r=left?j.Definition.LeftTemplate:j.Definition.RightTemplate;if(r is null || !p.EndDetailLibrary.Any(t=>string.Equals(t.Name,r.Name,StringComparison.OrdinalIgnoreCase) && t.Revision==r.Revision && t.SmartSection is not null))continue;
            var origin=left?ends.Start:ends.End;var sign=left?1:-1;
            result.Add(new(new(new(origin.X.Inches+sign*x*inset-y*6),new(origin.Y.Inches+sign*y*inset+x*6)),r.Name,angle){TextHeight=new(6)});
        }
        return result.ToImmutable();
    }
    public static SmartSectionBasis Basis(EndDetailTemplate template)
    {
        var condition=Conditions.Single(c=>c.Code==template.ConditionCode);
        if(template.SmartSection?.Basis is {} basis)return basis;
        if(condition.RequiresBasis)throw new ArgumentException("Choose the dimension reference explicitly for this condition.");
        return condition.FaceReferenced?SmartSectionBasis.FaceGap:SmartSectionBasis.Centerline;
    }
    public static bool NeedsFace(EndDetailTemplate template)=>template.SmartSection is not null && Basis(template)!=SmartSectionBasis.Centerline;
    public static string BasisDescription(EndDetailTemplate template)=>Basis(template) switch
    {SmartSectionBasis.FaceGap=>"Near face: EXT = −(distance + gap); SH/BCX add distance",SmartSectionBasis.FacePenetration=>"Near face: EXT = input − distance; SH/BCX add distance",_=>"Reference centerline; signed EXT and entered SH/BCX"};
    public static EndDetail Resolve(EndDetailTemplate template,string designation,Length? faceDistance=null)
    {
        if(template.SmartSection is not {} profile)return template.Detail;
        if(IsGirder(template))throw new ArgumentException("Choose a joist section for a joist; this picture is a girder profile.");
        var detail=Family(designation) switch {"K"=>profile.K,"LH"=>profile.LH,_=>throw new ArgumentException("This smart section requires an explicit K/KCS or LH designation. Use a manual end for other series.")};
        return ResolveDetail(template,detail,faceDistance);
    }
    public static EndDetail ResolveGirder(EndDetailTemplate template,Length? faceDistance=null)
    {
        if(!IsGirder(template))throw new ArgumentException("Choose a girder section.");
        return ResolveDetail(template,template.Detail,faceDistance);
    }
    private static EndDetail ResolveDetail(EndDetailTemplate template,EndDetail detail,Length? faceDistance)
    {
        var basis=Basis(template);
        detail=template.SmartSection?.Rules?.Evaluate(detail,faceDistance)??detail;
        EndDetail Finish(EndDetail value)
        {
            value=template.SmartSection?.Rules?.Round(value)??value;value.Validate();
            if(value.Clearance is {Inches:<0} || value.SeatHole is {Inches:<0} || value.BottomChordExtension is {Inches:<0})throw new ArgumentException("Section rules produced negative clearance, SH or BCX.");
            return value;
        }
        if(!Enum.IsDefined(basis))throw new ArgumentException("Choose a valid dimension reference.");
        if(basis==SmartSectionBasis.Centerline)
        {if(faceDistance is not null)throw new ArgumentException("Only a face-referenced section accepts a face distance.");return Finish(detail);}
        if(faceDistance is not {} face || face.Inches<0)throw new ArgumentException("Enter the centerline-to-support-face distance measured along this joist; it is not inferred from the section name.");
        if(detail.TopExtension.Inches<0)throw new ArgumentException("A face-relative formula must produce a nonnegative gap or penetration.");
        return Finish(detail with {TopExtension=new(basis==SmartSectionBasis.FaceGap?-(face.Inches+detail.TopExtension.Inches):detail.TopExtension.Inches-face.Inches),SeatHole=detail.SeatHole is {} sh?face+sh:null,BottomChordExtension=detail.BottomChordExtension is {} bc?face+bc:null});
    }
}
public enum SmartSectionBasis { Centerline, FaceGap, FacePenetration }
public sealed record SmartSectionProfile(EndDetail K,EndDetail LH)
{
    public string Notes {get;init;}="";
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SectionRules? Rules {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SmartSectionBasis? Basis {get;init;}
    internal void Validate(EndDetailTemplate template)
    {
        var condition=SmartSections.Conditions.SingleOrDefault(c=>c.Code==template.ConditionCode) ?? throw new ArgumentException("Choose a supported smart-section picture.");
        ArgumentNullException.ThrowIfNull(K);ArgumentNullException.ThrowIfNull(LH);ArgumentNullException.ThrowIfNull(Notes);
        Rules?.Validate(condition.HasShoeHole);K.Validate();LH.Validate();if(condition.Girder && K!=LH)throw new ArgumentException("A girder profile has one set of end values; K and LH storage must agree.");if(Notes.Length>5000)throw new ArgumentException("Section notes support 5,000 characters.");
        if(template.Detail!=K || K.TopExtension!=LH.TopExtension || K.SeatType!=LH.SeatType || K.BottomChordExtension!=LH.BottomChordExtension || K.SectionParameters!=LH.SectionParameters)
            throw new ArgumentException("Smart sections share EXT, Type and BCX; the base detail must match K values.");
        if(Basis is {} b && !Enum.IsDefined(b))throw new ArgumentException("Choose a valid dimension reference.");
        if(condition.RequiresBasis && Basis is null)throw new ArgumentException("Choose the dimension reference explicitly for this condition; the picture alone does not establish its calculation rules.");
        if(condition.FaceReferenced && Basis is not (null or SmartSectionBasis.FaceGap))throw new ArgumentException("This recorded column-face condition uses a face gap.");
        if(!condition.FaceReferenced && !condition.RequiresBasis && Basis is not (null or SmartSectionBasis.Centerline))throw new ArgumentException("This condition uses reference-centerline dimensions.");
        if(template.ApplicableSupports.Length!=1 || !condition.Special && template.ApplicableSupports[0]!=condition.Bearing)throw new ArgumentException("Smart-section bearing must match its picture.");
        foreach(var d in new[]{K,LH})
        {
            if(d.Connection is not null || d.DepthReference is not null)throw new ArgumentException("A smart-section picture does not define a fabricated connection or a standard-seat approval. Use the connection editor separately.");
            if(!condition.HasShoeHole && d.SeatHole is not null)throw new ArgumentException("The selected section has no shoe-hole field; clear SH.");
            if(d.BearingDepth is {Inches:<=0} || d.Clearance is {Inches:<0} || d.SeatHole is {Inches:<0} || d.BottomChordExtension is {Inches:<0})throw new ArgumentException("Bearing depth must be positive; clearance, shoe-hole and BCX values must be nonnegative when entered.");
            if(SmartSections.Basis(template)!=SmartSectionBasis.Centerline && d.TopExtension.Inches<0)throw new ArgumentException("Face-relative EXT must be a nonnegative gap or penetration; choose Centerline for signed reference values.");
        }
    }
}
