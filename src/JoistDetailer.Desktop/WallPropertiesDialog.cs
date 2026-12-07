using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class WallPropertiesDialog : OperationDialog
{
    public WallPropertiesDialog(ProjectWorkspace workspace,SupportElement wall,Action changed,bool isNew=false,Guid? coordinateReference=null)
        :base((wall.Curve is null?"Concrete Wall - ":"Arched Concrete Wall - ")+wall.Name,630,750)
    {
        var source=workspace.Project;FontSize=11;
        StackPanel Group(string label){var panel=new StackPanel();Fields.Children.Add(new GroupBox{Header=label,Content=panel,Padding=new Thickness(6)});return panel;}
        var general=Group("General");var mark=new TextBox{Text=wall.Name};var division=new TextBox{Text=wall.DivisionId};var thickness=new TextBox{Text=wall.Thickness?.ToArchitecturalExact()??"8\""};var length=new TextBlock();
        BeamPropertiesDialog.Row(general,"Mark:",mark,90);BeamPropertiesDialog.Row(general,"Division:",division,90);BeamPropertiesDialog.Row(general,"Length:",length,90);BeamPropertiesDialog.Row(general,"Thickness:",thickness,90);
        BeamArcPanel? arc=null;ReferencePointPanel? start=null,end=null;
        if(wall.Curve is {} curve){arc=new(source,curve,coordinateReference);Group("Arc").Children.Add(arc);}
        else {start=new(source,wall.Start,coordinateReference);end=new(source,wall.End,coordinateReference);Group("Start position").Children.Add(start);Group("End position").Children.Add(end);}
        var locked=SupportLevelEdits.Attached(source,wall.Id);
        var top=new BeamLevelPanel(source,wall.WallDetail?.TopLevel,wall.WallDetail?.TopLevelReference);var bottom=new BeamLevelPanel(source,wall.WallDetail?.BottomLevel,wall.WallDetail?.BottomLevelReference);
        var rightTop=new BeamLevelPanel(source,wall.WallDetail?.IndependentTopEnds==true?wall.WallDetail.RightTopLevel:wall.WallDetail?.TopLevel,wall.WallDetail?.IndependentTopEnds==true?wall.WallDetail.RightTopLevelReference:wall.WallDetail?.TopLevelReference);
        var independent=new CheckBox{Content="Independent left/right top elevations",IsChecked=wall.WallDetail?.IndependentTopEnds==true || wall.Curve is null,IsEnabled=!locked};Fields.Children.Add(independent);
        Group("Elevation — Left/start top").Children.Add(top);var rightGroup=Group("Elevation — Right/end top");rightGroup.Children.Add(rightTop);Group("Elevation — Bottom").Children.Add(bottom);
        top.IsEnabled=bottom.IsEnabled=rightTop.IsEnabled=!locked;
        if(locked)Message("Levels are locked while elements are attached to this wall. Detach those elements before changing level assignments or offsets.");
        Message("Top and bottom are recorded wall elevations. Blank means unknown. A linked level follows that level's elevation; these fields do not size the wall or alter its plan centerline.");
        SupportElement Read()
        {
            var t=top.Read();var b=bottom.Read();var rt=rightTop.Read();var detail=new WallDetail(t.Absolute,b.Absolute,t.Reference,b.Reference){IndependentTopEnds=independent.IsChecked==true,RightTopLevel=independent.IsChecked==true?rt.Absolute:null,RightTopLevelReference=independent.IsChecked==true?rt.Reference:null};
            var result=wall with {Name=mark.Text.Trim(),DivisionId=division.Text.Trim(),Thickness=Length.Parse(thickness.Text),WallDetail=locked?wall.WallDetail:detail==new WallDetail()?null:detail};
            if(arc is not null)result=CurvedSupports.SetArc(result,arc.Read());
            else {var a=start!.Read();var z=end!.Read();result=result with {Start=a,End=z,StartGrid=a==wall.Start?wall.StartGrid:null,EndGrid=z==wall.End?wall.EndGrid:null,StartColumn=a==wall.Start?wall.StartColumn:null,EndColumn=z==wall.End?wall.EndColumn:null};}
            return result;
        }
        void Refresh(){try{var candidate=Read();_=workspace.PreviewCurvedSupport(candidate);length.Text=CurvedSupports.Length(candidate).ToArchitecturalExact();Error.Text="";Accept.IsEnabled=true;}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;Accept.IsEnabled=false;}}
        foreach(var field in new[]{mark,division,thickness})field.TextChanged+=(_,_)=>Refresh();top.Changed+=Refresh;rightTop.Changed+=Refresh;bottom.Changed+=Refresh;independent.Checked+=(_,_)=>{rightGroup.Visibility=Visibility.Visible;Refresh();};independent.Unchecked+=(_,_)=>{rightGroup.Visibility=Visibility.Collapsed;Refresh();};rightGroup.Visibility=independent.IsChecked==true?Visibility.Visible:Visibility.Collapsed;if(arc is not null)arc.Changed+=Refresh;if(start is not null)start.Changed+=Refresh;if(end is not null)end.Changed+=Refresh;
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{workspace.ApplyDetailing(workspace.PreviewCurvedSupport(Read()));changed();});Refresh();
    }
}
