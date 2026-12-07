using System.Globalization;
using System.Text;
using System.Xml;
using JoistDetailer.Core;

namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    internal sealed record Sheet(string Name,string Title,string[] Headers,IEnumerable<string[]> Rows)
    { public int[] NumericColumns {get;init;}=[]; public double[] ColumnWidths {get;init;}=[]; public bool MergeTitle {get;init;} }
    private static string L(Length? value) => value?.ToArchitecturalExact() ?? "";
    private static string N(decimal? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";
    private static (PlanPoint Start,PlanPoint End) Ends(ProjectSnapshot p,DrawingAnnotation a)
    { if(!a.IsLinkedBridging) return (a.Start,a.End); var points=LinkedBridging.Points(p,a); return (points[0],points[^1]); }
    internal static Sheet[] Create(ProjectSnapshot p) =>
    [
        new("Support Schedule","Recorded supports and joist girders; no capacity check",
            ["Plan","Name","Kind","Section","Division","Start X","Start Y","End X","End Y","Thickness","Start grid","End grid","Start column","End column","Section width override","Drawing section width","Width source"],
            p.Supports.Select(s => new[] { s.PlanId,s.Name,s.Kind.ToString(),s.Section ?? "",s.DivisionId,L(s.Start.X),L(s.Start.Y),L(s.End.X),L(s.End.Y),L(s.Thickness),s.StartGrid?.ToString() ?? "",s.EndGrid?.ToString() ?? "",s.StartColumn?.ToString() ?? "",s.EndColumn?.ToString() ?? "",L(s.SectionWidth),L(s.DisplaySectionWidth),s.SectionWidth is not null?"User override":s.DisplaySectionWidth is not null?ApprovedDesignations.CurrentRecord(s)!.SourceRecord:"Unknown" })),
        new("Reference Checks","Recorded uniform-load checks only; engineer review required",
            ["Mark","Plan","Designation","Span","TL lb/ft","LL lb/ft","Status","Reason","Catalog","Acknowledgement","Reviewer / reason","Selection provenance"],
            p.Joists.Select(j => { var check = EngineeringChecks.Check(j.Definition,p.Catalog); return new[] { j.PieceMark,j.PlanId,j.Definition.Designation,L(j.Definition.ReferenceLength),
                N(j.Definition.Loads?.TotalPlf),N(j.Definition.Loads?.LivePlf),check.Status.ToString(),check.Reason,check.CatalogVersion ?? "Missing",
                EngineeringChecks.IsCurrentAcceptance(j,p.Catalog) ? "Retained nonstandard" : j.NonStandardAcceptance is null ? "" : "Expired",
                j.NonStandardAcceptance is { } a ? a.Reviewer+" / "+a.Reason : "",j.ReferenceSelection is { } selection ? selection.CatalogId+" / "+selection.Edition+" / "+selection.SourcePage+(EngineeringChecks.IsCurrentSelection(j,p.Catalog) ? " (current inputs)" : " (inputs changed)") : "" }; })),
        new("Issue History","Archived drafting issues; not a structural approval",
            ["Revision","Recorded by","Purpose","UTC","Member ID","Plan","Sequence","Issued mark","Issued designation","Issued reference","Issued OAL","Signature"],
            p.Issues.SelectMany(i => i.Pieces.Select(j => new[] { i.Revision,i.Reviewer,i.Purpose,i.RecordedAt.ToUniversalTime().ToString("O"),j.Id.ToString(),j.Plan,j.Sequence,j.Mark,j.Definition.Designation,L(j.Definition.ReferenceLength),L(j.Definition.HorizontalOverallLength),j.Signature })
                .Concat(IssueHistory.ReadSnapshot(i).Supports.Where(s=>s.GirderDetail is not null).Select(s=>new[] {i.Revision,i.Reviewer,i.Purpose,i.RecordedAt.ToUniversalTime().ToString("O"),s.Id.ToString(),s.PlanId,s.DivisionId,s.GirderMark!.PieceMark,s.Section!,L(GirderDetailing.Span(s)),L(GirderDetailing.Overall(s)),s.GirderMark.Signature})))),
        new("Bridging Schedule","Manually specified bridging; no structural sizing or placement check",
            ["Plan","Tag","Category","Material","Qty","Start X","Start Y","End X","End Y","Plane","Division","Linked joists","Stations from start","Type code","Type description","Drawing line type","Tag height","Show tag","Tag offset X","Tag offset Y","Symbol pattern","V orientation"],
            p.Annotations.Where(a => a.IsBridging).Select(a => {var ends=Ends(p,a); return new[] { a.Plan,a.Text,a.Kind.ToString(),a.Material,a.Quantity.ToString(CultureInfo.InvariantCulture),L(ends.Start.X),L(ends.Start.Y),L(ends.End.X),L(ends.End.Y),a.BridgingPlane.ToString(),a.Division,string.Join(", ",a.Members.Select(id=>p.Joists.Single(j=>j.Id==id).PieceMark)),string.Join("; ",a.BridgingStations.Select(d=>L(d))),a.BridgingStyle?.TypeCode ?? "",BridgingTypes.All.FirstOrDefault(t=>t.Code==a.BridgingStyle?.TypeCode)?.Description ?? "",a.BridgingStyle is null?"Legacy":BridgingDrawing.LineType(a),a.BridgingStyle is {} bs?L(bs.TextHeight):"",a.BridgingStyle?.ShowLabel.ToString() ?? "",a.BridgingStyle is {} b?L(b.LabelOffset.X):"",a.BridgingStyle is {} c?L(c.LabelOffset.Y):"",a.BridgingStyle?.SymbolPattern.ToString()??"Standard",a.BridgingStyle?.VerticalOrientation.ToString()??"Regular" }; })),
        new("Drawing Annotations","Equipment weights are annotations; no automatic load distribution",
            ["Plan","Type","Text","Start X","Start Y","End X","End Y","Weight lb","Linked members","Text rotation degrees","Dot diameter"],
            p.Annotations.Select(a => { var ends=Ends(p,a); return new[] { a.Plan,a.Kind.ToString(),string.Join("; ",a.Geometry(p).Labels.Select(l => l.Text)),L(ends.Start.X),L(ends.Start.Y),L(ends.End.X),L(ends.End.Y),N(a.WeightPounds),string.Join(", ",a.Members.Select(id => p.Joists.FirstOrDefault(j => j.Id == id)?.PieceMark ?? p.Supports.Single(s => s.Id == id).Name)),N(a.TextRotationDegrees),a.Kind==AnnotationKind.DraftPoint?L(a.PointDiameter):"" }; })),
        new("Member Details","Individual recorded properties and end values",
            ["ID","Mark","Plan","Sequence","Slope description","Left type","Left clearance","Left depth","Left hole","Left BCX","Right type","Right clearance","Right depth","Right hole","Right BCX","Note revisions","Left template","Right template","Left follows current","Right follows current"],
            p.Joists.Select(j => new[] { j.Id.ToString(),j.PieceMark,j.PlanId,j.SequenceId,j.Definition.Slope ?? "",j.Definition.Left.SeatType ?? "",L(j.Definition.Left.Clearance),L(j.Definition.Left.BearingDepth),L(j.Definition.Left.SeatHole),L(j.Definition.Left.BottomChordExtension),j.Definition.Right.SeatType ?? "",L(j.Definition.Right.Clearance),L(j.Definition.Right.BearingDepth),L(j.Definition.Right.SeatHole),L(j.Definition.Right.BottomChordExtension),string.Join("; ",j.Definition.Notes.Select(n => n.Code+" / "+n.ContentRevision)),j.Definition.LeftTemplate?.ToString() ?? "",j.Definition.RightTemplate?.ToString() ?? "",j.FollowLeftTemplate.ToString(),j.FollowRightTemplate.ToString() })),
        .. GirderSheets(p),
        .. MarkupSheets(p),
        .. DimensionLabelSheets(p),
        .. SjiSheets(p),
        .. GeometrySheets(p),
        .. ConnectionSheets(p),
        .. SmartSectionSheets(p),
        .. SectionParameterSheets(p),
        .. RuleAndBeamSheets(p),
        .. DesignationSheets(p),
        .. p.Plans.IsEmpty ? Array.Empty<Sheet>() : new[] {new Sheet("Plan Register","Recorded elevations and sheet organization; elevations do not change member geometry",
            ["Plan","Title","Sheet","Revision","Elevation","Reference system","Scale","Sheet size","Orientation","Joists","Supports"],
            p.Plans.Select(plan=>new[] {plan.Name,plan.Title,plan.SheetNumber,plan.Revision,L(plan.Elevation),p.ReferenceSystems.FirstOrDefault(s=>s.Id==plan.ReferenceSystemId)?.Name ?? "",plan.Settings(p.Settings).DrawingScaleLabel,plan.Settings(p.Settings).SheetSize.ToString(),plan.Settings(p.Settings).SheetOrientation.ToString(),p.Joists.Count(j=>j.PlanId==plan.Name).ToString(CultureInfo.InvariantCulture),p.Supports.Count(s=>s.PlanId==plan.Name).ToString(CultureInfo.InvariantCulture)})) }
        ,.. GroupBarSheets(p)
        ,.. LinkedDimensionSheets(p)
        ,.. DeckLabelSheets(p)
        ,.. DeckSheets(p)
        ,.. p.ElementVisibility.IsEmpty ? Array.Empty<Sheet>() : new[]{new Sheet("Element Visibility","Per-level drawing suppression only; quantities and attachments remain unchanged",["Element ID","Element","Hidden levels"],p.ElementVisibility.Select(v=>new[]{v.ElementId.ToString(),DrawingVisibility.Label(p,v.ElementId),string.Join(", ",v.HiddenPlans)}))}
        ,.. BridgingDetailSheets(p)
        ,.. PersonalizedDimensionSheets(p)
        ,.. LeaderPathSheets(p)
        ,.. BridgingMaterialSheets(p)
        ,.. CurvedSupportSheets(p)
        ,.. BeamContinuationSheets(p)
        ,.. ColumnDetailSheets(p)
        ,.. p.AxisLevelDisplays.IsEmpty?Array.Empty<Sheet>():new[]{new Sheet("Axis Level Display","Per-level drawing extents and bubble offsets; structural geometry unchanged",["Axis ID","Level","Start","End","Start bubble X","Start bubble Y","End bubble X","End bubble Y"],p.AxisLevelDisplays.Select(r=>new[]{r.AxisId.ToString(),r.Plan,L(r.Start),L(r.End),r.StartBubbleOffset is {} a?L(a.X):"",r.StartBubbleOffset is {} b?L(b.Y):"",r.EndBubbleOffset is {} c?L(c.X):"",r.EndBubbleOffset is {} d?L(d.Y):""}))}
        ,.. CircularArcSheets(p)
        ,.. DraftPathSheets(p)
        ,.. DeckZoneSheets(p)
        ,.. WallSheets(p)
        ,.. MemberDrawingSheets(p)
    ];
    private static string ColumnName(int zeroBased){var n=zeroBased+1;var result="";while(n>0){n--;result=(char)('A'+n%26)+result;n/=26;}return result;}
    private static IEnumerable<Sheet> SmartSectionSheets(ProjectSnapshot p)
    {
        if(!p.EndDetailLibrary.Any(t=>t.SmartSection is not null))yield break;
        yield return new("Smart Sections","Entered K/LH section values; pictures do not establish structural capacities",
            ["Library","Revision","Current","Picture","Bearing","Family","EXT input","Type","BD","Min Clear","SH input","BCX input","Reference","Notes","Edge input","Offset input","TH","TH Type","Side","TH2"],
            p.EndDetailLibrary.Where(t=>t.SmartSection is not null).SelectMany(t=>(SmartSections.IsGirder(t)?new[]{("Girder",t.Detail)}:new[]{("K",t.SmartSection!.K),("LH",t.SmartSection!.LH)}).Select(pair=>new[]{t.Name,t.Revision,t.IsCurrent.ToString(),t.ConditionCode,string.Join(",",t.ApplicableSupports),pair.Item1,L(pair.Item2.TopExtension),pair.Item2.SeatType??"",L(pair.Item2.BearingDepth),L(pair.Item2.Clearance),L(pair.Item2.SeatHole),L(pair.Item2.BottomChordExtension),t.SmartSection!.Basis is null && t.ConditionCode=="607"?"Column face; per-end face distance required":t.SmartSection!.Basis is null && !SmartSections.NeedsFace(t)?"Reference centerline":SmartSections.BasisDescription(t),t.SmartSection!.Notes,L(pair.Item2.SectionParameters?.Edge),L(pair.Item2.SectionParameters?.Offset),L(pair.Item2.SectionParameters?.TH),pair.Item2.SectionParameters?.THType??"",pair.Item2.SectionParameters?.Side??"",L(pair.Item2.SectionParameters?.TH2)})));
        yield return new("Smart Section Assignments","Resolved centerline values; face distances are explicitly entered along each joist",
            ["Mark","Plan","End","Library","Revision","Picture","Family","Face distance","EXT resolved","BD","Min Clear","SH resolved","BCX resolved","Follow updates"],
            p.Joists.SelectMany(j=>new[]{true,false}.Select(left=>(j,left,r:left?j.Definition.LeftTemplate:j.Definition.RightTemplate,d:left?j.Definition.Left:j.Definition.Right)))
                .Where(a=>a.r is not null && p.EndDetailLibrary.Any(t=>string.Equals(t.Name,a.r.Name,StringComparison.OrdinalIgnoreCase) && t.Revision==a.r.Revision && t.SmartSection is not null))
                .Select(a=>new[]{a.j.PieceMark,a.j.PlanId,a.left?"Left":"Right",a.r!.Name,a.r.Revision,p.EndDetailLibrary.Single(t=>string.Equals(t.Name,a.r.Name,StringComparison.OrdinalIgnoreCase) && t.Revision==a.r.Revision).ConditionCode,SmartSections.Family(a.j.Definition.Designation)??"",L(a.r.FaceDistance),L(a.d.TopExtension),L(a.d.BearingDepth),L(a.d.Clearance),L(a.d.SeatHole),L(a.d.BottomChordExtension),(a.left?a.j.FollowLeftTemplate:a.j.FollowRightTemplate).ToString()}));
    }
    private static IEnumerable<Sheet> DimensionLabelSheets(ProjectSnapshot p)
    {
        if (!p.GridDimensions.Any(d => d.TextOverride is not null || d.LabelNormalOffset!=Length.Zero || d.LabelHeight is not null || d.LabelRotationDegrees is not null)) yield break;
        yield return new("Dimension Labels", "Custom labels do not change measured geometry",
            ["Dimension ID", "Reference system", "First axis", "Second axis", "Measured inches", "Measured distance", "Custom text", "Displayed text", "Label along offset", "Label normal offset", "Label height inches", "Relative label rotation degrees", "Resolved world rotation degrees"],
            p.GridDimensions.Select(d =>
            {
                var s = p.ReferenceSystems.Single(s => s.Id == d.ReferenceSystemId); var measured = GridDimensionOperations.Measure(s, d);
                return new[] { d.Id.ToString(), s.Name, s.Axes.Single(a => a.Id == d.FirstAxisId).Name, s.Axes.Single(a => a.Id == d.SecondAxisId).Name,
                    N(measured.Inches), L(measured), d.TextOverride ?? "", d.TextOverride ?? L(measured), L(d.LabelOffset), L(d.LabelNormalOffset),N(d.LabelHeight?.Inches),N(d.LabelRotationDegrees),N(GridDimensionLabels.Rotation(s,d)) };
            })) { NumericColumns = [4,10,11,12] };
    }
    private static IEnumerable<Sheet> GeometrySheets(ProjectSnapshot p)
    {
        var members=p.Joists.Where(j=>j.Definition.SlopeGeometry is not null || j.Definition.EndSkew is not null).ToArray();
        if(members.Length==0) yield break;
        yield return new("Slope and Skew","Drafting geometry in inches; blank means unknown; not manufacturer fabrication lengths or seat design",
            ["ID","Mark","Plan","Plan reference inches","Plan overall inches","Rise inches","Slope in per ft","Sloped reference inches","Sloped overall inches","Start tip elevation inches","End tip elevation inches","Start seat run inches","End seat run inches","Start seat width inches","End seat width inches","Start seat fall inches","End seat fall inches","Start skew ratio","End skew ratio","Start skew offset inches","End skew offset inches","Convention"],
            members.Select(j=>
            {
                var d=j.Definition; var g=JoistGeometry.Calculate(d); var input=d.SlopeGeometry;
                return new[] {j.Id.ToString(),j.PieceMark,j.PlanId,N(g.PlanReference.Inches),N(g.PlanOverall.Inches),N(g.Rise?.Inches),N(g.SlopePerFoot),N(g.SlopedReference?.Inches),N(g.SlopedOverall?.Inches),
                    N(g.StartTipElevation?.Inches),N(g.EndTipElevation?.Inches),N(input?.LeftSeatRun?.Inches),N(input?.RightSeatRun?.Inches),N(input?.LeftSeatWidth?.Inches),N(input?.RightSeatWidth?.Inches),N(g.LeftSeatFall?.Inches),N(g.RightSeatFall?.Inches),N(g.LeftSkewRatio),N(g.RightSkewRatio),N(g.LeftSkewOffset?.Inches),N(g.RightSkewOffset?.Inches),JoistGeometry.Convention};
            })) {NumericColumns=Enumerable.Range(3,18).ToArray()};
    }
    private static IEnumerable<Sheet> SjiSheets(ProjectSnapshot p)
    {
        if(p.Catalog is not {Calculation:CatalogCalculation.Sji2020Asd} catalog) yield break;
        yield return new("SJI Table Inputs","SJI 2020 ASD K/KCS/LH/DLH uniform-load screening; published reference, not project engineering approval",
            ["Mark","Plan","Designation","Reference inches","Span adjustment inches","Published span inches","Span assumption","TL includes joist weight","Live deflection denominator","Entered TL plf","Entered LL plf","Approx weight plf","Checked TL plf","Table TL capacity plf","Table L360 load plf","Allowed LL plf","Interpolated","Status","Source row","Catalog fingerprint","Source PDF SHA256"],
            p.Joists.Select(j=>
            {
                var d=j.Definition; var input=d.TableInputs; var e=SjiReferenceChecks.Evaluate(d,catalog);
                return new[] {j.PieceMark,j.PlanId,d.Designation,N(d.ReferenceLength.Inches),N(input?.SpanAdjustment.Inches),N(e.TableSpan?.Inches),input?.SpanNote ?? "",input?.TotalIncludesSelfWeight.ToString() ?? "",N(input?.LiveDeflectionRatio),
                    N(d.Loads?.TotalPlf),N(d.Loads?.LivePlf),N(e.Capacity?.ApproximateWeightPlf),N(e.CheckedTotalPlf),N(e.Capacity?.TotalCapacityPlf),N(e.Capacity?.LiveCapacityPlf),N(e.AllowedLivePlf),e.Interpolated.ToString(),e.Check.Status.ToString(),e.Capacity?.SourcePage ?? e.Check.Reason,catalog.Fingerprint(),catalog.SourceSha256 ?? ""};
            })) {NumericColumns=[3,4,5,8,9,10,11,12,13,14,15]};
    }
    private static IEnumerable<Sheet> MarkupSheets(ProjectSnapshot p)
    {
        if(!p.Annotations.Any(a=>a.IsDetailMarkup)) yield break;
        yield return new("Detail References","Live drawing references; dimensions are projections, diagrams are recorded properties only",
            ["Annotation ID","Plan","Type","Text","Detail","Sheet reference","Point","Linked member","Anchor location","Input X / offset","Input Y / offset","Resolved X","Resolved Y","Measurements","Direction","Text height","Custom dimension text","Displayed dimension text"],
            p.Annotations.Where(a=>a.IsDetailMarkup).SelectMany(a=>
            {
                var measure=string.Join("; ",a.Geometry(p).Dimensions.Select(d=>L(d.Measurement)));
                var anchors=a.DetailAnchors.IsEmpty?new[] {new DrawingAnchor(null,LabelAnchor.Start,a.Start)}:a.DetailAnchors.ToArray();
                return anchors.Select((t,i)=> {var point=t.Resolve(p,a.Plan); var member=t.MemberId ?? (a.Kind==AnnotationKind.JoistEndDiagram?a.Members[0]:(Guid?)null);
                    return new[] {a.Id.ToString(),a.Plan,a.Kind.ToString(),a.Text,a.DetailNumber,a.SheetReference,(i+1).ToString(CultureInfo.InvariantCulture),member is {} id?DetailMarkup.MemberSummary(p,id):"Free point",a.Kind==AnnotationKind.JoistEndDiagram?"Diagram origin":t.MemberId is null?"Absolute":t.Location.ToString(),L(t.Position.X),L(t.Position.Y),L(point.X),L(point.Y),measure,a.Kind==AnnotationKind.PointDimension?a.DimensionDirection.ToString():"",L(a.DetailTextHeight),a.DimensionTextOverride ?? "",a.Kind==AnnotationKind.PointDimension?string.Join("; ",a.Geometry(p).Dimensions.Select(d=>d.DisplayText)):""};});
            }));
    }
    private static IEnumerable<Sheet> GirderSheets(ProjectSnapshot p)
    {
        if(!p.Supports.Any(s=>s.GirderDetail is not null)) yield break;
        yield return new("Girder BOM","Recorded girder details; engineer-supplied values, no capacity check",
            ["Mark","Qty","Designation","Reference span","Horizontal OAL","Depth","Left EXT","Right EXT","Left type","Right type","Left C","Right C","Left BD","Right BD","Left SH","Right SH","Left BCX","Right BCX","Notes / revisions","Plan quantities","Support names","Division quantities"],
            GirderDetailing.Rows(p).Select(r=> {var s=r.Prototype; var d=s.GirderDetail!; var matching=p.Supports.Where(t=>t.GirderDetail is not null && string.Equals(t.GirderMark?.PieceMark,r.Mark,StringComparison.OrdinalIgnoreCase) && GirderDetailing.Signature(t)==GirderDetailing.Signature(s)).ToArray();
                return new[] {r.Mark,r.Quantity.ToString(CultureInfo.InvariantCulture),s.Section!,L(GirderDetailing.Span(s)),L(GirderDetailing.Overall(s)),L(d.Depth),L(d.Left.TopExtension),L(d.Right.TopExtension),d.Left.SeatType ?? "",d.Right.SeatType ?? "",L(d.Left.Clearance),L(d.Right.Clearance),L(d.Left.BearingDepth),L(d.Right.BearingDepth),L(d.Left.SeatHole),L(d.Right.SeatHole),L(d.Left.BottomChordExtension),L(d.Right.BottomChordExtension),string.Join("; ",d.Notes.Select(n=>n.Code+" / "+n.ContentRevision)),string.Join("; ",r.ByPlan.Select(q=>q.Key+": "+q.Value)),string.Join("; ",matching.Select(t=>t.PlanId+" / "+t.Name)),string.Join("; ",matching.GroupBy(t=>t.DivisionId).Select(g=>g.Key+": "+g.Count()))}; })) {NumericColumns=[1]};
        yield return new("Girder Panels","Explicit panel stations and optional loads; blank loads remain unknown",
            ["Plan","Support","Mark","Panel","Station from start","Total kips","Live kips","Plan X","Plan Y"],
            p.Supports.Where(s=>s.GirderDetail is not null).SelectMany(s=>s.GirderDetail!.Panels.OrderBy(t=>t.Station.Inches).Select(t=> {var point=GirderDetailing.PanelPosition(s,t.Station); return new[] {s.PlanId,s.Name,s.GirderMark!.PieceMark,t.Tag,L(t.Station),N(t.TotalKips),N(t.LiveKips),L(point.X),L(point.Y)};}))) {NumericColumns=[5,6]};
    }
    internal static string Xml(Sheet sheet)
    {
        var output = new StringBuilder(); using var w = XmlWriter.Create(output,new XmlWriterSettings { OmitXmlDeclaration = true });
        w.WriteStartElement("worksheet","http://schemas.openxmlformats.org/spreadsheetml/2006/main");
        w.WriteStartElement("sheetViews"); w.WriteStartElement("sheetView"); w.WriteAttributeString("workbookViewId","0");
        w.WriteStartElement("pane"); w.WriteAttributeString("ySplit","2"); w.WriteAttributeString("topLeftCell","A3"); w.WriteAttributeString("state","frozen"); w.WriteAttributeString("activePane","bottomLeft"); w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
        w.WriteStartElement("cols");
        for(var c=0;c<sheet.Headers.Length;c++){w.WriteStartElement("col");w.WriteAttributeString("min",(c+1).ToString(CultureInfo.InvariantCulture));w.WriteAttributeString("max",(c+1).ToString(CultureInfo.InvariantCulture));w.WriteAttributeString("width",(c<sheet.ColumnWidths.Length?sheet.ColumnWidths[c]:24).ToString(CultureInfo.InvariantCulture));w.WriteAttributeString("customWidth","1");w.WriteEndElement();}
        w.WriteEndElement();
        w.WriteStartElement("sheetData");
        var row = 0;
        foreach (var cells in new[] { new[] { sheet.Title },sheet.Headers }.Concat(sheet.Rows))
        {
            row++; w.WriteStartElement("row"); w.WriteAttributeString("r",row.ToString(CultureInfo.InvariantCulture));
            for (var c=0;c<cells.Length;c++)
            {
                w.WriteStartElement("c"); w.WriteAttributeString("r",$"{ColumnName(c)}{row}");
                // Excel numbers retain at most 15 significant digits. Keep longer recorded values as exact text.
                if(row>2 && sheet.NumericColumns.Contains(c) && cells[c].Length>0 && cells[c].Where(char.IsDigit).SkipWhile(ch=>ch=='0').Count()<=15)
                { w.WriteAttributeString("s","4"); w.WriteElementString("v",cells[c]); w.WriteEndElement(); continue; }
                w.WriteAttributeString("t","inlineStr"); w.WriteAttributeString("s",row<=2 ? "3" : "4");
                w.WriteStartElement("is"); w.WriteStartElement("t"); w.WriteString(new string(cells[c].Where(ch => ch is '\t' or '\n' or '\r' || ch >= ' ').ToArray()));
                w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
            }
            w.WriteEndElement();
        }
        w.WriteEndElement();
        if (row>2) { w.WriteStartElement("autoFilter"); w.WriteAttributeString("ref",$"A2:{ColumnName(sheet.Headers.Length-1)}{row}"); w.WriteEndElement(); }
        if(sheet.MergeTitle){w.WriteStartElement("mergeCells");w.WriteAttributeString("count","1");w.WriteStartElement("mergeCell");w.WriteAttributeString("ref",$"A1:{ColumnName(sheet.Headers.Length-1)}1");w.WriteEndElement();w.WriteEndElement();}
        w.WriteStartElement("pageMargins"); foreach (var side in new[] { "left","right","top","bottom","header","footer" }) w.WriteAttributeString(side,"0.25"); w.WriteEndElement();
        w.WriteStartElement("pageSetup"); w.WriteAttributeString("orientation","landscape"); w.WriteAttributeString("fitToWidth","1"); w.WriteAttributeString("fitToHeight","0"); w.WriteEndElement();
        w.WriteEndElement(); w.Flush(); return output.ToString();
    }
}
