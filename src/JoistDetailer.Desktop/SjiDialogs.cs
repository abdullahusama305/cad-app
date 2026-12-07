using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public sealed class SjiInputDialog : DetailingOperationDialog
{
    public SjiInputDialog(ProjectWorkspace w,Guid[] ids,Action changed) : base("SJI table inputs",800,690)
    {
        var original=w.Project.Joists.Single(j=>j.Id==ids[0]).Definition.TableInputs;
        Message($"{ids.Length} selected joists. Published table span = drawing reference length + the adjustment below. The adjustment follows future reference-length edits. Confirm the support convention using SJI 100-2020 Figure 5.2-1; horizontal overall length and design length are different quantities.");
        Message("Example assumptions: a matching steel centerline reference uses 0 inches adjustment. An inside-face clear span requires the applicable clear bearing lengths at both ends. These are not inferred from extensions or support thickness.");
        var adjustment=TextField("Adjustment to reference length",original?.SpanAdjustment.ToArchitecturalExact() ?? "0\"");
        var note=TextField("Record the span convention / assumption",original?.SpanNote ?? "Steel support centerline reference used as published table span");
        var weight=Choice("Entered TL self-weight treatment",["TL already includes joist self-weight","Add the candidate's approximate tabulated joist weight"],original?.TotalIncludesSelfWeight==false?1:0);
        var ratio=TextField("Live-load deflection denominator (L / value)",(original?.LiveDeflectionRatio ?? 360).ToString(CultureInfo.InvariantCulture));
        Message("Use unfactored uniform service TL/LL in lb/ft, including all applicable accessory/building loads. KCS uses published moment/shear and gross inertia with 15% shear deformation; DLH includes published short-span rules. This profile does not screen LRFD, concentrated loads, slopes, uplift or connections.");
        var rows=new DataGrid {IsReadOnly=true,AutoGenerateColumns=true,Height=160}; Fields.Children.Add(rows);
        void Preview()
        {
            try { var delta=Length.Parse(adjustment.Text); rows.ItemsSource=w.Project.Joists.Where(j=>ids.Contains(j.Id)).Select(j=>new {j.PieceMark,j.PlanId,Reference=j.Definition.ReferenceLength.ToArchitecturalExact(),PublishedSpan=(j.Definition.ReferenceLength+delta).ToArchitecturalExact()}).ToArray(); Error.Text=""; }
            catch(Exception ex) when(MainWindow.IsUserError(ex)) {rows.ItemsSource=null; Error.Text=ex.Message;}
        }
        adjustment.TextChanged+=(_,_)=>Preview(); Preview();
        Accept.Content="Apply inputs";
        Accept.Click+=(_,_)=>Commit(()=> {w.SetTableInputs(ids,new(Length.Parse(adjustment.Text),weight.SelectedIndex==0,decimal.Parse(ratio.Text,CultureInfo.InvariantCulture),note.Text.Trim())); changed();});
    }
}

public sealed class SjiBatchDialog : DetailingOperationDialog
{
    public SjiBatchDialog(ProjectWorkspace w,Guid[] ids,bool seats,Action changed) : base(seats?"Standard non-sloping seat depths":"Batch SJI candidates",1120,800)
    {
        Message(seats ? "SJI 100-2020 Tables 5.4-1/2/3. Apply standard bearing-seat depth only where this standard end condition is appropriate. The minimum steel bearing and plate widths shown are reference values; plate design and anchorage remain separate."
            : "Choose the lightest published candidate that passes the recorded uniform service loads within your series and nominal-depth range. This is a screening workflow; existing end details must be reviewed after a designation changes.");
        var series=TextField("Family or depth + family (K, KCS, LH, DLH, 24K, 24LH, 52DLH)","K");
        var min=TextField("Minimum nominal depth (blank = no minimum)",""); var max=TextField("Maximum nominal depth (blank = no maximum)","");
        var left=Check("Left end",true); var right=Check("Right end",true); var replace=Check("Replace existing bearing-seat depths",false);
        if(seats) {series.IsEnabled=false; min.IsEnabled=false; max.IsEnabled=false;} else {left.IsEnabled=false; right.IsEnabled=false; replace.IsEnabled=false;}
        DetailingPreview? pending=null;
        var button=new Button {Content="Preview changes",HorizontalAlignment=HorizontalAlignment.Left}; Fields.Children.Add(button);
        var summary=Message("Preview before applying. One Undo restores the whole operation.");
        var rows=new DataGrid {IsReadOnly=true,AutoGenerateColumns=true,Height=280}; Fields.Children.Add(rows);
        Accept.Content="Apply preview"; Accept.IsEnabled=false;
        void Clear() {pending=null; Accept.IsEnabled=false; rows.ItemsSource=null; summary.Text="Inputs changed. Preview again.";}
        min.TextChanged+=(_,_)=>Clear(); max.TextChanged+=(_,_)=>Clear(); series.TextChanged+=(_,_)=>Clear();
        foreach(var check in new[] {left,right,replace}) {check.Checked+=(_,_)=>Clear(); check.Unchecked+=(_,_)=>Clear();}
        button.Click+=(_,_)=>
        {
            try
            {
                pending=seats?w.PreviewStandardSeats(ids,left.IsChecked==true,right.IsChecked==true,replace.IsChecked==true)
                    :w.PreviewTableCandidates(ids,series.Text.Trim(),string.IsNullOrWhiteSpace(min.Text)?null:Length.Parse(min.Text),string.IsNullOrWhiteSpace(max.Text)?null:Length.Parse(max.Text));
                rows.ItemsSource=pending.Result.Joists.Where(j=>ids.Contains(j.Id)).Select(j=>
                {
                    var before=pending.Source.Joists.Single(x=>x.Id==j.Id); var standard=SjiStandardEnds.For(j.Definition,pending.Result.Catalog);
                    var check=SjiReferenceChecks.Evaluate(j.Definition,pending.Result.Catalog!);
                    return new {j.PieceMark,j.PlanId,Before=before.Definition.Designation,After=j.Definition.Designation,
                        LeftBefore=before.Definition.Left.BearingDepth?.ToArchitecturalExact(),LeftAfter=j.Definition.Left.BearingDepth?.ToArchitecturalExact(),
                        RightBefore=before.Definition.Right.BearingDepth?.ToArchitecturalExact(),RightAfter=j.Definition.Right.BearingDepth?.ToArchitecturalExact(),
                        Weight=check.Capacity?.ApproximateWeightPlf,StandardClearBearing=standard.ClearBearingLength.ToArchitecturalExact(),MinimumSteelBearing=standard.MinimumBearingOnSteel.ToArchitecturalExact(),
                        MinimumPlateWidth=standard.MinimumPlateWidth.ToArchitecturalExact(),Result=seats?standard.Source:check.Check.Reason};
                }).ToArray();
                summary.Text=pending.Description; Error.Text=""; Accept.IsEnabled=true;
            }
            catch(Exception ex) when(MainWindow.IsUserError(ex)) {Clear(); Error.Text=ex.Message;}
        };
        Accept.Click+=(_,_)=>Commit(()=> {w.ApplyDetailing(pending ?? throw new ArgumentException("Preview first.")); changed();});
    }
}
