using System.ComponentModel;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
using Microsoft.Win32;

namespace JoistDetailer.Desktop;

public partial class MainWindow : Window
{
    private static string? ApplicationVersion=>typeof(MainWindow).Assembly.GetName().Version?.ToString(3);
    private ProjectWorkspace workspace = ProjectWorkspace.NewDrawing("Untitled project", ProjectSettings.VideoWorkspaceDefaults,phaseOneDefaults:true,applicationVersion:ApplicationVersion,startingDate:DateOnly.FromDateTime(DateTime.Today));
    private bool refreshing;
    private const string AllPlans = "All plans";
    private const string FileFilter = "Joist Detailer project (*.joist.json)|*.joist.json";
    private const string TemplateFilter = "Joist Detailer settings template (*.joist-template.json)|*.joist-template.json";
    private readonly string recoveryDirectory;
    private readonly string preferencesPath;
    private readonly DispatcherTimer recoveryTimer;
    private string activeRecoveryPath;
    private ApplicationPreferences preferences;

    public MainWindow(bool uiReview = false)
    {
        var applicationDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "JoistDetailer");
        recoveryDirectory = Path.Combine(applicationDirectory, "Recovery");
        preferencesPath = Path.Combine(applicationDirectory, "preferences.json");
        try { preferences = ApplicationPreferencesStorage.LoadOrDefault(preferencesPath); }
        catch (Exception ex) when (IsUserError(ex))
        {
            preferences = ApplicationPreferences.Defaults;
            App.LogNonFatal("Application preferences could not be loaded; defaults were used.", ex);
        }
        activeRecoveryPath = NewRecoveryPath();
        recoveryTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(preferences.AutoSaveMinutes) };
        recoveryTimer.Tick += (_, _) => WriteRecoveryIfNeeded();
        InitializeComponent();
        PopulateRecentProjects();
        GridPreview.AxisLevelRequested+=ManageAxisLevel;
        GridPreview.DeckEdgeRequested+=OnDeckEdgeRequested;
        GridPreview.DeckBundleRequested+=OnDeckBundleRequested;
        GridPreview.ElementDisplayRequested += OnElementDisplayRequested;
        GridPreview.QuickCommandRequested += OnQuickCommand;
        GridPreview.CurvedWallPointsChosen+=(_,e)=>OpenCurvedWallCreation(e.Curve,e.Plan);
        GridPreview.CurvedBeamPointsChosen+=(_,e)=>OpenCurvedBeamCreation(e.Curve,e.Plan,e.Start,e.End);
        GridPreview.BeamConvertArcRequested+=(_,_)=>ConvertSelectedBeamToArc(this,new RoutedEventArgs());GridPreview.BeamConvertLineRequested+=(_,_)=>ConvertSelectedBeamToLine(this,new RoutedEventArgs());
        GridPreview.ArcPropertiesRequested+=EditArcProperties;GridPreview.ArcToLineRequested+=ConvertArcToLine;GridPreview.LineToArcRequested+=ConvertLineToArc;GridPreview.ArcToAxisRequested+=ConvertArcToAxis;GridPreview.ArcTrimRequested+=TrimArcItem;
        GridPreview.AngularOffsetRequested += (_,_) => AngularOffsetSelectedItem(this,new RoutedEventArgs());
        RefreshFunctionKeyHints();
        InitializeEditorPanels();
        GridPreview.MemberLabelMoved += OnMemberLabelMoved;
        GridPreview.DetailChanged+=OnCanvasDetailChanged;
        GridPreview.BridgingPicked+=OnBridgingPicked;
        GridPreview.BridgingStationsRequested+=(_,_)=>EditBridgingStations();
        GridPreview.PrimitivePlaced+=OnPrimitivePlaced;
        GridPreview.ConstructionEditRequested+=(_,_)=>EditConstruction();
        GridPreview.ConstructionDeleteRequested+=(_,_)=>DeleteConstruction();
        GridPreview.ConstructionOffsetRequested+=(_,_)=>OffsetConstruction();
        GridPreview.MemberOffsetRequested+=(_,_)=>OffsetSelectedItem(this,new RoutedEventArgs());
        GridPreview.MemberOffsetSideChosen+=OnMemberOffsetSideChosen;
        GridPreview.PrimitiveCopyRequested+=(_,_)=>CopyPrimitive();
        GridPreview.DetailEditRequested+=(_,_)=>EditSelectedDetail();
        GridPreview.DetailDeleteRequested+=(_,_)=>DeleteSelectedDetail();
        GridPreview.DetailDetachRequested+=(_,_)=>DetachSelectedDetail();
        refreshing = true;
        ViewportFilter.ItemsSource = Enum.GetValues<GridViewportFilter>();
        ViewportFilter.SelectedItem = GridViewportFilter.All;
        refreshing = false;
        Refresh("Ready. Select an axis; O offsets, D dimensions, double-click edits. Load examples from the ? menu.");
        if (!uiReview)
        {
            Loaded += (_, _) => OfferLatestRecovery(interactive: false);
            recoveryTimer.Start();
        }
    }

    private void Refresh(string message, Guid? selected = null, Guid? selectedSystem = null,
        Guid? selectedAxis = null, Guid? selectedDimension = null,
        Guid? selectedSupport = null, Guid? selectedPlacementJoist = null)
    {
        var previousSelection = GridPreview.SelectedObjectIds.ToArray();
        var previousDetail=GridPreview.SelectedAnnotationId;
        var explicitModelSelection = selected ?? selectedSupport ?? selectedPlacementJoist;
        pendingOffset = null;pendingConstructionOffset=false;
        GridPreview.CancelTransientInteraction();
        selected ??= (Joists.SelectedItem as JoistDisplay)?.Id;
        refreshing = true;
        var filter = PlanFilter.SelectedItem as string ?? AllPlans;
        var plans = new[] { AllPlans }.Concat(DrawingPlans.Names(workspace.Project)).ToArray();
        PlanFilter.ItemsSource = plans;
        PlanFilter.SelectedItem = plans.Contains(filter) ? filter : AllPlans;
        selectedSystem ??= (ReferenceSystemPicker.SelectedItem as ReferenceSystem)?.Id;
        selectedAxis ??= (GridAxes.SelectedItem as GridAxisDisplay)?.Id;
        selectedDimension ??= (GridDimensions.SelectedItem as GridDimensionDisplay)?.Id;
        selectedSupport ??= (SupportsGrid.SelectedItem as SupportDisplay)?.Id;
        selectedPlacementJoist ??= (PlacementJoists.SelectedItem as PlacementJoistDisplay)?.Id;
        ReferenceSystemPicker.ItemsSource = workspace.ReferenceSystems;
        ReferenceSystemPicker.SelectedItem = workspace.ReferenceSystems.FirstOrDefault(s => s.Id == selectedSystem)
            ?? workspace.ReferenceSystems.FirstOrDefault();
        refreshing = false;
        GridPreview.Settings = workspace.Settings;
        PlacementPreview.Settings = workspace.Settings;
        PopulateInstances(selected);
        PopulateGrids(selectedAxis, selectedDimension);
        PopulatePlacement(selectedSupport, selectedPlacementJoist);
        PopulateNotes();
        PopulateEndDetails();
        var bom = workspace.Bom;
        Bom.ItemsSource = bom.Select(row => new BomDisplay(row)).ToArray();
        Title = (workspace.IsDirty ? "* " : "") + workspace.Project.ProjectName + " — Joist Detailer";
        var reviewCount = bom.Where(row => row.NeedsRemark).Sum(row => row.Quantity);
        Summary.Text = $"{workspace.Project.Joists.Length} joists · {bom.Select(row => row.PieceMark).Distinct(StringComparer.OrdinalIgnoreCase).Count()} marks"
            + (reviewCount > 0 ? $" · {reviewCount} need re-marking" : "");
        Summary.Foreground = reviewCount > 0 ? System.Windows.Media.Brushes.Firebrick : System.Windows.Media.Brushes.Black;
        UndoButton.IsEnabled = workspace.CanUndo;
        RedoButton.IsEnabled = workspace.CanRedo;
        SynchronizeCanvas();
        if (explicitModelSelection is { } modelId) RestoreModelSelection([modelId],modelId);
        else if (previousSelection.Length > 0) RestoreModelSelection(previousSelection);
        else if(previousDetail is not null) GridPreview.SelectDetail(previousDetail);
        if(restorePlanReference) { restorePlanReference=false; ApplyPlanReference(); }
        Status.Text = message;
        RefreshEngineeringReview();
        UpdateSelectionProperties();
    }

    private ReferenceSystem? SelectedReferenceSystem => ReferenceSystemPicker.SelectedItem as ReferenceSystem;

    private void PopulateGrids(Guid? selectedAxis = null, Guid? selectedDimension = null)
    {
        var system = SelectedReferenceSystem;
        if (selectedAxis is not null && system?.Axes.FirstOrDefault(a => a.Id == selectedAxis) is { } targetAxis)
            axisListFamily = targetAxis.Family;
        XAxisTab.IsChecked = axisListFamily == GridAxisFamily.X;
        YAxisTab.IsChecked = axisListFamily == GridAxisFamily.Y;
        var rows = system?.Axes.Where(a => a.Family == axisListFamily).OrderBy(a => a.Coordinate.Inches)
            .Select(a => new GridAxisDisplay(system, a)).ToArray() ?? [];
        var dimensions = system is null ? [] : workspace.GridDimensions
            .Where(d => d.ReferenceSystemId == system.Id)
            .Select(d => new GridDimensionDisplay(system, d)).ToArray();
        refreshing = true;
        GridAxes.ItemsSource = rows;
        GridAxes.SelectedItem = rows.FirstOrDefault(r => r.Id == selectedAxis);
        GridDimensions.ItemsSource = dimensions;
        GridDimensions.SelectedItem = dimensions.FirstOrDefault(r => r.Id == selectedDimension);
        refreshing = false;
        GridPreview.ReferenceSystem = system;
        GridPreview.Dimensions = system is null ? [] : workspace.GridDimensions
            .Where(d => d.ReferenceSystemId == system.Id).ToImmutableArray();
        GridPreview.SelectedAxisId = (GridAxes.SelectedItem as GridAxisDisplay)?.Id;
        GridPreview.SelectedDimensionId = (GridDimensions.SelectedItem as GridDimensionDisplay)?.Id;
        var hasSystem = system is not null;
        EditSystemButton.IsEnabled = DeleteSystemButton.IsEnabled = AddAxisButton.IsEnabled = hasSystem;
        var hasAxis = GridAxes.SelectedItem is GridAxisDisplay;
        OffsetAxisButton.IsEnabled = EditAxisButton.IsEnabled = DeleteAxisButton.IsEnabled = hasAxis;
        DeleteDimensionButton.IsEnabled = GridDimensions.SelectedItem is GridDimensionDisplay;
    }

    private void PopulateInstances(Guid? selected = null)
    {
        var filter = PlanFilter.SelectedItem as string ?? AllPlans;
        var reviewMarks = workspace.Bom.Where(row => row.NeedsRemark).Select(row => row.PieceMark).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rows = workspace.Project.Joists.Where(j => filter == AllPlans || j.PlanId == filter)
            .Select(j => new JoistDisplay(j,reviewMarks.Contains(j.PieceMark))).ToArray();
        var wasRefreshing = refreshing;
        refreshing = true;
        Joists.ItemsSource = rows;
        Joists.SelectedItem = rows.FirstOrDefault(j => j.Id == selected);
        refreshing = wasRefreshing;
        EditButton.IsEnabled = DeleteButton.IsEnabled = Joists.SelectedItem is JoistDisplay;
    }

    private void PopulatePlacement(Guid? selectedSupport = null, Guid? selectedJoist = null)
    {
        var previousPlan = PlacementPlanFilter.SelectedItem as string;
        var plans = DrawingPlans.Names(workspace.Project).ToArray();
        if (plans.Length == 0) plans = ["plan_1"];
        var plan = previousPlan is not null && plans.Contains(previousPlan) ? previousPlan : plans[0];
        var supportRows = workspace.Supports.Where(s => s.PlanId == plan)
            .OrderBy(s => s.Name).Select(s => new SupportDisplay(s)).ToArray();
        var joistRows = workspace.Project.Joists.Where(j => j.PlanId == plan)
            .OrderBy(j => j.PieceMark).Select(j => new PlacementJoistDisplay(j, workspace.Supports)).ToArray();
        refreshing = true;
        PlacementPlanFilter.ItemsSource = plans;
        PlacementPlanFilter.SelectedItem = plan;
        SupportsGrid.ItemsSource = supportRows;
        SupportsGrid.SelectedItem = supportRows.FirstOrDefault(r => r.Id == selectedSupport);
        PlacementJoists.ItemsSource = joistRows;
        PlacementJoists.SelectedItem = joistRows.FirstOrDefault(r => r.Id == selectedJoist);
        refreshing = false;
        PlacementPreview.PlanId = plan;
        PlacementPreview.Supports = workspace.Supports;
        PlacementPreview.Joists = workspace.Project.Joists;
        PlacementPreview.SelectedSupportId = (SupportsGrid.SelectedItem as SupportDisplay)?.Id;
        PlacementPreview.SelectedJoistId = (PlacementJoists.SelectedItem as PlacementJoistDisplay)?.Id;
        PlacementPreviewCaption.Text = $"{plan} · {supportRows.Length} supports · {joistRows.Count(j => j.IsPlaced)} placed";
        var hasSupport = SupportsGrid.SelectedItem is SupportDisplay;
        EditSupportButton.IsEnabled = DeleteSupportButton.IsEnabled = hasSupport;
        var selected = PlacementJoists.SelectedItem as PlacementJoistDisplay;
        PlaceJoistButton.IsEnabled = selected is not null && supportRows.Length >= 2;
        ClearPlacementButton.IsEnabled = selected?.IsPlaced == true;
    }

    private void PopulateNotes()
    {
        var selectedNote = (NoteLibraryGrid.SelectedItem as NoteDefinitionDisplay)?.Id;
        var selectedJoist = (NoteJoistPicker.SelectedItem as NoteJoistTargetDisplay)?.Id;
        var notes = workspace.NoteLibrary.OrderBy(note => note.Code, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(note => note.IsCurrent).ThenBy(note => note.Revision, StringComparer.Ordinal)
            .Select(note => new NoteDefinitionDisplay(note)).ToArray();
        var joists = workspace.Project.Joists.OrderBy(joist => joist.PlanId)
            .ThenBy(joist => joist.PieceMark, StringComparer.Ordinal)
            .Select(joist => new NoteJoistTargetDisplay(joist)).ToArray();
        refreshing = true;
        NoteLibraryGrid.ItemsSource = notes;
        NoteLibraryGrid.SelectedItem = notes.FirstOrDefault(note => note.Id == selectedNote)
            ?? notes.FirstOrDefault(note => note.IsCurrent);
        NoteJoistPicker.ItemsSource = joists;
        NoteJoistPicker.SelectedItem = joists.FirstOrDefault(joist => joist.Id == selectedJoist)
            ?? joists.FirstOrDefault();
        refreshing = false;
        PopulateNoteAssignments();
        UpdateNoteButtons();
    }

    private void PopulateNoteAssignments()
    {
        var selected = NoteAssignmentsGrid.SelectedItem as NoteAssignmentDisplay;
        var joistId = (NoteJoistPicker.SelectedItem as NoteJoistTargetDisplay)?.Id;
        var assignments = joistId is null ? [] : workspace.Project.Joists.Single(joist => joist.Id == joistId).Definition.Notes
            .Select(note => new NoteAssignmentDisplay(note, workspace.NoteLibrary)).ToArray();
        refreshing = true;
        NoteAssignmentsGrid.ItemsSource = assignments;
        NoteAssignmentsGrid.SelectedItem = assignments.FirstOrDefault(item =>
            item.Code == selected?.Code && item.Revision == selected.Revision);
        refreshing = false;
        UpdateNoteButtons();
    }

    private void UpdateNoteButtons()
    {
        var note = NoteLibraryGrid.SelectedItem as NoteDefinitionDisplay;
        ReviseNoteButton.IsEnabled = note?.IsCurrent == true;
        DeleteNoteButton.IsEnabled = note is not null;
        AssignNoteButton.IsEnabled = note?.CanAssignToJoist == true
            && NoteJoistPicker.SelectedItem is NoteJoistTargetDisplay;
        RemoveNoteButton.IsEnabled = NoteAssignmentsGrid.SelectedItem is NoteAssignmentDisplay
            && NoteJoistPicker.SelectedItem is NoteJoistTargetDisplay;
    }

    private void PopulateEndDetails()
    {
        var selectedTemplate = (EndDetailLibraryGrid.SelectedItem as EndDetailTemplateDisplay)?.Id;
        var selectedJoist = (EndDetailJoistPicker.SelectedItem as NoteJoistTargetDisplay)?.Id;
        var templates = workspace.EndDetailLibrary
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(item => item.IsCurrent)
            .ThenBy(item => item.Revision, StringComparer.Ordinal)
            .Select(item => new EndDetailTemplateDisplay(item)).ToArray();
        var joists = workspace.Project.Joists.OrderBy(item => item.PlanId)
            .ThenBy(item => item.PieceMark, StringComparer.Ordinal)
            .Select(item => new NoteJoistTargetDisplay(item)).ToArray();
        refreshing = true;
        EndDetailLibraryGrid.ItemsSource = templates;
        EndDetailLibraryGrid.SelectedItem = templates.FirstOrDefault(item => item.Id == selectedTemplate)
            ?? templates.FirstOrDefault(item => item.IsCurrent);
        EndDetailJoistPicker.ItemsSource = joists;
        EndDetailJoistPicker.SelectedItem = joists.FirstOrDefault(item => item.Id == selectedJoist)
            ?? joists.FirstOrDefault();
        refreshing = false;
        PopulateEndDetailAssignments();
        UpdateEndDetailButtons();
    }

    private void PopulateEndDetailAssignments()
    {
        var joistId = (EndDetailJoistPicker.SelectedItem as NoteJoistTargetDisplay)?.Id;
        var assignments = joistId is null ? [] : EndDetailAssignmentDisplay.For(
            workspace.Project.Joists.Single(item => item.Id == joistId), workspace.EndDetailLibrary);
        EndDetailAssignmentsGrid.ItemsSource = assignments;
        UpdateEndDetailButtons();
    }

    private void UpdateEndDetailButtons()
    {
        var template = EndDetailLibraryGrid.SelectedItem as EndDetailTemplateDisplay;
        var target = EndDetailJoistPicker.SelectedItem as NoteJoistTargetDisplay;
        ReviseEndDetailButton.IsEnabled = template?.IsCurrent == true;
        DeleteEndDetailButton.IsEnabled = template is not null;
        AssignLeftEndDetailButton.IsEnabled = AssignRightEndDetailButton.IsEnabled =
            template?.IsCurrent == true && target is not null;
        var joist = target is null ? null : workspace.Project.Joists.Single(item => item.Id == target.Id);
        ClearLeftEndDetailButton.IsEnabled = joist?.Definition.LeftTemplate is not null;
        ClearRightEndDetailButton.IsEnabled = joist?.Definition.RightTemplate is not null;
    }

    private bool ConfirmSave()
    {
        if(projectSaveTask is {IsCompleted:false}){Status.Text="The current save is finishing. Try again in a moment.";return false;}
        if (!workspace.IsDirty) return true;
        var result = MessageBox.Show(this, "Save changes to the current project?", "Unsaved changes",
            MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (result == MessageBoxResult.No)
        {
            DeleteActiveRecovery();
            return true;
        }
        return result == MessageBoxResult.Yes && Save(false);
    }

    private void AdoptWorkspace(ProjectWorkspace replacement)
    {
        GridPreview.LabelEditingEnabled = false;
        restorePlanReference = true;
        pendingOffset = null;pendingConstructionOffset=false;
        GridPreview.InteractionMode = GridViewportMode.Select;
        GridPreview.SelectObject(null, CanvasObjectKind.None);
        foreach (var window in editorWindows.Values.ToArray()) window.Close();
        DeleteActiveRecovery();
        workspace = replacement;
        activeRecoveryPath = NewRecoveryPath();
    }

    private void NewProject(object sender, RoutedEventArgs e)
    {
        var dialog = new ProjectNameDialog { Owner = this };
        if (dialog.ShowDialog() != true || !ConfirmSave()) return;
        AdoptWorkspace(ProjectWorkspace.NewDrawing(dialog.ProjectName, ProjectSettings.VideoWorkspaceDefaults,phaseOneDefaults:true,applicationVersion:ApplicationVersion,startingDate:DateOnly.FromDateTime(DateTime.Today)));
        Refresh("New project created.");
    }

    private void NewFromTemplate(object sender, RoutedEventArgs e)
    {
        var open = new OpenFileDialog { Filter = TemplateFilter };
        if (open.ShowDialog(this) != true) return;
        TryAction(() =>
        {
            var template = ProjectTemplateStorage.Load(open.FileName);
            var name = new ProjectNameDialog(template.TemplateName) { Owner = this };
            if (name.ShowDialog() != true || !ConfirmSave()) return;
            AdoptWorkspace(ProjectWorkspace.FromTemplate(template,name.ProjectName,ApplicationVersion,DateOnly.FromDateTime(DateTime.Today)));
            Refresh($"New project created from project template {template.TemplateName}.");
        });
    }

    private async void OpenProject(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Filter=FileFilter};
        if(dialog.ShowDialog(this)==true)await OpenProjectPathAsync(dialog.FileName);
    }

    private void LoadSample(object sender, RoutedEventArgs e) => TryAction(() =>
    {
        var candidate = ProjectWorkspace.FromSample(ProjectStorage.Load(
            Path.Combine(AppContext.BaseDirectory, "Samples", "charlotte-observed.joist.json"))
            with { Settings = ProjectSettings.VideoWorkspaceDefaults });
        if (!ConfirmSave()) return;
        AdoptWorkspace(candidate);
        Refresh("Sample: selected observed fields only. End details and structural validation are incomplete. Save creates your own project copy.");
    });

    private void LoadCadDemo(object sender, RoutedEventArgs e) => TryAction(() =>
    {
        var candidate = ProjectWorkspace.FromSample(ProjectStorage.Load(
            Path.Combine(AppContext.BaseDirectory, "Samples", "cad-interaction-demo.joist.json"))
            with { Settings = ProjectSettings.VideoWorkspaceDefaults });
        if (!ConfirmSave()) return;
        AdoptWorkspace(candidate);
        Refresh("CAD interaction demo loaded. Wheel zooms; middle mouse pans; Dimension creates a persisted grid dimension.");
    });

    private bool Save(bool saveAs)
    {
        if(projectSaveTask is {IsCompleted:false}){Status.Text="The current save is finishing.";return false;}
        var path = saveAs ? null : workspace.FilePath;
        if (path is null)
        {
            var dialog = new SaveFileDialog { Filter = FileFilter, DefaultExt = ".joist.json", FileName = "Project.joist.json", AddExtension = true };
            if (dialog.ShowDialog(this) != true) return false;
            path = dialog.FileName;
        }
        try
        {
            workspace.Save(path,ApplicationVersion);
            RememberProject(path);
            DeleteActiveRecovery();
            activeRecoveryPath = NewRecoveryPath();
            Refresh("Project saved.");
            return true;
        }
        catch (Exception ex) when (IsUserError(ex)) { ShowError(ex); return false; }
    }

    private async void SaveProject(object sender, RoutedEventArgs e) => await SaveProjectAsync(false);
    private async void SaveProjectAs(object sender, RoutedEventArgs e) => await SaveProjectAsync(true);
    private void RecoverAutosave(object sender, RoutedEventArgs e) => OfferLatestRecovery(interactive: true);
    private void EditApplicationPreferences(object sender, RoutedEventArgs e)
    {
        var dialog = new ApplicationPreferencesDialog(preferences) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result is null) return;
        TryAction(() =>
        {
            ApplicationPreferencesStorage.Save(preferencesPath, dialog.Result);
            preferences = dialog.Result;
            PopulateRecentProjects();
            recoveryTimer.Interval = TimeSpan.FromMinutes(preferences.AutoSaveMinutes);
            if (!preferences.AutoSaveEnabled) DeleteActiveRecovery();
            Status.Text = preferences.AutoSaveEnabled
                ? $"Autosave recovery enabled every {preferences.AutoSaveMinutes} minute(s)."
                : "Autosave recovery disabled.";
        });
    }
    private void EditProjectSettings(object sender, RoutedEventArgs e)
    {
        var dialog = new ProjectSettingsDialog(workspace.Settings, workspace.ReplaceSettings) { Owner = this };
        if (dialog.ShowDialog() == true)
            Refresh("Project CAD settings updated. Viewport colors, snaps and dimension display now use the saved project settings.");
    }
    private void SaveSettingsTemplate(object sender, RoutedEventArgs e)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safeName = new string(workspace.Project.ProjectName.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        if (safeName.Length == 0) safeName = "Project";
        var dialog = new SaveFileDialog
        {
            Filter = TemplateFilter,
            DefaultExt = ".joist-template.json",
            FileName = safeName + ".joist-template.json",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true) return;
        TryAction(() =>
        {
            ProjectTemplateStorage.Save(dialog.FileName, ProjectTemplate.Capture(workspace.Project,workspace.Project.ProjectName));
            Status.Text = "Project template saved: CAD settings, general defaults, load basis, libraries and marking policy. Job identity, dates and geometry are omitted.";
        });
    }
    private void ExportExcelBom(object sender, RoutedEventArgs e)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safeName = new string(workspace.Project.ProjectName.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        if (safeName.Length == 0) safeName = "Project";
        var dialog = new SaveFileDialog
        {
            Filter = "Excel workbook (*.xlsx)|*.xlsx",
            DefaultExt = ".xlsx",
            FileName = safeName + "-Joist-BOM.xlsx",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true) return;
        TryAction(() =>
        {
            ExcelBomExporter.Save(dialog.FileName, workspace.Project,ExcelBomLayout.SampleSchedule);
            Refresh("Excel BOM exported with the sample-style print sheet and detailed review sheets.");
        });
    }
    private void Undo(object sender, RoutedEventArgs e) { workspace.Undo(); Refresh("Last edit undone."); }
    private void Redo(object sender, RoutedEventArgs e) { workspace.Redo(); Refresh("Edit restored."); }

    private void AddReferenceSystem(object sender, RoutedEventArgs e)
    {
        var id = Guid.NewGuid();
        var dialog = new ReferenceSystemDialog(new ReferenceSystemDraft(), draft =>
            workspace.AddReferenceSystem(draft.ToReferenceSystem(id, []))) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("Reference system added.", selectedSystem: id);
    }

    private void EditReferenceSystem(object sender, RoutedEventArgs e)
    {
        var system = SelectedReferenceSystem;
        if (system is null) return;
        var dialog = new ReferenceSystemDialog(ReferenceSystemDraft.From(system), draft =>
            workspace.ReplaceReferenceSystem(draft.ToReferenceSystem(system.Id, system.Axes))) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("Reference system updated. Axis project coordinates were retained.", selectedSystem: system.Id);
    }

    private void DeleteReferenceSystem(object sender, RoutedEventArgs e)
    {
        var system = SelectedReferenceSystem;
        if (system is null) return;
        var dimensionCount = workspace.GridDimensions.Count(d => d.ReferenceSystemId == system.Id);
        if (MessageBox.Show(this, $"Delete reference system {system.Name}, its {system.Axes.Length} axes and {dimensionCount} dimensions? You can Undo this action.",
            "Delete reference system", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        workspace.RemoveReferenceSystem(system.Id);
        Refresh($"Reference system {system.Name} removed. Use Undo to restore it.");
    }

    private void AddAxis(object sender, RoutedEventArgs e)
    {
        var system = SelectedReferenceSystem;
        if (system is null) return;
        var id = Guid.NewGuid();
        var dialog = new GridAxisDialog(new GridAxisDraft(), draft => workspace.AddAxis(system.Id, draft.ToAxis(id))) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("Grid axis added.", selectedSystem: system.Id, selectedAxis: id);
    }

    private void OffsetAxis(object sender, RoutedEventArgs e)
    {
        var system = SelectedReferenceSystem;
        if (system is null || GridAxes.SelectedItem is not GridAxisDisplay selected)
        { Status.Text = "Select a grid axis in the drawing before choosing Offset."; return; }
        var match = Regex.Match(selected.Name, @"^(.*?)(\d+)(\D*)$");
        var draft = new GridOffsetDraft();
        if (match.Success && int.TryParse(match.Groups[2].Value,out var nextNumber) && nextNumber < int.MaxValue)
        {
            draft.Prefix = match.Groups[1].Value;
            draft.Suffix = match.Groups[3].Value;
            draft.FirstNumber = (nextNumber + 1).ToString();
        }
        else if (selected.Name.Length == 1 && char.IsAsciiLetter(selected.Name[0]))
            draft.AutoMark = selected.Name[0] is 'Z' or 'z' ? selected.Name : ((char)(selected.Name[0]+1)).ToString();
        else { draft.Prefix = selected.Name; draft.FirstNumber = "1"; }
        var reference = system.Axes.Single(axis => axis.Id == selected.Id);
        draft.Bubbles = reference.Bubbles; draft.State = reference.State;
        var dialog = new GridOffsetDialog(selected.Name, draft, value =>
        {
            var request = value.ToRequest(selected.Id);
            _ = GridOperations.AddOffsets(value.ToConstructionLine?system with {Axes=[reference]}:system,request); // Validate before asking for a side; no model mutation.
            pendingOffset = (system.Id,request);pendingConstructionOffset=value.ToConstructionLine;
        }) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            if (editorWindows.TryGetValue("Grids",out var list)) list.Hide();
            Activate(); GridPreview.BeginOffsetSide(selected.Id);
        }
    }

    private void EditAxis(object sender, RoutedEventArgs e)
    {
        if (GridAxes.SelectedItem is GridAxisDisplay selected) OpenAxesTable(selected.Id);
    }

    private void DeleteAxis(object sender,RoutedEventArgs e)
    {
        if(GridAxes.SelectedItem is GridAxisDisplay selected)DeleteDrawingItems([selected.Id]);
    }

    private void SelectViewportTool(object sender, RoutedEventArgs e)
    {
        GridPreview.LabelEditingEnabled = false;
        pendingOffset = null;pendingConstructionOffset=false;
        GridPreview.CancelTransientInteraction();
    }

    private void DimensionViewportTool(object sender, RoutedEventArgs e)
    {
        SelectViewportTool(sender,e);
        var system = SelectedReferenceSystem;
        if (system is null || system.Axes.Length < 2)
        {
            Status.Text = "Add at least two parallel grid axes before creating a dimension.";
            return;
        }
        GridPreview.InteractionMode = GridViewportMode.Dimension;
    }

    private void ZoomViewportExtents(object sender, RoutedEventArgs e) => GridPreview.ZoomExtents();

    private void ViewportFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (refreshing || ViewportFilter.SelectedItem is not GridViewportFilter filter) return;
        GridPreview.AxisFilter = filter;
        Status.Text = $"Viewport filter: {filter}.";
    }

    private void DeleteDimension(object sender, RoutedEventArgs e)
    {
        var system = SelectedReferenceSystem;
        if (system is null || GridDimensions.SelectedItem is not GridDimensionDisplay selected) return;
        workspace.RemoveGridDimension(selected.Id);
        Refresh($"Dimension {selected.Between} removed. Use Undo to restore it.", selectedSystem: system.Id);
    }

    private void ViewportAxisSelected(object sender, GridAxisSelectedEventArgs e)
    {
        PopulateGrids(e.AxisId);
        if (GridAxes.ItemsSource is not IEnumerable<GridAxisDisplay> rows) return;
        refreshing = true;
        GridAxes.SelectedItem = rows.FirstOrDefault(row => row.Id == e.AxisId);
        GridDimensions.SelectedItem = null;
        refreshing = false;
        GridPreview.SelectedAxisId = e.AxisId;
        GridPreview.SelectedDimensionId = null;
        var hasAxis = GridAxes.SelectedItem is GridAxisDisplay;
        OffsetAxisButton.IsEnabled = EditAxisButton.IsEnabled = DeleteAxisButton.IsEnabled = hasAxis;
        DeleteDimensionButton.IsEnabled = false;
        SynchronizeModelSelectionToTables();
    }

    private void ViewportDimensionSelected(object sender, GridDimensionSelectedEventArgs e)
    {
        if (GridDimensions.ItemsSource is not IEnumerable<GridDimensionDisplay> rows) return;
        refreshing = true;
        GridDimensions.SelectedItem = rows.FirstOrDefault(row => row.Id == e.DimensionId);
        GridAxes.SelectedItem = null;
        refreshing = false;
        GridPreview.SelectedAxisId = null;
        GridPreview.SelectedDimensionId = e.DimensionId;
        OffsetAxisButton.IsEnabled = EditAxisButton.IsEnabled = DeleteAxisButton.IsEnabled = false;
        DeleteDimensionButton.IsEnabled = GridDimensions.SelectedItem is GridDimensionDisplay;
        SynchronizeModelSelectionToTables();
    }

    private void ViewportDimensionRequested(object sender, GridDimensionRequestedEventArgs e)
    {
        var system = SelectedReferenceSystem;
        if (system is null) return;
        var id = Guid.NewGuid();
        TryAction(() =>
        {
            if (e.IsChain) id = workspace.AddGridDimensionChain(system.Id,e.FirstAxisId,e.SecondAxisId,e.LineCoordinate)[0].Id;
            else workspace.AddGridDimension(new GridDimension(id, system.Id,
                e.FirstAxisId, e.SecondAxisId, e.LineCoordinate, Length.Zero));
            GridPreview.InteractionMode = GridViewportMode.Select;
            Refresh(e.IsChain ? "Dimension chain added as one undoable edit." : "Grid dimension added. Its value follows the referenced axes.",
                selectedSystem: system.Id, selectedDimension: id);
        });
    }

    private void ViewportDimensionLabelMoved(object sender, GridDimensionLabelMovedEventArgs e)
    {
        var system = SelectedReferenceSystem;
        if (system is null) return;
        TryAction(() =>
        {
            var dimension = workspace.GridDimensions.Single(d => d.Id == e.DimensionId);
            workspace.ReplaceGridDimension(dimension with { LabelOffset = e.LabelOffset, LabelNormalOffset=e.NormalOffset });
            Refresh($"Dimension label moved {e.LabelOffset.ToArchitecturalExact()} from midpoint.",
                selectedSystem: system.Id, selectedDimension: dimension.Id);
        });
    }

    private void ViewportStatusChanged(object sender, GridViewportStatusEventArgs e) => Status.Text = e.Message;

    private void AddSupport(object sender, RoutedEventArgs e)
    {
        var plan = PlacementPlanFilter.SelectedItem as string ?? "plan_1";
        var id = Guid.NewGuid();
        var dialog = new SupportDialog(new SupportDraft { PlanId = plan },
            draft => workspace.AddSupport(draft.ToSupport(id)),SelectedReferenceSystem,preferences.Positions,isNew:true) { Owner = this };
        if (dialog.ShowDialog() == true)
            Refresh("Support added. It is available for joist attachment.", selectedSupport: id);
    }

    private void EditSupport(object sender, RoutedEventArgs e)
    {
        if (GridPreview.SelectedObjectIds.Count > 1) { BulkEditSelection(sender,e); return; }
        if (SupportsGrid.SelectedItem is not SupportDisplay selected) return;
        var support = workspace.Supports.Single(s => s.Id == selected.Id);
        if(support.Kind==SupportKind.Beam){new BeamPropertiesDialog(workspace,support,()=>Refresh("Beam and endpoint attachments updated.",selectedSupport:support.Id),coordinateReference:preferences.Positions==PositionCoordinates.ReferenceSystem?SelectedReferenceSystem?.Id:null){Owner=this}.ShowDialog();return;}
        if(support.Kind==SupportKind.Column){new ColumnPropertiesDialog(workspace,support,()=>Refresh("Column position and levels updated.",selectedSupport:support.Id),coordinateReference:preferences.Positions==PositionCoordinates.ReferenceSystem?SelectedReferenceSystem?.Id:null){Owner=this}.ShowDialog();return;}
        if(support.Kind==SupportKind.ConcreteWall){new WallPropertiesDialog(workspace,support,()=>Refresh("Concrete wall and elevations updated.",selectedSupport:support.Id),coordinateReference:preferences.Positions==PositionCoordinates.ReferenceSystem?SelectedReferenceSystem?.Id:null){Owner=this}.ShowDialog();return;}
        var dialog = new SupportDialog(SupportDraft.From(support),
            draft => workspace.ReplaceSupport(draft.ToSupport(support.Id)),SelectedReferenceSystem,preferences.Positions) { Owner = this };
        if (dialog.ShowDialog() == true)
            Refresh("Support updated; attached joist lengths and BOM were recalculated.", selectedSupport: support.Id);
    }

    private void DeleteSupport(object sender, RoutedEventArgs e)=>DeleteDrawingItems(SupportsGrid.SelectedItems.Cast<SupportDisplay>().Select(s=>s.Id));

    private void PlaceJoist(object sender, RoutedEventArgs e)
    {
        if (PlacementJoists.SelectedItem is not PlacementJoistDisplay selected) return;
        var joist = workspace.Project.Joists.Single(j => j.Id == selected.Id);
        var supports = workspace.Supports.Where(s => s.PlanId == joist.PlanId).ToImmutableArray();
        if (supports.Length < 2)
        {
            Status.Text = "Add at least two supports in this joist's plan before placing it.";
            return;
        }
        var draft = PlacementDraft.From(joist.Placement, supports);
        var dialog = new PlacementDialog(joist, supports, draft,
            value => workspace.PlaceJoist(joist.Id, value.ToPlacement())) { Owner = this };
        if (dialog.ShowDialog() == true)
            Refresh("Joist placement saved; reference length and BOM were updated from support geometry.",
                selectedPlacementJoist: joist.Id);
    }

    private void ClearJoistPlacement(object sender, RoutedEventArgs e)
    {
        if (PlacementJoists.SelectedItem is not PlacementJoistDisplay selected || !selected.IsPlaced) return;
        workspace.ClearJoistPlacement(selected.Id);
        Refresh("Joist placement cleared. The last derived reference length was retained.",
            selectedPlacementJoist: selected.Id);
    }

    private void PlacementPlanChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing)
        { GridPreview.CancelTransientInteraction(); GridPreview.ClearSelection(); PopulatePlacement(); ApplyPlanReference(); SynchronizeCanvas(); }
    }

    private void ZoomPlacementExtents(object sender, RoutedEventArgs e) => PlacementPreview.ZoomExtents();

    private void SupportSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (refreshing) return;
        var ids = SupportsGrid.SelectedItems.Cast<SupportDisplay>().Select(s => s.Id).ToArray();
        RestoreModelSelection(ids,(SupportsGrid.SelectedItem as SupportDisplay)?.Id);
    }

    private void PlacementSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (refreshing) return;
        var ids = PlacementJoists.SelectedItems.Cast<PlacementJoistDisplay>().Select(j => j.Id).ToArray();
        RestoreModelSelection(ids,(PlacementJoists.SelectedItem as PlacementJoistDisplay)?.Id);
    }

    private void PreviewSupportSelected(object sender, SupportSelectedEventArgs e)
    {
        if (SupportsGrid.ItemsSource is not IEnumerable<SupportDisplay> rows) return;
        refreshing = true;
        SupportsGrid.SelectedItem = rows.FirstOrDefault(r => r.Id == e.SupportId);
        PlacementJoists.SelectedItem = null;
        refreshing = false;
        PlacementPreview.SelectedSupportId = e.SupportId;
        PlacementPreview.SelectedJoistId = null;
        EditSupportButton.IsEnabled = DeleteSupportButton.IsEnabled = SupportsGrid.SelectedItem is SupportDisplay;
        PlaceJoistButton.IsEnabled = ClearPlacementButton.IsEnabled = false;
    }

    private void PreviewJoistSelected(object sender, PlacedJoistSelectedEventArgs e)
    {
        if (PlacementJoists.ItemsSource is not IEnumerable<PlacementJoistDisplay> rows) return;
        refreshing = true;
        PlacementJoists.SelectedItem = rows.FirstOrDefault(r => r.Id == e.JoistId);
        SupportsGrid.SelectedItem = null;
        refreshing = false;
        PlacementPreview.SelectedJoistId = e.JoistId;
        PlacementPreview.SelectedSupportId = null;
        var selected = PlacementJoists.SelectedItem as PlacementJoistDisplay;
        PlaceJoistButton.IsEnabled = selected is not null && SupportsGrid.Items.Count >= 2;
        ClearPlacementButton.IsEnabled = selected?.IsPlaced == true;
        EditSupportButton.IsEnabled = DeleteSupportButton.IsEnabled = false;
    }

    private void SupportDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(SupportsGrid, e.OriginalSource as DependencyObject) is DataGridRow)
            EditSupport(sender, e);
    }

    private void PlacementDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(PlacementJoists, e.OriginalSource as DependencyObject) is DataGridRow)
            PlaceJoist(sender, e);
    }

    private void AddProjectNote(object sender, RoutedEventArgs e)
    {
        var id = Guid.NewGuid();
        var dialog = new NoteDefinitionDialog(new NoteDefinitionDraft(), false,
            draft => workspace.AddNoteDefinition(draft.ToDefinition(id))) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("Project note added to the current revision library.");
    }

    private void ReviseProjectNote(object sender, RoutedEventArgs e)
    {
        if (NoteLibraryGrid.SelectedItem is not NoteDefinitionDisplay selected || !selected.IsCurrent) return;
        var original = workspace.NoteLibrary.Single(note => note.Id == selected.Id);
        var id = Guid.NewGuid();
        var draft = NoteDefinitionDraft.From(original);
        var dialog = new NoteDefinitionDialog(draft, true,
            value => workspace.ReviseNoteDefinition(original.Id, value.ToDefinition(id))) { Owner = this };
        if (dialog.ShowDialog() == true)
            Refresh($"Note {original.Code} revised. Existing assignments retained revision {original.Revision}.");
    }

    private void DeleteProjectNote(object sender, RoutedEventArgs e)
    {
        if (NoteLibraryGrid.SelectedItem is not NoteDefinitionDisplay selected) return;
        if (MessageBox.Show(this, $"Delete note {selected.Code} revision {selected.Revision}? Assigned revisions cannot be deleted.",
            "Delete note revision", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        TryAction(() =>
        {
            workspace.RemoveNoteDefinition(selected.Id);
            Refresh($"Note {selected.Code} revision {selected.Revision} deleted.");
        });
    }

    private void AssignProjectNote(object sender, RoutedEventArgs e)
    {
        if (NoteLibraryGrid.SelectedItem is not NoteDefinitionDisplay note
            || NoteJoistPicker.SelectedItem is not NoteJoistTargetDisplay joist) return;
        TryAction(() =>
        {
            workspace.AssignNote(joist.Id, note.Id);
            Refresh($"Note {note.Code} revision {note.Revision} assigned to {joist.Mark}.");
        });
    }

    private void RemoveProjectNote(object sender, RoutedEventArgs e)
    {
        if (NoteAssignmentsGrid.SelectedItem is not NoteAssignmentDisplay note
            || NoteJoistPicker.SelectedItem is not NoteJoistTargetDisplay joist) return;
        TryAction(() =>
        {
            workspace.UnassignNote(joist.Id, note.Code, note.Revision);
            Refresh($"Note {note.Code} removed from {joist.Mark}.");
        });
    }

    private void NoteLibrarySelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing) UpdateNoteButtons();
    }

    private void NoteAssignmentSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing) UpdateNoteButtons();
    }

    private void NoteJoistChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing) PopulateNoteAssignments();
    }

    private void NoteLibraryDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(NoteLibraryGrid, e.OriginalSource as DependencyObject) is DataGridRow)
            ReviseProjectNote(sender, e);
    }

    private void AddEndDetailTemplate(object sender, RoutedEventArgs e)
    {
        var id = Guid.NewGuid();
        var dialog = new EndDetailTemplateDialog(new EndDetailTemplateDraft(), false,
            draft => workspace.AddEndDetailTemplate(draft.ToTemplate(id))) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("End-detail template added to the project library.");
    }

    private void ReviseEndDetailTemplate(object sender, RoutedEventArgs e)
    {
        if (EndDetailLibraryGrid.SelectedItem is not EndDetailTemplateDisplay selected || !selected.IsCurrent) return;
        var original = workspace.EndDetailLibrary.Single(item => item.Id == selected.Id);
        var id = Guid.NewGuid();
        if(original.SmartSection is not null){new SmartSectionGallery(workspace,SelectedJoistIds(),()=>Refresh("Smart section updated."),original.Id){Owner=this}.ShowDialog();return;}
        var dialog = new EndDetailTemplateDialog(EndDetailTemplateDraft.From(original), true,
            draft => workspace.ReviseEndDetailTemplate(original.Id, draft.ToTemplate(id)),
            draft => workspace.PreviewEndRevision(original.Id,draft.ToTemplate(id)),workspace.ApplyDetailing) { Owner = this };
        if (dialog.ShowDialog() == true)
            Refresh($"End-detail {original.Name} revised. Following assignments updated; fixed assignments retain their recorded revisions.");
    }

    private void DeleteEndDetailTemplate(object sender, RoutedEventArgs e)
    {
        if (EndDetailLibraryGrid.SelectedItem is not EndDetailTemplateDisplay selected) return;
        if (MessageBox.Show(this,
            $"Delete end-detail {selected.Name} revision {selected.Revision}? Assigned revisions cannot be deleted.",
            "Delete end-detail revision", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        TryAction(() =>
        {
            workspace.RemoveEndDetailTemplate(selected.Id);
            Refresh($"End-detail {selected.Name} revision {selected.Revision} deleted.");
        });
    }

    private void AssignLeftEndDetail(object sender, RoutedEventArgs e) => AssignEndDetail(left: true);
    private void AssignRightEndDetail(object sender, RoutedEventArgs e) => AssignEndDetail(left: false);

    private void AssignEndDetail(bool left)
    {
        if (EndDetailLibraryGrid.SelectedItem is not EndDetailTemplateDisplay template
            || EndDetailJoistPicker.SelectedItem is not NoteJoistTargetDisplay joist) return;
        TryAction(() =>
        {
            workspace.AssignEndDetail(joist.Id, template.Id, left);
            Refresh($"{template.Name} revision {template.Revision} assigned to {joist.Mark} {Side(left)} end.");
        });
    }

    private void ClearLeftEndDetail(object sender, RoutedEventArgs e) => ClearEndDetail(left: true);
    private void ClearRightEndDetail(object sender, RoutedEventArgs e) => ClearEndDetail(left: false);

    private void ClearEndDetail(bool left)
    {
        if (EndDetailJoistPicker.SelectedItem is not NoteJoistTargetDisplay joist) return;
        TryAction(() =>
        {
            workspace.ClearEndDetailAssignment(joist.Id, left);
            Refresh($"Template reference cleared from {joist.Mark} {Side(left)} end; recorded values were retained.");
        });
    }

    private static string Side(bool left) => left ? "left" : "right";

    private void EndDetailLibrarySelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing) UpdateEndDetailButtons();
    }

    private void EndDetailJoistChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing) PopulateEndDetailAssignments();
    }

    private void EndDetailLibraryDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(EndDetailLibraryGrid, e.OriginalSource as DependencyObject) is DataGridRow)
            ReviseEndDetailTemplate(sender, e);
    }

    private void AddJoist(object sender, RoutedEventArgs e)
    {
        var id = Guid.NewGuid();
        var dialog = new JoistDialog(new JoistDraft(), draft => workspace.Add(draft.ToInstance(id)),catalog:workspace.Project.Catalog,project:workspace.Project) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("Joist added; BOM updated.", id);
    }

    private void EditJoist(object sender, RoutedEventArgs e)
    {
        if (GridPreview.SelectedObjectIds.Count > 1) { BulkEditSelection(sender,e); return; }
        if (Joists.SelectedItem is not JoistDisplay selected) return;
        var original = workspace.Project.Joists.Single(j => j.Id == selected.Id);
        var source=workspace.Project;
        var dialog = new JoistDialog(JoistDraft.From(original), draft =>
            workspace.ApplyDetailing(workspace.PreviewJoistProperties(source,draft.ToInstance(original.Id),draft.LeftFaceConfirmed,draft.RightFaceConfirmed)), original, workspace.Supports,workspace.Project.Catalog,workspace.Project) { Owner = this };
        if (dialog.ShowDialog() == true) Refresh("Joist updated; BOM recalculated.", original.Id);
    }

    private void DeleteJoist(object sender, RoutedEventArgs e)=>DeleteDrawingItems(Joists.SelectedItems.Cast<JoistDisplay>().Select(j=>j.Id));

    private void FilterChanged(object sender, SelectionChangedEventArgs e)
    { if (!refreshing) { GridPreview.ClearSelection(); PopulateInstances(); } }
    private void ReferenceSystemChanged(object sender, SelectionChangedEventArgs e)
    { if (!refreshing) { PopulateGrids(); SynchronizeCanvas(); } }
    private void GridSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var hasAxis = GridAxes.SelectedItem is GridAxisDisplay;
        OffsetAxisButton.IsEnabled = EditAxisButton.IsEnabled = DeleteAxisButton.IsEnabled = hasAxis;
        if (refreshing) return;
        GridPreview.SelectedAxisId = (GridAxes.SelectedItem as GridAxisDisplay)?.Id;
        if (hasAxis)
        {
            refreshing = true;
            GridDimensions.SelectedItem = null;
            refreshing = false;
            GridPreview.SelectedDimensionId = null;
            DeleteDimensionButton.IsEnabled = false;
        }
    }
    private void DimensionSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var hasDimension = GridDimensions.SelectedItem is GridDimensionDisplay;
        DeleteDimensionButton.IsEnabled = hasDimension;
        if (refreshing) return;
        GridPreview.SelectedDimensionId = (GridDimensions.SelectedItem as GridDimensionDisplay)?.Id;
        if (hasDimension)
        {
            refreshing = true;
            GridAxes.SelectedItem = null;
            refreshing = false;
            GridPreview.SelectedAxisId = null;
            OffsetAxisButton.IsEnabled = EditAxisButton.IsEnabled = DeleteAxisButton.IsEnabled = false;
        }
    }
    private void GridDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(GridAxes, e.OriginalSource as DependencyObject) is DataGridRow)
            EditAxis(sender, e);
    }
    private void SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (refreshing) return;
        var ids = Joists.SelectedItems.Cast<JoistDisplay>().Select(j => j.Id).ToArray();
        var primary = (Joists.SelectedItem as JoistDisplay)?.Id;
        if (ids.Length == 1)
        {
            var plan = workspace.Project.Joists.Single(j => j.Id == ids[0]).PlanId;
            if (PlacementPlanFilter.SelectedItem as string != plan)
            { refreshing = true; PlacementPlanFilter.SelectedItem = plan; refreshing = false; PopulatePlacement(); SynchronizeCanvas(); }
        }
        RestoreModelSelection(ids,primary);
    }
    private void JoistDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Ignore header/scrollbar double-clicks even if an old row is selected.
        if (ItemsControl.ContainerFromElement(Joists, e.OriginalSource as DependencyObject) is DataGridRow)
            EditJoist(sender, e);
    }
    private string NewRecoveryPath() => Path.Combine(recoveryDirectory,
        Guid.NewGuid().ToString("N") + ".joist-recovery.json");

    private void OfferLatestRecovery(bool interactive)
    {
        if (!Directory.Exists(recoveryDirectory))
        {
            if (interactive) Status.Text = "No autosave recovery files were found.";
            return;
        }
        var candidates = Directory.GetFiles(recoveryDirectory, "*.joist-recovery.json")
            .OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
        foreach (var path in candidates)
        {
            ProjectRecovery recovery;
            try { recovery = ProjectRecoveryStorage.Load(path); }
            catch (Exception ex) when (IsUserError(ex)) { continue; }
            var result = MessageBox.Show(this,
                $"An autosave was found for {recovery.Project.ProjectName} from "
                + $"{recovery.SavedAtUtc.ToLocalTime():g}. Recover it?\n\n"
                + "Yes: open the recovery as unsaved work.\nNo: discard this recovery.\nCancel: keep it for later.",
                "Autosave recovery", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                if (!ConfirmSave()) return;
                DeleteActiveRecovery();
                workspace = ProjectWorkspace.Recover(recovery);
                activeRecoveryPath = path;
                Refresh("Autosave recovered as unsaved work. Save the project to make it authoritative.");
            }
            else if (result == MessageBoxResult.No)
            {
                try { File.Delete(path); }
                catch (Exception ex) when (IsUserError(ex)) { ShowError(ex); }
                if (interactive) Status.Text = "Autosave recovery discarded.";
            }
            return;
        }
        if (interactive) Status.Text = "No valid autosave recovery files were found.";
    }

    private void DeleteActiveRecovery()
    {
        recoveryGeneration++;recoveredSnapshot=null;
        try { if (File.Exists(activeRecoveryPath)) File.Delete(activeRecoveryPath); }
        catch (Exception ex) when (IsUserError(ex))
        {
            Status.Text = "Could not remove an old autosave recovery: " + ex.Message;
        }
    }

    private void WindowKeyDown(object sender, KeyEventArgs e)
    {
        if (HandleFunctionKey(e)) return;
        var textEditing=false;
        for(var focused=Keyboard.FocusedElement as DependencyObject;focused is not null;
            focused=focused is System.Windows.Media.Visual?System.Windows.Media.VisualTreeHelper.GetParent(focused):LogicalTreeHelper.GetParent(focused))
            if(focused is System.Windows.Controls.Primitives.TextBoxBase or ComboBox or ComboBoxItem){textEditing=true;break;}
        if(sender==this && e.Key==Key.Escape && Keyboard.Modifiers==ModifierKeys.None)
        {SelectViewportTool(sender,e);e.Handled=true;return;}
        if(sender==this && !textEditing && e.Key==Key.Tab && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
        {e.Handled=GridPreview.CycleNearbySelection(Keyboard.Modifiers==ModifierKeys.Shift);return;}
        if (Keyboard.Modifiers == ModifierKeys.None && !textEditing && sender == this)
        {
            switch (e.Key)
            {
                case Key.O: OffsetSelectedItem(sender,e); break;
                case Key.M: StartQuickMove(sender,e); break;
                case Key.P: PanViewportTool(sender,e); break;
                case Key.Z: GridPreview.ZoomExtents(); break;
                case Key.J: StartJoistRunPlacement(sender,e); break;
                case Key.B: StartBridging(sender,e); break;
                case Key.C: CopySelectedJoists(sender,e); break;
                case Key.D: DimensionViewportTool(sender,e); break;
                case Key.T: StartQuickTrim(sender,e); break;
                case Key.E: StartQuickExtend(sender,e); break;
                case Key.Enter: if(!(GridPreview.TryCompleteDeckDirection() || GridPreview.TryCompleteArcRadius() || GridPreview.TryFinishLeaderPath() || GridPreview.TryShapeCurvedWall()))EditCanvasSelection(sender,e); break;
                case Key.Delete: DeleteCanvasSelection(sender,e); break;
                case Key.Escape: SelectViewportTool(sender,e); break;
                default: return;
            }
            e.Handled = true; return;
        }
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        if (textEditing && e.Key is Key.Z or Key.Y) return;
        switch (e.Key)
        {
            case Key.A: if (!textEditing && sender==this) SelectAllDrawingItems(sender,e); else return; break;
            case Key.X: if (!textEditing && sender==this) CutDrawingItems(sender,e); else return; break;
            case Key.C: if (!textEditing && sender==this) CopyDrawingItem(sender,e); else return; break;
            case Key.V: if (!textEditing && sender==this) PasteDrawingItem(sender,e); else return; break;
            case Key.N: NewProject(sender, e); break;
            case Key.O: OpenProject(sender, e); break;
            case Key.S: _=SaveProjectAsync(false); break;
            case Key.I: EditProjectInformation(sender, e); break;
            case Key.E: if (!textEditing) BulkEditSelection(sender,e); else return; break;
            case Key.K: OpenCommandSearch(sender,e); break;
            case Key.Z: Undo(sender, e); break;
            case Key.Y: Redo(sender, e); break;
            default: return;
        }
        e.Handled = true;
    }

    private void TryAction(Action action)
    {
        try { action(); }
        catch (Exception ex) when (IsUserError(ex)) { ShowError(ex); }
    }
    internal static bool IsUserError(Exception ex) => ex is ArgumentException or FormatException or InvalidOperationException or KeyNotFoundException
        or NotSupportedException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException or OverflowException;
    private void ShowError(Exception ex)
    {
        var message=ex is System.Text.Json.JsonException
            ? "This file is incomplete or is not a valid project file. Open another copy, or use File → Recover autosave to restore your work."
            : ex.Message;
        if(ex is System.Text.Json.JsonException)App.LogNonFatal("Project file could not be read.",ex);
        MessageBox.Show(this,message,"Could not complete action",MessageBoxButton.OK,MessageBoxImage.Warning);
    }
}

