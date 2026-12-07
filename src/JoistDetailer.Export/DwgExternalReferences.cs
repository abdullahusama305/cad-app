using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using ACadSharp;
using ACadSharp.Blocks;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using ACadSharp.Types.Units;
using CSMath;

namespace JoistDetailer.Export;

/// <summary>Transfer-only DWG overlay. Offsets are inches; source units are explicit or read from INSUNITS.</summary>
public sealed record DwgExternalReference(string File)
{
    public decimal X { get; init; }
    public decimal Y { get; init; }
    public decimal RotationDegrees { get; init; }
    public decimal Scale { get; init; } = 1;
    public decimal? InchesPerUnit { get; init; }
    [JsonIgnore] public string? StoredPath { get; init; }
}
public sealed record DwgReferenceReport(string File, string Sha256, string StoredPath, double Scale);
internal sealed record PreparedDwgReference(DwgExternalReference Source, CadDocument Document, decimal Unit, XYZ Min, XYZ Max, string Sha256);

internal static class DwgExternalReferences
{
    internal static string Hash(string path) { using var file=System.IO.File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant(); }
    internal static PreparedDwgReference Prepare(DwgExternalReference reference)
    {
        if (reference is null || string.IsNullOrWhiteSpace(reference.File) || !string.Equals(Path.GetExtension(reference.File),".dwg",StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Choose a DWG external reference.");
        if (reference.Scale is <=0 or >10000 || Math.Abs(reference.X)>100_000_000 || Math.Abs(reference.Y)>100_000_000 || Math.Abs(reference.RotationDegrees)>360) throw new ArgumentException("Reference scale must be positive, rotation within ±360° and offsets within 100,000,000 inches.");
        var hash=Hash(reference.File);
        CadDocument doc;
        try {doc=DwgReader.Read(reference.File,(_,e)=>{
            if(e.NotificationType is NotificationType.Error or NotificationType.NotSupported or NotificationType.NotImplemented or NotificationType.Warning)
                throw new InvalidOperationException("External reference could not be inspected: "+e.Message,e.Exception);
        });}
        catch(ACadSharp.Exceptions.DwgException e) {throw new InvalidOperationException("Cannot read DWG reference: "+e.Message,e);}
        // Copying a file with unresolved nested dependencies would not produce a portable transfer.
        if(doc.BlockRecords.Any(b=>(b.Flags&(BlockTypeFlags.XRef|BlockTypeFlags.XRefOverlay))!=0)
            || doc.BlockRecords.SelectMany(b=>b.Entities).Any(e=>e is RasterImage || e.GetType().Name.Contains("Underlay",StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Reference DWG has nested xrefs or image/underlay dependencies. Bind or remove them in CAD before attaching this file.");
        if(doc.ModelSpace.Entities.Count==0) throw new ArgumentException("Reference DWG needs model-space geometry.");
        var unit=reference.InchesPerUnit ?? (doc.Header.InsUnits switch {UnitsType.Inches=>1m,UnitsType.Feet=>12m,UnitsType.Millimeters=>1m/25.4m,UnitsType.Centimeters=>1m/2.54m,UnitsType.Meters=>1000m/25.4m,_=>throw new ArgumentException("Reference units are unknown. Enter inches per source unit.")});
        if(unit is <=0 or >100000) throw new ArgumentException("Inches per source unit must be positive and no greater than 100,000.");
        var bounds=doc.ModelSpace.GetBoundingBox();var origin=doc.Header.ModelSpaceInsertionBase;var scale=(double)(unit*reference.Scale);var angle=(double)reference.RotationDegrees*Math.PI/180;
        XYZ Transform(double x,double y) {var a=x-origin.X;var b=y-origin.Y;return new((double)reference.X+scale*(a*Math.Cos(angle)-b*Math.Sin(angle)),(double)reference.Y+scale*(a*Math.Sin(angle)+b*Math.Cos(angle)),0);}
        var corners=new[]{Transform(bounds.Min.X,bounds.Min.Y),Transform(bounds.Min.X,bounds.Max.Y),Transform(bounds.Max.X,bounds.Min.Y),Transform(bounds.Max.X,bounds.Max.Y)};
        if(corners.Any(p=>!double.IsFinite(p.X)||!double.IsFinite(p.Y)||Math.Abs(p.X)>100_000_000||Math.Abs(p.Y)>100_000_000)) throw new ArgumentException("Reference geometry has invalid or excessive drawing bounds.");
        if(Hash(reference.File)!=hash) throw new IOException("Reference changed while being inspected. Preview again.");
        return new(reference,doc,unit,new(corners.Min(p=>p.X),corners.Min(p=>p.Y),0),new(corners.Max(p=>p.X),corners.Max(p=>p.Y),0),hash);
    }
    internal static ImmutableArray<DwgReferenceReport> Add(CadDocument target,IReadOnlyList<PreparedDwgReference> references)
    {
        var reports=ImmutableArray.CreateBuilder<DwgReferenceReport>();
        for(var i=0;i<references.Count;i++)
        {
            var p=references[i];var r=p.Source;var path=r.StoredPath ?? Path.GetFullPath(r.File);
            var block=new BlockRecord("JD_XREF_"+(i+1)) {Flags=BlockTypeFlags.XRef|BlockTypeFlags.XRefOverlay,Units=p.Document.Header.InsUnits};
            block.BlockEntity.XRefPath=path;block.BlockEntity.BasePoint=p.Document.Header.ModelSpaceInsertionBase;
            target.BlockRecords.Add(block);
            if(!target.Layers.Contains("JD_XREF")) target.Layers.Add(new Layer("JD_XREF"));
            var scale=(double)(p.Unit*r.Scale);
            target.Entities.Add(new Insert(block) {InsertPoint=new((double)r.X,(double)r.Y,0),XScale=scale,YScale=scale,ZScale=scale,Rotation=(double)r.RotationDegrees*Math.PI/180,Layer=target.Layers["JD_XREF"]});
            reports.Add(new(Path.GetFileName(r.File),p.Sha256,path,scale));
        }
        return reports.ToImmutable();
    }
}
