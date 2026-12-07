using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class GirderSectionAssignmentDialog : DetailingOperationDialog
{
    public GirderSectionAssignmentDialog(ProjectWorkspace w,Guid[] ids,Action changed):base("Assign girder sections",820,790)
    {
        Message("Select detailed girders, choose a named section and verify each end's bearing. Free/grid endpoints use the bearing kind you explicitly record. Linked columns require Column. Face distance is entered along the girder.");
        var members=new ListBox {Height=120,SelectionMode=SelectionMode.Extended,DisplayMemberPath="Name",ItemsSource=w.Supports.Where(s=>s.GirderDetail is not null).ToArray()};Fields.Children.Add(members);
        foreach(var item in members.Items.Cast<SupportElement>().Where(s=>ids.Contains(s.Id)))members.SelectedItems.Add(item);
        var section=new ComboBox {ItemsSource=w.EndDetailLibrary.Where(t=>t.IsCurrent && SmartSections.IsGirder(t)).ToArray(),DisplayMemberPath="Name"};Fields.Children.Add(section);
        var picture=new Button {Content="Select picture…",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(picture);
        var bearing=Choice("Recorded bearing",Enum.GetValues<SupportKind>().Cast<object>().ToArray(),-1);
        var left=Check("Left / start",true);var right=Check("Right / end",true);var follow=Check("Follow future revisions",true);
        var lf=TextField("Left centerline-to-face distance (face reference only)","");var rf=TextField("Right centerline-to-face distance (face reference only)","");
        picture.Click+=(_,_)=>{var d=new AssignedSectionPictureDialog(w.EndDetailLibrary.Where(t=>t.IsCurrent && SmartSections.IsGirder(t)),(section.SelectedItem as EndDetailTemplate)?.Id){Owner=this};if(d.ShowDialog()==true)section.SelectedItem=d.Result;};
        section.SelectionChanged+=(_,_)=>{if(section.SelectedItem is EndDetailTemplate t){bearing.SelectedItem=t.ApplicableSupports[0];lf.IsEnabled=rf.IsEnabled=SmartSections.NeedsFace(t);if(!lf.IsEnabled)lf.Text=rf.Text="";}};
        PreviewOperation(()=>{
            var t=section.SelectedItem as EndDetailTemplate??throw new ArgumentException("Choose a named girder section.");
            var b=bearing.SelectedItem is SupportKind kind?kind:throw new ArgumentException("Choose the recorded bearing kind.");
            Length? L(TextBox box)=>string.IsNullOrWhiteSpace(box.Text)?null:Length.Parse(box.Text);
            return w.PreviewGirderSectionAssignment(members.SelectedItems.Cast<SupportElement>().Select(s=>s.Id),t.Id,left.IsChecked==true,right.IsChecked==true,b,follow.IsChecked==true,left.IsChecked==true?L(lf):null,right.IsChecked==true?L(rf):null);
        },p=>{w.ApplyDetailing(p);changed();});
    }
}

/// <summary>Local buffer: section choice changes never touch the workspace before the parent preview is applied.</summary>
internal sealed class GirderEndSectionPanel : StackPanel
{
    private sealed record Choice(EndDetailTemplate? Template){public override string ToString()=>Template is {} t?$"{t.Name} / {t.Revision}":"Manual values";}
    private EndDraft draft;private GirderSectionAssignment? assignment;private EndDetail baseline;private bool loading=true;private string? error;
    private readonly ProjectSnapshot source;private readonly SupportElement support;private readonly bool left;
    private readonly ComboBox section=new(),bearing=new(){ItemsSource=Enum.GetValues<SupportKind>()};private readonly TextBox face=new();private readonly CheckBox follow=new(){Content="Follow revisions"};private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};private readonly EndDetailEditor editor;
    public GirderEndSectionPanel(ProjectSnapshot p,SupportElement s,bool left,EndDraft draft,EndDetailEditor editor)
    {
        source=p;support=s;this.left=left;this.draft=draft;this.editor=editor;baseline=draft.ToDetail();assignment=left?s.GirderDetail?.LeftSection:s.GirderDetail?.RightSection;
        var choices=new List<Choice>{new(null)};choices.AddRange(p.EndDetailLibrary.Where(t=>SmartSections.IsGirder(t) && (t.IsCurrent || assignment is not null && t.Name==assignment.Reference.Name && t.Revision==assignment.Reference.Revision)).Select(t=>new Choice(t)));
        section.ItemsSource=choices;section.SelectedItem=choices.FirstOrDefault(c=>c.Template?.Name==assignment?.Reference.Name && c.Template?.Revision==assignment?.Reference.Revision)??choices[0];
        bearing.SelectedItem=assignment?.Bearing??((left?s.StartColumn:s.EndColumn) is null?null:SupportKind.Column);face.Text=assignment?.Reference.FaceDistance?.ToArchitecturalExact()??"";follow.IsChecked=assignment?.Follow==true;
        BeamPropertiesDialog.Row(this,"Section:",section);var pic=new Button {Content="Select section picture…",HorizontalAlignment=HorizontalAlignment.Left};Children.Add(pic);
        BeamPropertiesDialog.Row(this,"Bearing:",bearing);BeamPropertiesDialog.Row(this,"Face:",face);Children.Add(follow);Children.Add(status);
        void State(){var t=(section.SelectedItem as Choice)?.Template;face.IsEnabled=t is not null && SmartSections.NeedsFace(t);bearing.IsEnabled=follow.IsEnabled=t is not null;editor.SetShoeHoleEnabled(t is null || SmartSections.Conditions.Single(c=>c.Code==t.ConditionCode).HasShoeHole);}
        void Select()
        {
            if(loading)return;State();var t=(section.SelectedItem as Choice)?.Template;
            try
            {
                if(t is null){assignment=null;error=null;status.Text="Manual values retain the current dimensions.";return;}
                if(bearing.SelectedItem is not SupportKind kind)throw new ArgumentException("Choose the recorded bearing kind.");
                if(!GirderSections.Applicable(support,t,left,kind))throw new ArgumentException("Section and bearing do not match the linked column or picture.");
                var distance=face.IsEnabled && !string.IsNullOrWhiteSpace(face.Text)?Length.Parse(face.Text):(Length?)null;
                var detail=SmartSections.ResolveGirder(t,distance);assignment=new(new(t.Name,t.Revision){FaceDistance=distance},kind,follow.IsChecked==true);
                draft=EndDraft.From(detail);editor.DataContext=draft;baseline=detail;error=null;status.Text=t.Name+" / "+t.Revision+" — "+SmartSections.BasisDescription(t);
            }
            catch(Exception ex)when(MainWindow.IsUserError(ex)){error=ex.Message;status.Text=error;}
        }
        section.SelectionChanged+=(_,_)=>{if(!loading && (section.SelectedItem as Choice)?.Template is {} t){loading=true;bearing.SelectedItem=t.ApplicableSupports[0];if(!SmartSections.NeedsFace(t))face.Text="";loading=false;}Select();};
        bearing.SelectionChanged+=(_,_)=>Select();face.TextChanged+=(_,_)=>Select();follow.Checked+=(_,_)=>Select();follow.Unchecked+=(_,_)=>Select();
        pic.Click+=(_,_)=>{var d=new AssignedSectionPictureDialog(choices.Where(c=>c.Template is not null).Select(c=>c.Template!),((Choice)section.SelectedItem).Template?.Id){Owner=Window.GetWindow(this)};if(d.ShowDialog()!=true)return;loading=true;section.SelectedItem=choices.FirstOrDefault(c=>c.Template?.Id==d.Result?.Id)??choices[0];if(d.Result is {} t)bearing.SelectedItem=t.ApplicableSupports[0];loading=false;Select();};
        State();loading=false;
    }
    public (EndDetail Detail,GirderSectionAssignment? Assignment) Read()
    {
        if(error is not null)throw new ArgumentException(error);var detail=draft.ToDetail();
        return(detail,detail==baseline?assignment:null);
    }
}