public sealed class GridAxisDisplay(ReferenceSystem system, GridAxis axis)
{
    public Guid Id => axis.Id;
    public string Name => axis.Name;
    public string Family => axis.Family.ToString();
    public string Coordinate => axis.Coordinate.ToArchitecturalExact();
    public string Spacing => GridOperations.SpacingFromPrevious(system, axis)?.ToArchitecturalExact() ?? "—";
    public string Running => GridOperations.RunningCoordinate(system, axis).ToArchitecturalExact();
    public string Start => axis.Start.ToArchitecturalExact();
    public string End => axis.End.ToArchitecturalExact();
    public string Length => (axis.End - axis.Start).ToArchitecturalExact();
    public string Bubbles => axis.Bubbles.ToString();
    public string State => axis.State.ToString();
}

public sealed class GridDimensionDisplay(ReferenceSystem system, GridDimension dimension)
{
    private GridAxis First => system.Axes.Single(a => a.Id == dimension.FirstAxisId);
    private GridAxis Second => system.Axes.Single(a => a.Id == dimension.SecondAxisId);
    public Guid Id => dimension.Id;
    public string Between => $"{First.Name} – {Second.Name}";
    public string Measurement => GridDimensionOperations.Measure(system, dimension).ToArchitecturalExact();
    public string LineCoordinate => dimension.LineCoordinate.ToArchitecturalExact();
    public string LabelOffset => dimension.LabelOffset.ToArchitecturalExact();
}

