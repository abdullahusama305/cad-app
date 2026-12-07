using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class SupportDialog : Window
{
    private readonly SupportDraft draft;
    private readonly Action<SupportDraft> commit;
    private readonly ReferenceSystem? reference;
    private PositionCoordinates positions;
    private bool updatingPositions;

    public SupportDialog(SupportDraft draft, Action<SupportDraft> commit,ReferenceSystem? reference=null,PositionCoordinates positions=PositionCoordinates.Global,bool isNew=false)
    {
        this.draft = draft; this.commit = commit;this.reference=reference;
        InitializeComponent();
        updatingPositions=true;PositionsPicker.ItemsSource=reference is null?new[]{"Global"}:new[]{"Global","Reference System"};
        this.positions=reference is null?PositionCoordinates.Global:positions;draft.SetCoordinateFrame(this.positions,reference,!isNew);PositionsPicker.SelectedIndex=(int)this.positions;updatingPositions=false;
        KindPicker.ItemsSource = Enum.GetValues<SupportKind>();
        DataContext = draft;
        UpdateKindControls();
        UpdateSourceSummary();
        ShowPositions();
    }

    private void PositionsChanged(object sender,SelectionChangedEventArgs e)
    {
        if(updatingPositions||PositionsPicker.SelectedIndex<0)return;
        try{draft.SetCoordinateFrame((PositionCoordinates)PositionsPicker.SelectedIndex,reference);positions=(PositionCoordinates)PositionsPicker.SelectedIndex;DataContext=null;DataContext=draft;Error.Text="";ShowPositions();}
        catch(Exception ex)when(MainWindow.IsUserError(ex)){updatingPositions=true;PositionsPicker.SelectedIndex=(int)positions;updatingPositions=false;Error.Text=ex.Message;}
    }
    private void ShowPositions()=>PositionsHelp.Text=positions==PositionCoordinates.Global?"Absolute project X/Y coordinates.":$"Relative to {reference!.Name} origin X {reference.OriginX.ToArchitecturalExact()}, Y {reference.OriginY.ToArchitecturalExact()}. X/Y remain parallel to global axes; changing the entry view preserves geometry.";

    private void KindChanged(object sender, SelectionChangedEventArgs e) => UpdateKindControls();
    private void SectionChanged(object sender, TextChangedEventArgs e)=>UpdateSourceSummary();
    private void UpdateSourceSummary()
    {
        if(SourceSummary is null)return;
        var name=draft.Section.Trim();
        var r=ApprovedDesignations.Records.FirstOrDefault(r=>r.Id==draft.DesignationEvidence?.RecordId && r.Designation==name)
            ?? ApprovedDesignations.Lookup(name,"STEEL").Record;
        SourceSummary.Text=r is null?"No published dimensions for this exact selection.":
            r.SourceRecord+"\n"+string.Join(" | ",r.Properties.Where(p=>p.Name is "Flange width (detailing)" or "Outside width" or "Outside diameter" or "Depth (detailing)" or "Nominal weight").Select(p=>$"{p.Name}: {p.Value} {p.Unit}"))+"\nPublished drafting dimensions; an override takes precedence. Catalog identity does not establish structural suitability.";
    }

    private void UpdateKindControls()
    {
        if (EndXBox is null) return;
        EndXBox.IsEnabled = EndYBox.IsEnabled = draft.Kind != SupportKind.Column;
        GirderDrawnPanel.Visibility=draft.Kind==SupportKind.JoistGirder?Visibility.Visible:Visibility.Collapsed;
        ThicknessBox.IsEnabled = draft.Kind == SupportKind.ConcreteWall;
        if (draft.Kind == SupportKind.ConcreteWall && string.IsNullOrWhiteSpace(draft.Thickness))
            draft.Thickness = "8\"";
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        try {
            if(draft.Kind!=SupportKind.ConcreteWall && !string.IsNullOrWhiteSpace(draft.Section)){draft.DesignationEvidence=DesignationConfirmation.Check(this,draft.Section.Trim(),draft.Kind==SupportKind.JoistGirder?"GIRDER":"STEEL",draft.DesignationEvidence);if(draft.DesignationEvidence is null)return;}
            commit(draft); DialogResult = true; }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
    }
}
