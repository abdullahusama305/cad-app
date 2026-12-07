using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class BeamPropertiesDialog : OperationDialog
{
    internal bool ReviewInputInvalid=>Error.Text.Length>0;
    public BeamPropertiesDialog(ProjectWorkspace w,SupportElement beam,Action changed,bool isNew=false,Guid? coordinateReference=null):base((beam.Curve is null?"Beam - ":"Arched Beam - ")+beam.Name,670,750)
    {
        FontSize=11;MinWidth=610;var source=w.Project;var detail=beam.BeamDetail;
        StackPanel Group(Panel parent,string title){var panel=new StackPanel();parent.Children.Add(new GroupBox {Header=title,Content=panel,Padding=new Thickness(6),Margin=new Thickness(0,2,0,3)});return panel;}
        var general=Group(Fields,"General");var split=new Grid();split.ColumnDefinitions.Add(new(){Width=new GridLength(2,GridUnitType.Star)});split.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});general.Children.Add(split);
        var data=new StackPanel();var orientations=new StackPanel();Grid.SetColumn(orientations,1);split.Children.Add(data);split.Children.Add(orientations);
        var mark=new TextBox {Text=beam.Name,Width=95};var division=new TextBox {Text=beam.DivisionId,Width=80};var first=new StackPanel {Orientation=Orientation.Horizontal};Row(first,"Mark:",mark,50);Row(first,"Division:",division,55);data.Children.Add(first);
        var section=new TextBox {Text=beam.Section??""};Row(data,"Section:",SteelSectionPicker.WithBrowse(this,section,"BeamSection"),75);
        var gauge=new TextBox {Text=detail?.Gauge?.ToArchitecturalExact()??"",ToolTip="Blank follows the published Gage value; an entered value is an override."};
        var width=new TextBox {Text=beam.SectionWidth?.ToArchitecturalExact()??"",ToolTip="Blank follows published section dimensions and orientation; an override takes precedence."};
        Row(data,"Gauge:",gauge,75);Row(data,"Flange width:",width,75);var length=new TextBlock();Row(data,"Length:",length,75);
        var u=Group(orientations,"Orientation — U Section");var choices=Enum.GetValues<BeamOrientation>().Select(x=>new RadioButton {Content=x.ToString(),Tag=x,IsChecked=x==(detail?.Orientation??BeamOrientation.Unspecified),Margin=new Thickness(4,2,4,2)}).ToArray();
        var radios=new WrapPanel();foreach(var radio in choices)radios.Children.Add(radio);u.Children.Add(radios);
        var hss=Group(orientations,"HSS");var invert=new CheckBox {Content="Invert dimensions",IsChecked=detail?.InvertHssDimensions==true};hss.Children.Add(invert);
        var published=new TextBlock {TextWrapping=TextWrapping.Wrap};general.Children.Add(published);
        var studGroup=Group(Fields,"Shear stud(s)");var studRow=new Grid();foreach(var widthSpec in new[]{70,105,105,125})studRow.ColumnDefinitions.Add(new(){Width=new GridLength(widthSpec,GridUnitType.Star)});studGroup.Children.Add(studRow);
        var calculate=new Button {Content="Calculate…",MinWidth=75};var studs=new TextBox {Text=detail?.Studs?.ToString(CultureInfo.InvariantCulture)??""};
        var spacing=new TextBox {Text=(detail?.StudLayout?.Spacing??detail?.StudSpacing)?.ToArchitecturalExact()??""};var symbol=new TextBox {Text=detail?.StudSymbol??""};
        var glyph=new ComboBox {ItemsSource=Enum.GetValues<BeamStudGlyph>(),SelectedItem=detail?.StudGlyph??BeamStudGlyph.Legacy,ToolTip="Drafting choices; the source recording does not reveal the original symbol catalog."};
        var radius=new TextBox {Text=detail?.StudSymbolRadius?.ToArchitecturalExact()??"",ToolTip="New glyph radius in model inches. Blank uses 2.4 inches. Legacy retains the existing display/export size."};
        void StudCell(int column,string label,FrameworkElement control){var p=new StackPanel();if(label.Length>0)p.Children.Add(new TextBlock{Text=label});p.Children.Add(control);Grid.SetColumn(p,column);studRow.Children.Add(p);}
        StudCell(0,"",calculate);StudCell(1,"Quantity:",studs);StudCell(2,"Symbol:",glyph);StudCell(3,"Spacing:",spacing);
        var tagRow=new Grid();tagRow.ColumnDefinitions.Add(new());tagRow.ColumnDefinitions.Add(new());studGroup.Children.Add(tagRow);var tagPanel=new StackPanel();var sizePanel=new StackPanel();Grid.SetColumn(sizePanel,1);tagRow.Children.Add(tagPanel);tagRow.Children.Add(sizePanel);Row(tagPanel,"Tag:",symbol);Row(sizePanel,"Radius:",radius);
        var glyphPreview=new Canvas {Width=220,Height=56,ClipToBounds=true,Background=Brushes.Black,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,4)};studGroup.Children.Add(glyphPreview);
        var cueInfo=new TextBlock {TextWrapping=TextWrapping.Wrap};studGroup.Children.Add(cueInfo);
        var layout=detail?.StudLayout;var layoutInfo=new TextBlock {TextWrapping=TextWrapping.Wrap};studGroup.Children.Add(layoutInfo);
        var manual=new Button {Content="Use manual quantity",HorizontalAlignment=HorizontalAlignment.Left};studGroup.Children.Add(manual);
        var attaches=Group(Fields,"Attaches / Positions");var ends=new Grid();ends.ColumnDefinitions.Add(new());ends.ColumnDefinitions.Add(new());attaches.Children.Add(ends);
        var lp=new StackPanel();var rp=new StackPanel();Grid.SetColumn(rp,1);ends.Children.Add(lp);ends.Children.Add(rp);
        var leftGroup=Group(lp,"Left / start");var rightGroup=Group(rp,"Right / end");
        var left=new BeamEndpointPanel(source,beam,true);var right=new BeamEndpointPanel(source,beam,false);
        BeamArcPanel? arc=beam.Curve is {} curve?new(source,curve,coordinateReference):null;
        if(arc is null){leftGroup.Children.Add(left);rightGroup.Children.Add(right);}
        else
        {
            string Bearing(bool start)=>source.Supports.FirstOrDefault(s=>s.Id==(start?beam.StartColumn?.ColumnId:beam.EndColumn?.ColumnId))?.Name??((start?beam.StartGrid:beam.EndGrid) is {} grid?source.ReferenceSystems.FirstOrDefault(s=>s.Id==grid.ReferenceSystemId)?.Name??"Unknown":"Free arc endpoint");
            leftGroup.Children.Add(new TextBlock{Text="Bearing: "+Bearing(true)});rightGroup.Children.Add(new TextBlock{Text="Bearing: "+Bearing(false)});
            var arcGroup=Group(Fields,"Positions — Arc");arcGroup.Children.Add(arc);
        }
        var leftLevel=new BeamLevelPanel(source,detail?.LeftLevel,detail?.LeftLevelReference);var rightLevel=new BeamLevelPanel(source,detail?.RightLevel,detail?.RightLevelReference);leftGroup.Children.Add(leftLevel);rightGroup.Children.Add(rightLevel);
        var drawn=new TextBox {Text=(detail?.DrawnLengthPercent??100m).ToString(CultureInfo.InvariantCulture)+" %",Width=90};Row(Fields,"Drawn Length:",drawn,100);RegisterName("DrawnLengthPercent",drawn);RegisterName("BeamStudQuantity",studs);
        var summary=new TextBlock {Text=beam.Curve is null?"Drawn length is centered on the full reference line. Stud layout uses plan spacing; end levels remain separate from joist slopes.":"Arc center/radius/angles define the reference curve; stations and stud spacing follow its arc length. Linked endpoints must remain at their bearing positions. End levels remain separate from the plan curve.",TextWrapping=TextWrapping.Wrap};Fields.Children.Add(summary);
        Length? L(TextBox b)=>string.IsNullOrWhiteSpace(b.Text)?null:Length.Parse(b.Text);
        SupportElement Candidate(bool confirm)
        {
            var a=arc is null?left.Read():new BeamEndpointPanel.Value(beam.Start,beam.StartColumn,beam.StartGrid);var b=arc is null?right.Read():new BeamEndpointPanel.Value(beam.End,beam.EndColumn,beam.EndGrid);var designation=section.Text.Trim();var evidence=beam.DesignationEvidence;
            if(designation.Length>0)
            {
                if(confirm){evidence=DesignationConfirmation.Check(this,designation,"STEEL",evidence);if(evidence is null)throw new ArgumentException("Section selection was cancelled.");}
                else if(!ApprovedDesignations.Current(evidence,designation,"STEEL")){var found=ApprovedDesignations.Lookup(designation,"STEEL");evidence=found.Record is {} rec?ApprovedDesignations.Verify(rec,"STEEL"):null;}
            }
            var le=leftLevel.Read();var re=rightLevel.Read();
            var percent=decimal.Parse(drawn.Text.Replace("%","").Trim(),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture);
            var entered=new BeamDetail(L(gauge),layout is null && !string.IsNullOrWhiteSpace(studs.Text)?int.Parse(studs.Text,CultureInfo.InvariantCulture):null,(BeamOrientation)choices.Single(x=>x.IsChecked==true).Tag,le.Absolute,re.Absolute,invert.IsChecked==true,layout is null?L(spacing):null,string.IsNullOrWhiteSpace(symbol.Text)?null:symbol.Text.Trim())
                {StudGlyph=(BeamStudGlyph)glyph.SelectedItem,StudSymbolRadius=L(radius),StudLayout=layout,LeftLevelReference=le.Reference,RightLevelReference=re.Reference,DrawnLengthPercent=percent==100?null:percent};
            var candidate=beam with {BeamDetail=entered==new BeamDetail()?null:entered,Name=mark.Text.Trim(),DivisionId=division.Text.Trim(),Section=designation.Length==0?null:designation,DesignationEvidence=designation.Length==0?null:evidence,SectionWidth=L(width),Start=a.Point,End=b.Point,StartColumn=a.Column,EndColumn=b.Column,StartGrid=a.Grid,EndGrid=b.Grid};
            if(arc is not null)candidate=CurvedSupports.SetArc(candidate,arc.Read());
            candidate.BeamDetail?.Validate();BeamWorkflows.Validate(source,candidate);return candidate;
        }
        var refreshing=false;
        void Refresh()
        {
            if(refreshing)return;refreshing=true;
            try
            {
                studs.IsReadOnly=layout is not null;spacing.IsReadOnly=layout is not null;manual.Visibility=layout is null?Visibility.Collapsed:Visibility.Visible;
                var candidate=Candidate(false);radius.IsEnabled=(candidate.BeamDetail?.StudGlyph??BeamStudGlyph.Legacy) is not (BeamStudGlyph.Legacy or BeamStudGlyph.None);
                glyphPreview.Children.Clear();
                var sample=candidate with {Curve=null,Start=new(new(0),new(0)),End=new(new(60),new(0)),BeamDetail=(candidate.BeamDetail??new BeamDetail()) with {DrawnLengthPercent=null}};
                var sampleGlyph=BeamDrawing.StudGeometry(sample,new(1,new(12),new(new(12),new(0))),new(2.4m));
                var previewScale=Math.Min(3,22/(double)(candidate.BeamDetail?.StudSymbolRadius?.Inches??2.4m));
                Point Pixel(PlanPoint q)=>new(14+(double)q.X.Inches*previewScale,28-(double)q.Y.Inches*previewScale);
                void Line(DraftSegment line){var a=Pixel(line.Start);var b=Pixel(line.End);glyphPreview.Children.Add(new System.Windows.Shapes.Line {X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=Brushes.LimeGreen,StrokeThickness=1});}
                foreach(var line in sampleGlyph.Lines)Line(line);
                foreach(var circle in sampleGlyph.Circles){var at=Pixel(circle.Center);var r=(double)circle.Radius.Inches*previewScale;var shape=new System.Windows.Shapes.Ellipse {Width=2*r,Height=2*r,Stroke=Brushes.LimeGreen,StrokeThickness=1};Canvas.SetLeft(shape,at.X-r);Canvas.SetTop(shape,at.Y-r);glyphPreview.Children.Add(shape);}
                foreach(var line in BeamDrawing.ChannelCue(sample))Line(line);
                cueInfo.Text=BeamDrawing.ChannelCue(candidate).Length>0?"U is a schematic direction cue: Near opens right of start → end; Far left; Top toward end; Bottom toward start. It does not shift the reference line.":"Preview shows the chosen drafting glyph. Manual stud quantities do not create positions; Calculate establishes the layout.";
                length.Text=CurvedSupports.Length(candidate).ToArchitecturalExact()+(candidate.Curve is not null?" (arc)":"");
                published.Text="Effective gauge: "+(BeamWorkflows.Gauge(candidate)?.ToArchitecturalExact()??"unknown")+"   Display width: "+(candidate.DisplaySectionWidth?.ToArchitecturalExact()??"unknown")+". Blank fields use published dimensions.";
                if(layout is not null){studs.Text=BeamWorkflows.StudCount(candidate)!.Value.ToString(CultureInfo.InvariantCulture);spacing.Text=layout.Spacing.ToArchitecturalExact();}
                layoutInfo.Text=layout is null?"Manual quantity and spacing are recorded values.":"Fixed plan spacing; start clearance "+layout.StartClearance.ToArchitecturalExact()+", end clearance "+layout.EndClearance.ToArchitecturalExact()+". Recalculates after length changes. No capacity calculation.";
                Error.Text="";
            }
            catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}
            finally{refreshing=false;}
        }
        calculate.Click+=(_,_)=>{try{var d=new BeamStudLayoutDialog(Candidate(false),layout,L(spacing)){Owner=this};if(d.ShowDialog()==true){layout=d.Result;Refresh();}}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};
        manual.Click+=(_,_)=>{layout=null;Refresh();};
        left.Changed+=Refresh;right.Changed+=Refresh;leftLevel.Changed+=Refresh;rightLevel.Changed+=Refresh;if(arc is not null)arc.Changed+=Refresh;
        foreach(var box in new[]{section,gauge,width,studs,spacing,symbol,radius,drawn})box.TextChanged+=(_,_)=>Refresh();
        glyph.SelectionChanged+=(_,_)=>Refresh();
        foreach(var radio in choices)radio.Checked+=(_,_)=>Refresh();invert.Checked+=(_,_)=>Refresh();invert.Unchecked+=(_,_)=>Refresh();Refresh();
        Buttons.Children.Clear();Accept.Content="OK";Buttons.Children.Add(Accept);Buttons.Children.Add(Cancel);
        Accept.Click+=(_,_)=>Commit(()=>{var candidate=Candidate(true);if(isNew)w.AddSupport(candidate);else if(candidate.Curve is not null)w.ApplyDetailing(w.PreviewCurvedSupport(candidate));else w.ApplyDetailing(w.PreviewBeamProperties(source,candidate));changed();});
    }
    internal static void Row(Panel parent,string label,FrameworkElement content,double labelWidth=62){var p=new DockPanel {Margin=new Thickness(0,3,6,3)};p.Children.Add(new TextBlock {Text=label,Width=labelWidth,VerticalAlignment=VerticalAlignment.Center});content.MinHeight=22;p.Children.Add(content);parent.Children.Add(p);}
}
internal sealed class BeamLevelPanel : StackPanel
{
    internal sealed record Value(Length? Absolute,BeamLevelReference? Reference);
    private sealed record Option(string Name,DrawingPlan? Plan=null);
    private readonly ComboBox target=new(){DisplayMemberPath="Name"};private readonly TextBox offset=new();private readonly TextBlock resolved=new(){TextWrapping=TextWrapping.Wrap};
    private Option previous;private bool loading;public event Action? Changed;
    public BeamLevelPanel(ProjectSnapshot p,Length? absolute,BeamLevelReference? reference)
    {
        var choices=new[]{new Option("Absolute")}.Concat(p.Plans.Where(x=>x.Elevation is not null).Select(x=>new Option(x.Name,x))).ToArray();
        previous=choices.Single(x=>reference is null?x.Plan is null:x.Plan?.Id==reference.PlanId);target.ItemsSource=choices;target.SelectedItem=previous;
        offset.Text=(reference?.Offset??absolute)?.ToArchitecturalExact()??"";BeamPropertiesDialog.Row(this,"Level:",target);BeamPropertiesDialog.Row(this,"Elevation / offset:",offset,110);Children.Add(resolved);
        void Refresh(){try{var v=Read();resolved.Text="Absolute: "+((v.Reference?.Resolve(p)??v.Absolute)?.ToArchitecturalExact()??"unknown");}catch(Exception ex)when(MainWindow.IsUserError(ex)){resolved.Text=ex.Message;}Changed?.Invoke();}
        target.SelectionChanged+=(_,_)=>{if(loading)return;loading=true;try{var raw=string.IsNullOrWhiteSpace(offset.Text)?(Length?)null:Length.Parse(offset.Text);var value=raw is {} r?r+(previous.Plan?.Elevation??Length.Zero):(Length?)null;var next=(Option)target.SelectedItem;offset.Text=(next.Plan is {} plan?(value??plan.Elevation!.Value)-plan.Elevation!.Value:value)?.ToArchitecturalExact()??"";previous=next;}catch(Exception ex)when(MainWindow.IsUserError(ex)){target.SelectedItem=previous;resolved.Text=ex.Message;}finally{loading=false;}Refresh();};
        offset.TextChanged+=(_,_)=>{if(!loading)Refresh();};Refresh();
    }
    public Value Read(){var selected=(Option)target.SelectedItem;var value=string.IsNullOrWhiteSpace(offset.Text)?(Length?)null:Length.Parse(offset.Text);return selected.Plan is {} plan?new(null,new(plan.Id,value??throw new ArgumentException("Enter an offset for the linked level."))):new(value,null);}
}
public sealed class BeamStudLayoutDialog : OperationDialog
{
    public BeamStudLayout? Result {get;private set;}
    public BeamStudLayoutDialog(SupportElement beam,BeamStudLayout? original,Length? spacing):base("Calculate shear stud quantity",520,440)
    {
        Message("Geometric count only. Enter fixed spacing along the plan centerline and minimum clearances at both ends. The first stud is at the start clearance; remaining studs follow the entered spacing while respecting the far clearance. This does not size studs or verify shear capacity.");
        var step=TextField("Spacing",(original?.Spacing??spacing)?.ToArchitecturalExact()??"");
        var start=TextField("Start clearance",original?.StartClearance.ToArchitecturalExact()??"");var end=TextField("End clearance",original?.EndClearance.ToArchitecturalExact()??"");
        var preview=Message("");
        BeamStudLayout Read()=>new(Length.Parse(step.Text),Length.Parse(start.Text),Length.Parse(end.Text));
        void Refresh(){try{var layout=Read();var candidate=beam with {BeamDetail=(beam.BeamDetail??new()) with {StudLayout=layout,Studs=null,StudSpacing=null}};var at=BeamWorkflows.StudStations(candidate);preview.Text=$"Quantity: {at.Length}. First: {at[0].ToArchitecturalExact()}. Last: {at[^1].ToArchitecturalExact()}.";Error.Text="";}catch(Exception ex)when(MainWindow.IsUserError(ex)){preview.Text="Enter spacing and both clearances.";Error.Text=ex.Message;}}
        foreach(var box in new[]{step,start,end})box.TextChanged+=(_,_)=>Refresh();Refresh();
        Accept.Content="Use layout";Accept.Click+=(_,_)=>Commit(()=>{var value=Read();_=BeamWorkflows.StudStations(beam with {BeamDetail=(beam.BeamDetail??new()) with {StudLayout=value,Studs=null,StudSpacing=null}});Result=value;});
    }
}
internal sealed class BeamEndpointPanel : StackPanel
{
    internal sealed record Value(PlanPoint Point,ColumnLink? Column,GridAttachment? Grid);
    private sealed record Choice(string Name,SupportElement? Column=null,ReferenceSystem? Grid=null);
    public event Action? Changed;
    private readonly ProjectSnapshot source;private readonly SupportElement beam;private readonly PlanPoint initial;private PlanPoint lastPoint;
    private readonly ComboBox target=new(){DisplayMemberPath="Name"},xAxis=new(){DisplayMemberPath="Name"},yAxis=new(){DisplayMemberPath="Name"};
    private readonly TextBox x=new(){Margin=new Thickness(0)},y=new(){Margin=new Thickness(0)};
    private readonly ComboBox crossing=new();
    private readonly ComboBox coordinates=new(){ItemsSource=new[]{"Global","Attachment offsets"},SelectedIndex=0};
    private bool loading;
    public BeamEndpointPanel(ProjectSnapshot source,SupportElement beam,bool start)
    {
        this.source=source;this.beam=beam;initial=start?beam.Start:beam.End;lastPoint=initial;
        var choices=new List<Choice>{new("Free / Global")};choices.AddRange(source.Supports.Where(s=>s.Kind==SupportKind.Column && s.PlanId==beam.PlanId).Select(s=>new Choice(s.Name,s)));choices.AddRange(source.ReferenceSystems.Select(s=>new Choice("Grid: "+s.Name,Grid:s)));
        var column=start?beam.StartColumn:beam.EndColumn;var grid=start?beam.StartGrid:beam.EndGrid;
        target.ItemsSource=choices;target.SelectedItem=choices.FirstOrDefault(c=>column is not null && c.Column?.Id==column.ColumnId || grid is not null && c.Grid?.Id==grid.ReferenceSystemId)??choices[0];
        BeamPropertiesDialog.Row(this,"Attach:",target);BeamPropertiesDialog.Row(this,"Reference:",coordinates);BeamPropertiesDialog.Row(this,"X grid:",xAxis);BeamPropertiesDialog.Row(this,"Y grid:",yAxis);BeamPropertiesDialog.Row(this,"Crossing:",crossing);BeamPropertiesDialog.Row(this,"X:",x);BeamPropertiesDialog.Row(this,"Y:",y);
        var preferredCrossing=grid?.IntersectionIndex??0;
        void Crossings(){var previous=preferredCrossing;var c=(Choice)target.SelectedItem;var points=c.Grid is not null && xAxis.SelectedItem is GridAxis ax && yAxis.SelectedItem is GridAxis ay?GridGeometry.Intersections(ax,ay,false):[];crossing.ItemsSource=points.Select((p,i)=>$"{i+1}: X {p.X.ToArchitecturalExact()} / Y {p.Y.ToArchitecturalExact()}").ToArray();crossing.SelectedIndex=points.IsEmpty?-1:Math.Min(previous,points.Length-1);crossing.IsEnabled=points.Length>1;preferredCrossing=Math.Max(0,crossing.SelectedIndex);}
        void Targets()
        {
            loading=true;try {var c=(Choice)target.SelectedItem;var previousX=(xAxis.SelectedItem as GridAxis)?.Id??grid?.XAxisId;var previousY=(yAxis.SelectedItem as GridAxis)?.Id??grid?.YAxisId;
            xAxis.ItemsSource=c.Grid?.Axes.Where(a=>a.Family==GridAxisFamily.X).ToArray();yAxis.ItemsSource=c.Grid?.Axes.Where(a=>a.Family==GridAxisFamily.Y).ToArray();
            xAxis.SelectedItem=c.Grid?.Axes.FirstOrDefault(a=>a.Id==previousX);yAxis.SelectedItem=c.Grid?.Axes.FirstOrDefault(a=>a.Id==previousY);
            if(xAxis.SelectedItem is null)xAxis.SelectedIndex=0;if(yAxis.SelectedItem is null)yAxis.SelectedIndex=0;
            xAxis.IsEnabled=yAxis.IsEnabled=c.Grid is not null;Crossings();
            var offset=lastPoint;
            if(coordinates.SelectedIndex==1 && c.Column is {} col)offset=new(lastPoint.X-col.Start.X,lastPoint.Y-col.Start.Y);
            else if(coordinates.SelectedIndex==1 && c.Grid is {} g && xAxis.SelectedItem is GridAxis ax && yAxis.SelectedItem is GridAxis ay)
            {var origin=new GridAttachment(g.Id,ax.Id,ay.Id,default){IntersectionIndex=Math.Max(0,crossing.SelectedIndex)}.Resolve(source);offset=new PlanTransform(-ax.Transform.Degrees,default).Apply(new(lastPoint.X-origin.X,lastPoint.Y-origin.Y));}
            x.Text=offset.X.ToArchitecturalExact();y.Text=offset.Y.ToArchitecturalExact();}
            catch(Exception ex)when(MainWindow.IsUserError(ex)){x.Text=lastPoint.X.ToArchitecturalExact();y.Text=lastPoint.Y.ToArchitecturalExact();}
            finally{loading=false;}Changed?.Invoke();
        }
        Targets();target.SelectionChanged+=(_,_)=>Targets();coordinates.SelectionChanged+=(_,_)=>Targets();void AxisChanged(){if(loading)return;loading=true;try{preferredCrossing=0;Crossings();}finally{loading=false;}Changed?.Invoke();}
        xAxis.SelectionChanged+=(_,_)=>AxisChanged();yAxis.SelectionChanged+=(_,_)=>AxisChanged();crossing.SelectionChanged+=(_,_)=>{if(!loading){preferredCrossing=Math.Max(0,crossing.SelectedIndex);Changed?.Invoke();}};x.TextChanged+=(_,_)=>{if(!loading)Changed?.Invoke();};y.TextChanged+=(_,_)=>{if(!loading)Changed?.Invoke();};
    }
    public Value Read()
    {
        var c=(Choice)target.SelectedItem;var point=new PlanPoint(Length.Parse(x.Text),Length.Parse(y.Text));
        if(c.Column is {} column){var link=new ColumnLink(column.Id,coordinates.SelectedIndex==0?new(point.X-column.Start.X,point.Y-column.Start.Y):point);lastPoint=link.Resolve(source.Supports,beam.PlanId);return new(lastPoint,link,null);}
        if(c.Grid is {} grid){if(xAxis.SelectedItem is not GridAxis a || yAxis.SelectedItem is not GridAxis b)throw new ArgumentException("Choose an X and Y grid axis.");var origin=new GridAttachment(grid.Id,a.Id,b.Id,default){IntersectionIndex=Math.Max(0,crossing.SelectedIndex)}.Resolve(source);var offset=coordinates.SelectedIndex==0?new PlanTransform(-a.Transform.Degrees,default).Apply(new(point.X-origin.X,point.Y-origin.Y)):point;var link=new GridAttachment(grid.Id,a.Id,b.Id,offset){IntersectionIndex=Math.Max(0,crossing.SelectedIndex)};lastPoint=link.Resolve(source);return new(lastPoint,null,link);}
        lastPoint=point;return new(point,null,null);
    }
}
