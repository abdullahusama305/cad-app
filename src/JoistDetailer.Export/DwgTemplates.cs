using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using ACadSharp;
using ACadSharp.Blocks;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using ACadSharp.Types.Units;
using CSMath;
using JoistDetailer.Core;
namespace JoistDetailer.Export;

public sealed record DwgTemplateSelection(string File,string Block)
{
    public decimal? InchesPerUnit { get; init; }
    public decimal OffsetX { get; init; }
    public decimal OffsetY { get; init; }
    public decimal LeftMargin { get; init; } = .5m;
    public decimal RightMargin { get; init; } = .5m;
    public decimal BottomMargin { get; init; } = 1.5m;
    public decimal TopMargin { get; init; } = .5m;
    public Dictionary<string,string> Attributes { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
public sealed record DwgTemplateBlock(string Name,string Units,ImmutableArray<string> Tags);
public sealed record DwgTemplateInfo(string Sha256,ImmutableArray<DwgTemplateBlock> Blocks);
public sealed record DwgTemplateReport(string File,string Block,string Sha256,decimal InchesPerUnit,ImmutableArray<string> FilledTags,ImmutableArray<string> UnmappedTags);

/// <summary>Imports static native title blocks. External, dynamic and unsupported objects fail explicitly.</summary>
public static class DwgTemplates
{
    private static CadDocument Read(string path)
    {
        if(!string.Equals(Path.GetExtension(path),".dwg",StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Choose a native DWG template.");
        if(!System.IO.File.Exists(path)) throw new FileNotFoundException("DWG template not found.",path);
        try {return DwgReader.Read(path,(_,e)=>
        {
            if(e.NotificationType is NotificationType.Error or NotificationType.NotSupported or NotificationType.NotImplemented or NotificationType.Warning)
                throw new InvalidOperationException("Template cannot be read without loss: "+e.Message,e.Exception);
        });}
        catch(ACadSharp.Exceptions.DwgException ex) {throw new InvalidOperationException("Cannot read DWG template: "+ex.Message,ex);}
    }
    public static DwgTemplateInfo Inspect(string path)
    {
        var doc=Read(path);
        return new(Hash(path),doc.BlockRecords.Where(b=>b.Layout is null && !b.Name.StartsWith('*')).Select(b=>new DwgTemplateBlock(b.Name,Unit(b,doc).ToString(),b.AttributeDefinitions.Select(a=>a.Tag).ToImmutableArray())).OrderBy(b=>b.Name,StringComparer.Ordinal).ToImmutableArray());
    }
    private static string Hash(string path)=>Convert.ToHexString(SHA256.HashData(System.IO.File.ReadAllBytes(path))).ToLowerInvariant();
    private static UnitsType Unit(BlockRecord b,CadDocument doc)=>b.Units==UnitsType.Unitless?doc.Header.InsUnits:b.Units;
    public static Dictionary<string,string> Values(ProjectSnapshot p,string? planName,int page=1,int pages=1)
    {
        var plan=DrawingPlans.Find(p,planName); var i=p.Information;
        return new(StringComparer.OrdinalIgnoreCase) {
            ["PROJECT"]=p.ProjectName,["PROJECT_NUMBER"]=i.ProjectNumber,["LOCATION"]=i.Location,["CUSTOMER"]=i.Customer,
            ["ARCHITECT"]=i.Architect,["ENGINEER"]=i.Engineer,["DETAILER"]=i.Detailer,["CHECKER"]=i.Checker,
            ["OFFICE"]=i.DetailingOffice,["OFFICE_ADDRESS"]=i.OfficeAddress,["TITLE"]=plan?.Title ?? planName ?? "Grids",["SHEET"]=plan?.SheetNumber ?? "",
            ["REVISION"]=plan?.Revision ?? "",["SCALE"]="1:"+(plan?.Settings(p.Settings) ?? p.Settings).DrawingScaleDenominator,
            ["CHECKING_DATE"]=i.CheckingDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture) ?? "",
            ["APPROVAL_DATE"]=i.SentForApprovalDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture) ?? "",
            ["USE_DATE"]=i.SentForUseDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture) ?? "",
            ["PAGE"]=page.ToString(CultureInfo.InvariantCulture),["PAGES"]=pages.ToString(CultureInfo.InvariantCulture)
        };
    }
    internal static DwgTemplateReport Import(CadDocument target,DwgTemplateSelection selection,ProjectSnapshot project,string? plan,bool monochrome)
    {
        if(selection.Attributes is null) throw new ArgumentException("Initialize template attributes.");
        var source=Read(selection.File);
        if(!source.BlockRecords.TryGetValue(selection.Block,out var original) || original.Layout is not null || original.Name.StartsWith('*')) throw new ArgumentException("Choose an existing named title block from the DWG template.");
        Validate(original,new HashSet<BlockRecord>(),0);
        var unit=selection.InchesPerUnit ?? (Unit(original,source) switch {UnitsType.Inches=>1m,UnitsType.Feet=>12m,UnitsType.Millimeters=>1m/25.4m,UnitsType.Centimeters=>1m/2.54m,UnitsType.Meters=>1000m/25.4m,_=>throw new ArgumentException("Template units are unknown. Set Inches per template unit explicitly.")});
        if(unit<=0 || unit>100000 || Math.Abs(selection.OffsetX)>100000 || Math.Abs(selection.OffsetY)>100000) throw new ArgumentException("Template scale must be positive and offsets bounded.");
        var block=(BlockRecord)original.Clone();
        // Namespace imported dependencies so a template's GRID / TEXT styles cannot
        // silently inherit unrelated project definitions of the same name.
        var visited=new HashSet<BlockRecord>();
        void Prepare(BlockRecord b,bool root=false)
        {
            if(!visited.Add(b)) return;
            if(target.BlockRecords.Contains(b.Name) || !root) b.Name="JD_TEMPLATE_"+b.Name;
            foreach(var e in b.Entities.Concat(b.Entities.OfType<Insert>().SelectMany(i=>i.Attributes)))
            {
                if(e.Layer.Name!="0") e.Layer.Name=e.Layer.Name.StartsWith("JD_TEMPLATE_",StringComparison.Ordinal)?e.Layer.Name:"JD_TEMPLATE_"+e.Layer.Name;
                if(e.LineType.Name is not "ByLayer" and not "ByBlock" and not "Continuous" && !e.LineType.Name.StartsWith("JD_TEMPLATE_",StringComparison.Ordinal)) e.LineType.Name="JD_TEMPLATE_"+e.LineType.Name;
                if(e.Layer.LineType.Name is not "Continuous" and not "ByLayer" and not "ByBlock" && !e.Layer.LineType.Name.StartsWith("JD_TEMPLATE_",StringComparison.Ordinal)) e.Layer.LineType.Name="JD_TEMPLATE_"+e.Layer.LineType.Name;
                var style=e is TextEntity t?t.Style:e is MText mt?mt.Style:null;
                if(style is not null && !style.Name.StartsWith("JD_TEMPLATE_",StringComparison.Ordinal)) style.Name="JD_TEMPLATE_"+style.Name;
                if(monochrome) {e.Color=new Color((short)7);e.Layer.Color=new Color((short)7);}
                if(e is Insert nested) Prepare(nested.Block);
            }
        }
        Prepare(block,true); target.BlockRecords.Add(block);
        var scale=(double)unit; var basePoint=block.BlockEntity.BasePoint;
        var insert=new Insert(block) {Layer=target.Layers[DwgExporter.SheetLayer],XScale=scale,YScale=scale,ZScale=scale,
            InsertPoint=new XYZ(basePoint.X*scale+(double)selection.OffsetX,basePoint.Y*scale+(double)selection.OffsetY,basePoint.Z*scale)};
        // ACadSharp UpdateAttributes leaves attributes relative to the block base
        // point; explicitly transform definition clones into paper-space WCS.
        foreach(var a in insert.Attributes.ToArray()) insert.Attributes.Remove(a);
        foreach(var definition in block.AttributeDefinitions.Where(d=>!d.Flags.HasFlag(AttributeFlags.Constant)).ToArray())
        {
            var attribute=new AttributeEntity(definition);
            // Uniform paper-unit conversion. GetTransform in 3.8 subtracts the
            // unscaled base point, so do not use it for scaled block attributes.
            attribute.InsertPoint=definition.InsertPoint*scale+new XYZ((double)selection.OffsetX,(double)selection.OffsetY,0);
            attribute.AlignmentPoint=definition.AlignmentPoint*scale+new XYZ((double)selection.OffsetX,(double)selection.OffsetY,0);
            attribute.Height=definition.Height*scale;
            attribute.Thickness=definition.Thickness*scale;
            insert.Attributes.Add(attribute);
        }
        var values=Values(project,plan);
        foreach(var (tag,value) in selection.Attributes)
        {
            if(string.IsNullOrWhiteSpace(tag) || value is null || value.Any(c=>char.IsControl(c) && c!='\n') || value.Length>2000) throw new ArgumentException("Attribute tags require plain text values of at most 2000 characters.");
            values[tag]=value;
        }
        var filled=ImmutableArray.CreateBuilder<string>(); var missing=ImmutableArray.CreateBuilder<string>();
        missing.AddRange(block.AttributeDefinitions.Where(d=>d.Flags.HasFlag(AttributeFlags.Constant)).Select(d=>d.Tag));
        foreach(var attribute in insert.Attributes)
        {
            if(values.TryGetValue(attribute.Tag,out var value) && !attribute.Flags.HasFlag(AttributeFlags.Constant)) {attribute.Value=value;filled.Add(attribute.Tag);}
            else missing.Add(attribute.Tag);
        }
        target.PaperSpace.Entities.Add(insert);
        var box=insert.GetBoundingBox();
        if(new[]{box.Min.X,box.Min.Y,box.Max.X,box.Max.Y}.Any(v=>!double.IsFinite(v) || Math.Abs(v)>100000)) throw new ArgumentException("Template has invalid or unbounded geometry.");
        return new(Path.GetFileName(selection.File),selection.Block,Hash(selection.File),unit,filled.ToImmutable(),missing.ToImmutable());
    }
    private static void Validate(BlockRecord b,HashSet<BlockRecord> ancestors,int depth)
    {
        if(depth>24 || !ancestors.Add(b)) throw new ArgumentException("Template block nesting is cyclic or too deep.");
        if(b.IsDynamic || !string.IsNullOrWhiteSpace(b.BlockEntity.XRefPath) || (b.BlockEntity.Flags & (BlockTypeFlags.XRef|BlockTypeFlags.XRefOverlay|BlockTypeFlags.XRefDependent))!=0)
            throw new NotSupportedException("Use a static, bound title block. Dynamic blocks and external references are not supported by template transfer.");
        if(b.Entities.Count==0) throw new ArgumentException("The selected template block is empty.");
        foreach(var entity in b.Entities)
        {
            if(entity is Insert nested) {Validate(nested.Block,ancestors,depth+1);continue;}
            if(entity is not (Line or LwPolyline or Circle or Arc or Ellipse or Solid or TextEntity or MText)) throw new NotSupportedException("Template entity "+entity.ObjectName+" is not supported; convert the title block to static lines, text and blocks.");
            if(entity is AttributeBase {MText:not null}) throw new NotSupportedException("Multiline template attributes are not supported. Use single-line attributes.");
        }
        ancestors.Remove(b);
    }
}
