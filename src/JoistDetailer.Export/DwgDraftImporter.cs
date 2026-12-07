using System.Collections.Immutable;
using System.Globalization;
using ACadSharp;
using ACadSharp.Blocks;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Types.Units;
using CSMath;
using JoistDetailer.Core;

namespace JoistDetailer.Export;

public sealed record DwgDraftImportOptions(string Plan)
{
    public decimal X {get;init;}
    public decimal Y {get;init;}
    public decimal RotationDegrees {get;init;}
    public decimal Scale {get;init;}=1;
    public decimal? InchesPerUnit {get;init;}
    public bool IncludeHidden {get;init;}
}
public sealed record DwgImportOmission(string EntityType,string Reason,int Count);
public sealed record DwgDraftImportPreview(string File,string Sha256,string SourceUnits,decimal InchesPerUnit,
    DwgDraftImportOptions Options,ImmutableArray<DrawingAnnotation> Annotations,ImmutableArray<DwgImportOmission> Omissions,
    ImmutableArray<string> Warnings,int SourceEntityCount,int HiddenEntityCount)
{
    public bool RequiresAcknowledgement=>!Omissions.IsEmpty||!Warnings.IsEmpty;
    public string Summary=>$"{Path.GetFileName(File)} · {SourceUnits} · {InchesPerUnit.ToString(CultureInfo.InvariantCulture)} inches/unit\n"
        +$"{SourceEntityCount} model-space entities inspected; {Annotations.Length} editable drafting objects; {HiddenEntityCount} hidden objects excluded.\n"
        +string.Join("\n",Omissions.Select(o=>$"OMITTED {o.Count} × {o.EntityType}: {o.Reason}"))
        +"\n"+string.Join("\n",Warnings.Select(w=>"NOTICE: "+w));
    public ImmutableArray<DrawingAnnotation> Accept(bool acknowledgeConversions)
    {
        if(RequiresAcknowledgement&&!acknowledgeConversions)throw new InvalidOperationException("Review and acknowledge all omitted objects and style conversions before importing.");
        if(Annotations.IsEmpty)throw new InvalidOperationException("No supported drafting objects were found.");
        if(DwgExternalReferences.Hash(File)!=Sha256)throw new IOException("The DWG changed after preview. Preview it again before importing.");
        return Annotations;
    }
}

