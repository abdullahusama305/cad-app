using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void SubstituteMember(object sender,RoutedEventArgs e)=>TryAction(()=>{
        if(GridPreview.SelectedObjectIds.Count!=1)throw new ArgumentException("Select one beam, placed joist or joist girder.");
        var id=GridPreview.SelectedObjectIds.Single();new MemberSubstitutionDialog(workspace,id,()=>Refresh("Member substituted. Undo restores the source.")){Owner=this}.ShowDialog();
    });
}
public sealed class MemberSubstitutionDialog:DetailingOperationDialog
{
    public MemberSubstitutionDialog(ProjectWorkspace w,Guid id,Action changed):base("Substitution",590,720)
    {
        var source=w.Project;var support=source.Supports.FirstOrDefault(s=>s.Id==id);var joist=source.Joists.FirstOrDefault(j=>j.Id==id);
        var plan=support?.PlanId??joist?.PlanId??throw new ArgumentException("Select an existing framing member.");
        Message("Substitute the member at its exact endpoints. Enter the target properties explicitly; section strength and connection details are not converted between types.");
        var target=Choice("Replace with",Enum.GetValues<MemberSubstitutionTarget>().Cast<object>().ToArray());
        var name=TextField("New support name",support?.Name??joist!.PieceMark);var section=TextField("New support section / girder designation","");
        var bearings=source.Supports.Where(s=>s.PlanId==plan && s.Id!=id).Cast<object>().ToArray();
        var first=Choice("Joist start bearing",bearings);first.DisplayMemberPath=nameof(SupportElement.Name);var last=Choice("Joist end bearing",bearings,1);last.DisplayMemberPath=nameof(SupportElement.Name);
        var designation=TextField("New joist designation","");var left=TextField("New joist left extension","0\"");var right=TextField("New joist right extension","0\"");
        var retain=Check("Retain an unverified target designation");var reason=TextField("Reason for retaining it","");reason.IsEnabled=false;retain.Checked+=(_,_)=>reason.IsEnabled=true;retain.Unchecked+=(_,_)=>reason.IsEnabled=false;
        var remove=Check("Remove annotations that depend on the original member type");
        void Update(){var isJoist=target.SelectedItem is MemberSubstitutionTarget.Joist;foreach(var field in new Control[]{first,last,designation,left,right})field.IsEnabled=isJoist;name.IsEnabled=section.IsEnabled=!isJoist;}
        target.SelectionChanged+=(_,_)=>Update();Update();
        PreviewOperation(()=>{
            if(!w.IsCurrent(source))throw new ArgumentException("The project changed. Reopen Substitution.");
            var kind=(MemberSubstitutionTarget)target.SelectedItem;
            var definition=kind==MemberSubstitutionTarget.Joist?new JoistDefinition(designation.Text.Trim(),new(1),ReferenceLengthBasis.Unspecified,new(Length.Parse(left.Text)),new(Length.Parse(right.Text)),null,[]):null;
            return w.PreviewMemberSubstitution(new(id,kind,name.Text,section.Text,(first.SelectedItem as SupportElement)?.Id,(last.SelectedItem as SupportElement)?.Id,definition,remove.IsChecked==true,retain.IsChecked==true?reason.Text:null));
        },p=>{w.ApplyDetailing(p);changed();});
    }
}
