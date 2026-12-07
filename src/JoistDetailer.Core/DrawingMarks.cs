namespace JoistDetailer.Core;

/// <summary>Drawing labels only; schedules and issued fabrication identity retain erection marks.</summary>
public static class DrawingMarks
{
    // Original system numbering is not stored in legacy rebuild files. This stable ID label is
    // explicitly a rebuild convention; never renumber or overwrite a fabrication mark to display it.
    public static string System(Guid id,string prefix)=>prefix+"-"+id.ToString("N");
    public static string Joist(ProjectSnapshot p,JoistInstance j)=>p.Information.MarkDisplay switch
    {ProjectMarkDisplay.Design=>j.DesignMark??"[No design mark]",ProjectMarkDisplay.System=>System(j.Id,"P"),_=>j.PieceMark};
    public static string Support(ProjectSnapshot p,SupportElement s)=>s.Kind!=SupportKind.JoistGirder?s.Name:p.Information.MarkDisplay switch
    {ProjectMarkDisplay.Design=>s.DesignMark??"[No design mark]",ProjectMarkDisplay.System=>s.Name,_=>GirderDetailing.Label(s)};
}
