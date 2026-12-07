using System.IO;
using System.Collections.Immutable;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    /// <summary>Opt-in Windows-only renderer review: writes actual WPF captures and measured layout checks.</summary>
    internal async Task<int> RunUiReview(string directory)
    {
        Directory.CreateDirectory(directory);
        var results = new List<string>();
        var failures = new List<string>();
        var captures = new List<object>();
        void Check(bool condition,string description)
        { (condition ? results : failures).Add(description); }
        async Task Capture(Window window,string name)
        {
            await Dispatcher.InvokeAsync(window.UpdateLayout,DispatcherPriority.Render);
            var content = window.Content as FrameworkElement
                ?? throw new InvalidOperationException("The reviewed window has no content.");
            Check(content.ActualWidth > 100 && content.ActualHeight > 100,name + " has visible content");
            var dpi = VisualTreeHelper.GetDpi(content);
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth*dpi.DpiScaleX),
                (int)Math.Ceiling(content.ActualHeight*dpi.DpiScaleY),dpi.PixelsPerInchX,dpi.PixelsPerInchY,PixelFormats.Pbgra32);
            bitmap.Render(content);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var output = File.Create(Path.Combine(directory,name+".png")); encoder.Save(output);
            captures.Add(new {Name=name,WidthDip=content.ActualWidth,HeightDip=content.ActualHeight,
                PixelWidth=bitmap.PixelWidth,PixelHeight=bitmap.PixelHeight,DpiX=dpi.PixelsPerInchX,DpiY=dpi.PixelsPerInchY});
        }
        async Task ReviewDialog(Window dialog,string name)
        {
            dialog.Owner = this;
            try { dialog.Show(); await Capture(dialog,name); }
            finally { dialog.Close(); }
        }
        try
        {
            WindowState = WindowState.Normal; Width = 1280; Height = 800;
            await Capture(this,"01-new-drawing");
            Check(GridPreview.ActualHeight > 600,"main canvas occupies at least 600 DIPs at 1280×800");
            Check(MainMenu.Items.Count == 10,"ten classic top-level menus");
            Check(workspace.ReferenceSystems.Single().Axes.Length == 2,"new drawing contains perpendicular starter axes");
            var sample = ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","cad-interaction-demo.joist.json"))
                with { Settings = ProjectSettings.VideoWorkspaceDefaults };
            workspace = ProjectWorkspace.FromSample(sample); Refresh("UI review demo"); GridPreview.ZoomExtents();
            await ReviewPreferenceDialogs(Capture,Check);
            await Capture(this,"02-model-canvas");
            var selectionPlan=CanvasPlanPicker.SelectedItem as string??"plan_1";
            await ReviewDialog(new DrawingSelectionDialog(workspace.Project,selectionPlan),"02b-group-selection");
            var selectionSnapshot=ProjectStorage.Serialize(workspace.Project);
            SelectAllDrawingItems(this,new RoutedEventArgs());
            var expectedSelection=DrawingSelection.Find(workspace.Project,new(){Plan=selectionPlan}).Select(i=>i.Id).ToHashSet();
            Check(expectedSelection.SetEquals(GridPreview.SelectedDrawingIds),"V40 Select All retains mixed drawing IDs after table synchronization");
            await Capture(this,"02c-select-all");
            Check(selectionSnapshot==ProjectStorage.Serialize(workspace.Project),"Group selection does not mutate the drawing");
            GridPreview.ClearSelection();Check(GridPreview.SelectedDrawingIds.Count==0,"V40 Clear Selection removes the mixed drawing group");
            await ReviewQuickEditing(Capture,Check);
            await ReviewViewportInteractions(Capture,Check);
            if(SelectedReferenceSystem is {} selectionGrid)await ReviewDialog(new AutomaticDimensionsDialog(workspace,selectionGrid.Id,()=>{}),"02e-automatic-dimensions");
            ToggleMemberLabelEditing(this,new RoutedEventArgs());
            Check(GridPreview.ReviewF2DimensionLabelFallthrough(),"V39 F2 skips absent member labels and starts a real rendered grid dimension label drag");
            GridPreview.CancelTransientInteraction();SelectViewportTool(this,new RoutedEventArgs());
            foreach (var key in new[] { "Grids","Joists","Notes","Ends","Bom","Supports" })
            {
                OpenEditor(key); await Capture(editorWindows[key],"03-"+key.ToLowerInvariant());
                editorWindows[key].Close();
                Check(!editorWindows.ContainsKey(key),key+" closes without retaining the window");
                OpenEditor(key); await Capture(editorWindows[key],"04-reopened-"+key.ToLowerInvariant()); editorWindows[key].Close();
            }
            var joist = workspace.Project.Joists[0];
            Joists.SelectedItem = Joists.Items.Cast<JoistDisplay>().Single(item => item.Id == joist.Id);
            Check(GridPreview.SelectedObjectId == joist.Id,"joist table selection follows onto the main canvas");
            await ReviewDialog(new JoistDialog(JoistDraft.From(joist),_=>{},joist,workspace.Supports),"05-joist-properties");
            await ReviewDialog(new GridOffsetDialog("A1",new GridOffsetDraft(),_=>{}),"06-item-offset");
            await ReviewDialog(new ProjectInformationDialog(ProjectInformationDraft.From(workspace.Project),_=>{}),"07-general-info");
            await ReviewDialog(new AxisTableDialog(workspace.Project.ProjectName,workspace.ReferenceSystems[0],null,_=>{}),"07b-axes-table");
            var presentationBefore = ProjectStorage.Serialize(workspace.Project);
            var bubbleAxis = workspace.ReferenceSystems[0].Axes[0];
            GridPreview.InteractionMode = GridViewportMode.EditBubbles;
            CanvasAxisEdited(this,new GridAxisEditedEventArgs(GridPresentationOperations.MoveBubble(bubbleAxis,false,
                new PlanPoint(bubbleAxis.Coordinate+Length.Parse("5'"),bubbleAxis.End+Length.Parse("3'")))));
            Check(GridPreview.InteractionMode == GridViewportMode.EditBubbles,"bubble editing remains active after a completed drag");
            await Capture(this,"07c-bubble-jog");
            workspace.Undo(); Refresh("Presentation undo reviewed");
            Check(presentationBefore == ProjectStorage.Serialize(workspace.Project),"bubble editing undo restores the model");
            var reviewPlan=CanvasPlanPicker.SelectedItem as string ?? "plan_1";
            workspace.AddConstructionLine(new(Guid.NewGuid(),reviewPlan,"Review H",new(new(150),new(201)),new(new(152),new(201))));
            workspace.AddConstructionLine(new(Guid.NewGuid(),reviewPlan,"Review V",new(new(151),new(200)),new(new(151),new(202))));
            Refresh("Valid review intersection");
            CanvasColumnPointChosen(this,new CanvasPointEventArgs(new PlanPoint(new Length(151),new Length(201))));
            Check(workspace.Supports.Length == sample.Supports.Length+1,"drawing point creates one column");
            Check(GridPreview.InteractionMode == GridViewportMode.ColumnPoint,"column placement remains active for the next point");
            await Capture(this,"07d-clicked-column");
            workspace.Undo(); workspace.Undo(); workspace.Undo(); Refresh("Column undo reviewed");
            Check(presentationBefore == ProjectStorage.Serialize(workspace.Project),"column placement undo restores the model");
            var axis = workspace.ReferenceSystems[0].Axes[0];
            ViewportAxisSelected(this,new GridAxisSelectedEventArgs(axis.Id));
            var before = ProjectStorage.Serialize(workspace.Project);
            var request = new GridOffsetRequest(axis.Id,Length.Parse("3'"),2,OffsetDirection.Positive,"REVIEW",1,"");
            pendingOffset = (workspace.ReferenceSystems[0].Id,request);
            GridPreview.BeginOffsetSide(axis.Id); GridPreview.CancelTransientInteraction(); pendingOffset = null;
            Check(before == ProjectStorage.Serialize(workspace.Project),"canceling offset side selection leaves the model unchanged");
            pendingOffset = (workspace.ReferenceSystems[0].Id,request);
            CanvasOffsetSideChosen(this,new OffsetSideEventArgs(OffsetDirection.Negative));
            Check(workspace.ReferenceSystems[0].Axes.Length == sample.ReferenceSystems[0].Axes.Length+2,"offset creates all requested axes");
            workspace.Undo(); Refresh("Undo reviewed");
            Check(before == ProjectStorage.Serialize(workspace.Project),"one undo restores the complete offset operation");
            await Capture(this,"08-after-undo");
            var columns = workspace.Supports.Where(s => s.Kind == SupportKind.Column).Select(s => s.Id).ToArray();
            RestoreModelSelection(columns);
            Check(GridPreview.SelectedObjectIds.Count == 2 && SupportsGrid.SelectedItems.Count == 2,
                "two selected columns remain selected in canvas and support table");
            await Capture(this,"09-multiple-columns");
            await ReviewDialog(new BatchEditDialog(workspace.Project,columns,_=>{}),"10-bulk-supports");
            var batchBefore = ProjectStorage.Serialize(workspace.Project);
            workspace.BulkEdit(columns,new BatchChanges(new SupportBatchChanges { Rotation = new(90) },new()));
            Refresh("Bulk update review");
            Check(GridPreview.SelectedObjectIds.Count == 2 && SupportsGrid.SelectedItems.Count == 2,
                "refresh preserves the complete batch selection");
            workspace.Undo(); Refresh("Bulk undo review");
            Check(batchBefore == ProjectStorage.Serialize(workspace.Project),"one undo restores both column rotations");
            var firstBeam = workspace.Supports.First(s => s.Kind == SupportKind.Beam);
            var secondBeam = workspace.Supports.Where(s => s.Kind == SupportKind.Beam).Skip(1).First();
            var runDraft = new JoistRunDraft { StartSupportId = firstBeam.Id,EndSupportId = secondBeam.Id,
                FirstCoordinate = "50\"",Spacing = "50\"",Count = "2",Designation = "24K10" };
            await ReviewDialog(new JoistRunDialog(workspace,"plan_1",runDraft,_=>{}),"11-joist-run");
            var run = workspace.AddJoistRun(runDraft.ToRequest(workspace.Project));
            Refresh("Run review"); RestoreModelSelection(run.Select(j => j.Id));
            Check(PlacementJoists.SelectedItems.Count == 2 && Joists.SelectedItems.Count == 2,
                "new run selects every new joist in both tables");
            await Capture(this,"12-placed-run");
            await ReviewDialog(new BatchEditDialog(workspace.Project,run.Select(j => j.Id).ToArray(),_=>{}),"13-bulk-joists");
            workspace.Undo(); Refresh("Run undo review");
            Check(batchBefore == ProjectStorage.Serialize(workspace.Project),"one undo removes the whole run");
            await ReviewDialog(new BeamPlacementDialog("W14X22","1",(_,_)=>{}),"14-beam-tool");
            CanvasBeamPointsChosen(this,new BeamPointsEventArgs(new PlanPoint(new Length(100),Length.Zero),new PlanPoint(new Length(100),new Length(240))));
            Check(GridPreview.InteractionMode == GridViewportMode.BeamPoints && workspace.Supports.Length == sample.Supports.Length+1,
                "beam placement adds one beam and keeps drawing mode active");
            GridPreview.CancelTransientInteraction();
            workspace.Undo(); Refresh("Beam undo review");
            Check(batchBefore == ProjectStorage.Serialize(workspace.Project),"one undo removes the beam");
            workspace = ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","marking-workflow-demo.joist.json")));
            Refresh("Synthetic marking review"); GridPreview.ZoomExtents();
            await Capture(this,"15-temporary-marks");
            await ReviewDialog(new PieceMarkingDialog(workspace,[],_=>{}),"16-piece-marker-preview");
            var unmarked = ProjectStorage.Serialize(workspace.Project);
            workspace.ApplyMarks(workspace.PreviewMarks(new())); Refresh("Automatic marking review");
            Check(workspace.Bom.Length == 8 && workspace.Bom.Sum(r => r.Quantity) == 18,"marking creates eight groups for eighteen pieces");
            await Capture(this,"17-marked-drawing");
            var marked = ProjectStorage.Serialize(workspace.Project);
            await ReviewDialog(new DwgExportDialog(workspace.Project,"Demo",null),"17b-dwg-ready");
            var dwgPath = Path.Combine(directory,"marked-review.dwg");
            var dwgReport = DwgExporter.Save(dwgPath,workspace.Project,new("Demo",null));
            Check(dwgReport.PlacedJoists == 18 && dwgReport.CanExport && File.Exists(dwgPath),"native DWG saves eighteen marked joists on Windows");
            Check(marked == ProjectStorage.Serialize(workspace.Project),"DWG export does not alter source project");
            var pair = workspace.Project.Joists.Take(2).ToArray();
            workspace.AssignNote(pair[0].Id,workspace.NoteLibrary.Single(n => n.Code == "P1").Id);
            workspace.AssignNote(pair[1].Id,workspace.NoteLibrary.Single(n => n.Code == "P2").Id);
            Refresh("Changed note review"); OpenEditor("Bom"); await Capture(editorWindows["Bom"],"18-conflicting-bom"); editorWindows["Bom"].Close();
            Check(workspace.Bom.Count(r => r.PieceMark == "J1") == 2,"edited equal marks remain separate draft rows");
            await ReviewDialog(new DwgExportDialog(workspace.Project,"Demo",null),"18b-dwg-pending-marks");
            Check(!DwgExporter.Preview(workspace.Project,new("Demo",null)).CanExport,"DWG preflight blocks changed marks");
            await ReviewDialog(new PieceMarkingDialog(workspace,[],_=>{}),"19-remark-preview");
            workspace.ApplyMarks(workspace.PreviewMarks(new())); Refresh("Re-marked note split");
            Check(workspace.Bom.Length == 9 && !workspace.Bom.Any(r => r.NeedsRemark),"re-marking splits the notes into nine consistent groups");
            await Capture(this,"20-remarked-drawing");
            workspace.Undo(); workspace.Undo(); workspace.Undo(); Refresh("Mark undo review");
            Check(marked == ProjectStorage.Serialize(workspace.Project),"undo restores both notes and the previous marks");
            workspace.Undo(); Check(unmarked == ProjectStorage.Serialize(workspace.Project),"one marking undo restores temporary labels");
            var completion = ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","completion-workflow-demo.joist.json"));
            workspace = ProjectWorkspace.FromSample(completion); Refresh("V12 workflow review"); GridPreview.ZoomExtents();
            await Capture(this,"21-v12-workflow");
            await ReviewDialog(new EngineeringDialog(workspace,()=>{}),"22-reference-checks");
            await ReviewDialog(new IssueHistoryDialog(workspace,()=>{}),"23-issue-history");
            await ReviewDialog(new AnnotationManager(workspace,"Demo",[],()=>{}),"24-annotations");
            await ReviewDialog(new AnnotationDialog(workspace,"Demo",[],completion.Annotations[0],()=>{}),"25-member-dimensions");
            await ReviewDialog(new GridAttachmentDialog(workspace,completion.Supports[0],()=>{}),"26-grid-attachment");
            await ReviewDialog(new SteelSectionDialog(workspace,null,()=>{}),"27-steel-catalog");
            await ReviewDialog(new GridAlignmentDialog(workspace,()=>{}),"28-grid-alignment");
            await ReviewDialog(new AnnotationDialog(workspace,"Demo",[],completion.Annotations.Last(),()=>{}),"29-revision-cloud");
            var completionReport = DwgExporter.Save(Path.Combine(directory,"v12-workflow.dwg"),completion,new("Demo",completion.ReferenceSystems[0].Id));
            ExcelBomExporter.Save(Path.Combine(directory,"v12-workflow.xlsx"),completion);
            Check(completionReport.Dimensions == 2,"V12 exports both member dimensions on Windows");
            Check(IssueHistory.Compare(completion,completion.Issues[0]).Length == 1,"V12 demo records one changed member since issue A");
            Check(EngineeringChecks.Check(completion.Joists[0].Definition,completion.Catalog).Status == DesignationStatus.ReferenceDataUnavailable,"V12 demo does not claim structural validation");
            var detailing = ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","detailing-workflow-demo.joist.json"));
            workspace = ProjectWorkspace.FromSample(detailing); Refresh("V13 detailing review"); GridPreview.ZoomExtents();
            await Capture(this,"30-v13-detailing");
            var ids = detailing.Joists.Take(3).Select(j=>j.Id).ToArray();
            await ReviewDialog(new SmartSectionGallery(workspace,System.Collections.Immutable.ImmutableArray.CreateRange(ids),()=>{}),"31-smart-section-gallery");
            await ReviewDialog(new ModelTransformDialog(workspace,detailing.Supports.Select(s=>s.Id).ToArray(),_=>{}),"32-model-transform");
            await ReviewDialog(new MemberLabelDialog(workspace,[ids[0]],()=>{}),"33-member-labels");
            await ReviewDialog(new ColumnAttachmentDialog(workspace,detailing.Supports[0],()=>{}),"34-column-attachment");
            await ReviewDialog(new AnnotationDialog(workspace,"Demo",[],detailing.Annotations.Last(),()=>{}),"35-beam-dimensions");
            await ReviewDialog(new BeamConversionDialog(workspace,detailing.Supports[0],_=>{}),"36-beam-to-joists");
            var template = detailing.EndDetailLibrary.Single();
            await ReviewDialog(new EndDetailTemplateDialog(EndDetailTemplateDraft.From(template),true,_=>{},d=>workspace.PreviewEndRevision(template.Id,d.ToTemplate(Guid.NewGuid())),workspace.ApplyDetailing),"37-condition-revision");
            ToggleMemberLabelEditing(this,new RoutedEventArgs()); Check(GridPreview.LabelEditingEnabled,"F2 mode enables member label dragging");
            var beforeLabel = workspace.Project.Joists[0]; OnMemberLabelMoved(this,new(beforeLabel.Id,new(new(12),new(0))));
            Check(GridPreview.LabelEditingEnabled && workspace.Project.Joists[0].LabelOffset.X == beforeLabel.LabelOffset.X+new Length(12),"label drag commits while retaining F2 mode");
            Check(workspace.Project.Joists[0].Placement == beforeLabel.Placement,"label drag preserves member geometry");
            SelectViewportTool(this,new RoutedEventArgs()); Check(!GridPreview.LabelEditingEnabled,"Esc/select exits label editing");
            var detailedReport = DwgExporter.Save(Path.Combine(directory,"v13-detailing.dwg"),detailing,new("Demo",detailing.ReferenceSystems[0].Id));
            Check(detailedReport.Dimensions == 3,"V13 exports the linked support dimension on Windows");
            ExcelBomExporter.Save(Path.Combine(directory,"v13-detailing.xlsx"),detailing);
            var deliverables=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","deliverables-workflow-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(deliverables); ActivatePlan("Lower roof"); await Capture(this,"38-v14-lower-roof");
            CanvasPlanPicker.SelectedItem="Upper roof";
            Check(SelectedReferenceSystem?.Id==deliverables.Plans.Single(p=>p.Name=="Upper roof").ReferenceSystemId,"switching plans also selects the saved grid reference");
            await Capture(this,"39-v14-upper-roof");
            await ReviewDialog(new PlanManagerDialog(workspace,"Upper roof",_=>{}),"40-plan-manager");
            await ReviewDialog(new PlanSheetDialog(workspace,"Upper roof",_=>{}),"41-plan-sheet-settings");
            await ReviewDialog(new PlanOperationDialog(workspace,"Upper roof",true,_=>{}),"42-copy-plan");
            await ReviewDialog(new DeleteMembersDialog(workspace,[deliverables.Supports[0].Id],()=>{}),"43-delete-dependencies");
            await ReviewDialog(new DrawingScheduleDialog(workspace,"Lower roof",deliverables.Annotations.First(a=>a.Kind==AnnotationKind.NoteSchedule),()=>{}),"44-live-note-schedule");
            await ReviewDialog(new PackageExportDialog(deliverables),"45-package-preflight");
            var packagePreview=DeliverablePackage.Preview(deliverables); Check(packagePreview.CanExport,"V14 package preflight succeeds on Windows");
            var package=DeliverablePackage.Save(Path.Combine(directory,"V14-Package"),packagePreview);
            Check(package.Sheets.Length==2 && package.Files.Length==5,"V14 Windows package contains two DWGs plus workbook/source/readme");
            var assemblies=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","assembly-workflow-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(assemblies); ActivatePlan("Assembly study"); await Capture(this,"46-v15-assemblies");
            var firstBay=assemblies.Joists.Take(18).Select(j=>j.Id).ToImmutableArray();
            await ReviewDialog(new AssemblyTransformDialog(workspace,firstBay.ToArray(),_=>{}),"47-rotate-mirror");
            await ReviewDialog(new ReverseEndsDialog(workspace,firstBay,()=>{}),"48-reverse-ends");
            await ReviewDialog(new BridgingRowsDialog(workspace,firstBay,()=>{}),"49-linked-bridging-run");
            await ReviewDialog(new LinkedBridgingDialog(workspace,assemblies.Annotations.First(a=>a.IsLinkedBridging),()=>{}),"50-linked-bridging-editor");
            var mirrorTransform=new OrthogonalTransform(AssemblyTransform.MirrorVertical,default,new(new(3600),new(0)));
            foreach(var column in workspace.Supports.Where(s=>s.Kind==SupportKind.Column).ToArray())
            {
                var target=mirrorTransform.Point(column.Start);
                workspace.AddConstructionLine(new(Guid.NewGuid(),column.PlanId,"Mirror H "+column.Name,new(target.X-new Length(1),target.Y),new(target.X+new Length(1),target.Y)));
                workspace.AddConstructionLine(new(Guid.NewGuid(),column.PlanId,"Mirror V "+column.Name,new(target.X,target.Y-new Length(1)),new(target.X,target.Y+new Length(1))));
            }
            var mirrored=workspace.PreviewAssemblyTransform([firstBay[0]],new(AssemblyTransform.MirrorVertical,default,new(new(3600),new(0))),true,true,true);
            workspace.ApplyDetailing(mirrored); Check(workspace.Project.Joists.Length==54,"V15 connected assembly mirror creates 18 joists on Windows");
            workspace.Undo(); Check(workspace.Project.Joists.Length==36,"V15 assembly mirror undoes atomically");
            var assemblyReport=DwgExporter.Save(Path.Combine(directory,"v15-assemblies.dwg"),workspace.Project,new("Assembly study",assemblies.ReferenceSystems[0].Id));
            Check(assemblyReport.PlacedJoists==36,"V15 exports both framing orientations on Windows");
            ExcelBomExporter.Save(Path.Combine(directory,"v15-assemblies.xlsx"),workspace.Project);
            var girders=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","girder-workflow-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(girders); ActivatePlan("Girder study"); await Capture(this,"51-v16-girders");
            await ReviewDialog(new GirderManager(workspace,"Girder study",()=>{}),"52-girder-manager");
            await ReviewDialog(new GirderDetailDialog(workspace,girders.Supports[0].Id,()=>{}),"53-girder-details");
            await ReviewDialog(new GirderMarkDialog(workspace,"Girder study",[],()=>{}),"54-girder-marks");
            await ReviewDialog(new GirderDiagramDialog(workspace,girders.Supports[0].Id,girders.Annotations.First(a=>a.Kind==AnnotationKind.GirderElevation),()=>{}),"55-girder-diagram");
            await ReviewDialog(new DrawingScheduleDialog(workspace,"Girder study",girders.Annotations.First(a=>a.Kind==AnnotationKind.GirderSchedule),()=>{}),"56-girder-schedule");
            var girder=workspace.Supports[0]; workspace.ApplyDetailing(workspace.PreviewGirderDetails(girder.Id,girder.Section!,girder.GirderDetail! with {Depth=new(40)}));
            Check(GirderDetailing.NeedsRemark(workspace.Project,workspace.Supports[0]),"V16 girder changes require re-marking");
            workspace.ApplyGirderMarks(workspace.PreviewGirderMarks(new())); Check(!GirderDetailing.Rows(workspace.Project).Any(r=>r.NeedsRemark),"V16 re-marking resolves the changed girder group");
            workspace.Undo(); workspace.Undo(); Check(ProjectStorage.Serialize(girders)==ProjectStorage.Serialize(workspace.Project),"V16 undo restores girder details marks and issued archive");
            var girderReport=DwgExporter.Save(Path.Combine(directory,"v16-girders.dwg"),workspace.Project,new("Girder study",null));
            Check(girderReport.Dimensions==2 && girderReport.PendingMarks==0,"V16 Windows export includes both girder reference diagrams");
            ExcelBomExporter.Save(Path.Combine(directory,"v16-girders.xlsx"),workspace.Project);
            var markup=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","markup-workflow-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(markup); ActivatePlan("Detail study"); await Capture(this,"57-v17-detail-annotations");
            var index=58;
            foreach(var kind in new[] {AnnotationKind.LeaderNote,AnnotationKind.DetailCallout,AnnotationKind.PointDimension,AnnotationKind.JoistEndDiagram})
                await ReviewDialog(new DetailMarkupDialog(workspace,"Detail study",[],markup.Annotations.First(a=>a.Kind==kind),kind,()=>{}),$"{index++}-v17-{kind}");
            var leader=markup.Annotations.First(a=>a.Kind==AnnotationKind.LeaderNote);
            await ReviewDialog(new DetachMarkupDialog(workspace,leader.Id,()=>{}),"62-detach-detail-links");
            var originalTip=leader.DetailAnchors[0].Resolve(workspace.Project,leader.Plan);
            workspace.ApplyDetailing(workspace.PreviewReverseJoistEnds(leader.Members));
            Check(originalTip==workspace.Project.Annotations.Single(a=>a.Id==leader.Id).DetailAnchors[0].Resolve(workspace.Project,leader.Plan),"V17 reversing ends preserves physical leader point"); workspace.Undo();
            workspace.ApplyDetailing(workspace.PreviewDetachMarkup(leader.Id)); Check(workspace.Project.Annotations.Single(a=>a.Id==leader.Id).Members.IsEmpty,"V17 detaches detail anchors"); workspace.Undo();
            Check(ProjectStorage.Serialize(markup)==ProjectStorage.Serialize(workspace.Project),"V17 undo restores annotations and issued history");
            var markupReport=DwgExporter.Save(Path.Combine(directory,"v17-details.dwg"),workspace.Project,new("Detail study",null));
            Check(markupReport.Dimensions==6,"V17 exports two point dimensions and joist/girder reference dimensions");
            ExcelBomExporter.Save(Path.Combine(directory,"v17-details.xlsx"),workspace.Project);
            var canvasDetails=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","canvas-detail-workflow-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(canvasDetails); ActivatePlan("Canvas details"); await Capture(this,"63-v18-canvas-details");
            var options=new CanvasDetailOptions(AnnotationKind.LeaderNote) {Text="Windows pointer review",Repeat=false};
            await ReviewDialog(new CanvasDetailDialog(options),"64-canvas-detail-options");
            workspace.ReplaceSettings(workspace.Settings with {ObjectSnapEnabled=true,SnapEnabled=false}); Refresh("Canvas picking review");
            var source=ProjectStorage.Serialize(workspace.Project); var count=workspace.Project.Annotations.Length;
            var memberPoint=CanvasDetailing.Snaps(workspace.Project,"Canvas details").First(s=>s.Anchor.MemberId==workspace.Project.Joists[0].Id && s.Anchor.Location==LabelAnchor.Midpoint).Point;
            var labelPoint=new PlanPoint(new(-400),new(800));
            GridPreview.BeginCanvasDetail(options); GridPreview.ReviewDetailPointer(memberPoint,"pick"); GridPreview.ReviewDetailPointer(labelPoint,"move");
            Check(source==ProjectStorage.Serialize(workspace.Project),"V18 hover is transient"); await Capture(this,"65-canvas-detail-preview");
            GridPreview.ReviewDetailPointer(labelPoint,"pick");
            Check(workspace.Project.Annotations.Length==count+1,"V18 two-click leader commits once");
            var placed=workspace.Project.Annotations.Last(); Check(placed.DetailAnchors[0].MemberId==workspace.Project.Joists[0].Id,"V18 member snap creates a live link");
            GridPreview.SelectDetail(placed.Id); await Capture(this,"66-canvas-detail-grips");
            var movedPoint=new PlanPoint(new(-350),new(750));
            GridPreview.ReviewDetailPointer(placed.Start,"grip"); GridPreview.ReviewDetailPointer(movedPoint,"move"); GridPreview.ReviewDetailPointer(movedPoint,"release");
            Check(workspace.Project.Annotations.Last().Start==movedPoint,"V18 square grip moves the label");
            Check(workspace.Project.Annotations.Last().DetailAnchors[0]==placed.DetailAnchors[0],"V18 label drag preserves member point"); await Capture(this,"67-canvas-detail-moved");
            var afterMove=ProjectStorage.Serialize(workspace.Project);
            GridPreview.ReviewDetailPointer(movedPoint,"grip"); GridPreview.ReviewDetailPointer(labelPoint,"move"); GridPreview.CancelTransientInteraction();
            Check(afterMove==ProjectStorage.Serialize(workspace.Project),"V18 cancelled drag leaves the project intact");
            workspace.Undo(); workspace.Undo(); Refresh("Canvas operations undone"); Check(source==ProjectStorage.Serialize(workspace.Project),"V18 two Undos restore placement and drag");
            GridPreview.BeginCanvasDetail(options with {Repeat=true}); GridPreview.ReviewDetailPointer(memberPoint,"pick"); GridPreview.ReviewDetailPointer(labelPoint,"pick");
            Check(GridPreview.InteractionMode==GridViewportMode.DetailPoints,"V18 repeat restores placement mode");
            GridPreview.ReviewDetailPointer(memberPoint,"pick"); GridPreview.CancelTransientInteraction();
            Check(workspace.Project.Annotations.Length==count+1,"V18 cancel keeps completed details and discards unfinished next item");
            workspace.Undo(); Refresh("Canvas repeat undone"); Check(source==ProjectStorage.Serialize(workspace.Project),"V18 repeated placement undoes once");
            DwgExporter.Save(Path.Combine(directory,"v18-canvas-details.dwg"),workspace.Project,new("Canvas details",null));
            ExcelBomExporter.Save(Path.Combine(directory,"v18-canvas-details.xlsx"),workspace.Project);
            var referenceDemo=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","reference-workflow-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(referenceDemo); ActivatePlan("Demo"); await Capture(this,"68-v19-reference-demo");
            Check(workspace.Project.Catalog!.Rows.Length==6158,"V19 published reference rows are present");
            Check(workspace.Project.Joists.All(j=>EngineeringChecks.Check(j.Definition,workspace.Project.Catalog).Status==DesignationStatus.Valid),"V19 synthetic loads pass table screening");
            await ReviewDialog(new EngineeringDialog(workspace,()=>Refresh("Reference review")),"69-v19-engineering-catalog");
            await ReviewDialog(new SjiInputDialog(workspace,[workspace.Project.Joists[0].Id],()=>{}),"70-v19-table-inputs");
            await ReviewDialog(new SjiBatchDialog(workspace,workspace.Project.Joists.Select(j=>j.Id).ToArray(),false,()=>{}),"71-v19-candidate-options");
            await ReviewDialog(new SjiBatchDialog(workspace,workspace.Project.Joists.Select(j=>j.Id).ToArray(),true,()=>{}),"72-v19-standard-seats");
            DwgExporter.Save(Path.Combine(directory,"v19-reference-demo.dwg"),workspace.Project,new("Demo",null));
            ExcelBomExporter.Save(Path.Combine(directory,"v19-reference-demo.xlsx"),workspace.Project);
            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","slope-skew-workflow-demo.joist.json")));
            ActivatePlan("Slope skew"); await Capture(this,"73-v20-slope-skew-plan");
            var slopeMember=workspace.Project.Joists[0];
            Check(slopeMember.Definition.SlopeGeometry!.Rise.Inches==20,"V20 numeric rise is present");
            Check(slopeMember.Definition.EndSkew!.LeftRatio==-.25m,"V20 bearing skew is derived");
            await ReviewDialog(new JoistDialog(JoistDraft.From(slopeMember),_=>{},slopeMember,workspace.Supports,workspace.Project.Catalog),"74-v20-joist-properties");
            await ReviewDialog(new JoistRunDialog(workspace,"Slope skew",new() {UseStations=true,StartSupportId=workspace.Supports[0].Id,EndSupportId=workspace.Supports[1].Id,StartStation="10\"",EndStation="20\"",Designation="24K4"},_=>{}),"75-v20-skew-stations");
            await ReviewDialog(new BatchEditDialog(workspace.Project,[slopeMember.Id],_=>{}),"76-v20-bulk-geometry");
            DwgExporter.Save(Path.Combine(directory,"v20-slope-skew-demo.dwg"),workspace.Project,new("Slope skew",null));
            ExcelBomExporter.Save(Path.Combine(directory,"v20-slope-skew-demo.xlsx"),workspace.Project);
            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","connection-workflow-demo.joist.json")));
            ActivatePlan("Connections"); await Capture(this,"77-v21-seat-connections");
            var connectionMember=workspace.Project.Joists[0];
            Check(connectionMember.Definition.Left.Connection!.Bolts!.Centers().Length==4,"V21 bolt pattern is present");
            await ReviewDialog(new SeatConnectionDialog(connectionMember.Definition.Left.Connection,_=>{}),"78-v21-connection-editor");
            await ReviewDialog(new ConnectionBatchDialog(workspace,[connectionMember.Id],()=>{}),"79-v21-bulk-connections");
            await ReviewDialog(new SeatDepthReferenceDialog(workspace,[connectionMember.Id],()=>{}),"80-v21-seat-reference");
            DwgExporter.Save(Path.Combine(directory,"v21-connection-demo.dwg"),workspace.Project,new("Connections",null));
            ExcelBomExporter.Save(Path.Combine(directory,"v21-connection-demo.xlsx"),workspace.Project);
            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","review-workflow-demo.joist.json")));
            ActivatePlan("Roof"); await Capture(this,"81-v22-rotated-plan");
            Check(workspace.Supports.Where(s=>s.Kind==SupportKind.Column).All(s=>s.Intersection is not null),"V22 columns retain intersections");
            Check(workspace.Project.Joists.All(j=>ApprovedDesignations.JoistStatus(j.Definition)=="VERIFIED"),"V22 exact joist designations verified");
            await ReviewDialog(new ApprovedDesignationDialog(workspace,[],()=>{}),"82-v22-approved-library");
            await ReviewDialog(new GridRotationDialog(workspace,workspace.ReferenceSystems[0],null,"Roof",()=>{}),"83-v22-grid-rotation");
            await ReviewDialog(new DrawingLayersDialog(workspace,()=>{}),"84-v22-layer-visibility");
            await ReviewDialog(new ConstructionLinesDialog(workspace,"Roof",()=>{}),"85-v22-construction-lines");
            DwgExporter.Save(Path.Combine(directory,"v22-review-demo.dwg"),workspace.Project,new("Roof",workspace.ReferenceSystems[0].Id));
            ExcelBomExporter.Save(Path.Combine(directory,"v22-review-demo.xlsx"),workspace.Project);
            var widthBeam=workspace.Supports.First(s=>s.Kind==SupportKind.Beam);
            Check(widthBeam.SectionWidth is null && widthBeam.DisplaySectionWidth?.Inches==7,"W24x55 draws with published 7-inch detailing flange width and no manual override");
            await ReviewDialog(new SupportDialog(SupportDraft.From(widthBeam),_=>{}),"86-published-support-dimensions");
            var zoomSnapshot=ProjectStorage.Serialize(workspace.Project);
            var annotationMetrics=GridPreview.ReviewAnnotationMetrics();
            foreach(var factor in new[]{0.25,0.5,1.0,2.0,4.0})
            {
                GridPreview.ZoomExtents(); await Dispatcher.InvokeAsync(GridPreview.UpdateLayout,DispatcherPriority.Render);
                GridPreview.ReviewZoom(factor);await Capture(this,"87-zoom-"+factor.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture));
                Check(annotationMetrics==GridPreview.ReviewAnnotationMetrics(),"V41 bubble, grid, member, dimension and note text sizes remain constant at zoom "+factor);
            }
            Check(zoomSnapshot==ProjectStorage.Serialize(workspace.Project),"zoom matrix leaves dimensions, references, quantities and saved model unchanged");
            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","interaction-workflow-demo.joist.json")));
            ActivatePlan("Roof"); await Capture(this,"88-v25-custom-dimensions");
            var interactionSystem=workspace.ReferenceSystems[0];
            await ReviewDialog(new AxisTableDialog(workspace.Project.ProjectName,interactionSystem,interactionSystem.Axes[0].Id,_=>{}),"89-v25-axis-table");
            await ReviewDialog(new FunctionKeysDialog(ApplicationPreferences.Defaults,_=>{}),"90-v25-function-keys");
            var customDimension=workspace.GridDimensions.First(d=>d.TextOverride is not null);
            await ReviewDialog(new GridDimensionDialog(workspace,customDimension,()=>{}),"91-v25-custom-dimension-editor");
            Check(GridDimensionOperations.Measure(interactionSystem,customDimension).Inches==112 && customDimension.TextOverride=="450","V25 custom grid label retains its 112-inch measurement");
            DwgExporter.Save(Path.Combine(directory,"v25-interaction-demo.dwg"),workspace.Project,new("Roof",interactionSystem.Id));
            ExcelBomExporter.Save(Path.Combine(directory,"v25-interaction-demo.xlsx"),workspace.Project);
            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","alignment-drafting-demo.joist.json")));
            ActivatePlan("Drafting");await Capture(this,"92-v26-drafting-study");
            var draftingBefore=ProjectStorage.Serialize(workspace.Project);
            var draftSystem=workspace.ReferenceSystems[0];
            var axisOrder=draftSystem.Axes.Where(a=>a.Family==GridAxisFamily.X).Reverse().Select(a=>a.Id).ToArray();
            GridPreview.RestoreGridSelection(JoistDetailer.Workspace.GridSelectionKind.Axis,axisOrder);
            Check(GridPreview.GridSelection.Ids.Count==3 && GridPreview.GridSelection.Reference==axisOrder[^1],"V26 canvas retains last-selected alignment reference through table synchronization");
            await Capture(this,"93-v26-last-selected-reference");
            workspace.AlignSelectedGrid(GridPreview.GridSelection,draftSystem.Id,JoistDetailer.Workspace.GridAlignmentSide.Top);Refresh("Axes aligned");
            Check(workspace.ReferenceSystems[0].Axes.Where(a=>a.Family==GridAxisFamily.X).All(a=>a.End.Inches==600),"V26 canvas selection aligns the intended ends");
            workspace.Undo();Refresh("Alignment undone");Check(draftingBefore==ProjectStorage.Serialize(workspace.Project),"V26 alignment undo restores the model");
            var primitiveCount=workspace.Project.Annotations.Length;
            GridPreview.BeginPrimitive(AnnotationKind.DraftLine);GridPreview.ReviewPrimitivePointer(new(new(480),new(300)),"pick");
            GridPreview.ReviewPrimitivePointer(new(new(600),new(420)),"move");await Capture(this,"94-v26-line-preview");
            Check(draftingBefore==ProjectStorage.Serialize(workspace.Project),"V26 drawing hover has no saved side effects");
            GridPreview.ReviewPrimitivePointer(new(new(600),new(420)),"pick");
            Check(workspace.Project.Annotations.Length==primitiveCount+1 && GridPreview.InteractionMode==GridViewportMode.DraftPrimitive,"V26 second click commits one line and repeats the tool");
            GridPreview.CancelTransientInteraction();GridPreview.SelectDetail(workspace.Project.Annotations.Last().Id);await Capture(this,"95-v26-drawing-grips");
            workspace.Undo();Refresh("Line undone");Check(draftingBefore==ProjectStorage.Serialize(workspace.Project),"V26 drawing placement undoes completely");
            await ReviewDialog(new PrimitiveDialog(workspace,workspace.Project.Annotations.First(a=>a.Kind==AnnotationKind.DraftEllipse),()=>{}),"96-v26-ellipse-properties");
            await ReviewDialog(new ConstructionOffsetDialog(workspace,workspace.Project.ConstructionLines[0].Id,()=>{}),"97-v26-construction-offset");
            await ReviewDialog(new GridDimensionDialog(workspace,workspace.GridDimensions[0],()=>{}),"98-v26-displaced-dimension-text");
            DwgExporter.Save(Path.Combine(directory,"v26-drafting-demo.dwg"),workspace.Project,new("Drafting",draftSystem.Id));
            ExcelBomExporter.Save(Path.Combine(directory,"v26-drafting-demo.xlsx"),workspace.Project);
            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","combined-marking-demo.joist.json")));
            ActivatePlan("Demo");await Capture(this,"99-v27-combined-study");
            var combinedBefore=ProjectStorage.Serialize(workspace.Project);
            await ReviewDialog(new PieceMarkingDialog(workspace,[],_=>{}),"100-v27-combined-marker");
            workspace.ApplyCombinedMarks(workspace.PreviewCombinedMarks(new()));Refresh("Combined marks");
            Check(workspace.Project.Joists.All(j=>!j.IsTemporaryMark) && workspace.Supports.All(s=>s.GirderMark is not null),"V27 one operation marks joists and girders");
            await Capture(this,"101-v27-combined-marks");workspace.Undo();Refresh("Combined marks undone");
            Check(combinedBefore==ProjectStorage.Serialize(workspace.Project),"V27 combined marks undo together");workspace.Redo();Refresh("Combined marks redone");
            var titleTemplate=new DwgTemplateSelection(Path.Combine(AppContext.BaseDirectory,"Samples","synthetic-title-block.dwg"),"StudyTitle");
            await ReviewDialog(new DwgTemplateDialog(workspace.Project,titleTemplate,"Demo"),"102-v27-template-attributes");
            await ReviewDialog(new DwgTransferDialog(workspace.Project),"103-v27-transfer-sheets");
            DwgExporter.Save(Path.Combine(directory,"v27-template-study.dwg"),workspace.Project,new("Demo",null){Template=titleTemplate});
            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","additional-pages-demo.joist.json")));
            ActivatePlan("Drafting");Refresh("Additional pages study");
            await ReviewDialog(new ProjectInformationDialog(ProjectInformationDraft.From(workspace.Project),_=>{}),"104-v28-additional-title-boxes");
            await ReviewDialog(new DwgTransferDialog(workspace.Project),"105-v28-pages-and-transfer-options");
            var pages=DwgTransfer.Create(workspace.Project);
            Check(pages.Sheets.Length==3 && pages.Sheets[1].Level=="TB1" && pages.Sheets[2].Level=="TB2","V28 extra title pages follow model rows");
            DwgTransfer.Save(directory,"v28-pages",workspace.Project,pages with {ShowPlanSize=true,AddOfficeAddress=true,DimensionLabels=DwgDimensionLabels.Above});

            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","text-bars-demo.joist.json")));
            ActivatePlan("Text and bars");Refresh("Text and designation bars study");GridPreview.ZoomExtents();
            await Capture(this,"106-v29-text-and-bars");
            var lowText=workspace.Project.Annotations.First(a=>a.Kind==AnnotationKind.Note && a.TextRotationDegrees==90);
            Check(GridPreview.ReviewTextHit(new(new(30),new(100)))==lowText.Id,"V29 rotated text uses a rotated hit region");
            await ReviewDialog(new DrawingTextDialog(workspace.Project,lowText),"107-v29-text-editor");
            await ReviewDialog(new DesignationBarDialog(workspace,workspace.Project.Annotations.First(a=>a.UseDesignationBars),()=>{}),"108-v29-designation-properties");
            var textSource=ProjectStorage.Serialize(workspace.Project);var textCount=workspace.Project.Annotations.Length;
            GridPreview.BeginDrawingPaste(DrawingClipboard.Decode(DrawingClipboard.Encode(lowText)));
            GridPreview.ReviewPastePointer(new(new(760),new(100)),false);await Capture(this,"109-v29-paste-preview");
            Check(ProjectStorage.Serialize(workspace.Project)==textSource,"V29 paste preview leaves project unchanged");
            GridPreview.CancelTransientInteraction();Check(ProjectStorage.Serialize(workspace.Project)==textSource,"V29 cancel discards ghost text");
            GridPreview.BeginDrawingPaste(lowText);GridPreview.ReviewPastePointer(new(new(760),new(100)),true);
            Check(workspace.Project.Annotations.Length==textCount+1,"V29 paste click adds one independent annotation");
            var copiedText=workspace.Project.Annotations.Last();Check(copiedText.TextStyle==lowText.TextStyle && copiedText.TextRotationDegrees==90,"V29 paste retains style and rotation");
            await Capture(this,"110-v29-pasted-rotated-text");workspace.Undo();Check(ProjectStorage.Serialize(workspace.Project)==textSource,"V29 undo restores complete pre-paste project");

            workspace=ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","bridging-drawing-demo.joist.json")));
            ActivatePlan("Text and bars");Refresh("Bridging drawing study");GridPreview.ZoomExtents();
            await Capture(this,"111-v30-bridging-study");
            var bridgeRow=workspace.Project.Annotations.First(a=>a.IsLinkedBridging && a.Kind==AnnotationKind.HorizontalBridging);
            await ReviewDialog(new BridgingCreationDialog(workspace.Project,bridgeRow),"112-v30-horizontal-bridging");
            await ReviewDialog(new BridgingCreationDialog(workspace.Project,workspace.Project.Annotations.First(a=>a.Kind==AnnotationKind.UpliftBridging)),"113-v30-uplift-bridging");
            await ReviewDialog(new BridgingCreationDialog(workspace.Project,workspace.Project.Annotations.First(a=>a.Kind==AnnotationKind.CrossBridging)),"114-v30-x-bridging");
            await ReviewDialog(new BridgingTypeDialog("001"),"115-v30-bridging-types");
            var bridgeBefore=ProjectStorage.Serialize(workspace.Project);
            GridPreview.BeginBridging();GridPreview.ReviewBridgingPointer(new(new(0),new(200)),"pick");
            GridPreview.ReviewBridgingPointer(new(new(720),new(200)),"move");await Capture(this,"116-v30-bridging-preview");
            Check(ProjectStorage.Serialize(workspace.Project)==bridgeBefore,"V30 bridging preview is transient");
            GridPreview.CancelTransientInteraction();Check(ProjectStorage.Serialize(workspace.Project)==bridgeBefore,"V30 cancel preserves project");
            GridPreview.SelectDetail(bridgeRow.Id);var bridgeCenter=BridgingDrawing.Center(workspace.Project,bridgeRow);
            GridPreview.ReviewDetailPointer(bridgeCenter,"grip");GridPreview.ReviewDetailPointer(new(bridgeCenter.X,bridgeCenter.Y+new Length(24)),"move");
            await Capture(this,"117-v30-linked-row-drag");GridPreview.ReviewDetailPointer(default,"release");
            Check(workspace.Project.Annotations.Single(a=>a.Id==bridgeRow.Id).BridgingStations.All(s=>s.Inches==264),"V30 linked midpoint grip moves stations along joists");
            workspace.Undo();Refresh("Bridging move undone");Check(ProjectStorage.Serialize(workspace.Project)==bridgeBefore,"V30 linked row drag undoes in one step");
            GridPreview.SelectDetail(bridgeRow.Id);var bridgeTag=BridgingDrawing.LabelPoint(workspace.Project,bridgeRow);
            GridPreview.ReviewDetailPointer(bridgeTag,"grip");GridPreview.ReviewDetailPointer(new(bridgeTag.X+new Length(36),bridgeTag.Y+new Length(24)),"move");GridPreview.ReviewDetailPointer(default,"release");
            var movedBridgeTag=workspace.Project.Annotations.Single(a=>a.Id==bridgeRow.Id);
            Check(movedBridgeTag.BridgingStyle!.LabelOffset!=default && movedBridgeTag.BridgingStations.SequenceEqual(bridgeRow.BridgingStations),"V30 tag grip leaves row stations fixed");
            await Capture(this,"118-v30-bridging-tag-grip");workspace.Undo();Refresh("Bridging tag move undone");
            Check(ProjectStorage.Serialize(workspace.Project)==bridgeBefore,"V30 tag movement undoes completely");
            var smartStudy=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","smart-sections-demo.joist.json"));
            AdoptWorkspace(ProjectWorkspace.FromSample(smartStudy));ActivatePlan("Demo");GridPreview.ZoomExtents();
            var smartBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,"119-v31-smart-section-labels");
            await ReviewDialog(new SmartSectionGallery(workspace,workspace.Project.Joists.Select(j=>j.Id).ToImmutableArray(),()=>{},workspace.EndDetailLibrary[0].Id),"120-v31-smart-section-library");
            await ReviewDialog(new SmartSectionSelectionDialog("607"),"121-v31-picture-picker");
            await ReviewDialog(new SmartSectionGallery(workspace,[],()=>{},workspace.EndDetailLibrary[1].Id),"122-v31-column-face-section");
            var smartJoist=workspace.Project.Joists[2];
            await ReviewDialog(new JoistDialog(JoistDraft.From(smartJoist),_=>{},smartJoist,workspace.Supports,workspace.Project.Catalog,workspace.Project),"123-v31-joist-end-selectors");
            await ReviewDialog(new BeamPropertiesDialog(workspace,workspace.Supports[0],()=>{}),"124-v31-beam-attachments");
            await ReviewDialog(new AssignedSectionPictureDialog(workspace.EndDetailLibrary.Where(t=>t.SmartSection is not null && EndDetailUpdates.Applicable(workspace.Project,smartJoist,t,false)),smartJoist.Definition.RightTemplate is null?null:workspace.EndDetailLibrary[1].Id),"125-v31-filtered-end-pictures");
            Check(ProjectStorage.Serialize(workspace.Project)==smartBefore,"V31 closing library picker and property dialogs preserves the project");
            AdoptWorkspace(ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","conditions-attachments-demo.joist.json"))));
            ActivatePlan("Demo");GridPreview.ZoomExtents();var conditionBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,"126-v32-conditions-attachments-study");
            foreach(var entry in new[]{("W-PEN","127-v32-wall-reference"),("G-SEAT","128-v32-girder-bearing"),("OPPOSED","129-v32-opposed-condition"),("SPECIAL","130-v32-special-section")})
                await ReviewDialog(new SmartSectionGallery(workspace,[],()=>{},workspace.EndDetailLibrary.Single(t=>t.Name==entry.Item1).Id),entry.Item2);
            await ReviewDialog(new SmartSectionSelectionDialog("605a"),"131-v32-expanded-picture-gallery");
            var wallJoist=workspace.Project.Joists[0];var wallDraft=JoistDraft.From(wallJoist);
            var attachmentDialog=new JoistDialog(wallDraft,_=>{},wallJoist,workspace.Supports,workspace.Project.Catalog,workspace.Project){Owner=this};
            try
            {
                attachmentDialog.Show();await Capture(attachmentDialog,"132-v32-editable-joist-attachments");
                var face=(System.Windows.Controls.TextBox)attachmentDialog.FindName("RightFace");face.Text="invalid";
                Check(attachmentDialog.ReviewSectionInputInvalid,"V32 invalid face distance is flagged");
                attachmentDialog.ReviewRefreshAttachmentDraft();Check(attachmentDialog.ReviewSectionInputInvalid,"V32 attachment refresh retains invalid face input");
                face.Text="5\"";Check(!attachmentDialog.ReviewSectionInputInvalid,"V32 valid face distance clears validation");
                ((System.Windows.Controls.ComboBox)attachmentDialog.FindName("RightAttach")).SelectedItem=workspace.Supports.Single(s=>s.Name=="G1");
                ((System.Windows.Controls.TextBox)attachmentDialog.FindName("RightStation")).Text="100\"";
                Check(attachmentDialog.ReviewSectionInputInvalid,"V32 incompatible wall section remains visibly invalid after girder reattachment");
                await Capture(attachmentDialog,"133-v32-incompatible-condition");
                ((System.Windows.Controls.ComboBox)attachmentDialog.FindName("RightSection")).SelectedIndex=0;
                Check(!attachmentDialog.ReviewSectionInputInvalid,"V32 explicit manual values clears incompatible condition");
                Check(wallDraft.ToInstance(wallJoist.Id).Placement!.End.SupportId==workspace.Supports.Single(s=>s.Name=="G1").Id,"V32 support dropdown edits the local placement");
            }
            finally {attachmentDialog.Close();}
            await ReviewDialog(new BeamPropertiesDialog(workspace,workspace.Supports[0],()=>{}),"134-v32-global-beam-coordinates");
            Check(ProjectStorage.Serialize(workspace.Project)==conditionBefore,"V32 cancelled condition and attachment dialogs preserve the complete project");
            AdoptWorkspace(ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","edge-girder-sections-demo.joist.json"))));
            ActivatePlan("Demo");GridPreview.ZoomExtents();var girderSectionBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,"135-v33-edge-girder-study");
            await ReviewDialog(new SmartSectionGallery(workspace,[],()=>{},workspace.EndDetailLibrary.Single(t=>t.Name=="G-WALL").Id),"136-v33-enabled-girder-library");
            await ReviewDialog(new SmartSectionGallery(workspace,[],()=>{},workspace.EndDetailLibrary.Single(t=>t.Name=="EDGE").Id),"137-v33-edge-offset-library");
            await ReviewDialog(new SmartSectionSelectionDialog("702b"),"138-v33-side-connection-pictures");
            await ReviewDialog(new SmartSectionSelectionDialog("SP-GIRDER"),"139-v33-special-girder-picker");
            var galleryGirder=workspace.Supports.Single(s=>s.Name=="G1");
            await ReviewDialog(new GirderSectionAssignmentDialog(workspace,[galleryGirder.Id],()=>{}),"140-v33-girder-batch-assignment");
            await ReviewDialog(new GirderDetailDialog(workspace,galleryGirder.Id,()=>{}),"141-v33-girder-end-selectors");
            await ReviewDialog(new SectionParametersDialog(galleryGirder.GirderDetail!.Left.SectionParameters,_=>{}),"142-v33-recorded-parameters");
            Check(ProjectStorage.Serialize(workspace.Project)==girderSectionBefore,"V33 cancelled girder gallery assignment and parameter editors preserve the complete project");
            AdoptWorkspace(ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","phase1-workflows-demo.joist.json"))));
            ActivatePlan("Demo");GridPreview.ZoomExtents();var phaseBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,"143-v34-rules-and-beam-study");
            var ruleTemplate=workspace.EndDetailLibrary.Single(t=>t.Name=="G-WALL" && t.Revision=="r2");
            await ReviewDialog(new SmartSectionGallery(workspace,[],()=>{},ruleTemplate.Id),"144-v34-section-rules");
            await ReviewDialog(new SectionRulesDialog(ruleTemplate.SmartSection!.Rules,false),"145-v34-formulas-and-rounding");
            await ReviewDialog(new BeamPropertiesDialog(workspace,workspace.Supports.Single(s=>s.Name=="B1"),()=>{}),"146-v34-beam-properties");
            Check(ProjectStorage.Serialize(workspace.Project)==phaseBefore,"V34 cancelled rules and beam dialogs preserve the complete project");
            ExcelBomExporter.Save(Path.Combine(directory,"v34-sample-schedule.xlsx"),workspace.Project,ExcelBomLayout.SampleSchedule);
            AdoptWorkspace(ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","beam-workflows-demo.joist.json"))));
            ActivatePlan("Beam study");GridPreview.ZoomExtents();var beamBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,"147-v35-beam-layout-and-width");
            var studiedBeam=workspace.Supports.Single(s=>s.Name=="B1");
            var properties=new BeamPropertiesDialog(workspace,studiedBeam,()=>{}){Owner=this};
            try
            {
                properties.Show();await Capture(properties,"148-v35-compact-beam-dialog");
                Check(((System.Windows.Controls.TextBox)properties.FindName("BeamStudQuantity")).Text=="10","V35 calculated quantity displays ten studs");
                var percent=(System.Windows.Controls.TextBox)properties.FindName("DrawnLengthPercent");percent.Text="0";
                Check(properties.ReviewInputInvalid,"V35 zero drawn percentage is rejected visibly");percent.Text="80 %";
                Check(!properties.ReviewInputInvalid,"V35 valid drawn percentage clears the error");
            }
            finally{properties.Close();}
            await ReviewDialog(new BeamStudLayoutDialog(studiedBeam,studiedBeam.BeamDetail!.StudLayout,null),"149-v35-stud-calculation");
            Check(ProjectStorage.Serialize(workspace.Project)==beamBefore,"V35 cancelled beam and layout dialogs preserve the project");
            ExcelBomExporter.Save(Path.Combine(directory,"v35-beam-workflows.xlsx"),workspace.Project,ExcelBomLayout.SampleSchedule);
            AdoptWorkspace(ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","connected-workflows-demo.joist.json"))));
            ActivatePlan("Beam study");GridPreview.ZoomExtents();var connectedBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,"150-v36-connected-detailing");
            Check(workspace.Project.Joists.Select(j=>j.Definition.SlopeGeometry!.Rise.Inches).SequenceEqual(new decimal[]{0,-15,-30}),"V36 beam-linked rise follows bearing stations");
            await ReviewDialog(new DesignMarksDialog(workspace.Project),"151-v36-design-marks");
            await ReviewDialog(new PieceMarkingDialog(workspace,[],workspace.ApplyCombinedMarks),"152-v36-design-piecemarker");
            await ReviewDialog(new BeamSlopeDialog(workspace,workspace.Project.Joists.Select(j=>j.Id)),"153-v36-bearing-elevations");
            await ReviewDialog(new DesignationBarDialog(workspace,workspace.Project.Annotations.Single(a=>a.UseNumericDepth),()=>{}),"154-v36-numeric-depth-bar");
            await ReviewDialog(new BridgingCreationDialog(workspace.Project,workspace.Project.Annotations.Single(a=>a.IsBridging),true),"155-v36-bridging-mark-identity");
            Check(ProjectStorage.Serialize(workspace.Project)==connectedBefore,"V36 cancelled design, slope, depth and bridging editors preserve the complete project");
            ExcelBomExporter.Save(Path.Combine(directory,"v36-connected-workflows.xlsx"),workspace.Project,ExcelBomLayout.SampleSchedule);
            AdoptWorkspace(ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","bridging-reference-demo.joist.json"))));
            ActivatePlan("Beam study");GridPreview.ZoomExtents();var bridgingReferenceBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,"156-v37-bridging-reference-layout");
            await ReviewDialog(new BridgingReferenceReviewDialog(workspace,()=>{}),"157-v37-bridging-reference-runs");
            var referenceRow=workspace.Project.Annotations.First(a=>a.BridgingReference is not null);
            await ReviewDialog(new BridgingReferenceDialog(workspace,referenceRow.Members,()=>{},referenceRow),"158-v37-reference-inputs");
            Check(ProjectStorage.Serialize(workspace.Project)==bridgingReferenceBefore,"V37 cancelled reference review and regeneration preserve project");
            Check(workspace.Project.Annotations.All(a=>BridgingReferences.IsCurrent(workspace.Project,a)),"V37 saved reference run remains current");
            await ReviewDialog(new AutomaticMarkingDialog(workspace,()=>{}),"159-v38-automatic-marking");
            workspace.ApplyDetailing(workspace.PreviewAutomaticMarking(new()));var automaticBefore=ProjectStorage.Serialize(workspace.Project);var changedPiece=workspace.Project.Joists[0];
            workspace.Replace(changedPiece with {Definition=changedPiece.Definition with {Left=changedPiece.Definition.Left with {TopExtension=changedPiece.Definition.Left.TopExtension+new Length(1)}}});
            Check(workspace.Project.Joists[0].PieceMark!=changedPiece.PieceMark,"V38 property edit automatically splits the piece mark");workspace.Undo();
            Check(ProjectStorage.Serialize(workspace.Project)==automaticBefore,"V38 automatic geometry and marks undo together");
            var studyNumber=160;
            foreach(var name in new[]{"charlotte-car-wash-replay","bridging-orientations-demo","extended-reference-demo","beam-symbols-demo"})
            {
                AdoptWorkspace(ProjectWorkspace.FromSample(ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples",name+".joist.json"))));
                var planName=workspace.Project.Plans.FirstOrDefault()?.Name??workspace.Project.Joists.FirstOrDefault()?.PlanId??workspace.Project.Supports.FirstOrDefault()?.PlanId;
                if(planName is not null)ActivatePlan(planName);GridPreview.ZoomExtents();await Capture(this,(studyNumber++)+"-v38-"+name);
                var original=ProjectStorage.Serialize(workspace.Project);
                if(workspace.Project.Joists.Length>0)await ReviewDialog(new JoistDialog(JoistDraft.From(workspace.Project.Joists[0]),_=>{},workspace.Project.Joists[0],workspace.Supports,workspace.Project.Catalog,workspace.Project),(studyNumber++)+"-v38-bearing-offsets");
                if(name=="extended-reference-demo")await ReviewDialog(new EngineeringReviewDialog(workspace,()=>{}),(studyNumber++)+"-v39-drawing-engineering-review");
                if(workspace.Project.Annotations.FirstOrDefault(a=>a.BridgingStyle is not null) is {} bridge)await ReviewDialog(new BridgingCreationDialog(workspace.Project,bridge,true),(studyNumber++)+"-v38-bridging-orientation");
                if(workspace.Supports.FirstOrDefault(s=>s.BeamDetail is not null) is {} beamSymbol)await ReviewDialog(new BeamPropertiesDialog(workspace,beamSymbol,()=>{}),(studyNumber++)+"-v38-beam-glyphs");
                Check(original==ProjectStorage.Serialize(workspace.Project),"V38 cancelled study editors preserve "+name);
            }
            var offsetStudy=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","beam-workflows-demo.joist.json"));
            var offsetBeam=new SupportElement(Guid.NewGuid(),"Beam study","Offset reference",SupportKind.Beam,new(new(10),new(0)),new(new(10),new(360)),"01","W14x22",null,0){DesignationEvidence=ApprovedDesignations.Verify("W14x22","STEEL")};
            AdoptWorkspace(ProjectWorkspace.FromSample(offsetStudy with {Supports=offsetStudy.Supports.Add(offsetBeam)}));ActivatePlan("Beam study");GridPreview.ZoomExtents();
            var offsetBefore=ProjectStorage.Serialize(workspace.Project);var offsetSource=workspace.Project;var offsetJoist=workspace.Project.Joists[1];
            await ReviewDialog(new ItemOffsetDialog(workspace.Project,offsetBeam.Id,2,new(20)),(studyNumber++)+"-v39-item-offset-beams");
            await ReviewDialog(new ItemOffsetDialog(workspace.Project,offsetBeam.Id,2,new(20),true),(studyNumber++)+"-v39-item-offset-to-joists");
            await ReviewDialog(new ItemOffsetDialog(workspace.Project,offsetJoist.Id,2,new(20)),(studyNumber++)+"-v39-item-offset-joists");
            Check(ProjectStorage.Serialize(workspace.Project)==offsetBefore,"V39 closing all Item Offset dialogs preserves the complete project");
            var offsetRequest=new MemberOffsetRequest(offsetBeam.Id,2,new(20));
            GridPreview.BeginMemberOffset(offsetSource,offsetRequest);GridPreview.ReviewMemberOffsetPointer(new(new(50),new(180)),false);
            await Capture(this,(studyNumber++)+"-v39-item-offset-side-preview");
            Check(GridPreview.ReviewMemberOffsetPending && ProjectStorage.Serialize(workspace.Project)==offsetBefore,"V39 side hover shows a transient offset preview");
            GridPreview.ReviewMemberOffsetPointer(new(new(10),new(180)),true);
            Check(GridPreview.ReviewMemberOffsetPending && ProjectStorage.Serialize(workspace.Project)==offsetBefore,"V39 clicking the reference line does not choose an offset side or alter geometry");
            GridPreview.CancelTransientInteraction();
            Check(!GridPreview.ReviewMemberOffsetPending && GridPreview.InteractionMode==GridViewportMode.Select && ProjectStorage.Serialize(workspace.Project)==offsetBefore,"V39 cancel clears the Item Offset session and preview without a mutation");
            GridPreview.BeginMemberOffset(workspace.Project,offsetRequest);GridPreview.InteractionMode=GridViewportMode.Pan;
            Check(!GridPreview.ReviewMemberOffsetPending && ProjectStorage.Serialize(workspace.Project)==offsetBefore,"V39 changing tools discards a pending Item Offset session");
            GridPreview.BeginMemberOffset(workspace.Project,offsetRequest);GridPreview.ReviewMemberOffsetPointer(new(new(50),new(180)),true);
            var offsetCopies=workspace.Supports.Where(s=>!offsetSource.Supports.Any(old=>old.Id==s.Id)).ToArray();
            Check(!GridPreview.ReviewMemberOffsetPending && offsetCopies.Length==2 && offsetCopies.Select(s=>s.Start.X.Inches).Order().SequenceEqual(new decimal[]{30,50}),"V39 beam side click commits two exact copies through the production event handler");
            Check(GridPreview.SelectedObjectIds.Count==2 && offsetCopies.All(s=>GridPreview.SelectedObjectIds.Contains(s.Id)),"V39 Item Offset selects all committed copies");
            await Capture(this,(studyNumber++)+"-v39-item-offset-beam-copies");workspace.Undo();Refresh("Offset beam copies undone");
            Check(ProjectStorage.Serialize(workspace.Project)==offsetBefore,"V39 one undo restores the whole beam offset operation");
            var conversionRequest=offsetRequest with {ToJoists=true,StartBearing=offsetStudy.Supports[0].Id,EndBearing=offsetStudy.Supports[1].Id,JoistProperties=offsetStudy.Joists[0].Definition};
            GridPreview.BeginMemberOffset(workspace.Project,conversionRequest);GridPreview.ReviewMemberOffsetPointer(new(new(50),new(180)),true);
            var converted=workspace.Project.Joists.Where(j=>!offsetSource.Joists.Any(old=>old.Id==j.Id)).ToArray();
            Check(converted.Length==2 && workspace.Supports.Contains(offsetBeam) && converted.Select(j=>PlacementOperations.Resolve(j.Placement!,workspace.Supports,j.PlanId).Start.X.Inches).Order().SequenceEqual(new decimal[]{30,50}),"V39 beam-to-joist side click retains the reference beam and places both joists exactly");
            workspace.Undo();Refresh("Offset conversion undone");Check(ProjectStorage.Serialize(workspace.Project)==offsetBefore,"V39 beam-to-joist side click undoes atomically");
            GridPreview.BeginMemberOffset(workspace.Project,new(offsetJoist.Id,2,new(20),true));GridPreview.ReviewMemberOffsetPointer(new(new(20),new(180)),true);
            var joistCopies=workspace.Project.Joists.Where(j=>!offsetSource.Joists.Any(old=>old.Id==j.Id)).ToArray();
            Check(joistCopies.Length==2 && joistCopies.Select(j=>PlacementOperations.Resolve(j.Placement!,workspace.Supports,j.PlanId).Start.X.Inches).Order().SequenceEqual(new decimal[]{20,40}),"V39 joist side click commits exact repeated positions through the same workflow");
            workspace.Undo();Refresh("Offset joists undone");Check(ProjectStorage.Serialize(workspace.Project)==offsetBefore,"V39 joist side click undoes atomically");
            var stationSelected=JoistGeometry.Recalculate(offsetJoist with {Placement=offsetJoist.Placement! with {Start=offsetJoist.Placement!.Start with {NormalOffset=new(4)},End=offsetJoist.Placement.End with {NormalOffset=new(-6)}}},workspace.Supports);
            workspace.Replace(stationSelected);Refresh("Repeat station review");var repeatBefore=ProjectStorage.Serialize(workspace.Project);
            var repeatedDraft=JoistRepeatDraft.FromSelection(workspace.Project,new(){UseStations=true,StartStation="0\"",EndStation="0\"",StartStep="10\"",EndStep="15\"",Spacing="20\"",Count="2"},stationSelected);
            await ReviewDialog(new JoistRunDialog(workspace,"Beam study",repeatedDraft,_=>{}),(studyNumber++)+"-v39-repeat-separate-stations");
            Check(ProjectStorage.Serialize(workspace.Project)==repeatBefore,"V39 canceling the repeat station dialog preserves the project");
            var repeated=workspace.AddJoistRun(repeatedDraft.ToRequest(workspace.Project));var repeatedEnds=PlacementOperations.Resolve(repeated[0].Placement!,workspace.Supports,"Beam study");
            Check(repeated.Length==2 && repeatedEnds.Start==new PlanPoint(new(70),new(4)) && repeatedEnds.End==new PlanPoint(new(75),new(354)),"V39 repeat advances the selected start and end stations independently and retains both bearing offsets");
            Refresh("Repeated station run");await Capture(this,(studyNumber++)+"-v39-repeat-station-result");workspace.Undo();Refresh("Repeat station run undone");
            Check(ProjectStorage.Serialize(workspace.Project)==repeatBefore,"V39 one undo restores the complete repeated station run");
            var newDrafting=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","drafting-extensions-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(newDrafting);ActivatePlan("Drafting extensions");Refresh("V40 drafting review");GridPreview.ZoomExtents();
            var v40DraftingBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,(studyNumber++)+"-v40-linked-dimensions-clouds");
            await ReviewDialog(new LinearDimensionDialog(workspace,newDrafting.Annotations[0],()=>{}),(studyNumber++)+"-v40-continue-properties");
            await ReviewDialog(new RevisionCloudDialog(workspace,newDrafting.Annotations[1],()=>{}),(studyNumber++)+"-v40-cloud-properties");
            await ReviewDialog(new PrimitiveDialog(workspace,newDrafting.Annotations[2],()=>{}),(studyNumber++)+"-v40-continuous-line-properties");
            await ReviewDialog(new DrawingPrintPreview(DrawingPrintPreview.Drawing(workspace.Project,"Drafting extensions",workspace.ReferenceSystems[0].Id),"Drawing print preview"),(studyNumber++)+"-v40-print-preview");
            Check(v40DraftingBefore==ProjectStorage.Serialize(workspace.Project),"V40 cancelled drafting and print dialogs preserve project geometry and settings");
            GridPreview.BeginRevisionCloud(RevisionCloudMode.Rectangle);
            GridPreview.ReviewCloudPointer(new(new(30),new(30)),"pick");GridPreview.ReviewCloudPointer(new(new(90),new(90)),"move");
            Check(v40DraftingBefore==ProjectStorage.Serialize(workspace.Project),"V40 cloud drag preview remains transient");
            GridPreview.ReviewCloudPointer(new(new(90),new(90)),"release");
            Check(workspace.Project.Annotations.Length==newDrafting.Annotations.Length+1,"V40 cloud drag release commits one annotation through production events");
            GridPreview.CancelTransientInteraction();workspace.Undo();Refresh("Cloud undo reviewed");Check(v40DraftingBefore==ProjectStorage.Serialize(workspace.Project),"V40 cloud drag undoes atomically");
            GridPreview.BeginContinueDimension(newDrafting.Annotations[0].Id);GridPreview.ReviewContinueDimension(new(new(360),new(60)),"move");
            Check(v40DraftingBefore==ProjectStorage.Serialize(workspace.Project),"V40 continued dimension hover remains transient");
            GridPreview.ReviewContinueDimension(new(new(360),new(60)),"pick");
            Check(workspace.Project.Annotations.Length==newDrafting.Annotations.Length+1,"V40 continued dimension commits the next live referenced distance");
            GridPreview.CancelTransientInteraction();workspace.Undo();Refresh("Dimension undo reviewed");Check(v40DraftingBefore==ProjectStorage.Serialize(workspace.Project),"V40 continued dimension undoes atomically");
            var continuousLeader=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","continuous-leader-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(continuousLeader);ActivatePlan("Leaders");Refresh("Continuous leader review");GridPreview.ZoomExtents();
            await Capture(this,(studyNumber++)+"-v40-continuous-leader-canvas");
            Check(workspace.Project.Annotations.All(a=>a.IsLeaderPath),"V40 continuous leader samples use independent paths without required member anchors");
            var deckReview=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples","manual-deck-labels-demo.joist.json"));
            workspace=ProjectWorkspace.FromSample(deckReview);ActivatePlan("Deck labels");Refresh("V40 deck review");GridPreview.ZoomExtents();
            var deckBefore=ProjectStorage.Serialize(workspace.Project);
            await Capture(this,(studyNumber++)+"-v40-deck-labels");
            await ReviewDialog(new ManualDeckLabelDialog(workspace.Project,"Deck labels",default,workspace.Project.Annotations[0]),(studyNumber++)+"-v40-deck-label-properties");
            await ReviewDialog(new DeckScheduleDialog(workspace),(studyNumber++)+"-v40-deck-bundles");
            Check(deckBefore==ProjectStorage.Serialize(workspace.Project),"V40 cancelled deck dialogs preserve quantities and labels");
            foreach(var sampleName in new[]{"circular-arcs-demo","curved-supports-demo","beam-continuations-demo","support-elevations-demo","dimension-preferences-demo","deck-zones-demo","deck-interactions-demo","deck-drafting-demo","split-beam-demo","axis-levels-demo","tie-joists-demo","drawn-length-demo"})
            {
                var study=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"Samples",sampleName+".joist.json"));workspace=ProjectWorkspace.FromSample(study);var studyPlan=DrawingPlans.Names(study)[0];ActivatePlan(studyPlan);Refresh("V40 video workflow review");GridPreview.ZoomExtents();await Capture(this,(studyNumber++)+"-v40-"+sampleName+"-canvas");var studyBefore=ProjectStorage.Serialize(workspace.Project);
                if(sampleName=="circular-arcs-demo")
                {
                    var arc=study.Annotations.First(a=>a.DraftArc is not null);await ReviewDialog(new ArcPropertiesDialog(study,arc.DraftArc!,arc.Layer),(studyNumber++)+"-v40-arc-properties");
                    GridPreview.BeginArcTool();GridPreview.ReviewArcPointer(new(new(900),new(900)),"pick");GridPreview.ReviewArcPointer(new(new(1000),new(1000)),"pick");GridPreview.ReviewArcPointer(new(new(1100),new(900)),"move");Check(studyBefore==ProjectStorage.Serialize(workspace.Project),"V40 arc hover is transient");GridPreview.ReviewArcPointer(new(new(1100),new(900)),"pick");Check(workspace.Project.Annotations.Length==study.Annotations.Length+1,"V40 third arc pick commits through production event");GridPreview.CancelTransientInteraction();workspace.Undo();Refresh("Arc gesture undo reviewed");
                    GridPreview.BeginCurvedWall();GridPreview.CancelTransientInteraction();
                }
                if(sampleName=="curved-supports-demo")await ReviewDialog(new BeamPropertiesDialog(workspace,study.Supports.First(x=>x.Curve is not null),()=>{}),(studyNumber++)+"-v40-curved-beam-properties");
                if(sampleName=="beam-continuations-demo")await ReviewDialog(new BeamContinuationDialog(workspace,study.Supports.First(x=>x.StartContinuation is not null||x.EndContinuation is not null),()=>{}),(studyNumber++)+"-v40-continuation-properties");
                if(sampleName=="support-elevations-demo")
                {await ReviewDialog(new ColumnPropertiesDialog(workspace,study.Supports.First(x=>x.Kind==SupportKind.Column),()=>{}),(studyNumber++)+"-v40-column-levels");await ReviewInlineSteelSections(workspace,study.Supports.First(x=>x.Kind==SupportKind.Column),Capture,Check);await ReviewDialog(new WallPropertiesDialog(workspace,study.Supports.First(x=>x.Kind==SupportKind.ConcreteWall),()=>{}),(studyNumber++)+"-v40-wall-levels");}
                if(sampleName=="dimension-preferences-demo")await ReviewDialog(new DimensionPreferencesDialog(workspace,()=>{}),(studyNumber++)+"-v40-dimension-preferences");
                if(sampleName=="deck-zones-demo")
                {await ReviewDialog(new DeckCreationPreferencesDialog(study.DeckCreationPreferences??study.Annotations.First(a=>a.DeckZone is not null).DeckZone!.Preferences),(studyNumber++)+"-v40-deck-preferences");await ReviewDialog(new DeckZoneDialog(study,study.Annotations.First(a=>a.DeckZone is not null)),(studyNumber++)+"-v40-deck-zone");GridPreview.BeginDeckZone((_,_,_)=>throw new Exception("Cancelled deck tool must not commit."));GridPreview.CancelTransientInteraction();}
                if(sampleName=="deck-interactions-demo")await ReviewDeckInteractions(Capture,Check);
                if(sampleName=="deck-drafting-demo")foreach(var symbol in study.Annotations.Where(a=>a.StartDeck is not null||a.EdgeOfDeck is not null))await ReviewDialog(new DeckSymbolDialog(study,symbol),(studyNumber++)+"-v40-deck-symbol");
                if(sampleName=="axis-levels-demo")await ReviewDialog(new AxisLevelDialog(workspace,study.ReferenceSystems[0].Axes[0].Id,studyPlan,()=>{}),(studyNumber++)+"-v40-axis-level");
                if(sampleName=="tie-joists-demo")await ReviewDialog(new TieJoistPreferencesDialog(workspace,()=>{}),(studyNumber++)+"-v40-tie-joist-preferences");
                Check(studyBefore==ProjectStorage.Serialize(workspace.Project),"V40 study cancellations preserve "+sampleName);
            }


        }
        catch (Exception ex) { failures.Add(ex.ToString()); }
        finally
        {
            foreach (var window in editorWindows.Values.ToArray()) window.Close();
            workspace = ProjectWorkspace.New("UI review complete");
        }
        File.WriteAllText(Path.Combine(directory,"review-results.json"),JsonSerializer.Serialize(new
        {
            Platform = Environment.OSVersion.ToString(), Runtime = Environment.Version.ToString(),
            Version=typeof(MainWindow).Assembly.GetName().Version?.ToString(),Captures=captures,
            ProcessArchitecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
            Passed = results, Failed = failures, Note = "Screenshots show actual WPF content. Visual comparison with the source recordings still requires review."
        },new JsonSerializerOptions { WriteIndented = true }));
        return failures.Count == 0 ? 0 : 1;
    }
}
