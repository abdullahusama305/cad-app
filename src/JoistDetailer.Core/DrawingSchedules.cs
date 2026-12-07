using System.Collections.Immutable;
using System.Text.Json;
namespace JoistDetailer.Core;
public sealed record ScheduleTable(string[] Headers,ImmutableArray<string[]> Rows,ImmutableArray<string> Warnings);
public static class DrawingSchedules
{
    public static ScheduleTable Build(ProjectSnapshot p,DrawingAnnotation a)
    {
        var members=p.Joists.Where(j=>j.PlanId==a.Plan).ToArray(); var rows=ImmutableArray.CreateBuilder<string[]>(); var warnings=ImmutableArray.CreateBuilder<string>();
        string L(Length? value)=>value?.ToArchitecturalExact() ?? "—";
        if(a.Kind==AnnotationKind.NoteSchedule)
        {
            var entries=new Dictionary<string,NoteDefinition>(StringComparer.OrdinalIgnoreCase);
            foreach(var assignment in members.SelectMany(j=>j.Definition.Notes).Concat(p.Supports.Where(s=>s.PlanId==a.Plan && s.GirderDetail is not null).SelectMany(s=>s.GirderDetail!.Notes)).Distinct())
            {
                var note=p.NoteLibrary.FirstOrDefault(n=>string.Equals(n.Code,assignment.Code,StringComparison.OrdinalIgnoreCase)&&n.Revision==assignment.ContentRevision);
                if(note is null) { var warning=$"Unresolved note {assignment.Code} / {assignment.ContentRevision}"; warnings.Add(warning); rows.Add([assignment.Code,assignment.ContentRevision,warning]); }
                else entries.TryAdd(note.Code+"\0"+note.Revision,note);
            }
            if(a.IncludeTypicalNotes)
                foreach(var note in p.NoteLibrary.Where(n=>n.IsCurrent && (n.Type==ProjectNoteType.TypicalJoist && members.Length>0 || n.Type==ProjectNoteType.TypicalGirder && p.Supports.Any(s=>s.PlanId==a.Plan && s.Kind==SupportKind.JoistGirder)))) entries.TryAdd(note.Code+"\0"+note.Revision,note);
            foreach(var note in entries.Values.OrderBy(n=>n.Code,StringComparer.Ordinal).ThenBy(n=>n.Revision,StringComparer.Ordinal)) rows.Add([note.Code,note.Revision,note.Description]);
            return new(["Note","Revision","Description"],rows.ToImmutable(),warnings.Distinct().ToImmutableArray());
        }
        if(a.Kind==AnnotationKind.EndDetailSchedule)
        {
            var ends=members.SelectMany(j=>new[] {(Detail:j.Definition.Left,Reference:j.Definition.LeftTemplate),(Detail:j.Definition.Right,Reference:j.Definition.RightTemplate)})
                .GroupBy(e=>JsonSerializer.Serialize(e.Detail)+"|"+JsonSerializer.Serialize(e.Reference)).Select(g=>g.First()).ToArray();
            var manual=0;
            foreach(var end in ends.OrderBy(e=>e.Reference?.Name ?? "~",StringComparer.Ordinal).ThenBy(e=>e.Reference?.Revision,StringComparer.Ordinal))
            {
                var name=end.Reference?.Name ?? "Manual "+(++manual); var revision=end.Reference?.Revision ?? "—";
                if(end.Reference is {} r && !p.EndDetailLibrary.Any(t=>string.Equals(t.Name,r.Name,StringComparison.OrdinalIgnoreCase)&&t.Revision==r.Revision)) warnings.Add($"Unresolved end template {r.Name} / {r.Revision}");
                var d=end.Detail; rows.Add([name,revision,d.SeatType ?? "—",L(d.TopExtension),L(d.Clearance),L(d.BearingDepth),L(d.SeatHole),L(d.BottomChordExtension)]);
            }
            return new(["Detail","Rev","Type","EXT","C","BD","SH","BCX"],rows.ToImmutable(),warnings.ToImmutable());
        }
        if(a.Kind==AnnotationKind.JoistSchedule)
        {
            foreach(var row in BomProjection.BuildRows(p).Where(r=>r.ByPlan.ContainsKey(a.Plan)))
                rows.Add([row.PieceMark+(row.NeedsRemark?" *":""),row.ByPlan[a.Plan].ToString(System.Globalization.CultureInfo.InvariantCulture),ApprovedDesignations.Normalize(row.Definition.Designation),ProjectLengthDisplay.Format(row.Definition.HorizontalOverallLength,p.Information),string.Join(", ",row.Definition.Notes.Select(n=>n.Code))]);
            return new(["Mark","Qty","Designation","OAL","Notes"],rows.ToImmutable(),[]);
        }
        if(a.Kind==AnnotationKind.GirderSchedule)
        {
            foreach(var row in GirderDetailing.Rows(p).Where(r=>r.ByPlan.ContainsKey(a.Plan)))
                rows.Add([row.Mark+(row.NeedsRemark?" *":""),row.ByPlan[a.Plan].ToString(System.Globalization.CultureInfo.InvariantCulture),ApprovedDesignations.Normalize(row.Prototype.Section!),L(GirderDetailing.Overall(row.Prototype)),string.Join(", ",row.Prototype.GirderDetail!.Notes.Select(n=>n.Code))]);
            return new(["Mark","Qty","Girder","OAL","Notes"],rows.ToImmutable(),GirderDetailing.OutputIssues(p,a.Plan));
        }
        throw new ArgumentException("Choose a drawing schedule type.");
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation a)
    {
        var table=Build(p,a); if(table.Rows.Length>1000) throw new ArgumentException("A drawing schedule is limited to 1000 rows. Split the project into plans.");
        var ratios=a.Kind switch {AnnotationKind.NoteSchedule=>new[] {.16m,.14m,.70m},AnnotationKind.EndDetailSchedule=>new[] {.16m,.10m,.14m,.12m,.12m,.12m,.12m,.12m},_=>new[] {.15m,.10m,.20m,.25m,.30m}};
        var lines=ImmutableArray.CreateBuilder<DraftSegment>(); var labels=ImmutableArray.CreateBuilder<DraftLabel>();
        var widths=ratios.Select(r=>a.ScheduleWidth*r).ToArray(); var h=a.ScheduleTextHeight; var pad=h*.4m; var lineHeight=h*1.7m; var y=a.Start.Y;
        string[] Wrap(string text,Length width)
        {
            var limit=Math.Max(1,(int)decimal.Floor((width-pad*2).Inches/(h.Inches*1.2m))); var result=new List<string>();
            foreach(var paragraph in text.Replace("\r","").Split('\n'))
            {
                var value=paragraph; if(value.Length==0) result.Add("");
                while(System.Globalization.StringInfo.ParseCombiningCharacters(value) is var indexes && indexes.Length>limit)
                { var boundary=indexes[limit]; var take=value.LastIndexOf(' ',boundary-1,boundary); if(take<=0) take=boundary; result.Add(value[..take]); value=value[take..].TrimStart(); }
                if(value.Length>0) result.Add(value);
            }
            return result.ToArray();
        }
        void Row(string[] values,Length[] sizes)
        {
            var content=values.Select((v,i)=>Wrap(v,sizes[i])).ToArray(); var rowHeight=lineHeight*content.Max(c=>c.Length)+pad*2; var x=a.Start.X;
            lines.Add(new(new(a.Start.X,y),new(a.Start.X+a.ScheduleWidth,y)));
            for(var c=0;c<values.Length;c++)
            {
                lines.Add(new(new(x,y),new(x,y-rowHeight)));
                for(var n=0;n<content[c].Length;n++) { if(labels.Count>=10000) throw new ArgumentException("Schedule exceeds 10,000 text lines; shorten notes or split plans."); labels.Add(new(new(x+pad,y-pad-h-lineHeight*n),content[c][n]) {TextHeight=h}); }
                x+=sizes[c];
            }
            lines.Add(new(new(x,y),new(x,y-rowHeight))); y-=rowHeight;
        }
        Row([a.Text.Length>0?a.Text:a.Kind.ToString()],[a.ScheduleWidth]); Row(table.Headers,widths);
        foreach(var row in table.Rows) Row(row,widths);
        if(table.Rows.IsEmpty) Row(["No matching records on this plan."],[a.ScheduleWidth]);
        lines.Add(new(new(a.Start.X,y),new(a.Start.X+a.ScheduleWidth,y)));
        return new(lines.ToImmutable(),labels.ToImmutable(),[]);
    }
}
