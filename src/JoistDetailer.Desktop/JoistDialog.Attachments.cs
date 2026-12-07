using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class JoistDialog
{
    private ProjectSnapshot? attachmentProject;
    private bool attachmentLoading;
    private Action? refreshSectionLists;
    private Action? refreshSectionValues;
    internal bool ReviewSectionInputInvalid=>leftSectionInvalid || rightSectionInvalid;
    internal void ReviewRefreshAttachmentDraft()=>RefreshAttachmentDraft(true);
    private void InitializeAttachments(ProjectSnapshot? project)
    {
        attachmentProject=project;attachmentLoading=true;
        var candidates=supports.IsDefault?[]:supports.Where(s=>s.PlanId==draft.Plan).ToArray();
        foreach(var left in new[]{true,false})
        {
            var combo=left?LeftAttach:RightAttach;var box=left?LeftStation:RightStation;var offset=left?LeftNormalOffset:RightNormalOffset;var a=left?draft.Placement?.Start:draft.Placement?.End;
            combo.ItemsSource=candidates;combo.SelectedItem=candidates.FirstOrDefault(s=>s.Id==a?.SupportId);combo.IsEnabled=project is not null && original is not null;
            var s=combo.SelectedItem as SupportElement;box.Text=s is null?"0\"":(a!.DistanceFromStart??CurvedSupports.Length(s)*a.Position).ToArchitecturalExact();box.IsEnabled=combo.IsEnabled && s?.Kind!=SupportKind.Column;
            offset.Text=(a?.NormalOffset??Length.Zero).ToArchitecturalExact();offset.IsEnabled=box.IsEnabled;
            combo.SelectionChanged+=(_,_)=>{
                if(attachmentLoading)return;
                attachmentLoading=true;box.Text="0\"";offset.Text="0\"";box.IsEnabled=combo.IsEnabled && (combo.SelectedItem as SupportElement)?.Kind!=SupportKind.Column;offset.IsEnabled=box.IsEnabled;attachmentLoading=false;RefreshAttachmentDraft(false);
            };
            box.TextChanged+=(_,_)=>{if(!attachmentLoading)RefreshAttachmentDraft(false);};
            offset.TextChanged+=(_,_)=>{if(!attachmentLoading)RefreshAttachmentDraft(false);};
        }
        attachmentLoading=false;ShowAttachmentPositions();
    }
    private void ShowAttachmentPositions()
    {
        if(draft.Placement is null || supports.IsDefault){LeftPosition.Text=RightPosition.Text="Not placed";return;}
        var points=PlacementOperations.Resolve(draft.Placement,supports,draft.Plan);
        LeftPosition.Text=$"X: {points.Start.X.ToArchitecturalExact()}\nY: {points.Start.Y.ToArchitecturalExact()}";
        RightPosition.Text=$"X: {points.End.X.ToArchitecturalExact()}\nY: {points.End.Y.ToArchitecturalExact()}";
    }
    private void RefreshAttachmentDraft(bool throwOnError)
    {
        if(attachmentProject is null || original is null)return;
        try
        {
            if(LeftAttach.SelectedItem is null && RightAttach.SelectedItem is null && original.Placement is null)return;
            if(LeftAttach.SelectedItem is not SupportElement l || RightAttach.SelectedItem is not SupportElement r)throw new ArgumentException("Choose both attachment supports.");
            var placement=new JoistPlacement(JoistAttachmentEditing.AtStation(attachmentProject,draft.Plan,l.Id,Length.Parse(LeftStation.Text),Length.Parse(LeftNormalOffset.Text)),JoistAttachmentEditing.AtStation(attachmentProject,draft.Plan,r.Id,Length.Parse(RightStation.Text),Length.Parse(RightNormalOffset.Text)));
            var length=PlacementOperations.DeriveReferenceLength(placement,supports,draft.Plan);
            // Store links only after both stations and the pair are valid. A rejected intermediate input stays in the dialog.
            draft.RefreshEndSkew(placement,supports);draft.SetPlacement(placement);draft.Reference=length.ToArchitecturalExact();
            RefreshBeamSlope();DataContext=null;DataContext=draft;ShowAttachmentPositions();EndSchematic.InvalidateVisual();refreshSectionLists?.Invoke();
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;if(throwOnError)throw;}
    }
    private void RefreshBeamSlope()
    {
        if(draft.BeamSlopeLink is null || attachmentProject is null)return;
        var j=BeamSlopeLinks.Update(attachmentProject,draft.ToInstance(original?.Id??Guid.NewGuid()));
        draft.BearingRise=j.Definition.SlopeGeometry!.Rise.ToArchitecturalExact();draft.RefreshEndSkew(draft.Placement,supports);
    }
    private void RefreshSectionsForDesignation(){refreshSectionLists?.Invoke();refreshSectionValues?.Invoke();}
    private JoistInstance? SectionMember()=>original is null?null:original with {Placement=draft.Placement,Definition=original.Definition with {Designation=draft.Designation}};
}