/// <summary>Explicit 2D native-DWG drafting subset. Never infers structural members or silently flattens 3D entities.</summary>
public static class DwgDraftImporter
{
    public const int MaximumObjects=20000;
    public static DwgDraftImportPreview Preview(string path,DwgDraftImportOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Plan);
        if(!string.Equals(Path.GetExtension(path),".dwg",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Choose a native DWG drawing.");
        if(options.Plan.Length>200||options.Plan.Any(char.IsControl)||options.Plan!=options.Plan.Trim())throw new ArgumentException("Enter a valid destination plan name.");
        if(options.Scale is <=0 or >10000||Math.Abs(options.RotationDegrees)>360||Math.Abs(options.X)>100_000_000||Math.Abs(options.Y)>100_000_000)throw new ArgumentException("Scale must be positive (up to 10,000), rotation within ±360°, and offsets within 100,000,000 inches.");
        if(new FileInfo(path).Length>100_000_000)throw new ArgumentException("The drafting importer supports DWG files up to 100 MB. Split this drawing in CAD first.");
        var hash=DwgExternalReferences.Hash(path);var warnings=new HashSet<string>(StringComparer.Ordinal);
        CadDocument document;
        try{document=DwgReader.Read(path,(_,e)=>{
            if(e.NotificationType==NotificationType.Error)throw new InvalidOperationException("DWG read error: "+e.Message,e.Exception);
            if(e.NotificationType is NotificationType.Warning or NotificationType.NotSupported or NotificationType.NotImplemented)warnings.Add("DWG reader: "+e.Message);
        });}catch(ACadSharp.Exceptions.DwgException e){throw new InvalidOperationException("Cannot read native DWG: "+e.Message,e);}
        var unit=options.InchesPerUnit??(document.Header.InsUnits switch {UnitsType.Inches=>1m,UnitsType.Feet=>12m,UnitsType.Millimeters=>1m/25.4m,UnitsType.Centimeters=>1m/2.54m,UnitsType.Meters=>1000m/25.4m,_=>throw new ArgumentException("DWG insertion units are unspecified or unsupported. Enter explicit inches per source unit and preview again.")});
        if(unit is <=0 or >100000)throw new ArgumentException("Inches per source unit must be positive and at most 100,000.");
        var scale=unit*options.Scale;var angle=(double)options.RotationDegrees*Math.PI/180;var cos=(decimal)Math.Cos(angle);var sin=(decimal)Math.Sin(angle);var origin=document.Header.ModelSpaceInsertionBase;
        var items=ImmutableArray.CreateBuilder<DrawingAnnotation>();var omitted=new Dictionary<(string Type,string Reason),int>();var hidden=0;var inspected=0;var visited=0;
        decimal Coordinate(double x){if(!double.IsFinite(x)||Math.Abs(x)>1e12)throw new ArgumentException("DWG contains a nonfinite or excessive coordinate.");return (decimal)x;}
        Length L(decimal x)=>new(decimal.Round(x,6,MidpointRounding.AwayFromZero));
        PlanPoint At(XYZ p)
        {
            if(Math.Abs(p.Z)>0.0000001)throw new UnsupportedGeometry("Nonzero elevation / 3D geometry is not flattened.");
            var x=Coordinate(p.X)-Coordinate(origin.X);var y=Coordinate(p.Y)-Coordinate(origin.Y);var xx=options.X+scale*(x*cos-y*sin);var yy=options.Y+scale*(x*sin+y*cos);
            if(Math.Abs(xx)>100_000_000||Math.Abs(yy)>100_000_000)throw new ArgumentException("Imported geometry exceeds the drawing coordinate limit.");return new(L(xx),L(yy));
        }
        void Normal(XYZ normal,double thickness=0){if(Math.Abs(normal.X)>1e-8||Math.Abs(normal.Y)>1e-8||Math.Abs(normal.Z-1)>1e-8||Math.Abs(thickness)>1e-8)throw new UnsupportedGeometry("Only flat XY objects with +Z normal and no thickness are supported.");}
        void Add(DrawingAnnotation a){if(items.Count>=MaximumObjects)throw new ArgumentException($"Import exceeds {MaximumObjects} drafting objects. Split the source drawing first.");items.Add(a);}
        void Omit(Entity entity,string reason){var key=(entity.GetType().Name,reason);omitted[key]=omitted.GetValueOrDefault(key)+1;}
        void Line(XYZ start,XYZ end){var a=At(start);var b=At(end);if(a==b)throw new UnsupportedGeometry("Zero-length or sub-microinch line.");Add(DraftPrimitives.Create(options.Plan,AnnotationKind.DraftLine,a,b));}
        void Text(string value,XYZ position,double height,double rotation,TextJustification alignment)
        {
            DrawingTextStyle.ValidateText(value);var h=L(Coordinate(height)*scale);if(h.Inches is <.125m or >120)throw new UnsupportedGeometry("Scaled text height falls outside 1/8–120 inches.");
            var degrees=Coordinate(rotation)*180m/(decimal)Math.PI+options.RotationDegrees;degrees%=360;
            Add(new(Guid.NewGuid(),options.Plan,AnnotationKind.Note,At(position),default,value,"",1,null,[]){TextStyle=new(){Height=h,Justification=alignment},TextRotationDegrees=degrees});
            warnings.Add("Text uses Arial with supported alignment; source fonts, formatting, widths and colors are converted. Baseline is mapped to bottom alignment.");
        }
        void Visit(Entity entity,int depth)
        {
            if(++visited>100000||depth>24)throw new ArgumentException("DWG nesting or object count exceeds the import limit.");
            if(!options.IncludeHidden&&(entity.IsInvisible||!entity.Layer.IsOn)){hidden++;return;}
            var checkpoint=items.Count;
            try
            {
                switch(entity)
                {
                    case Insert insert:
                        Normal(insert.Normal);_=At(insert.InsertPoint);
                        if((insert.Block.Flags&(BlockTypeFlags.XRef|BlockTypeFlags.XRefOverlay))!=0||insert.Block.IsDynamic)throw new UnsupportedGeometry("External references and dynamic blocks must be bound/exploded in CAD first.");
                        if(insert.Attributes.Count>0)throw new UnsupportedGeometry("Attributed blocks require exploding with attribute values retained in CAD first.");
                        if(insert.RowCount!=1||insert.ColumnCount!=1)throw new UnsupportedGeometry("Array block inserts must be exploded in CAD first.");
                        if(insert.XScale<=0||Math.Abs(insert.XScale-insert.YScale)>1e-8)throw new UnsupportedGeometry("Mirrored or nonuniformly scaled blocks must be exploded in CAD first.");
                        foreach(var child in insert.Explode())Visit(child,depth+1);break;
                    case Arc arc:
                        Normal(arc.Normal,arc.Thickness);var arcCenter=At(arc.Center);var arcRadius=L(Coordinate(arc.Radius)*scale);
                        var arcStart=PlanTransform.Normalize(Coordinate(arc.StartAngle)*180m/(decimal)Math.PI+options.RotationDegrees);
                        var arcSweep=PlanTransform.Normalize(Coordinate(arc.EndAngle-arc.StartAngle)*180m/(decimal)Math.PI);
                        if(arcRadius.Inches<=0 || arcSweep==0)throw new UnsupportedGeometry("Arc requires a positive radius and a nonzero sweep.");
                        Add(DraftArcs.Create(options.Plan,new(arcCenter,arcRadius,arcStart,arcSweep)));break;
                    case Line line:Normal(line.Normal,line.Thickness);Line(line.StartPoint,line.EndPoint);break;
                    case Circle circle:
                        Normal(circle.Normal,circle.Thickness);var center=At(circle.Center);var radius=L(Coordinate(circle.Radius)*scale);if(radius.Inches<=0)throw new UnsupportedGeometry("Circle radius must be positive.");
                        Add(DraftPrimitives.Create(options.Plan,AnnotationKind.DraftEllipse,new(center.X-radius,center.Y-radius),new(center.X+radius,center.Y+radius)));break;
                    case Ellipse ellipse:
                        Normal(ellipse.Normal,ellipse.Thickness);if(!ellipse.IsFullEllipse)throw new UnsupportedGeometry("Partial ellipses are not supported.");
                        var ex=Coordinate(ellipse.MajorAxisEndPoint.X)*cos-Coordinate(ellipse.MajorAxisEndPoint.Y)*sin;var ey=Coordinate(ellipse.MajorAxisEndPoint.X)*sin+Coordinate(ellipse.MajorAxisEndPoint.Y)*cos;
                        if(Math.Abs(ex)>0.000001m&&Math.Abs(ey)>0.000001m&&Math.Abs(ellipse.RadiusRatio-1)>1e-8)throw new UnsupportedGeometry("Rotated noncircular ellipses are not supported.");
                        var c=At(ellipse.Center);var rx=Coordinate(Math.Sqrt((double)(ex*ex+ey*ey)))*scale;var ry=rx*Coordinate(ellipse.RadiusRatio);if(Math.Abs(ey)>Math.Abs(ex))(rx,ry)=(ry,rx);
                        if(rx<=0||ry<=0)throw new UnsupportedGeometry("Ellipse radii must be positive.");Add(DraftPrimitives.Create(options.Plan,AnnotationKind.DraftEllipse,new(c.X-L(rx),c.Y-L(ry)),new(c.X+L(rx),c.Y+L(ry))));break;
                    case LwPolyline poly:
                        Normal(poly.Normal,poly.Thickness);if(Math.Abs(poly.Elevation)>1e-8)throw new UnsupportedGeometry("Polyline elevation is not flattened.");
                        if(poly.Vertices.Any(v=>Math.Abs(v.Bulge)>1e-10))throw new UnsupportedGeometry("Polyline contains curved bulge segments; the complete polyline is omitted.");
                        if(poly.Vertices.Count<2)throw new UnsupportedGeometry("Polyline has fewer than two vertices.");
                        for(var i=0;i<poly.Vertices.Count-1+(poly.IsClosed?1:0);i++){var a=poly.Vertices[i].Location;var b=poly.Vertices[(i+1)%poly.Vertices.Count].Location;Line(new(a.X,a.Y,0),new(b.X,b.Y,0));}
                        if(poly.ConstantWidth!=0||poly.Vertices.Any(v=>v.StartWidth!=0||v.EndWidth!=0))warnings.Add("Polyline widths are converted to drawing line widths.");break;
                    case AttributeDefinition:throw new UnsupportedGeometry("Attribute definitions are not imported as text values.");
                    case TextEntity text:
                        Normal(text.Normal,text.Thickness);
                        if(text.HorizontalAlignment is TextHorizontalAlignment.Aligned or TextHorizontalAlignment.Fit)throw new UnsupportedGeometry("Fit/aligned text must be converted to ordinary text in CAD first.");
                        var horizontal=text.HorizontalAlignment is TextHorizontalAlignment.Center or TextHorizontalAlignment.Middle?1:text.HorizontalAlignment==TextHorizontalAlignment.Right?2:0;
                        var vertical=text.VerticalAlignment.ToString() switch {"Top"=>0,"Middle"=>1,_=>2};
                        Text(text.Value,text.HorizontalAlignment!=TextHorizontalAlignment.Left||text.VerticalAlignment!=TextVerticalAlignmentType.Baseline?text.AlignmentPoint:text.InsertPoint,text.Height,text.Rotation,(TextJustification)(vertical*3+horizontal));break;
                    case MText text:
                        Normal(text.Normal);Text(text.PlainText,text.InsertPoint,text.Height,text.Rotation,(TextJustification)((int)text.AttachmentPoint-1));break;
                    default:throw new UnsupportedGeometry("Entity type is not in the supported 2D drafting subset.");
                }
            }
            catch(UnsupportedGeometry e){while(items.Count>checkpoint)items.RemoveAt(items.Count-1);Omit(entity,e.Message);}
            catch(ArgumentException e)when(entity is TextEntity or MText){while(items.Count>checkpoint)items.RemoveAt(items.Count-1);Omit(entity,"Unsupported text: "+e.Message);}
        }
        if(Math.Abs(origin.Z)>1e-8)throw new ArgumentException("A nonzero insertion-base elevation requires CAD normalization before importing.");
        foreach(var entity in document.ModelSpace.Entities){inspected++;Visit(entity,0);}
        warnings.Add("Imported objects are editable drafting annotations, not structural supports or joists. Source layers, linetypes, lineweights and colors use the destination drawing styles.");
        if(document.Layouts.Count()>1)warnings.Add("Only model space is imported. Paper-space layouts and viewports are not imported.");
        if(DwgExternalReferences.Hash(path)!=hash)throw new IOException("DWG changed during preview. Try again.");
        return new(Path.GetFullPath(path),hash,document.Header.InsUnits.ToString()+(options.InchesPerUnit.HasValue?" (explicit conversion)":""),unit,options,items.ToImmutable(),omitted.OrderBy(o=>o.Key.Type,StringComparer.Ordinal).ThenBy(o=>o.Key.Reason,StringComparer.Ordinal).Select(o=>new DwgImportOmission(o.Key.Type,o.Key.Reason,o.Value)).ToImmutableArray(),warnings.Order(StringComparer.Ordinal).ToImmutableArray(),inspected,hidden);
    }
    private sealed class UnsupportedGeometry(string message):Exception(message);
}