public sealed class SupportDisplay(SupportElement support)
{
    public Guid Id => support.Id;
    public string Name => support.Name;
    public string Kind => support.Kind.ToString();
    public string Geometry => support.Kind == SupportKind.Column
        ? $"({support.Start.X.ToArchitecturalExact()}, {support.Start.Y.ToArchitecturalExact()}) · {support.RotationDegrees:0.##}°"
        : $"({support.Start.X.ToArchitecturalExact()}, {support.Start.Y.ToArchitecturalExact()}) → "
            + $"({support.End.X.ToArchitecturalExact()}, {support.End.Y.ToArchitecturalExact()})";
    public string Section => support.Section ?? (support.Thickness is null ? "—" : support.Thickness.Value.ToArchitecturalExact());
    public string Division => support.DivisionId;
}

public sealed class PlacementJoistDisplay(JoistInstance joist, ImmutableArray<SupportElement> supports)
{
    public Guid Id => joist.Id;
    public string Mark => joist.PieceMark;
    public string Designation => joist.Definition.Designation;
    public bool IsPlaced => joist.Placement is not null;
    public string Reference => joist.Definition.ReferenceLength.ToArchitecturalExact();
    public string Attachment
    {
        get
        {
            if (joist.Placement is null) return "Not placed";
            var start = supports.Single(s => s.Id == joist.Placement.Start.SupportId);
            var end = supports.Single(s => s.Id == joist.Placement.End.SupportId);
            return $"{start.Name} @{Position(joist.Placement.Start)} → "
                + $"{end.Name} @{Position(joist.Placement.End)}";
        }
    }

