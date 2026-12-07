using System.Collections.Immutable;
using System.Globalization;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Header;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Tables;
using ACadSharp.Types.Units;
using ACadSharp.XData;
using CSMath;
using JoistDetailer.Core;

namespace JoistDetailer.Export;

public enum DwgFileVersion { AutoCad2013, AutoCad2018 }
public enum DwgDimensionLabels { Grouped, Above }
public sealed record DwgSheetInformation(string Title,string SheetNumber,string Revision,int Page,int Pages,
    string Status,string CheckingDate,string UseDate,string OfficeAddress);
public sealed record DwgExportOptions(string? PlanId, Guid? ReferenceSystemId)
{
    public DwgFileVersion Version { get; init; } = DwgFileVersion.AutoCad2013;
    public bool AllowDraft { get; init; }
    public bool Monochrome { get; init; }
    public DwgTemplateSelection? Template { get; init; }
    public bool IncludeDesignations { get; init; } = true;
    public bool AdditionalTitleBox { get; init; }
    public bool ExternalReferencesOnly { get; init; }
    public ImmutableArray<DwgExternalReference> ExternalReferences { get; init; } = [];
    public DwgDimensionLabels DimensionLabels { get; init; }
    public bool ShowPlanSize { get; init; }
    public DwgSheetInformation? SheetInformation { get; init; }
}
public sealed record DwgExportReport(string Plan, string Version, int PlacedJoists, int UnplacedJoists,
    int Supports, int GridAxes, int Dimensions, int PendingMarks, int ModelEntities,
    double SheetWidthInches, double SheetHeightInches, int ScaleDenominator, bool FitsSheet,
    bool CanExport, ImmutableArray<string> Warnings)
{
    public DwgTemplateReport? Template { get; init; }
    public string OutputKind { get; init; } = "Drawing";
    public ImmutableArray<DwgReferenceReport> ExternalReferences { get; init; } = [];
    public double PlanWidthInches { get; init; }
    public double PlanHeightInches { get; init; }
}

/// <summary>One plan and one optional reference system per DWG, at original project coordinates in inches.</summary>
public static class DwgExporter
{
    public const string ApplicationId = "JOIST_DETAILER";
    public const string ViewportLayer = "JD_VIEWPORTS";
    public const string SheetLayer = "JD_SHEET";
    private const double MaxCoordinate = 100_000_000;

    public static DwgExportReport Preview(ProjectSnapshot project, DwgExportOptions options) => Compose(project,options).Report;

