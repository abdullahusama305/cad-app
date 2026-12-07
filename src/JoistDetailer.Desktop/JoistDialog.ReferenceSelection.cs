using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public partial class JoistDialog
{
    private void InitializeReferenceInputs()
    {
        var input=draft.TableInputs;
        TableSpanAdjustment.Text=input?.SpanAdjustment.ToArchitecturalExact()??"0\"";
        TableSpanNote.Text=input?.SpanNote??"";
        TableWeightTreatment.SelectedIndex=input?.TotalIncludesSelfWeight==false?1:0;
        TableDeflection.Text=(input?.LiveDeflectionRatio??360).ToString(CultureInfo.InvariantCulture);
        UseSjiInputs.IsChecked=input is not null;
        var record=ApprovedDesignations.Lookup(draft.Designation,ApprovedDesignations.JoistCategory(draft.Designation)).Record;
        CandidateRequest.Text=SjiCandidateRequest.TryParse(draft.Designation,out _)?draft.Designation:
            record?.NominalDepthInches is {} depth?depth.ToString("G29",CultureInfo.InvariantCulture)+record.Series:"K";
        ReferenceCandidates.SelectionChanged+=(_,_)=>CandidateDetails.Text=ReferenceCandidates.SelectedItem is CatalogLoadRow r?
            $"{r.Designation}: TL capacity {r.TotalCapacityPlf:0.####} lb/ft, L/360 load {r.LiveCapacityPlf:0.####} lb/ft, approximate weight {r.ApproximateWeightPlf:0.####} lb/ft. {r.SourcePage}":"";
        AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((_,_)=>PreviewReferenceInputs()));
        UseSjiInputs.Checked+=(_,_)=>PreviewReferenceInputs();UseSjiInputs.Unchecked+=(_,_)=>PreviewReferenceInputs();
        TableWeightTreatment.SelectionChanged+=(_,_)=>PreviewReferenceInputs();BasisPicker.SelectionChanged+=(_,_)=>PreviewReferenceInputs();
        PreviewReferenceInputs();
    }
    private void ReadSjiInputs()
    {
        draft.TableInputs=UseSjiInputs.IsChecked==true?new(Length.Parse(TableSpanAdjustment.Text),TableWeightTreatment.SelectedIndex==0,
            decimal.Parse(TableDeflection.Text,CultureInfo.InvariantCulture),TableSpanNote.Text.Trim()):null;
        if(draft.TableInputs is {} input)input.Validate(Length.Parse(draft.Reference));
    }
    private void PreviewReferenceInputs()
    {
        if(SjiCandidateRequest.TryParse(draft.Designation,out _))
        {
            ReferenceResult.Text="This is a family/depth selection request. Confirm TL/LL and SJI inputs, find passing candidates, then use a complete published designation.";
            if(CandidateRequest.Text!=draft.Designation)CandidateRequest.Text=draft.Designation;
            return;
        }
        CheckReference(this,new RoutedEventArgs());
    }
    private void FindReferenceCandidates(object sender,RoutedEventArgs e)
    {
        try
        {
            RefreshAttachmentDraft(true);ReadSjiInputs();if(catalog is null)throw new ArgumentException("Install a reference catalog before finding candidates.");
            if(!supports.IsDefault)draft.RefreshEndSkew(draft.Placement,supports);
            var member=draft.ToInstance(Guid.NewGuid());var rows=EngineeringChecks.Candidates(member.Definition,catalog,CandidateRequest.Text);
            ReferenceCandidates.ItemsSource=rows;ReferenceCandidates.SelectedIndex=rows.IsEmpty?-1:0;
            if(rows.IsEmpty)throw new ArgumentException(catalog.Calculation==CatalogCalculation.Sji2020Asd?
                SjiCandidateRequest.Parse(CandidateRequest.Text).NoCandidateReason(member.Definition,catalog):"No matching candidate passes the installed recorded rows.");
            Error.Text="";
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){ReferenceCandidates.ItemsSource=null;Error.Text=ex.Message;}
    }
    private void UseReferenceCandidate(object sender,RoutedEventArgs e)
    {
        try
        {
            RefreshAttachmentDraft(true);ReadSjiInputs();var row=ReferenceCandidates.SelectedItem as CatalogLoadRow??throw new ArgumentException("Find and select a passing candidate first.");
            if(catalog is null)throw new ArgumentException("Install a reference catalog first.");
            if(!supports.IsDefault)draft.RefreshEndSkew(draft.Placement,supports);
            draft.SelectReferenceCandidate(catalog,row);DesignationBox.Text=draft.Designation;RefreshSectionsForDesignation();CheckReference(sender,e);Error.Text="";
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}
    }
}
