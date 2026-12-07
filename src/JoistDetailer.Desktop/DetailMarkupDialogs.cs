using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class DetailMarkupDialog : DetailingOperationDialog
{
    private sealed record MemberChoice(Guid? Id,string Name) {public override string ToString()=>Name;}
    private sealed class AnchorEditor : StackPanel
    {
        private readonly ComboBox member,location; private readonly TextBox x,y;
        public AnchorEditor(ProjectWorkspace w,DrawingAnchor anchor,string title)
        {
            Children.Add(new TextBlock {Text=title,FontWeight=FontWeights.Bold,Margin=new(0,10,0,5)});
            var choices=new[] {new MemberChoice(null,"Free drawing point")}.Concat(w.Supports.Select(s=>new MemberChoice(s.Id,s.PlanId+" / "+s.Name+" / "+s.Kind)))
                .Concat(w.Project.Joists.Where(j=>j.Placement is not null).Select(j=>new MemberChoice(j.Id,j.PlanId+" / "+j.PieceMark+" / Joist"))).ToArray();
            member=new ComboBox {ItemsSource=choices,SelectedItem=choices.FirstOrDefault(c=>c.Id==anchor.MemberId) ?? choices[0],Margin=new(0,3,0,6)}; Children.Add(member);
            location=new ComboBox {ItemsSource=Enum.GetValues<LabelAnchor>(),SelectedItem=anchor.Location,Margin=new(0,3,0,6)}; Children.Add(location);
            var caption=new TextBlock(); Children.Add(caption);
            var row=new Grid(); row.ColumnDefinitions.Add(new()); row.ColumnDefinitions.Add(new());
            x=new TextBox {Text=anchor.Position.X.ToArchitecturalExact(),ToolTip="X coordinate / offset"}; y=new TextBox {Text=anchor.Position.Y.ToArchitecturalExact(),ToolTip="Y coordinate / offset"}; Grid.SetColumn(y,1); row.Children.Add(x); row.Children.Add(y); Children.Add(row);
            void Update() {var linked=(member.SelectedItem as MemberChoice)?.Id is not null; location.IsEnabled=linked; caption.Text=linked?"X / Y offsets from linked member point":"Absolute drawing X / Y";}
            member.SelectionChanged+=(_,_)=>Update(); Update();
        }
        public DrawingAnchor Read()=>new((member.SelectedItem as MemberChoice)?.Id,(LabelAnchor)location.SelectedItem,new(Length.Parse(x.Text),Length.Parse(y.Text)));
    }
    public DetailMarkupDialog(ProjectWorkspace w,string plan,Guid[] selected,DrawingAnnotation? original,AnnotationKind kind,Action changed) : base(kind switch {AnnotationKind.LeaderNote=>"Linked leader note",AnnotationKind.DetailCallout=>"Detail / sheet callout",AnnotationKind.PointDimension=>"Point-to-point dimension",AnnotationKind.SeatConnectionDiagram=>"Seat connection diagram",_=>"Joist end-detail diagram"},820,880)
    {
        var id=original?.Id ?? Guid.NewGuid(); var actual=original?.Kind ?? kind;
        Message("Free points keep absolute coordinates. Member points follow their start, midpoint or end plus an exact X/Y offset. Select members in the drawing before opening to prefill links. Preview before Apply; Undo restores the operation.");
        var plans=DrawingPlans.Names(w.Project).Cast<object>().ToArray(); if(plans.Length==0) plans=[plan];
        var planBox=Choice("Plan",plans); planBox.SelectedItem=original?.Plan ?? plan;
        var x=TextField(actual==AnnotationKind.PointDimension?"Dimension line X (used for vertical dimension)":"Label / diagram X",original?.Start.X.ToArchitecturalExact() ?? "-10'");
        var y=TextField(actual==AnnotationKind.PointDimension?"Dimension line Y (used for horizontal dimension)":"Label / diagram Y",original?.Start.Y.ToArchitecturalExact() ?? "50'");
        var height=TextField("Text height in model units",original?.DetailTextHeight.ToArchitecturalExact() ?? (actual==AnnotationKind.SeatConnectionDiagram?"1\"":"6\""));
        var anchors=new List<AnchorEditor>(); ComboBox? joist=null,direction=null; TextBox? number=null,sheet=null,note=null,dimensionText=null,trackingAngle=null; CheckBox? summary=null; ComboBox? end=null;
        if(actual is AnnotationKind.JoistEndDiagram or AnnotationKind.SeatConnectionDiagram)
        {
            Message("Shows the recorded reference and horizontal overall lengths, end fields, templates and note revisions. Seat connection diagrams show entered rectangular outlines, holes/slots and weld lines in local coordinates; no connection strength is inferred.");
            var choices=(actual==AnnotationKind.SeatConnectionDiagram?SeatConnections.Ends(w.Project).Where(e=>e.End.Connection is not null).Select(e=>new MemberChoice(e.Id,e.Plan+" / "+e.Mark+" / "+e.Member)).Distinct():w.Project.Joists.Select(j=>new MemberChoice(j.Id,j.PlanId+" / "+j.PieceMark+" / "+j.Definition.Designation))).ToArray();
            if(actual==AnnotationKind.SeatConnectionDiagram) end=Choice("End to detail",new object[] {"Start","End"},original?.ConnectionAtStart==false?1:0);
            joist=Choice(actual==AnnotationKind.SeatConnectionDiagram?"Member":"Joist",choices.Cast<object>().ToArray()); var target=original?.Members.FirstOrDefault() ?? selected.FirstOrDefault(); joist.SelectedItem=choices.FirstOrDefault(j=>j.Id==target) ?? choices.FirstOrDefault();
        }
        else
        {
            var count=actual==AnnotationKind.PointDimension?2:1;
            for(var i=0;i<count;i++)
            {
                var member=selected.Length==0?(Guid?)null:selected[Math.Min(i,selected.Length-1)];
                var a=original is not null?original.DetailAnchors[i]:new DrawingAnchor(member,actual==AnnotationKind.PointDimension?(i==0?LabelAnchor.Start:LabelAnchor.End):LabelAnchor.Midpoint,member is null?new(new(i*120),Length.Zero):default);
                var editor=new AnchorEditor(w,a,count==1?"Leader arrow point":"Measured point "+(i+1)); Fields.Children.Add(editor); anchors.Add(editor);
            }
            if(actual==AnnotationKind.PointDimension)
            {
                direction=Choice("Measurement direction",Enum.GetValues<DimensionDirection>().Cast<object>().ToArray(),(int)(original?.DimensionDirection ?? DimensionDirection.Horizontal));
                trackingAngle=TextField("Projected angle in degrees (blank uses direction above)",original?.LinearDimensionAngleDegrees?.ToString(CultureInfo.InvariantCulture) ?? "");
                direction.SelectionChanged+=(_,_)=>{trackingAngle.Text="";trackingAngle.IsEnabled=direction.SelectedItem is not DimensionDirection.Aligned;};trackingAngle.IsEnabled=direction.SelectedItem is not DimensionDirection.Aligned;
                dimensionText=TextField("Custom dimension text (blank shows the measurement)",original?.DimensionTextOverride ?? "");
                if (original is not null) Message("Measured distance: " + original.Geometry(w.Project).Dimensions.Single().Measurement.ToArchitecturalExact());
            }
            if(actual==AnnotationKind.DetailCallout) {number=TextField("Detail number",original?.DetailNumber ?? ""); sheet=TextField("Sheet reference",original?.SheetReference ?? "");}
            else {note=TextField(actual==AnnotationKind.LeaderNote?"Note text (multiple lines supported)":"Optional dimension caption",original?.Text ?? ""); note.AcceptsReturn=true; note.Height=80; note.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;}
            if(actual==AnnotationKind.LeaderNote) summary=Check("Include live member mark and designation",original?.ShowMemberSummary ?? true);
        }
        PreviewOperation(()=>
        {
            var references=anchors.Select(a=>a.Read()).ToImmutableArray();
            var members=actual is AnnotationKind.JoistEndDiagram or AnnotationKind.SeatConnectionDiagram?ImmutableArray.Create((joist?.SelectedItem as MemberChoice)?.Id ?? throw new ArgumentException("Choose a joist.")):DetailMarkup.References(references);
            var a=new DrawingAnnotation(id,planBox.SelectedItem as string ?? throw new ArgumentException("Choose a plan."),actual,new(Length.Parse(x.Text),Length.Parse(y.Text)),default,note?.Text ?? "","",1,null,members)
            {ConnectionAtStart=end?.SelectedIndex!=1,DetailAnchors=references,DetailTextHeight=Length.Parse(height.Text),DetailNumber=number?.Text.Trim() ?? "",SheetReference=sheet?.Text.Trim() ?? "",ShowMemberSummary=summary?.IsChecked==true,DimensionDirection=direction?.SelectedItem is DimensionDirection d?d:DimensionDirection.Horizontal};
            a = a with { DimensionTextOverride = DimensionText.Normalize(dimensionText?.Text),LinearDimensionAngleDegrees=string.IsNullOrWhiteSpace(trackingAngle?.Text)?null:decimal.Parse(trackingAngle.Text,CultureInfo.InvariantCulture) };
            return w.PreviewDetailMarkup(a);
        },p=> {w.ApplyDetailing(p); changed();});
    }
}
public sealed class DetachMarkupDialog : DetailingOperationDialog
{
    public DetachMarkupDialog(ProjectWorkspace w,Guid id,Action changed) : base("Detach annotation references",720,480)
    {Message("Keep the current points and note text as free drafting information. Future member moves or re-marking will no longer update this annotation."); PreviewOperation(()=>w.PreviewDetachMarkup(id),p=> {w.ApplyDetailing(p); changed();});}
}