    private static string Position(SupportAttachment value) =>
        (value.DistanceFromStart?.ToArchitecturalExact() ?? (value.Position * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%")
        + (value.NormalOffset==Length.Zero?"":$" (normal {value.NormalOffset.ToArchitecturalExact()})");
}

public sealed class NoteDefinitionDisplay(NoteDefinition note)
{
    public Guid Id => note.Id;
    public string Code => note.Code;
    public string Description => note.Description;
    public string Type => note.Type.ToString();
    public string Revision => note.Revision;
    public string State => note.IsCurrent ? "Current" : "Historical";
    public bool IsCurrent => note.IsCurrent;
    public bool CanAssignToJoist => note.IsCurrent && note.CanAssignToJoist;
}

public sealed class NoteJoistTargetDisplay(JoistInstance joist)
{
    public Guid Id => joist.Id;
    public string Mark => joist.PieceMark;
    public string Label => $"{joist.PieceMark} · {joist.PlanId} · {joist.Definition.Designation} · {joist.Id.ToString("N")[..8]}";
}

public sealed class NoteAssignmentDisplay(PieceNote assignment, ImmutableArray<NoteDefinition> library)
{
    private NoteDefinition? Definition => library.FirstOrDefault(note =>
        string.Equals(note.Code, assignment.Code, StringComparison.OrdinalIgnoreCase)
        && note.Revision == assignment.ContentRevision);
    public string Code => assignment.Code;
    public string Revision => assignment.ContentRevision;
    public string Status => NoteLibraryOperations.Status(assignment, library).ToString();
    public string Description => Definition?.Description ?? "Definition not present in this project library";
}

public sealed class EndDetailTemplateDisplay(EndDetailTemplate template)
{
    public Guid Id => template.Id;
    public string Name => template.Name;
    public string Description => template.Description;
    public string Revision => template.Revision;
    public string TopExtension => template.Detail.TopExtension.ToArchitecturalExact();
    public string SeatType => template.Detail.SeatType ?? "—";
    public string State => template.IsCurrent ? "Current" : "Historical";
    public bool IsCurrent => template.IsCurrent;
}

public sealed class EndDetailAssignmentDisplay
{
    public required string Side { get; init; }
    public required string Template { get; init; }
    public required string Revision { get; init; }
    public required string Status { get; init; }
    public required string TopExtension { get; init; }

    public static EndDetailAssignmentDisplay[] For(
        JoistInstance joist, ImmutableArray<EndDetailTemplate> library) =>
    [
        Create("Left", joist.Definition.Left, joist.Definition.LeftTemplate, library),
        Create("Right", joist.Definition.Right, joist.Definition.RightTemplate, library)
    ];

    private static EndDetailAssignmentDisplay Create(string side, EndDetail detail,
        EndDetailTemplateReference? reference, ImmutableArray<EndDetailTemplate> library) => new()
    {
        Side = side,
        Template = reference?.Name ?? "Manual values",
        Revision = reference?.Revision ?? "—",
        Status = EndDetailLibraryOperations.Status(detail, reference, library).ToString(),
        TopExtension = detail.TopExtension.ToArchitecturalExact()
    };
}

public sealed class JoistDisplay(JoistInstance item, bool needsRemark = false)
{
    public Guid Id => item.Id;
    public string MarkStatus => needsRemark ? "Re-mark needed" : item.AutomaticMark is null ? "Manual" : "Current";
    public string Mark => item.PieceMark;
    public string Plan => item.PlanId;
    public string Sequence => item.SequenceId;
    public string Designation => item.Definition.Designation;
    public string Reference => item.Definition.ReferenceLength.ToArchitecturalExact();
    public string Left => item.Definition.Left.TopExtension.ToArchitecturalExact();
    public string Right => item.Definition.Right.TopExtension.ToArchitecturalExact();
    public string Overall => item.Definition.HorizontalOverallLength.ToArchitecturalExact();
    public string Notes => string.Join(", ", item.Definition.Notes.Select(n => n.Code));
}

public sealed class BomDisplay(BomRow item)
{
    public string MarkStatus => item.HasIssuedConflict ? "Issued mark conflict" : item.HasMarkConflict ? "Conflicting properties" : item.HasStaleMark ? "Re-mark needed" : item.HasTemporaryMark ? "Temporary mark" : "Consistent";
    public string Mark => item.PieceMark;
    public int Quantity => item.Quantity;
    public string Designation => ApprovedDesignations.Normalize(item.Definition.Designation);
    public string Slope => ReferenceJoistList.Values(new(1,"Display",[]),item,false)[2];
    public string Reference => item.Definition.ReferenceLength.ToArchitecturalExact();
    public string Left => item.Definition.Left.TopExtension.ToArchitecturalExact();
    public string Right => item.Definition.Right.TopExtension.ToArchitecturalExact();
    private static string L(Length? value)=>value?.ToArchitecturalExact()??"----";
    public string LeftType=>item.Definition.Left.SeatType??"----";
    public string RightType=>item.Definition.Right.SeatType??"----";
    public string LeftClearance=>L(item.Definition.Left.Clearance);
    public string RightClearance=>L(item.Definition.Right.Clearance);
    public string LeftDepth=>L(item.Definition.Left.BearingDepth);
    public string RightDepth=>L(item.Definition.Right.BearingDepth);
    public string LeftHole=>L(item.Definition.Left.SeatHole);
    public string RightHole=>L(item.Definition.Right.SeatHole);
    public string LeftBottom=>L(item.Definition.Left.BottomChordExtension);
    public string RightBottom=>L(item.Definition.Right.BottomChordExtension);
    public string Overall => item.Definition.HorizontalOverallLength.ToArchitecturalExact();
    public string Notes => string.Join(", ", item.Definition.Notes.Select(n => n.Code=="DT"?"DT":"("+n.Code+")"));
}

