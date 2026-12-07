using JoistDetailer.Core;

namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> ConnectionSheets(ProjectSnapshot p)
    {
        var placed=SeatConnections.Ends(p).Where(e=>e.End.Connection is not null).ToArray();
        var records=placed.Select(e=>(Scope:e.Member,Id:e.Id.ToString(),e.Plan,e.Mark,End:e.Left?"Start":"End",Connection:e.End.Connection!))
            .Concat(p.EndDetailLibrary.Where(t=>t.Detail.Connection is not null).Select(t=>(Scope:"Template",Id:t.Name+" / "+t.Revision,Plan:"",Mark:t.Name,End:t.Revision,Connection:t.Detail.Connection!))).ToArray();
        if(records.Length>0)
        {
            yield return new("Seat Connections","Entered end geometry; dimensions in inches; blank means unknown. Rectangular seats only; no connection capacity check.",
                ["Scope","Member ID / template","Plan","Mark","End / revision","Length in","Width in","Thickness in","Bearing in","Detail reference","Notes"],
                records.Select(e=>new[] {e.Scope,e.Id,e.Plan,e.Mark,e.End,N(e.Connection.Length.Inches),N(e.Connection.Width.Inches),N(e.Connection.Thickness?.Inches),N(e.Connection.BearingLength?.Inches),e.Connection.DetailReference,e.Connection.Notes})) {NumericColumns=[5,6,7,8]};
            yield return new("Bolt Holes","One row per entered bolt/hole. Local X from outer end into member, Y from near side; geometric fit only.",
                ["Scope","Member ID / template","Plan","Mark","End / revision","Hole","X in","Y in","Bolt diameter in","Grade","Hole shape","Width in","Length in","Installation"],
                records.Where(e=>e.Connection.Bolts is not null).SelectMany(e=>e.Connection.Bolts!.Centers().Select((c,i)=>new[] {e.Scope,e.Id,e.Plan,e.Mark,e.End,(i+1).ToString(),N(c.X.Inches),N(c.Y.Inches),N(e.Connection.Bolts!.BoltDiameter.Inches),e.Connection.Bolts.BoltGrade,e.Connection.Bolts.Shape.ToString(),N(e.Connection.Bolts.HoleWidth.Inches),N(e.Connection.Bolts.HoleLength.Inches),e.Connection.Bolts.Installation.ToString()}))) {NumericColumns=[5,6,7,8,11,12]};
            yield return new("Seat Welds","Entered centered longitudinal fillets only; quantities are not strength checks or AWS symbols.",
                ["Scope","Member ID / template","Plan","Mark","End / revision","Leg in","Length per side in","Sides","Lines","Total length in","Electrode","Installation"],
                records.Where(e=>e.Connection.Weld is not null).Select(e=> {var w=e.Connection.Weld!; return new[] {e.Scope,e.Id,e.Plan,e.Mark,e.End,N(w.Leg.Inches),N(w.LengthPerSide.Inches),w.Sides.ToString(),w.LineCount.ToString(),N(w.TotalLength.Inches),w.Electrode,w.Installation.ToString()};})) {NumericColumns=[5,6,8,9]};
            var connections=placed.Select(e=>e.End.Connection!).ToArray();
            yield return new("Connection Quantities","Per recorded member end; templates excluded. Washers/nuts, weld volume and capacity are not inferred.",
                ["Item","Diameter / leg in","Grade / electrode","Installation","Quantity","Unit"],
                connections.Where(c=>c.Bolts is not null).Select(c=>c.Bolts!).GroupBy(b=>new {b.BoltDiameter,b.BoltGrade,b.Installation}).Select(g=>new[] {"Bolt",N(g.Key.BoltDiameter.Inches),g.Key.BoltGrade,g.Key.Installation.ToString(),g.Sum(b=>b.Rows*b.Columns).ToString(),"each"})
                .Concat(connections.Where(c=>c.Weld is not null).Select(c=>c.Weld!).GroupBy(w=>new {w.Leg,w.Electrode,w.Installation}).Select(g=>new[] {"Fillet weld",N(g.Key.Leg.Inches),g.Key.Electrode,g.Key.Installation.ToString(),N(g.Sum(w=>w.TotalLength.Inches)),"in"}))) {NumericColumns=[1,4]};
        }
        var references=p.Joists.SelectMany(j=>new[] {(j,Left:true,End:j.Definition.Left),(j,Left:false,End:j.Definition.Right)}).Where(e=>e.End.DepthReference is not null).ToArray();
        if(references.Length>0) yield return new("Seat Depth References","Published reference depths only; changed geometry retains the entered depth and flags the reference stale.",
            ["Member ID","Mark","Plan","End","Rule","RP in","Recorded depth in","Reference depth in","Status","Source","Input fingerprint"],
            references.Select(e=>new[] {e.j.Id.ToString(),e.j.PieceMark,e.j.PlanId,e.Left?"Start":"End",e.End.DepthReference!.Rule.ToString(),N(e.End.DepthReference.ReactionPosition?.Inches),N(e.End.BearingDepth?.Inches),N(e.End.DepthReference.Depth.Inches),SeatDepthReferences.Status(e.j.Definition,e.Left),e.End.DepthReference.Source,e.End.DepthReference.Fingerprint})) {NumericColumns=[5,6,7]};
    }
}
