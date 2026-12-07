using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public partial class JoistDialog
{
    private bool leftSectionInvalid,rightSectionInvalid;
    private sealed record SectionChoice(EndDetailTemplate? Template,bool Incompatible=false){public string Name=>Template is {} t?$"{t.Name} / {t.Revision}"+(Incompatible?" — incompatible":""):"Manual values";}
    private void InitializeSections(ProjectSnapshot? project)
    {
        foreach(var left in new[]{true,false})
        {
            var combo=left?LeftSection:RightSection;var box=left?LeftFace:RightFace;var panel=left?LeftFacePanel:RightFacePanel;var follow=left?LeftFollow:RightFollow;var picture=left?LeftPicture:RightPicture;
            var reference=left?original?.Definition.LeftTemplate:original?.Definition.RightTemplate;
            var current=project?.EndDetailLibrary.FirstOrDefault(t=>string.Equals(t.Name,reference?.Name,StringComparison.OrdinalIgnoreCase) && t.Revision==reference?.Revision);
            var choices=new List<SectionChoice>();bool loading=true,valueInvalid=false;
            void Invalid(bool value){if(left)leftSectionInvalid=value;else rightSectionInvalid=value;}
            void State()
            {
                var t=(combo.SelectedItem as SectionChoice)?.Template;
                panel.Visibility=t is not null && SmartSections.NeedsFace(t)?Visibility.Visible:Visibility.Collapsed;
                var c=t?.SmartSection is not null?SmartSections.Conditions.Single(c=>c.Code==t.ConditionCode):null;(left?LeftEndEditor:RightEndEditor).SetShoeHoleEnabled(c?.HasShoeHole!=false);
            }
            void Populate()
            {
                loading=true;var member=SectionMember();choices=[new(null)];
                if(project is not null && member is not null)
                {
                    choices.AddRange(project.EndDetailLibrary.Where(t=>(t.IsCurrent || t.Id==current?.Id) && EndDetailUpdates.Applicable(project,member,t,left)).Select(t=>new SectionChoice(t)));
                    if(current is not null && choices.All(c=>c.Template?.Id!=current.Id))choices.Add(new(current,true));
                }
                combo.ItemsSource=choices;combo.SelectedItem=choices.FirstOrDefault(c=>c.Template?.Id==current?.Id)??choices[0];
                var invalid=(combo.SelectedItem as SectionChoice)?.Incompatible==true;Invalid(invalid || valueInvalid);if(invalid)Error.Text="An assigned section is incompatible with this support or designation. Choose another section or Manual values.";
                State();loading=false;
            }
            void Selected()
            {
                if(loading)return;current=(combo.SelectedItem as SectionChoice)?.Template;State();
                try
                {
                    if((combo.SelectedItem as SectionChoice)?.Incompatible==true)throw new ArgumentException("Choose a section compatible with the current support and designation, or Manual values.");
                    draft.SelectEndTemplate(current,left,follow.IsChecked==true,current is not null && SmartSections.NeedsFace(current) && !string.IsNullOrWhiteSpace(box.Text)?Length.Parse(box.Text):null);
                    loading=true;DataContext=null;DataContext=draft;EndSchematic.InvalidateVisual();valueInvalid=false;Invalid(false);if(!leftSectionInvalid && !rightSectionInvalid)Error.Text="";
                }
                catch(Exception ex)when(MainWindow.IsUserError(ex)){valueInvalid=true;Invalid(true);Error.Text=ex.Message;}
                finally{loading=false;}
            }
            box.Text=reference?.FaceDistance?.ToArchitecturalExact()??"";follow.IsChecked=left?original?.FollowLeftTemplate==true:original?.FollowRightTemplate==true;
            combo.IsEnabled=picture.IsEnabled=follow.IsEnabled=project is not null && original is not null;Populate();
            picture.Click+=(_,_)=>{
                Populate();var d=new AssignedSectionPictureDialog(choices.Where(c=>!c.Incompatible && c.Template?.SmartSection is not null).Select(c=>c.Template!).ToArray(),current?.Id){Owner=this};
                if(d.ShowDialog()!=true)return;loading=true;combo.SelectedItem=choices.FirstOrDefault(c=>c.Template?.Id==d.Result?.Id)??choices[0];loading=false;Selected();
            };
            combo.SelectionChanged+=(_,_)=>Selected();box.TextChanged+=(_,_)=>{if(panel.Visibility==Visibility.Visible)Selected();};follow.Checked+=(_,_)=>Selected();follow.Unchecked+=(_,_)=>Selected();
            refreshSectionLists+=Populate;
            refreshSectionValues+=()=>{
                // Do not overwrite manually changed ends or implicitly confirm a new support's face distance.
                try{var j=draft.ToInstance(original?.Id??Guid.NewGuid());var r=left?j.Definition.LeftTemplate:j.Definition.RightTemplate;
                    if(r is null || current is null)return;
                    var sameSupport=(left?original?.Placement?.Start.SupportId:original?.Placement?.End.SupportId)==(left?draft.Placement?.Start.SupportId:draft.Placement?.End.SupportId);
                    if(sameSupport || !SmartSections.NeedsFace(current))Selected();
                }catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}
            };
        }
    }
}
