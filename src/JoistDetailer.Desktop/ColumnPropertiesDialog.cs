using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class ColumnPropertiesDialog:OperationDialog
{
    public ColumnPropertiesDialog(ProjectWorkspace w,SupportElement column,Action changed,bool isNew=false,Guid? coordinateReference=null):base("Column - "+column.Name,640,730)
    {
        var source=w.Project;var locked=SupportLevelEdits.Attached(source,column.Id);FontSize=11;
        var mark=TextField("Mark",column.Name);mark.IsReadOnly=!isNew;var division=TextField("Division",column.DivisionId);Fields.Children.Add(new TextBlock {Text="Section"});var section=new TextBox {Text=column.Section??""};Fields.Children.Add(SteelSectionPicker.WithBrowse(this,section,"ColumnSection"));var rotation=TextField("Rotation (global degrees)",column.RotationDegrees.ToString(CultureInfo.InvariantCulture));
        Heading("Bottom position");var position=new ReferencePointPanel(source,column.Start,coordinateReference);Fields.Children.Add(position);
        Heading("Bottom elevation / offset");var bottom=new BeamLevelPanel(source,column.ColumnDetail?.BottomLevel,column.ColumnDetail?.BottomLevelReference);Fields.Children.Add(bottom);
        Heading("Top position");Message("The column is vertical: top X/Y follow the bottom plan point.");
        Heading("Top elevation / offset");var top=new BeamLevelPanel(source,column.ColumnDetail?.TopLevel,column.ColumnDetail?.TopLevelReference);Fields.Children.Add(top);
        top.IsEnabled=bottom.IsEnabled=!locked;if(locked)Message("Levels are locked while elements are attached to this column. Detach those elements before changing level assignments or offsets.");
        Message("Blank elevations remain unknown. These fields record levels and offsets; section capacity and column design are not calculated.");
        SupportElement Read()
        {
            var point=position.Read();var t=top.Read();var b=bottom.Read();var detail=new ColumnDetail(t.Absolute,b.Absolute,t.Reference,b.Reference);var profile=ApprovedDesignations.Normalize(section.Text,"STEEL");
            return column with {Name=mark.Text.Trim(),DivisionId=division.Text.Trim(),Section=profile.Length==0?null:profile,DesignationEvidence=ApprovedDesignations.SameName(profile,column.Section)?column.DesignationEvidence:null,RotationDegrees=decimal.Parse(rotation.Text,CultureInfo.InvariantCulture),Start=point,End=point,StartGrid=point==column.Start?column.StartGrid:null,Intersection=point==column.Start?column.Intersection:DraftingReferences.At(source,column.PlanId,point),ColumnDetail=locked?column.ColumnDetail:detail==new ColumnDetail()?null:detail};
        }
        void Refresh(){try{var s=Read();var p=source with {Supports=isNew?source.Supports.Add(s):source.Supports.Replace(column,s)};JoistGeometry.Recalculate(GridAttachments.Recalculate(SupportLevelEdits.Check(source,p))).Validate();Error.Text="";Accept.IsEnabled=true;}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;Accept.IsEnabled=false;}}
        foreach(var box in new[]{mark,division,section,rotation})box.TextChanged+=(_,_)=>Refresh();position.Changed+=Refresh;top.Changed+=Refresh;bottom.Changed+=Refresh;
        RegisterName("ColumnTopLevels",top);RegisterName("ColumnBottomLevels",bottom);Accept.Content="OK";Accept.Click+=(_,_)=>
        {
            try
            {
                var result=Read();
                if(result.Section is {} name)
                {var evidence=DesignationConfirmation.Check(this,name,"STEEL",result.DesignationEvidence);if(evidence is null)return;result=result with {DesignationEvidence=evidence};}
                Commit(()=>{if(isNew)w.AddSupport(result);else w.ReplaceSupport(result);changed();});
            }
            catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}
        };Refresh();
    }
}
