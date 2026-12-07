using System.Windows;
using System.Collections.Immutable;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class JoistDialog : Window
{
    private readonly JoistDraft draft;
    private readonly Action<JoistDraft> commit;
    private readonly EngineeringCatalog? catalog;
    private readonly JoistInstance? original;
    private readonly ImmutableArray<SupportElement> supports;

    public JoistDialog(JoistDraft draft, Action<JoistDraft> commit,
        JoistInstance? original = null, ImmutableArray<SupportElement> supports = default, EngineeringCatalog? catalog = null,ProjectSnapshot? project = null)
    {
        this.draft = draft; this.catalog = catalog; this.original=original; this.supports=supports;
        this.commit = commit;
        InitializeComponent();
        BasisPicker.ItemsSource = new[]
        {
            new { Value = ReferenceLengthBasis.Unspecified, Label = "Unspecified" },
            new { Value = ReferenceLengthBasis.GridCenterToCenter, Label = "Grid center to center" },
            new { Value = ReferenceLengthBasis.InsideWallFaces, Label = "Inside wall faces" }
        };
        DataContext = draft;
        EndSchematic.Draft = draft;
        AddHandler(System.Windows.Controls.TextBox.TextChangedEvent,
            new System.Windows.Controls.TextChangedEventHandler((_,_) => EndSchematic.InvalidateVisual()));
        NonStandardReviewer.Text = original?.NonStandardAcceptance?.Reviewer ?? "";
        NonStandardReason.Text = original?.NonStandardAcceptance?.Reason ?? "";
        ReferenceResult.Text = catalog is null ? "No reviewed load-table rows installed. Import through Libraries → Engineering reference catalog." : $"Reference catalog: {catalog.Id} / {catalog.Edition}. Use Check after editing.";
        InitializeAttachments(project);
        InitializeSections(project);
        InitializeNotes(project);
        BearingRiseBox.IsReadOnly=draft.BeamSlopeLink is not null;
        BeamSlopeHint.Text=draft.BeamSlopeLink is null?"":"Rise follows beam elevations. Use Tools → Joist bearing elevations to change offsets or detach the link.";
        DesignationBox.LostKeyboardFocus+=(_,_)=>RefreshSectionsForDesignation();
        InitializeReferenceInputs();

    }

    private void PreviewGeometry(object sender,RoutedEventArgs e)
    {
        try
        {
            var j=draft.ToInstance(Guid.NewGuid());
            if(attachmentProject is not null)j=BeamSlopeLinks.Update(attachmentProject,j);
            if(j.Placement is not null && !supports.IsDefault) j=JoistGeometry.Recalculate(j,supports);
            GeometryResult.Text=JoistGeometry.Summary(j.Definition)+"\n"+SeatDepthReferences.Summary(j.Definition);
        }
        catch(Exception ex) when(MainWindow.IsUserError(ex)) {GeometryResult.Text=ex.Message;}
    }

    private void CheckReference(object sender,RoutedEventArgs e)
    {
        try { ReadSjiInputs(); if(!supports.IsDefault) draft.RefreshEndSkew(draft.Placement,supports); var check = EngineeringChecks.Check(draft.ToInstance(Guid.NewGuid()).Definition,catalog); ReferenceResult.Text = ApprovedDesignations.Lookup(draft.Designation.Trim(),ApprovedDesignations.JoistCategory(draft.Designation.Trim())).Message+"\nProject table screening: "+(check.Status == DesignationStatus.Valid ? "Table pass" : check.Status.ToString())+": "+check.Reason; }
        catch(Exception ex) when(MainWindow.IsUserError(ex)) { ReferenceResult.Text = ex.Message; }
    }
    private void Apply(object sender, RoutedEventArgs e)
    {
        try
        {
            RefreshAttachmentDraft(true);
            ReadSjiInputs();
            if(SjiCandidateRequest.TryParse(draft.Designation,out _))throw new ArgumentException("A family/depth request is not a complete designation. Use Find passing candidates in Loads and reference checks, then choose a published designation.");
            if(leftSectionInvalid || rightSectionInvalid)throw new ArgumentException("Correct the selected smart section and its face distance, or choose Manual values.");
            if(!supports.IsDefault) draft.RefreshEndSkew(draft.Placement,supports);
            RefreshBeamSlope();
            var member = draft.ToInstance(Guid.NewGuid()); var check = EngineeringChecks.Check(member.Definition,catalog);
            if (check.Status is DesignationStatus.OutsideLimits or DesignationStatus.Unsupported && !EngineeringChecks.IsCurrentAcceptance(member,catalog))
            {
                if (MessageBox.Show(this,check.Reason+"\n\nKeep this designation as nonstandard?", "Non-Standard Designation",MessageBoxButton.YesNo,MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                draft.AcknowledgeNonStandard(catalog,NonStandardReviewer.Text,NonStandardReason.Text);
            }
            draft.DesignationEvidence=DesignationConfirmation.Check(this,draft.Designation.Trim(),ApprovedDesignations.JoistCategory(draft.Designation.Trim()),draft.DesignationEvidence);
            if(draft.DesignationEvidence is null)return;
            commit(draft); DialogResult = true;
        }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
    }
}
