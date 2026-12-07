using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class ItemOffsetDialog : OperationDialog
{
    private sealed record Option(Guid Id,string Name);
    public MemberOffsetRequest? Result {get;private set;}
    public ItemOffsetDialog(ProjectSnapshot p,Guid id,int count,Length distance,bool convert=false,IReadOnlyCollection<Guid>? additionalSources=null):base("Item Offset",360,340)
    {
        var others=(additionalSources??Array.Empty<Guid>()).ToImmutableArray();
        var source=MemberOffsets.Source(p,id);Title=$"Item Offset ({(source.IsJoist?"Joists":"Beams")}) ({others.Length+1})";MinWidth=320;Width=360;FontSize=11;
        StackPanel Group(string title){var panel=new StackPanel();Fields.Children.Add(new GroupBox {Header=title,Content=panel,Margin=new Thickness(0,2,0,5),Padding=new Thickness(7)});return panel;}
        var options=Group("Offset Options");
        var number=new TextBox {Name="OffsetCount",Text=count.ToString(CultureInfo.InvariantCulture)};var spacing=new TextBox {Name="OffsetSpacing",Text=distance.ToArchitecturalExact()};var total=new TextBox {Name="OffsetTotal",IsReadOnly=true,IsTabStop=false,ToolTip="Number of copies × spacing; the original is not counted."};
        Row(options,"Number of item(s):",number);Row(options,"Distance between items:",spacing);Row(options,"Total Length:",total);
        var beam=new CheckBox {IsEnabled=!source.IsJoist,IsChecked=!source.IsJoist && !convert};var joist=new CheckBox {IsEnabled=!source.IsJoist,IsChecked=source.IsJoist || convert};
        Row(options,"Offset to beam(s):",beam);Row(options,"Offset to joist(s):",joist);
        var conversion=new StackPanel();var advanced=new Expander {Header="Joist bearings and properties",Content=conversion,Visibility=Visibility.Collapsed};Fields.Children.Add(advanced);
        var supports=p.Supports.Where(s=>s.Id!=id && s.PlanId==source.Plan && s.Kind!=SupportKind.Column).ToArray();
        var a=new ComboBox {ItemsSource=supports,DisplayMemberPath=nameof(SupportElement.Name)};var b=new ComboBox {ItemsSource=supports,DisplayMemberPath=nameof(SupportElement.Name)};
        bool Contains(SupportElement s,PlanPoint point)
        {var (x,y)=DimensionGeometry.Unit(s.Start,s.End);var dx=(point.X-s.Start.X).Inches;var dy=(point.Y-s.Start.Y).Inches;var station=dx*x+dy*y;return decimal.Abs(dx*y-dy*x)<.000001m && station>=0 && station<=JoistGeometry.Distance(s.Start,s.End).Inches;}
        var atStart=supports.Where(s=>Contains(s,source.Start)).ToArray();var atEnd=supports.Where(s=>Contains(s,source.End)).ToArray();
        if(atStart.Length==1)a.SelectedItem=atStart[0];if(atEnd.Length==1)b.SelectedItem=atEnd[0];
        Row(conversion,"Start bearing:",a,110);Row(conversion,"End bearing:",b,110);
        var prototypes=new[]{new Option(Guid.Empty,"New entered designation")}.Concat(p.Joists.Where(j=>j.PlanId==source.Plan).Select(j=>new Option(j.Id,j.PieceMark+" · "+j.Definition.Designation))).ToArray();
        var prototype=new ComboBox {ItemsSource=prototypes,DisplayMemberPath="Name",SelectedIndex=0};Row(conversion,"Properties:",prototype,110);
        var designation=new TextBox();Row(conversion,"Designation:",designation,110);
        conversion.Children.Add(new TextBlock {Text="A new designation starts with unassigned end details. Choose a joist prototype to retain its ends and notes.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,5)});
        Fields.Children.Add(new TextBlock {Text=$"Reference: {source.Name}"+(others.Length>0?$" · {others.Length+1} selected joists":"")+"\nOK → click the copy side. Esc cancels.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,7,0,4)});
        var changing=false;
        void Mode(bool toJoists){if(changing)return;changing=true;joist.IsChecked=source.IsJoist || toJoists;beam.IsChecked=!source.IsJoist && !toJoists;advanced.Visibility=!source.IsJoist && toJoists?Visibility.Visible:Visibility.Collapsed;advanced.IsExpanded=advanced.Visibility==Visibility.Visible;Height=Math.Min(advanced.IsExpanded?580:340,SystemParameters.WorkArea.Height-50);changing=false;}
        beam.Checked+=(_,_)=>Mode(false);joist.Checked+=(_,_)=>Mode(true);
        beam.Unchecked+=(_,_)=>{if(!changing && joist.IsChecked!=true)Mode(true);};joist.Unchecked+=(_,_)=>{if(!changing && beam.IsChecked!=true)Mode(false);};Mode(convert);
        void UpdateTotal(){try{total.Text=(Length.Parse(spacing.Text)*int.Parse(number.Text,CultureInfo.InvariantCulture)).ToArchitecturalExact();}catch(Exception ex)when(MainWindow.IsUserError(ex)){total.Text="";}}
        number.TextChanged+=(_,_)=>UpdateTotal();spacing.TextChanged+=(_,_)=>UpdateTotal();UpdateTotal();
        prototype.SelectionChanged+=(_,_)=>designation.IsEnabled=((Option)prototype.SelectedItem).Id==Guid.Empty;
        Buttons.Children.Clear();Accept.Content="OK";Buttons.Children.Add(Accept);Buttons.Children.Add(Cancel);
        Accept.Click+=(_,_)=>Commit(()=>{
            JoistDefinition? definition=null;
            if(!source.IsJoist && joist.IsChecked==true)
            {
                var selected=(Option)prototype.SelectedItem;
                if(selected.Id!=Guid.Empty)definition=p.Joists.Single(j=>j.Id==selected.Id).Definition;
                else
                {
                    ArgumentException.ThrowIfNullOrWhiteSpace(designation.Text);var name=designation.Text.Trim();
                    var evidence=DesignationConfirmation.Check(this,name,ApprovedDesignations.JoistCategory(name),null)??throw new ArgumentException("Joist designation selection was cancelled.");
                    definition=new(name,new(1),ReferenceLengthBasis.Unspecified,new(Length.Zero),new(Length.Zero),null,ImmutableArray<PieceNote>.Empty){DesignationEvidence=evidence};
                }
            }
            var request=new MemberOffsetRequest(id,int.Parse(number.Text,CultureInfo.InvariantCulture),Length.Parse(spacing.Text),joist.IsChecked==true,(a.SelectedItem as SupportElement)?.Id,(b.SelectedItem as SupportElement)?.Id,definition){AdditionalSourceIds=others};
            MemberOffsets.Validate(p,request);Result=request;
        });
        Loaded+=(_,_)=>{spacing.Focus();spacing.SelectAll();};
    }
    private static void Row(Panel panel,string label,FrameworkElement control,double width=180)
    {var row=new DockPanel {Margin=new Thickness(0,4,0,4)};row.Children.Add(new TextBlock {Text=label,Width=width,VerticalAlignment=VerticalAlignment.Center});control.MinHeight=22;row.Children.Add(control);panel.Children.Add(row);}
}
