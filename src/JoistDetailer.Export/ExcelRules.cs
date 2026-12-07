using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> RuleAndBeamSheets(ProjectSnapshot p)
    {
        if(p.AutomaticMarking is {} marking)yield return new("Automatic Marking","Optional project policy — exact modeled identities; issued labels protected",["Joist prefix","Tie prefix","Girder prefix","First number","Continuous tie numbering"],new[]{new[]{marking.JoistPrefix,marking.TiePrefix,marking.GirderPrefix,N(marking.StartNumber),marking.ContinuousTieNumbers.ToString()}}){NumericColumns=[3]};
        var placed=p.Joists.Where(j=>j.Placement is {} a && (a.Start.NormalOffset!=Length.Zero || a.End.NormalOffset!=Length.Zero)).ToArray();
        if(placed.Length>0)yield return new("Bearing Offsets","Exact signed normal offsets; positive is left of support Start → End",["Plan","Piece mark","Start support","End support","Start normal offset","End normal offset","Start X","Start Y","End X","End Y"],placed.Select(j=>{var a=j.Placement!;var ends=PlacementOperations.Resolve(a,p.Supports,j.PlanId);return new[]{j.PlanId,j.PieceMark,p.Supports.Single(s=>s.Id==a.Start.SupportId).Name,p.Supports.Single(s=>s.Id==a.End.SupportId).Name,L(a.Start.NormalOffset),L(a.End.NormalOffset),L(ends.Start.X),L(ends.Start.Y),L(ends.End.X),L(ends.End.Y)};})){MergeTitle=true,ColumnWidths=[24,18,22,22,24,24,20,20,20,20]};
        if(p.Catalog is {Calculation:CatalogCalculation.Sji2020Asd} referenceCatalog)
        {
            var kcs=p.Joists.Select(j=>(Joist:j,Evaluation:SjiReferenceChecks.Evaluate(j.Definition,referenceCatalog))).Where(x=>x.Evaluation.Kcs is not null).ToArray();
            if(kcs.Length>0)yield return new("KCS Screening","Uniform loads only; source and conservative span policy retained",["Plan","Mark","Designation","Table span","Moment demand kip-in","Moment capacity kip-in","Shear demand lb","Shear capacity lb","Gross inertia in4","Live deflection in","Allowed live deflection in","Shear factor","Span policy","Result"],kcs.Select(x=>{var k=x.Evaluation.Kcs!;return new[]{x.Joist.PlanId,x.Joist.PieceMark,x.Joist.Definition.Designation,L(x.Evaluation.TableSpan),N(k.MomentDemandKipInches),N(k.MomentCapacityKipInches),N(k.ShearDemandPounds),N(k.ShearCapacityPounds),N(k.GrossInertiaIn4),N(k.LiveDeflectionInches),N(k.AllowedLiveDeflectionInches),N(k.ShearDeflectionFactor),k.SpanAssumption,x.Evaluation.Check.Status.ToString()};})){NumericColumns=[4,5,6,7,8,9,10,11],MergeTitle=true,ColumnWidths=[18,14,20,22,25,25,24,24,24,24,28,16,80,24]};
        }
        var referenceRows=p.Annotations.Where(a=>a.BridgingReference is not null).ToArray();
        if(referenceRows.Length>0)yield return new("Bridging References","SJI 2020 reference layouts — design review required; scope and source in Bridging Sources",
            ["Plan","Tag","Status","Saved row count","Top chord ry","Property source","Span basis","Material","Quantity","Source","Fingerprint","Designation","Saved span","Table minimum rows","Maximum spacing","Regular spacing","Table horizontal force lb","Table diagonal force lb","Reference weld"],
            referenceRows.Select(a=>{var r=a.BridgingReference!;return new[]{a.Plan,a.Text,BridgingReferences.Status(p,a),N(r.RowCount),L(r.Inputs.TopChordRy),r.Inputs.PropertySource,r.Inputs.SpanBasis,a.Material,N(a.Quantity),"See Bridging Sources",r.Fingerprint,r.Designation,L(r.Span),N(r.Result.TableRows),L(r.Result.MaximumSpacing),L(r.Result.DrawingSpacing),N(r.Result.HorizontalForcePounds),N(r.Result.DiagonalForcePounds),r.Result.ReferenceWeld};})){NumericColumns=[3,8,13,16,17],MergeTitle=true,ColumnWidths=[18,14,42,20,18,50,60,45,14,24,68,18,20,22,24,24,28,28,24]};
        if(referenceRows.Length>0)yield return new("Bridging Sources","Saved reference sources and supported boundary",["Record","Value"],
            new[]{new[]{"Scope",BridgingReferences.Scope},new[]{"Layout policy","Equal intervals; confirmed uniform level bays through 60 ft. Both chords; explicit material. No capacity or erection approval."}}
                .Concat(referenceRows.GroupBy(a=>a.BridgingReference!.RunId).SelectMany(g=>new[]{new[]{"Run",g.Key.ToString()},new[]{"Plan / first tag",g.First().Plan+" / "+g.First().Text},new[]{"Reference",g.First().BridgingReference!.Source},new[]{"Fingerprint",g.First().BridgingReference!.Fingerprint}}))){MergeTitle=true,ColumnWidths=[24,110]};
        var levelJoists=p.Joists.Where(j=>j.BeamSlopeLink is not null).ToArray();
        if(levelJoists.Length>0)yield return new("Joist Bearing Levels","Interpolated beam datum plus explicit vertical offset; right minus left rise",
            ["Plan","Mark","Left beam","Right beam","Left offset","Right offset","Left bearing elevation","Right bearing elevation","Rise"],
            levelJoists.Select(j=>{var e=BeamSlopeLinks.Bearings(p,j);return new[]{j.PlanId,j.PieceMark,p.Supports.Single(s=>s.Id==j.Placement!.Start.SupportId).Name,p.Supports.Single(s=>s.Id==j.Placement!.End.SupportId).Name,L(j.BeamSlopeLink!.LeftOffset),L(j.BeamSlopeLink.RightOffset),L(e.Left),L(e.Right),L(e.Right-e.Left)};}));
        var marked=p.Joists.Where(j=>j.DesignMark is not null).Select(j=>new[]{j.PlanId,"Joist",j.PieceMark,j.DesignMark!,j.Definition.Designation})
            .Concat(p.Supports.Where(s=>s.DesignMark is not null).Select(s=>new[]{s.PlanId,"Girder",s.GirderMark?.PieceMark??"Unmarked",s.DesignMark!,s.Section??""})).ToArray();
        if(marked.Length>0)yield return new("Design Marks","Entered design labels and current assigned piece marks",["Plan","Kind","Piece mark","Design mark","Designation"],marked);
        var attachments=p.Joists.SelectMany(j=>BridgingPieceIdentity.Attachments(p,j.Id).Select(a=>new[]{j.PlanId,j.PieceMark,L(a.Station),a.Side,L(a.Bay),a.Kind.ToString(),a.Plane.ToString(),a.Type,a.Material,N(a.Quantity),a.Pattern})).ToArray();
        if(attachments.Length>0)yield return new("Bridging Attachments","Linked attachments included in piece identity; tags and display styles excluded",["Plan","Mark","Station","Side from start","Adjacent bay","Category","Plane","Type","Material","Quantity","Pattern"],attachments){NumericColumns=[9]};
        var sections=p.EndDetailLibrary.Where(t=>t.SmartSection?.Rules is not null).ToArray();
        if(sections.Length>0)yield return new("Section Rules","Formulas read raw inches; face conversion then explicit rounding",
            ["Library","Revision","Field","Formula","Rounding","Increment"],
            sections.SelectMany(t=>new[]{("EXT",t.SmartSection!.Rules!.EXT),("C",t.SmartSection!.Rules!.Clear),("SH",t.SmartSection!.Rules!.SH),("BCX",t.SmartSection!.Rules!.BCX)}.Where(r=>r.Item2 is not null).Select(r=>new[]{t.Name,t.Revision,r.Item1,r.Item2!.Formula??"Entered",r.Item2.Rounding.ToString(),L(r.Item2.Increment)})));
        var beams=p.Supports.Where(s=>s.BeamDetail is not null).ToArray();
        if(beams.Length>0)yield return new("Beam Details","Entered beam properties; unknown gauge, studs and levels remain blank",
            ["Plan","Mark","Gauge","Stud quantity","U orientation","HSS invert dimensions","Stud spacing","Stud symbol","Left level","Right level","Stud glyph","Symbol radius"],
            beams.Select(s=>{var d=s.BeamDetail!;return new[]{s.PlanId,s.Name,L(BeamWorkflows.Gauge(s)),N(BeamWorkflows.StudCount(s)),d.Orientation.ToString(),d.InvertHssDimensions.ToString(),L(d.StudLayout?.Spacing??d.StudSpacing),d.StudSymbol??"",L(BeamWorkflows.Elevation(p,s,true)),L(BeamWorkflows.Elevation(p,s,false)),d.StudGlyph.ToString(),L(d.StudSymbolRadius)};})){NumericColumns=[3]};
        var layouts=beams.Where(s=>BeamWorkflows.HasWorkflow(s.BeamDetail)).ToArray();
        if(layouts.Length>0)yield return new("Beam Layout","Plan-station spacing; level offsets resolve from named drawing plans; no shear design",
            ["Plan","Mark","Plan length","Drawn percent","Drawn start X","Drawn start Y","Drawn end X","Drawn end Y","Stud mode","Start clearance","End clearance","Left level reference","Left offset","Right level reference","Right offset","Displayed width","Gauge source"],
            layouts.Select(s=>{var d=s.BeamDetail!;var drawn=BeamWorkflows.DrawnSegment(s);string Level(BeamLevelReference? r)=>r is null?"Absolute":p.Plans.Single(x=>x.Id==r.PlanId).Name;
                return new[]{s.PlanId,s.Name,L(CurvedSupports.Length(s)),N(d.DrawnLengthPercent??100),L(drawn.Start.X),L(drawn.Start.Y),L(drawn.End.X),L(drawn.End.Y),d.StudLayout is null?"Manual":"Fixed plan spacing",L(d.StudLayout?.StartClearance),L(d.StudLayout?.EndClearance),Level(d.LeftLevelReference),L(d.LeftLevelReference?.Offset),Level(d.RightLevelReference),L(d.RightLevelReference?.Offset),L(s.DisplaySectionWidth),d.Gauge is not null?"Override":BeamWorkflows.Gauge(s) is null?"Unknown":"Published Gage"};})){NumericColumns=[3]};
        var studded=beams.Where(s=>s.BeamDetail!.StudLayout is not null).ToArray();
        if(studded.Length>0)yield return new("Beam Stud Layout","All geometric stations; shortened display hides symbols only, not quantities",
            ["Plan","Mark","Number","Station","Global X","Global Y","Symbol"],
            studded.SelectMany(s=>BeamWorkflows.Studs(s).Select(x=>new[]{s.PlanId,s.Name,N(x.Number),L(x.Station),L(x.Position.X),L(x.Position.Y),s.BeamDetail!.StudSymbol??""}))){NumericColumns=[2]};
    }
}