    public static DwgExportReport Save(string path, ProjectSnapshot project, DwgExportOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!string.Equals(Path.GetExtension(path),".dwg",StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose a .dwg filename.");
        var (document,report) = Compose(project,options);
        if (!report.CanExport) throw new InvalidOperationException(string.Join(Environment.NewLine,report.Warnings)
            + "\nResolve these issues or explicitly enable Draft export.");
        var absolute = Path.GetFullPath(path);
        if (!Directory.Exists(Path.GetDirectoryName(absolute))) throw new DirectoryNotFoundException("The export folder does not exist.");
        var temporary = absolute + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var messages = new List<string>();
        void Notify(object sender, NotificationEventArgs e)
        {
            if (e.NotificationType is NotificationType.Error or NotificationType.NotSupported or NotificationType.NotImplemented)
                throw new InvalidOperationException("DWG library: " + e.Message,e.Exception);
            if (e.NotificationType == NotificationType.Warning) messages.Add(e.Message);
        }
        try
        {
            DwgSummaryCompatibility.Prepare(document.SummaryInfo);
            DwgWriter.Write(temporary,document,new DwgWriterConfiguration(),Notify);
            DwgHeaderCompatibility.NormalizeGeneratedFile(temporary);
            using (var stream = File.OpenRead(temporary))
            {
                var signature = new byte[6]; stream.ReadExactly(signature);
                if (System.Text.Encoding.ASCII.GetString(signature) != report.Version)
                    throw new InvalidOperationException("The DWG header failed verification.");
            }
            // Verify the complete file before replacing any existing deliverable.
            var readback = DwgReader.Read(temporary,Notify);
            if (readback.Header.InsUnits != UnitsType.Inches || readback.Entities.Count != document.Entities.Count
                || readback.PaperSpace.Entities.Count != document.PaperSpace.Entities.Count
                || readback.Entities.OfType<DimensionLinear>().Count() != report.Dimensions)
                throw new InvalidOperationException("DWG read-back did not preserve the expected units or entities.");
            if(options.Template is not null)
            {
                var expected=document.PaperSpace.Entities.OfType<Insert>().Single();
                var actual=readback.PaperSpace.Entities.OfType<Insert>().Single();
                if(actual.Block.Name!=expected.Block.Name || actual.Attributes.Count!=expected.Attributes.Count || actual.Attributes.Any(a=>expected.Attributes.All(e=>e.Tag!=a.Tag || e.Value!=a.Value)))
                    throw new InvalidOperationException("DWG read-back did not preserve template attributes.");
            }
            var expectedRefs=document.Entities.OfType<Insert>().Where(e=>e.Block.Flags.HasFlag(ACadSharp.Blocks.BlockTypeFlags.XRef)).ToArray();
            var actualRefs=readback.Entities.OfType<Insert>().Where(e=>e.Block.Flags.HasFlag(ACadSharp.Blocks.BlockTypeFlags.XRef)).ToArray();
            if(expectedRefs.Length!=actualRefs.Length || expectedRefs.Any(e=>!actualRefs.Any(a=>a.Block.Name==e.Block.Name && a.Block.BlockEntity.XRefPath==e.Block.BlockEntity.XRefPath && a.InsertPoint==e.InsertPoint && a.XScale==e.XScale && a.Rotation==e.Rotation)))
                throw new InvalidOperationException("DWG read-back did not preserve external reference paths or transforms.");
            File.Move(temporary,absolute,true);
        }
        catch (ACadSharp.Exceptions.DwgException ex) { throw new InvalidOperationException("DWG export failed: "+ex.Message,ex); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        return report with { Warnings = report.Warnings.AddRange(messages.Distinct()) };
    }

    private static (CadDocument Document,DwgExportReport Report) Compose(ProjectSnapshot project,DwgExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(project); ArgumentNullException.ThrowIfNull(options); project.Validate();
        if (!Enum.IsDefined(options.Version) || !Enum.IsDefined(options.DimensionLabels)) throw new ArgumentException("Choose supported DWG and dimension-label options.");
        if(options.ExternalReferences.IsDefault) throw new ArgumentException("Initialize external references.");
        if(options.AdditionalTitleBox && (options.PlanId is not null || options.ReferenceSystemId is not null || !options.ExternalReferences.IsEmpty)) throw new ArgumentException("Additional title boxes have no model plan or references.");
        var references=options.ExternalReferences.Select(DwgExternalReferences.Prepare).ToArray();
        if(options.ExternalReferencesOnly && !options.AdditionalTitleBox && references.Length==0) throw new ArgumentException("External references only: attach at least one DWG to each selected plan row.");
        var includeModel=!options.AdditionalTitleBox && !options.ExternalReferencesOnly;
        var allPlans = DrawingPlans.Names(project);
        var plan = DrawingPlans.Find(project,options.PlanId);
        if(plan is not null) project=project with {Settings=plan.Settings(project.Settings)};
        if (!options.AdditionalTitleBox && (options.PlanId is null && allPlans.Length > 0 || options.PlanId is not null && !allPlans.Contains(options.PlanId)))
            throw new ArgumentException("Choose one existing plan. Plans are exported separately to preserve their original coordinates.");
        var system = options.ReferenceSystemId is { } systemId
            ? project.ReferenceSystems.SingleOrDefault(s => s.Id == systemId) ?? throw new ArgumentException("Choose an existing reference system.") : null;
        var supports = project.Supports.Where(s => includeModel && s.PlanId == options.PlanId && DrawingVisibility.Visible(project,s.Id,options.PlanId)).ToArray();
        var joists = project.Joists.Where(j => includeModel && j.PlanId == options.PlanId && DrawingVisibility.Visible(project,j.Id,j.PlanId)).ToArray();
        var placed = joists.Where(j => j.Placement is not null).ToArray();
        var annotations = project.Annotations.Where(a => includeModel && a.Plan == options.PlanId).ToArray();
        var hiddenAnnotationIds=annotations.Where(a=>!DrawingLayers.Visible(project,DrawingLayers.For(a))).Select(a=>a.Id).ToHashSet();
        var axes = system?.Axes.Where(a => includeModel && a.State != GridAxisDisplayState.Invisible && DrawingVisibility.Visible(project,a.Id,options.PlanId)).Select(a=>AxisLevelDisplays.ForPlan(project,a,options.PlanId)).ToArray() ?? [];
        // Dimension references remain valid when an axis is suppressed from the drawing.
        var dimensions = project.GridDimensions.Where(d => includeModel && d.ReferenceSystemId == system?.Id).ToArray();
        if (!options.AdditionalTitleBox && references.Length + supports.Length + placed.Length + axes.Length + dimensions.Length + annotations.Length + project.ConstructionLines.Count(l=>includeModel && l.PlanId==options.PlanId && l.Visible && DrawingVisibility.Visible(project,l.Id,options.PlanId)) == 0)
            throw new InvalidOperationException("Nothing drawable in this scope. Place the joists or select a reference system. Unplaced list data has no CAD geometry.");
        var reviewMarks = BomProjection.BuildDraft(project).Where(r => r.NeedsRemark).Select(r => r.PieceMark).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var pending = joists.Count(j => reviewMarks.Contains(j.PieceMark))+supports.Count(s=>GirderDetailing.NeedsRemark(project,s));
        var omitted = joists.Length-placed.Length;
        var warnings = new List<string>();
        var hiddenElements=includeModel?project.ElementVisibility.Count(v=>v.HiddenPlans.Contains(options.PlanId??"",StringComparer.Ordinal)):0;
        if(hiddenElements>0)warnings.Add($"{hiddenElements} elements hidden on this level are omitted from its DWG; quantities and attachment geometry are retained in the project.");
        if(project.Information.JoistLengthAccuracyDenominator is not null && annotations.Any(a=>a.Kind==AnnotationKind.JoistEndDiagram))warnings.Add("Joist end-diagram dimensions have rounded display text from General Info; CAD edits do not update that text. Measured geometry remains exact.");
        var scheduleWarnings = annotations.Where(a=>a.IsSchedule).SelectMany(a=>DrawingSchedules.Build(project,a).Warnings).Concat(includeModel?GirderDetailing.OutputIssues(project,options.PlanId):[]).Concat(annotations.Where(a=>a.BridgingReference is not null && !BridgingReferences.IsCurrent(project,a)).Select(a=>a.Text+": "+BridgingReferences.Status(project,a))).Distinct().ToArray();
        warnings.AddRange(scheduleWarnings);
        if(annotations.Any(a=>a.BridgingReference is not null))warnings.Add(BridgingReferences.Scope);
        if(includeModel) warnings.AddRange(ApprovedDesignations.Warnings(project,options.PlanId));
        if(includeModel)
            foreach(var issue in EngineeringReview.Build(project).Where(r=>r.Plan==options.PlanId && (r.Check.Status!=DesignationStatus.Valid || r.ExpiredSelection))
                .GroupBy(r=>new {r.Mark,r.Designation,r.State,r.Check.Reason,r.RetainedNonstandard,r.ExpiredAcknowledgement,r.ExpiredSelection}))
            {
                var row=issue.Key;var count=issue.Count();
                warnings.Add($"{row.Mark} / {row.Designation} ({count} member{(count==1?"":"s")}): ENGINEERING CHECK {row.State}. {row.Reason}"
                    +(row.RetainedNonstandard?" Retained nonstandard for current inputs; this is still a failed/unsupported check.":row.ExpiredAcknowledgement?" Previous nonstandard acknowledgement has expired.":"")
                    +(row.ExpiredSelection?" Previous candidate selection was based on different inputs.":""));
            }
        if(options.AdditionalTitleBox) warnings.Add("Additional title box: blank drawing area for CAD detailing; no model geometry is implied.");
        if(references.Length>0) warnings.Add("External DWGs are linked overlays. Keep the References folder with the drawings; reload references in CAD. Reference colors and fonts are preserved from the source DWG.");
        if(options.ExternalReferencesOnly && !options.AdditionalTitleBox) warnings.Add("External references only: project members, grids and annotations are omitted.");
        if(options.DimensionLabels==DwgDimensionLabels.Above && includeModel) warnings.Add("Above dimension labels are separate text. CAD edits to dimension geometry do not update detached labels.");
        if (omitted > 0) warnings.Add($"{omitted} unplaced joists will be omitted; no position is inferred.");
        if (pending > 0) warnings.Add($"{pending} members have temporary, changed or conflicting marks; re-mark before final handoff.");
        var scale = project.Settings.DrawingScaleDenominator;
        var textHeight = .1*scale;
        var doc = new CadDocument(options.Version == DwgFileVersion.AutoCad2013 ? ACadVersion.AC1027 : ACadVersion.AC1032);
        doc.Header.InsUnits = UnitsType.Inches; doc.ModelSpace.Units = UnitsType.Inches; doc.PaperSpace.Units = UnitsType.Inches;
        doc.Header.MeasurementUnits = MeasurementUnits.English;
        doc.Header.LinearUnitFormat = LinearUnitFormat.Architectural;
        // AutoCAD stores architectural precision as log2(denominator), capped at 1/256.
        var precision = (short)Math.Min(8,Math.Log2(project.Settings.DimensionPrecisionDenominator));
        doc.Header.LinearUnitPrecision = precision;
        if (project.Settings.DimensionPrecisionDenominator > 256)
            warnings.Add("AutoCAD architectural dimension precision is capped at 1/256 inch; model coordinates are not rounded.");
        doc.Header.ShowModelSpace = true;
        doc.Header.DisplayLineWeight = true;
        doc.Header.LineTypeScale = scale;
        doc.Header.PaperSpaceLineTypeScaling = SpaceLineTypeScaling.Normal;
        doc.SummaryInfo.Title = project.ProjectName;
        doc.SummaryInfo.Subject = options.PlanId ?? "Grid study";
        doc.SummaryInfo.Author = project.Information.Detailer;
        doc.SummaryInfo.Comments = "Joist Detailer drafting export. Model units: inches. Joists/beams are reference centerlines; column symbols are schematic. AutoCAD edits do not update the source project.";
        foreach (var (name,pattern) in CadLinePatterns.Definitions)
            AddLineType(doc,name,pattern.Select(part => (double)part).ToArray());
        foreach (var definition in project.Settings.EffectiveLayers)
        {
            var type = definition.LineType.Trim().ToUpperInvariant();
            if (!doc.LineTypes.TryGetValue(type,out var lineType))
            { lineType = doc.LineTypes[LineType.ContinuousName]; warnings.Add($"Layer {definition.Name}: unknown line type {definition.LineType}; exported Continuous."); }
            var layer = new Layer(definition.Name) { Color = options.Monochrome ? new Color((short)7) : Hex(definition.ScreenColorHex), LineType = lineType };
            if (definition.LineweightMillimeters is { } weight)
            {
                layer.LineWeight = Enum.GetValues<LineWeightType>().Where(v => (int)v >= 0)
                    .MinBy(v => Math.Abs((decimal)(int)v/100-weight));
                if ((decimal)(int)layer.LineWeight/100 != weight) warnings.Add($"Layer {definition.Name}: lineweight mapped to {(int)layer.LineWeight/100m:0.00} mm.");
            }
            if (doc.Layers.TryGetValue(definition.Name,out var existing))
            { existing.Color = layer.Color; existing.LineType = layer.LineType; existing.LineWeight = layer.LineWeight; }
            else doc.Layers.Add(layer);
        }
        foreach(var name in new[]{"CONSTRUCTION","GRID_MARKS","MEMBER_LABELS"}) AddLayer(doc,name,name!="CONSTRUCTION");
        // Presentation layers may serve annotations from different visibility groups.
        // Preserve each owner's visibility on its entities instead of globally disabling a shared style.
        foreach(var layer in doc.Layers) layer.IsOn=DrawingLayers.Visible(project,layer.Name);
        AddLayer(doc,ViewportLayer,false); AddLayer(doc,SheetLayer,true);
        if(annotations.Any(a=>a.BridgingStyle is not null)) {AddLayer(doc,"BRIDGING_LABELS",true);doc.Layers["BRIDGING_LABELS"].IsOn=DrawingLayers.Visible(project,"BRIDGING");}
        var textStyle = new TextStyle("JD_TEXT") { Filename = FixedDrawingStyle.FontFile }; doc.TextStyles.Add(textStyle);
        var scheduleStyle = new TextStyle("JD_SCHEDULE") { Filename = FixedDrawingStyle.FontFile }; doc.TextStyles.Add(scheduleStyle);
        var markStyle = new TextStyle("JD_MARK") { Filename = "arialbd.ttf",TrueType=FontFlags.Bold }; doc.TextStyles.Add(markStyle);
        // Default cell formats otherwise retain unattached TextStyle instances (handle zero).
        foreach (var table in doc.TableStyles)
            foreach (var cell in table.CellStyles.Concat(new[] { table.TableCellStyle,table.DataCellStyle,table.HeaderCellStyle,table.TitleCellStyle }))
                cell.TextStyle = textStyle;
        // Use explicit model-space sizes: the writer generates MTEXT height without applying DIMSCALE.
        // DIMSCALE=1 also keeps AutoCAD regeneration consistent with the generated block.
        DimensionStyle DimensionStyle(string name,bool extensions)=>new(name) { LinearUnitFormat = LinearUnitFormat.Architectural,
            DimensionUnit = 4, DecimalPlaces = precision, ScaleFactor = 1, LinearScaleFactor = 1,
            TextHeight = .1*scale, ArrowSize = .08*scale, TickSize = .06*scale, DimensionLineGap = .04*scale,
            ExtensionLineOffset = .04*scale, ExtensionLineExtension = .08*scale, Style = textStyle,
            DimensionLineWeight = (LineWeightType)18, ExtensionLineWeight = (LineWeightType)18,
            SuppressFirstExtensionLine = !extensions, SuppressSecondExtensionLine = !extensions };
        var dimStyle=DimensionStyle("JD_ARCH",true); var detailDimStyle=DimensionStyle("JD_DETAIL",true);
        doc.DimensionStyles.Add(dimStyle);
        doc.DimensionStyles.Add(detailDimStyle);
        var gridLabelStyles=new Dictionary<decimal,DimensionStyle>();
        DimensionStyle GridLabelStyle(Length? height)
        {
            if(height is not {} h)return dimStyle;
            if(gridLabelStyles.TryGetValue(h.Inches,out var found))return found;
            var style=DimensionStyle("JD_GRID_LABEL_"+(gridLabelStyles.Count+1),true);style.TextHeight=C(h);
            doc.DimensionStyles.Add(style);gridLabelStyles.Add(h.Inches,style);return style;
        }
        var seatStyles=new Dictionary<decimal,DimensionStyle>();
        DimensionStyle SeatStyle(Length height)
        {
            if(seatStyles.TryGetValue(height.Inches,out var found)) return found;
            var style=DimensionStyle("JD_SEAT_"+(seatStyles.Count+1),true); var h=C(height);
            style.TextHeight=h; style.ArrowSize=h*.8; style.TickSize=h*.6; style.DimensionLineGap=h*.4;
            style.ExtensionLineOffset=h*.4; style.ExtensionLineExtension=h*.8;
            doc.DimensionStyles.Add(style);seatStyles.Add(height.Inches,style);return style;
        }
        var app = new AppId(ApplicationId); doc.AppIds.Add(app);
        var detailedAnnotations = new HashSet<Guid>();var leaderMetadata = new HashSet<Guid>();
        void Add(Entity entity,string layer,Guid? id = null,string? kind = null)
        {
            entity.Layer = doc.Layers[layer]; entity.Color = Color.ByLayer;
            entity.LineWeight = LineWeightType.ByLayer;
            if(id is {} annotationId && hiddenAnnotationIds.Contains(annotationId))entity.IsInvisible=true;
            if(entity is TextEntity or MText) {entity.Color = new Color((short)7);entity.LineWeight=(LineWeightType)18;}
            if (id is { } value)
            {
                var data = new ExtendedData(); data.Records.Add(new ExtendedDataString(value.ToString("D")));
                data.Records.Add(new ExtendedDataString(kind ?? ""));
                if(kind=="Beam" && project.Supports.FirstOrDefault(s=>s.Id==value)?.BeamDetail is {} beamDetail)
                {
                    data.Records.Add(new ExtendedDataString("JD_BEAM_DETAIL"));
                    var json=System.Text.Json.JsonSerializer.Serialize(beamDetail);
                    for(var pos=0;pos<json.Length;pos+=200)data.Records.Add(new ExtendedDataString(json.Substring(pos,Math.Min(200,json.Length-pos))));
                    if(BeamWorkflows.HasWorkflow(beamDetail))
                    {
                        var beam=project.Supports.Single(s=>s.Id==value);
                        data.Records.Add(new ExtendedDataString("JD_BEAM_RESOLVED"));
                        var resolved=System.Text.Json.JsonSerializer.Serialize(new {Count=BeamWorkflows.StudCount(beam),LeftLevel=BeamWorkflows.Elevation(project,beam,true),RightLevel=BeamWorkflows.Elevation(project,beam,false),Start=beam.Start,End=beam.End});
                        for(var pos=0;pos<resolved.Length;pos+=200)data.Records.Add(new ExtendedDataString(resolved.Substring(pos,Math.Min(200,resolved.Length-pos))));
                    }
                }
                if(project.Supports.FirstOrDefault(s=>s.Id==value) is {} continued && (continued.StartContinuation is not null || continued.EndContinuation is not null))
                {
                    data.Records.Add(new ExtendedDataString("JD_BEAM_CONTINUATION"));var metadata=System.Text.Json.JsonSerializer.Serialize(new{continued.StartContinuation,continued.EndContinuation});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(project.Supports.FirstOrDefault(s=>s.Id==value)?.WallDetail is {} wall)
                {
                    data.Records.Add(new ExtendedDataString("JD_WALL_DETAIL"));var metadata=System.Text.Json.JsonSerializer.Serialize(new{Inputs=wall,Top=wall.Top(project),RightTop=wall.Top(project,true),Bottom=wall.Bottom(project)});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(project.Supports.FirstOrDefault(s=>s.Id==value)?.ColumnDetail is {} column)
                {
                    data.Records.Add(new ExtendedDataString("JD_COLUMN_DETAIL"));var metadata=System.Text.Json.JsonSerializer.Serialize(new{Inputs=column,Top=column.Top(project),Bottom=column.Bottom(project)});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                var drawnPercent=project.Joists.FirstOrDefault(j=>j.Id==value)?.DrawnLengthPercent??project.Supports.FirstOrDefault(s=>s.Id==value)?.DrawnLengthPercent;
                if(drawnPercent is {} percent)
                {data.Records.Add(new ExtendedDataString("JD_DRAWN_LENGTH_PERCENT"));data.Records.Add(new ExtendedDataString(percent.ToString(System.Globalization.CultureInfo.InvariantCulture)));}
                var axisCurve=project.ReferenceSystems.SelectMany(s=>s.Axes).FirstOrDefault(a=>a.Id==value);var constructionCurve=project.ConstructionLines.FirstOrDefault(l=>l.Id==value);
                if(axisCurve?.Curve is not null || constructionCurve?.Curve is not null)
                {
                    data.Records.Add(new ExtendedDataString("JD_CIRCULAR_REFERENCE"));var metadata=System.Text.Json.JsonSerializer.Serialize(new{Axis=axisCurve,Construction=constructionCurve});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(kind=="JoistReferenceLine" && project.Joists.FirstOrDefault(j=>j.Id==value) is {} member && (member.BeamSlopeLink is not null || member.DesignMark is not null || BridgingPieceIdentity.Fingerprint(project,value) is not null))
                {
                    data.Records.Add(new ExtendedDataString("JD_JOIST_WORKFLOWS"));
                    var levels=member.BeamSlopeLink is null?((Length Left,Length Right)?)null:BeamSlopeLinks.Bearings(project,member);
                    var metadata=System.Text.Json.JsonSerializer.Serialize(new {member.DesignMark,member.BeamSlopeLink,LeftElevation=levels?.Left,RightElevation=levels?.Right,member.Definition.SlopeGeometry,BridgingFingerprint=BridgingPieceIdentity.Fingerprint(project,value),AttachmentCount=BridgingPieceIdentity.Attachments(project,value).Length,Signature=PieceIdentity.Signature(member,project)});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(kind=="JoistReferenceLine" && project.Joists.FirstOrDefault(j=>j.Id==value)?.Placement is {} placement && (placement.Start.NormalOffset!=Length.Zero || placement.End.NormalOffset!=Length.Zero))
                {
                    data.Records.Add(new ExtendedDataString("JD_BEARING_OFFSETS"));
                    var metadata=System.Text.Json.JsonSerializer.Serialize(placement);
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(project.Annotations.FirstOrDefault(a=>a.Id==value) is {} bridgingRow && BridgingDrawing.PatternCode(bridgingRow).Length>0)
                {
                    data.Records.Add(new ExtendedDataString("JD_BRIDGING_PATTERN"));
                    var metadata=System.Text.Json.JsonSerializer.Serialize(new {bridgingRow.BridgingStyle,bridgingRow.BridgingPlane,bridgingRow.Members,bridgingRow.BridgingStations});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(project.Annotations.FirstOrDefault(a=>a.Id==value)?.BridgingReference is {} bridging)
                {
                    var row=project.Annotations.Single(a=>a.Id==value);
                    data.Records.Add(new ExtendedDataString("JD_BRIDGING_REFERENCE"));
                    var metadata=System.Text.Json.JsonSerializer.Serialize(new {Reference=bridging,Status=BridgingReferences.Status(project,row)});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(project.Annotations.FirstOrDefault(a=>a.Id==value) is {BridgingDetail:not null} detailedBridge)
                {
                    data.Records.Add(new ExtendedDataString("JD_BRIDGING_PROPERTIES"));
                    var metadata=System.Text.Json.JsonSerializer.Serialize(new{detailedBridge.BridgingDetail,Resolved=BridgingDetails.Resolve(project,detailedBridge)});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(project.Supports.FirstOrDefault(s=>s.Id==value)?.Curve is {} supportCurve)
                {
                    data.Records.Add(new ExtendedDataString("JD_CURVED_SUPPORT"));var metadata=System.Text.Json.JsonSerializer.Serialize(supportCurve);
                    for(var i=0;i<metadata.Length;i+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(i,Math.Min(200,metadata.Length-i))));
                }
                if(project.Annotations.FirstOrDefault(a=>a.Id==value) is {PersonalizedOffset:not null} personalized)
                {
                    data.Records.Add(new ExtendedDataString("JD_PERSONALIZED_OFFSET"));
                    var metadata=System.Text.Json.JsonSerializer.Serialize(new{personalized.PersonalizedOffset,personalized.DimensionLineReferences,personalized.Start});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(project.Annotations.FirstOrDefault(a=>a.Id==value) is {IsLeaderPath:true} leader && leaderMetadata.Add(value))
                {
                    data.Records.Add(new ExtendedDataString("JD_LEADER_PATH"));
                    var metadata=System.Text.Json.JsonSerializer.Serialize(new{leader.LeaderPoints,leader.Text,leader.TextStyle,leader.TextRotationDegrees});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                if(project.Annotations.FirstOrDefault(a=>a.Id==value) is {} drafting &&
                   detailedAnnotations.Add(value) && (drafting.StartDeck is not null || drafting.EdgeOfDeck is not null || drafting.DimensionPreferences is not null || drafting.DeckZone is not null || drafting.DeckLabel is not null || drafting.DraftArc is not null || drafting.IsLinkedDimension || !drafting.CloudVertices.IsEmpty || !drafting.DraftIntermediatePoints.IsEmpty || drafting.DraftRotationDegrees!=0))
                {
                    data.Records.Add(new ExtendedDataString("JD_DRAFTING_PROPERTIES"));
                    var metadata=System.Text.Json.JsonSerializer.Serialize(new{drafting.Kind,drafting.StartDeck,drafting.EdgeOfDeck,drafting.DimensionPreferences,drafting.DeckZone,drafting.DraftArc,drafting.DeckLabel,drafting.DimensionLineReferences,drafting.DetailAnchors,drafting.LinearDimensionAngleDegrees,drafting.LinearDimensionFreeStart,drafting.CloudVertices,drafting.CloudLayer,drafting.CloudArcSpan,drafting.DraftIntermediatePoints,drafting.DraftClosed,drafting.DraftRotationDegrees,drafting.DraftLayer});
                    for(var pos=0;pos<metadata.Length;pos+=200)data.Records.Add(new ExtendedDataString(metadata.Substring(pos,Math.Min(200,metadata.Length-pos))));
                }
                entity.ExtendedData.Add(app,data);
            }
            doc.Entities.Add(entity);
        }
        TextEntity Text(string value,XYZ at,double height,bool centered = false,double rotation = 0) => new(Clean(value))
        { InsertPoint = at, AlignmentPoint = at, Height = height, Style = textStyle, Rotation = rotation,
            HorizontalAlignment = centered ? TextHorizontalAlignment.Center : TextHorizontalAlignment.Left,
            VerticalAlignment = centered ? TextVerticalAlignmentType.Middle : TextVerticalAlignmentType.Baseline };
        Entity MemberText(string value,string mark,MemberLabel labelStyle,XYZ at,double height,bool emphasize)
        {
            var prefix=emphasize?DrawingLabelEmphasis.MemberPrefix(labelStyle,mark,value):0;
            if(prefix>0 && prefix<value.Length)return DrawingTextExport.Emphasized(value,at,height,labelStyle.RotationDegrees,textStyle,[new(0,prefix)]);
            var text=Text(value,at,height,rotation:(double)labelStyle.RotationDegrees*Math.PI/180);if(prefix>0)text.Style=markStyle;return text;
        }
        void LabelMode(DimensionLinear dimension,XYZ a,XYZ b,Guid id)
        {
            if(options.DimensionLabels!=DwgDimensionLabels.Above) return;
            var along=new XYZ(Math.Cos(dimension.Rotation),Math.Sin(dimension.Rotation),0);var normal=new XYZ(-along.Y,along.X,0);
            var midpoint=(a+b)*.5;var delta=dimension.TextMiddlePoint-midpoint;
            var parallel=delta.X*along.X+delta.Y*along.Y;
            var above=midpoint+along*parallel+normal*(dimension.Style.DimensionLineGap+dimension.Style.TextHeight*.5);
            foreach(var text in dimension.Block.Entities.OfType<MText>().ToArray())
            {
                var detached=(MText)text.Clone();detached.InsertPoint+=above-dimension.TextMiddlePoint;
                dimension.Block.Entities.Remove(text);Add(detached,"DIMENSIONS",id,"DetachedDimensionLabel");
            }
            // A single blank is AutoCAD's documented suppression value; native measurement remains editable.
            dimension.Text=" ";dimension.TextMiddlePoint=above;
        }
        foreach (var axis in axes)
        {
            var a = AxisPoint(axis,true); var b = AxisPoint(axis,false);
            if(GridGeometry.Curve(axis) is {} curve)
                foreach(var arc in curve.ToDraftArcs()){var entity=new Arc{Center=Point(arc.Center),Radius=(double)arc.Radius.Inches,StartAngle=(double)arc.StartDegrees*Math.PI/180,EndAngle=(double)arc.EndDegrees*Math.PI/180};if(axis.State==GridAxisDisplayState.Hidden)entity.LineType=doc.LineTypes["HIDDEN"];Add(entity,"GRID",axis.Id,"GridAxis");}
            else {var line = new Line(a,b);if (axis.State == GridAxisDisplayState.Hidden) line.LineType = doc.LineTypes["HIDDEN"];Add(line,"GRID",axis.Id,"GridAxis");}
            foreach (var start in new[] { true,false })
            {
                if (axis.Bubbles == GridBubblePlacement.None || axis.Bubbles == GridBubblePlacement.Start && !start
                    || axis.Bubbles == GridBubblePlacement.End && start) continue;
                var anchor = start ? a : b;
                var offset = start ? axis.StartBubbleOffset : axis.EndBubbleOffset;
                var center = Point(GridPresentationOperations.BubbleCenter(axis,start));
                if (offset != default)
                {
                    var first = axis.Family == GridAxisFamily.X ? new XYZ(anchor.X,(anchor.Y+center.Y)/2,0) : new XYZ((anchor.X+center.X)/2,anchor.Y,0);
                    var second = axis.Family == GridAxisFamily.X ? new XYZ(center.X,first.Y,0) : new XYZ(first.X,center.Y,0);
                    foreach (var (p,q) in new[] { (anchor,first),(first,second),(second,center) })
                        if (p != q) Add(new Line(p,q) { LineType = doc.LineTypes[LineType.ContinuousName] },"GRID");
                }
                Add(new Circle { Center = center,Radius = .125*scale },"GRID_MARKS");
                Add(Text(axis.Name,center,textHeight,true),"GRID_MARKS");
            }
        }
        foreach(var line in project.ConstructionLines.Where(l=>includeModel && l.PlanId==options.PlanId && l.Visible && DrawingVisibility.Visible(project,l.Id,options.PlanId)))
        {
            if(line.Curve is {} curve)foreach(var arc in curve.ToDraftArcs())Add(new Arc{Center=Point(arc.Center),Radius=(double)arc.Radius.Inches,StartAngle=(double)arc.StartDegrees*Math.PI/180,EndAngle=(double)arc.EndDegrees*Math.PI/180,LineType=doc.LineTypes["DASHED"]},"CONSTRUCTION",line.Id,"ConstructionLine");
            else Add(new Line(Point(line.Start),Point(line.End)) {LineType=doc.LineTypes["DASHED"]},"CONSTRUCTION",line.Id,"ConstructionLine");
        }
        foreach (var support in supports)
        {
            var drawn=BeamWorkflows.DrawnSegment(support);
            var a = Point(drawn.Start); var b = Point(drawn.End);
            var layer = support.Kind switch { SupportKind.Column => "COLUMNS",SupportKind.ConcreteWall => "WALLS",SupportKind.JoistGirder => "JOIST_GIRDERS",_ => "BEAMS" };
            if (support.Kind == SupportKind.Column)
            {
                var half = .06*scale; var angle = (double)support.RotationDegrees*Math.PI/180;
                XYZ Corner(double x,double y) => a+new XYZ(x*Math.Cos(angle)-y*Math.Sin(angle),x*Math.Sin(angle)+y*Math.Cos(angle),0);
                var corners = new[] { Corner(-half,-half),Corner(half,-half),Corner(half,half),Corner(-half,half) };
                for (var i=0;i<4;i++) Add(new Line(corners[i],corners[(i+1)%4]),layer,support.Id,"ColumnSymbol");
                Add(new Line(Corner(-half,0),Corner(half,0)),layer);
            }
            else
            {
                if(CurvedSupports.DrawnArc(support) is {} curve)
                {var arc=curve.ToDraftArc();Add(new Arc(Point(arc.Center),C(arc.Radius),(double)arc.StartDegrees*Math.PI/180,(double)(arc.EndDegrees%360)*Math.PI/180),layer,support.Id,"Curved"+support.Kind);}
                else Add(new Line(a,b),layer,support.Id,support.Kind.ToString());
                foreach(var curveWidth in BeamDrawing.WidthArcs(support)){var arc=curveWidth.ToDraftArc();Add(new Arc(Point(arc.Center),C(arc.Radius),(double)arc.StartDegrees*Math.PI/180,(double)(arc.EndDegrees%360)*Math.PI/180),layer,support.Id,"CurvedSupportWidth");}
                foreach(var line in BeamDrawing.WidthLines(support))Add(new Line(Point(line.Start),Point(line.End)),layer);
            }
            foreach(var line in BeamDrawing.ChannelCue(support))Add(new Line(Point(line.Start),Point(line.End)),layer,support.Id,"BeamChannelOrientation");
            foreach(var stud in BeamWorkflows.VisibleStuds(support))
            {
                var glyph=BeamDrawing.StudGeometry(support,stud,new(.025m*scale));
                foreach(var circle in glyph.Circles)Add(new Circle {Center=Point(circle.Center),Radius=C(circle.Radius)},layer,support.Id,"BeamStudSymbol");
                foreach(var line in glyph.Lines)Add(new Line(Point(line.Start),Point(line.End)),layer,support.Id,"BeamStudCross");
            }
            var style = support.Label ?? MemberLabel.Defaults;
            if(support.GirderDetail is {} detail)
                foreach(var panel in detail.Panels.Where(panel=>MemberDrawing.VisibleStation(support,panel.Station)))
                {
                    var at=Point(GirderDetailing.PanelPosition(support,panel.Station)); var vertical=support.Start.X==support.End.X; var tick=vertical?new XYZ(4,0,0):new XYZ(0,4,0);
                    Add(new Line(at-tick,at+tick),layer,support.Id,"GirderPanel");
                    Add(Text(panel.Tag,at+new XYZ(6,6,0),textHeight*.6),"MEMBER_LABELS",support.Id,"GirderPanelLabel");
                }
            foreach(var sectionLabel in GirderSections.Labels(project,support))
            {var text=Text(sectionLabel.Text,Point(sectionLabel.At),(double)sectionLabel.TextHeight!.Value.Inches);text.Rotation=(double)sectionLabel.RotationDegrees*Math.PI/180;Add(text,"MEMBER_LABELS",support.Id,"GirderSectionEndLabel");}
            var labelText = style.Text(DrawingMarks.Support(project,support),support.Section,support.DisplaySectionWidth ?? support.Thickness,GirderDetailing.NeedsRemark(project,support));
            if(labelText.Length>0 && support.Kind!=SupportKind.ConcreteWall && ApprovedDesignations.SupportStatus(support)!="VERIFIED") labelText+=" [UNVERIFIED]";
            if (labelText.Length>0)
            {
                var label = MemberText(labelText,DrawingMarks.Support(project,support),style,Point(CurvedSupports.LabelPosition(support))+new XYZ(textHeight*.6,textHeight*.6,0),textHeight*.8,support.Kind==SupportKind.JoistGirder);
                Add(label,"MEMBER_LABELS",support.Id,"SupportLabel");
            }
        }
        foreach (var joist in placed)
        {
            var points = PlacementOperations.Resolve(joist.Placement!,project.Supports,joist.PlanId);
            var a = Point(points.Start); var b = Point(points.End);
            var visible=MemberDrawing.Trim(points.Start,points.End,joist.DrawnLengthPercent);
            Add(new Line(Point(visible.Start),Point(visible.End)),"JOISTS",joist.Id,"JoistReferenceLine");
            foreach(var sectionLabel in SmartSections.Labels(project,joist))
            {var text=Text(sectionLabel.Text,Point(sectionLabel.At),(double)sectionLabel.TextHeight!.Value.Inches);text.Rotation=(double)sectionLabel.RotationDegrees*Math.PI/180;Add(text,"MEMBER_LABELS",joist.Id,"SmartSectionEndLabel");}
            var style = (joist.Label ?? MemberLabel.Defaults) with { ShowSection = (joist.Label?.ShowSection ?? true) && options.IncludeDesignations };
            var labelText = style.Text(DrawingMarks.Joist(project,joist),joist.Definition.Designation,null,reviewMarks.Contains(joist.PieceMark));
            if(labelText.Length>0 && ApprovedDesignations.JoistStatus(joist.Definition)!="VERIFIED") labelText+=" [UNVERIFIED]";
            if (labelText.Length>0)
            {
                var label = MemberText(labelText,DrawingMarks.Joist(project,joist),style,Point(style.Position(points.Start,points.End,joist.LabelOffset))+new XYZ(textHeight*.6,textHeight*.6,0),textHeight,true);
                Add(label,"MEMBER_LABELS",joist.Id,"JoistLabel");
            }
        }
        foreach(var joist in placed.Where(j=>j.Definition.SlopeGeometry is not null || j.Definition.EndSkew is not null))
        {
            var pair=PlacementOperations.Resolve(joist.Placement!,project.Supports,joist.PlanId);
            var g=JoistGeometry.Calculate(joist.Definition);
            var label="RISE "+(g.Rise?.ToArchitecturalExact() ?? "UNKNOWN")+" | SKEW "+(g.LeftSkewRatio?.ToString("0.######",System.Globalization.CultureInfo.InvariantCulture) ?? "?")+" / "+(g.RightSkewRatio?.ToString("0.######",System.Globalization.CultureInfo.InvariantCulture) ?? "?");
            Add(Text(label,Point((joist.Label ?? MemberLabel.Defaults).Position(pair.Start,pair.End,joist.LabelOffset))+new XYZ(textHeight*.6,-textHeight*1.4,0),textHeight*.55),"MEMBER_LABELS",joist.Id,"JoistGeometryLabel");
        }
        foreach (var dimension in dimensions)
        {
            var g=GridGeometry.Dimension(system!,dimension);
            var p=Point(g.Start);var q=Point(g.End);
            if(p==q) throw new InvalidOperationException("A zero-length grid dimension cannot be exported.");
            var angle=(Math.Atan2(q.Y-p.Y,q.X-p.X)+Math.PI)%Math.PI;
            var entity=new DimensionLinear {FirstPoint=Point(g.ExtensionStart),SecondPoint=Point(g.ExtensionEnd),DefinitionPoint=q,Rotation=angle,Style=GridLabelStyle(dimension.LabelHeight)};
            if (dimension.TextOverride is not null || dimension.CreationPreferences is not null) entity.Text = DimensionPreferences.GridText(system!,dimension);
            if(DimensionPreferences.Leader(system!,dimension) is {} leader)Add(new Line(Point(leader.Start),Point(leader.End)),"DIMENSIONS",dimension.Id,"DimensionLeader");
            UpdateDimensionBlock(entity,p,q,GridDimensionOperations.Measure(system!,dimension));
            var normal=new XYZ(-Math.Sin(angle),Math.Cos(angle),0);
            var textAt=Point(g.Label)+normal*(entity.Style.DimensionLineGap+entity.Style.TextHeight*.5);
            var shift=textAt-entity.TextMiddlePoint;
            entity.TextMiddlePoint=textAt;
            foreach(var text in entity.Block.Entities.OfType<MText>()) text.InsertPoint+=shift;
            if(dimension.LabelRotationDegrees is not null)
            {
                var labelAngle=(double)GridDimensionLabels.Rotation(system!,dimension)*Math.PI/180;
                entity.TextRotation=labelAngle-angle;
                foreach(var text in entity.Block.Entities.OfType<MText>())text.AlignmentPoint=new XYZ(Math.Cos(labelAngle),Math.Sin(labelAngle),0);
            }
            LabelMode(entity,p,q,dimension.Id);Add(entity,"DIMENSIONS",dimension.Id,"GridDimension");
        }
        foreach (var annotation in annotations)
        {
            var drawingLayer=FixedDrawingStyle.AnnotationLines(annotation);
            var geometry = annotation.Geometry(project);
            foreach (var line in geometry.Lines)
            {
                var entity = new Line(Point(line.Start),Point(line.End));
                if (annotation.IsBridging) entity.LineType = doc.LineTypes[BridgingDrawing.LineType(annotation)];
                Add(entity,line.StyleLayer ?? drawingLayer,annotation.Id,annotation.Kind.ToString());
            }
            foreach(var triangle in geometry.Triangles) Add(new Solid {FirstCorner=Point(triangle.A),SecondCorner=Point(triangle.B),ThirdCorner=Point(triangle.C),FourthCorner=Point(triangle.C)},drawingLayer,annotation.Id,"DesignationArrow");
            foreach (var arc in geometry.Arcs) Add(new Arc(Point(arc.Center),C(arc.Radius),(double)arc.StartDegrees*Math.PI/180,(double)(arc.EndDegrees%360)*Math.PI/180),drawingLayer,annotation.Id,annotation.Kind+"Arc");
            foreach(var ellipse in geometry.Ellipses)
            {
                var horizontal=ellipse.RadiusX.Inches>=ellipse.RadiusY.Inches;
                Add(new Ellipse {Center=Point(ellipse.Center),MajorAxisEndPoint=horizontal?new XYZ(C(ellipse.RadiusX),0,0):new XYZ(0,C(ellipse.RadiusY),0),
                    RadiusRatio=(double)(horizontal?ellipse.RadiusY.Inches/ellipse.RadiusX.Inches:ellipse.RadiusX.Inches/ellipse.RadiusY.Inches),StartParameter=0,EndParameter=2*Math.PI},drawingLayer,annotation.Id,"DraftEllipse");
            }
            foreach(var dot in geometry.Dots)
            {
                // A zero-hole native donut: two semicircles, centerline radius r/2 and width r.
                var x=C(dot.Center.X);var y=C(dot.Center.Y);var radius=C(dot.Radius);
                var circle=new LwPolyline {IsClosed=true,ConstantWidth=radius};
                circle.Vertices.Add(new LwPolyline.Vertex {Location=new XY(x-radius*.5,y),Bulge=1});
                circle.Vertices.Add(new LwPolyline.Vertex {Location=new XY(x+radius*.5,y),Bulge=1});
                Add(circle,drawingLayer,annotation.Id,"DraftPoint");
            }
            foreach (var label in geometry.Labels)
            {
                if(label.Style is {} noteStyle)
                {Add(DrawingTextExport.Create(doc,label,Point(label.At),C(noteStyle.Height)),annotation.BridgingStyle is null?annotation.Layer:"BRIDGING_LABELS",annotation.Id,annotation.Kind.ToString());continue;}
                if(!label.BoldRanges.IsEmpty)
                {
                    var at=label.TextHeight is not null?Point(label.At):Point(label.At)+new XYZ(textHeight*.5,textHeight*.6,0);
                    Add(DrawingTextExport.Emphasized(label.Text,at,label.TextHeight is {} h?C(h):textHeight,label.RotationDegrees,textStyle,label.BoldRanges),annotation.Layer,annotation.Id,annotation.Kind.ToString());continue;
                }
                var text = label.TextHeight is {} labelHeight ? Text(label.Text,Point(label.At),C(labelHeight)) : Text(label.Text,Point(label.At)+new XYZ(textHeight*.5,textHeight*.6,0),textHeight);
                if(label.TextHeight is not null) text.Style=scheduleStyle;
                text.Rotation = (double)label.RotationDegrees*Math.PI/180; Add(text,annotation.Layer,annotation.Id,annotation.Kind.ToString());
            }
            foreach (var dimension in geometry.Dimensions)
            {
                var a = Point(dimension.Start); var b = Point(dimension.End);
                var entity = new DimensionLinear { FirstPoint = Point(dimension.FirstOrigin ?? dimension.Start),SecondPoint = Point(dimension.SecondOrigin ?? dimension.End),DefinitionPoint = b,
                    Rotation = (Math.Atan2(b.Y-a.Y,b.X-a.X)+Math.PI)%Math.PI,Style = annotation.Kind==AnnotationKind.SeatConnectionDiagram?SeatStyle(annotation.DetailTextHeight):dimension.FirstOrigin is not null || dimension.SecondOrigin is not null?detailDimStyle:dimStyle };
                if (dimension.TextOverride is not null) entity.Text = dimension.TextOverride;
                UpdateDimensionBlock(entity,a,b,dimension.Measurement);LabelMode(entity,a,b,annotation.Id);Add(entity,"DIMENSIONS",annotation.Id,"MemberDimension");
            }
        }
        var nativeDimensionCount = doc.Entities.OfType<DimensionLinear>().Count();
        var extentPoints=new List<XYZ>();
        extentPoints.AddRange(annotations.SelectMany(a=>a.Geometry(project).Labels).Where(l=>l.Style is not null).SelectMany(l=>DrawingTextExport.Envelope(l,C)));
        extentPoints.AddRange(dimensions.Where(d=>d.LabelHeight is not null || d.LabelRotationDegrees is not null).Select(d=>GridDimensionLabels.Label(system!,d,scale)).SelectMany(l=>DrawingTextExport.Envelope(l,C)));
        if(doc.ModelSpace.Entities.Count>0) {var modelBounds=doc.ModelSpace.GetBoundingBox();extentPoints.Add(modelBounds.Min);extentPoints.Add(modelBounds.Max);}
        foreach(var reference in references) {extentPoints.Add(reference.Min);extentPoints.Add(reference.Max);}
        if(extentPoints.Count==0) extentPoints.Add(XYZ.Zero);
        foreach(var point in extentPoints) CheckBounds(point);
        var bounds=new BoundingBox(new XYZ(extentPoints.Min(p=>p.X),extentPoints.Min(p=>p.Y),0),new XYZ(extentPoints.Max(p=>p.X),extentPoints.Max(p=>p.Y),0));
        var referenceReports=DwgExternalReferences.Add(doc,references);
        var centerPoint = (bounds.Min+bounds.Max)*.5;
        var width = Math.Max(1,bounds.Max.X-bounds.Min.X); var height = Math.Max(1,bounds.Max.Y-bounds.Min.Y);
        doc.Header.ModelSpaceExtMin = bounds.Min; doc.Header.ModelSpaceExtMax = bounds.Max;
        doc.Header.ModelSpaceLimitsMin = new XY(bounds.Min.X,bounds.Min.Y); doc.Header.ModelSpaceLimitsMax = new XY(bounds.Max.X,bounds.Max.Y);
        var active = doc.VPorts[VPort.DefaultName]; active.Center = new XY(centerPoint.X,centerPoint.Y);
        active.ViewHeight = Math.Max(height,width/1.6)*1.12; active.AspectRatio = 1.6; active.ShowGrid = false;
        var (paperWidth,paperHeight) = Sheet(project.Settings);
        var left=(double)(options.Template?.LeftMargin ?? .5m); var right=(double)(options.Template?.RightMargin ?? .5m);
        var bottom=(double)(options.Template?.BottomMargin ?? 1.5m); var top=(double)(options.Template?.TopMargin ?? .5m);
        if(new[]{left,right,bottom,top}.Any(v=>v<0) || left+right>=paperWidth || bottom+top>=paperHeight) throw new ArgumentException("Template margins must leave a positive sheet viewport.");
        var viewWidth = paperWidth-left-right; var viewHeight = paperHeight-bottom-top;
        var fits = width <= viewWidth*scale && height <= viewHeight*scale;
        if (!fits) warnings.Add($"The drawing exceeds the sheet viewport at 1:{scale}. Model space is complete; the layout will clip. Choose a larger sheet or smaller plot scale in Drawing Parameters.");
        var layout = doc.Layouts[Layout.PaperLayoutName];
        // DWG plot media dimensions are millimeters, even when paper-space units are inches.
        layout.PaperWidth = paperWidth*25.4; layout.PaperHeight = paperHeight*25.4; layout.PaperUnits = PlotPaperUnits.Inches;
        layout.PaperSize = FormattableString.Invariant($"UserDefined_{paperWidth:0.###}x{paperHeight:0.###}_Inches");
        layout.SystemPrinterName = "None"; layout.PageName = "Joist Detailer"; layout.PlotType = PlotType.LayoutInformation;
        layout.NumeratorScale = 1; layout.DenominatorScale = 1;
        layout.Flags = PlotFlags.DrawViewportsFirst | PlotFlags.PrintLineweights;
        layout.MinLimits = new XY(0,0); layout.MaxLimits = new XY(paperWidth,paperHeight);
        layout.MinExtents = XYZ.Zero; layout.MaxExtents = new XYZ(paperWidth,paperHeight,0);
        layout.PaperViewport.Width = paperWidth; layout.PaperViewport.Height = paperHeight;
        layout.PaperViewport.Center = new XYZ(paperWidth/2,paperHeight/2,0);
        layout.PaperViewport.ViewCenter = new XY(paperWidth/2,paperHeight/2); layout.PaperViewport.ViewHeight = paperHeight;
        var viewCenter = project.Settings.CenterDrawing ? new XY(centerPoint.X,centerPoint.Y)
            : new XY(bounds.Min.X+viewWidth*scale/2,bounds.Min.Y+viewHeight*scale/2);
        var viewport = new Viewport { Center = new XYZ(left+viewWidth/2,bottom+viewHeight/2,0), Width = viewWidth,Height = viewHeight,
            ViewCenter = viewCenter,ViewHeight = viewHeight*scale,ViewDirection = XYZ.AxisZ,ViewTarget = XYZ.Zero,
            Layer = doc.Layers[ViewportLayer],ActiveStatus = 1,Status = ViewportStatusFlags.CurrentlyAlwaysEnabled | ViewportStatusFlags.ViewportZoomLocking };
        if(!options.AdditionalTitleBox) layout.AddViewport(viewport);
        void Paper(Entity e) { e.Layer = doc.Layers[SheetLayer]; e.Color = Color.ByLayer; e.LineWeight=e is TextEntity or MText ? (LineWeightType)18 : LineWeightType.ByLayer; doc.PaperSpace.Entities.Add(e); }
        DwgTemplateReport? templateReport=null;
        if(options.Template is null)
        {
        var border = new[] { new XYZ(.25,.25,0),new XYZ(paperWidth-.25,.25,0),new XYZ(paperWidth-.25,paperHeight-.25,0),new XYZ(.25,paperHeight-.25,0) };
        for (var i=0;i<4;i++) Paper(new Line(border[i],border[(i+1)%4]));
        var si=options.SheetInformation;
        var title = Text(project.ProjectName+" | "+(si?.Title ?? (plan is not null && plan.Title.Length>0 ? plan.Title : options.PlanId ?? "Grids"))+
            (si is not null ? " | Sheet "+si.SheetNumber+" | Rev "+si.Revision+" | Page "+si.Page+" of "+si.Pages : plan is null ? "" : " | Sheet "+plan.SheetNumber+" | Rev "+plan.Revision+(plan.Elevation is {} elevation ? " | EL "+elevation.ToArchitecturalExact() : "")),new XYZ(.5,1.05,0),.14);
        // Bound long title width within the printable border without changing its content.
        title.WidthFactor = Math.Min(1,(paperWidth-1)/Math.Max(1,title.Value.Length*.14*.75)); Paper(title);
        Paper(Text(options.AdditionalTitleBox ? "ADDITIONAL DRAWING PAGE | Blank drawing area for detailing in CAD" : $"MODEL: inches, 1:1 | VIEW: 1:{scale} | Joists/beams: reference lines; columns: symbols",new XYZ(.5,.78,0),.1));
        Paper(Text((options.AdditionalTitleBox?"No project members on this page; add details in CAD.":options.ExternalReferencesOnly?$"EXTERNAL REFERENCES ONLY | Linked DWGs: {references.Length}":$"Placed joists: {placed.Length} | Unplaced omitted: {omitted} | Pending marks: {pending}")+
            (options.AllowDraft ? " | DRAFT EXPORT" : " | FOR CAD REVIEW"),new XYZ(.5,.56,0),.1));
        var unverified = joists.Count(j => EngineeringChecks.Check(j.Definition,project.Catalog).Status != DesignationStatus.Valid);
        if(includeModel) Paper(Text($"REFERENCE CHECK: {joists.Length-unverified}/{joists.Length} pass recorded TL/LL criteria | ENGINEER REVIEW REQUIRED",new XYZ(.5,.35,0),.08));
        if (!fits) Paper(Text("LAYOUT CLIPS GEOMETRY - REVIEW MODEL SPACE",new XYZ(paperWidth/2,1.05,0),.08));
        }
        else
        {
            templateReport=DwgTemplates.Import(doc,options.Template,project,options.PlanId,options.Monochrome);
            if(templateReport.UnmappedTags.Length>0) warnings.Add("Template defaults retained for unmapped/constant tags: "+string.Join(", ",templateReport.UnmappedTags));
            warnings.Add("Imported static title block; verify template margins, fonts and plotted layout in CAD.");
        }
        void Note(string value,double y,double height=.09)
        {
            if(string.IsNullOrWhiteSpace(value)) return;
            var text=Text(value,new XYZ(.5,y,0),height);text.WidthFactor=Math.Min(1,(paperWidth-1)/Math.Max(1,text.Value.Length*height*.75));Paper(text);
        }
        // Reserve an explicit strip above the default title text; imported blocks receive metadata as attributes.
        if(options.Template is null && options.SheetInformation is {} sheetInfo)
        {
            Note(string.Join(" | ",new[]{sheetInfo.Status,sheetInfo.CheckingDate.Length>0?"Checked: "+sheetInfo.CheckingDate:"",sheetInfo.UseDate.Length>0?"Sent for use: "+sheetInfo.UseDate:""}.Where(s=>s.Length>0)),1.28);
            Note(sheetInfo.OfficeAddress,1.4,.08);
        }
        if(options.ShowPlanSize && !options.AdditionalTitleBox) Note(FormattableString.Invariant($"PLAN SIZE: {bounds.Max.X-bounds.Min.X:0.###} × {bounds.Max.Y-bounds.Min.Y:0.###} inches (drawing extents)"),paperHeight-.42,.08);
        doc.Header.PaperSpaceExtMin = XYZ.Zero; doc.Header.PaperSpaceExtMax = new XYZ(paperWidth,paperHeight,0);
        doc.Header.PaperSpaceLimitsMin = XY.Zero; doc.Header.PaperSpaceLimitsMax = new XY(paperWidth,paperHeight);
        return (doc,new(options.AdditionalTitleBox ? options.SheetInformation?.Title ?? "Additional title box" : options.PlanId ?? "Grids",doc.Header.Version.ToString(),placed.Length,omitted,supports.Length,
            axes.Length,nativeDimensionCount,pending,doc.Entities.Count,paperWidth,paperHeight,scale,fits,
            options.AllowDraft || omitted+pending+scheduleWarnings.Length == 0 && fits,warnings.Distinct().ToImmutableArray()) {Template=templateReport,OutputKind=options.AdditionalTitleBox?"AdditionalTitleBox":options.ExternalReferencesOnly?"ExternalReferencesOnly":"Drawing",ExternalReferences=referenceReports,PlanWidthInches=bounds.Max.X-bounds.Min.X,PlanHeightInches=bounds.Max.Y-bounds.Min.Y});
    }

    private static void UpdateDimensionBlock(DimensionLinear dimension,XYZ start,XYZ end,Length measurement,double labelOffset=0)
    {
        // ACadSharp 3.8 generates centered MTEXT without the linear dimension's
        // rotation or half-height clearance. Persist the intended native text
        // location and correct its initial block so it is readable before REGEN.
        var along=new XYZ(Math.Cos(dimension.Rotation),Math.Sin(dimension.Rotation),0);
        var normal=new XYZ(-along.Y,along.X,0);
        dimension.TextMiddlePoint=(start+end)*.5+along*labelOffset+normal*(dimension.Style.DimensionLineGap+dimension.Style.TextHeight*.5);
        dimension.IsTextUserDefinedLocation=true;
        dimension.UpdateBlock();
        // Use the known, finite projected model endpoints for the initial block.
        // ACadSharp 3.8's line intersection/normalization can generate NaN for
        // rotated dimensions or coincident extension origins. The native
        // dimension retains its editable references; AutoCAD can regenerate it.
        foreach(var entity in dimension.Block.Entities.Where(e=>e is not MText).ToArray()) dimension.Block.Entities.Remove(entity);
        void Line(XYZ a,XYZ b){CheckBounds(a);CheckBounds(b);dimension.Block.Entities.Add(new Line(a,b));}
        Line(start,end);
        var tick=(along+normal)*(dimension.Style.TickSize/Math.Sqrt(2));
        Line(start-tick,start+tick);Line(end-tick,end+tick);
        void Extension(XYZ origin,XYZ at,bool suppress)
        {
            if(suppress)return;
            var v=at-origin;var distance=Math.Sqrt(v.X*v.X+v.Y*v.Y);
            if(distance<1e-8)return;
            var direction=v*(1/distance);
            Line(origin+direction*dimension.Style.ExtensionLineOffset,at+direction*dimension.Style.ExtensionLineExtension);
        }
        Extension(dimension.FirstPoint,start,dimension.Style.SuppressFirstExtensionLine);
        Extension(dimension.SecondPoint,end,dimension.Style.SuppressSecondExtensionLine);
        foreach(var text in dimension.Block.Entities.OfType<MText>())
        {
            text.AlignmentPoint=along;
            // Persist the native override as well as its initial block, so CAD
            // regeneration retains entered text while measurement stays geometric.
            text.Value=string.IsNullOrEmpty(dimension.Text)
                ? measurement.Format(1 << dimension.Style.DecimalPlaces,MidpointRounding.AwayFromZero) : dimension.Text;
        }
    }

    public static (double Width,double Height) Sheet(ProjectSettings settings)
    {
        var (shortSide,longSide) = settings.SheetSize switch
        { SheetSize.Review11x17 => (11d,17d),SheetSize.Small18x24 => (18,24),SheetSize.AnsiD22x34 => (22,34),
          SheetSize.Engineering24x36 => (24,36),SheetSize.Large30x42 => (30,42),SheetSize.Large36x48 => (36,48),_ => throw new ArgumentException("Unknown sheet size.") };
        return settings.SheetOrientation == SheetOrientation.Landscape ? (longSide,shortSide) : (shortSide,longSide);
    }
    private static double C(Length length)
    {
        if (decimal.Abs(length.Inches) > (decimal)MaxCoordinate) throw new ArgumentException("DWG coordinates must stay within 100,000,000 inches of the project origin.");
        return (double)length.Inches;
    }
    private static XYZ Point(PlanPoint p) => new(C(p.X),C(p.Y),0);
    private static XYZ AxisPoint(GridAxis a,bool start) => Point(GridGeometry.Point(a,start?a.Start:a.End));
    private static void CheckBounds(XYZ p)
    {
        if (!double.IsFinite(p.X) || !double.IsFinite(p.Y) || Math.Abs(p.X) > MaxCoordinate || Math.Abs(p.Y) > MaxCoordinate)
            throw new ArgumentException("DWG drawing bounds are invalid or too far from the origin.");
    }
    private static string Clean(string s) => s.Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');
    private static Color Hex(string s) => new(byte.Parse(s.AsSpan(1,2),NumberStyles.HexNumber),byte.Parse(s.AsSpan(3,2),NumberStyles.HexNumber),byte.Parse(s.AsSpan(5,2),NumberStyles.HexNumber));
    private static void AddLayer(CadDocument doc,string name,bool plot)
    {
        if (doc.Layers.TryGetValue(name,out var existing)) { existing.PlotFlag = plot; return; }
        doc.Layers.Add(new Layer(name) { PlotFlag = plot,Color = new Color((short)7) });
    }
    private static void AddLineType(CadDocument doc,string name,double[] pattern)
    {
        var lineType = new LineType(name); foreach (var part in pattern) lineType.AddSegment(new LineType.Segment { Length = part });
        doc.LineTypes.Add(lineType);
    }
}
