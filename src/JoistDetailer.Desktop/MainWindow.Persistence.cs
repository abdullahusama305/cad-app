using System.IO;
using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using Microsoft.Win32;
namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private Task<bool>? projectSaveTask;
    private Task? recoveryWriteTask;
    private bool loadingProject,recoveryWriting,closeApproved,closingFlow;
    private ProjectSnapshot? recoveredSnapshot;
    private int recoveryGeneration;

    private async Task<bool> SaveProjectAsync(bool saveAs)
    {
        while(projectSaveTask is {IsCompleted:false} pending)
        {
            if(!await pending)return false;
            if(!saveAs)return true;
        }
        projectSaveTask=SaveCapturedProjectAsync(saveAs);
        return await projectSaveTask;
    }
    private async Task<bool> SaveCapturedProjectAsync(bool saveAs)
    {
        var owner=workspace;var path=saveAs?null:owner.FilePath;
        if(path is null)
        {
            var dialog=new SaveFileDialog{Filter=FileFilter,DefaultExt=".joist.json",FileName=owner.Project.ProjectName+".joist.json",AddExtension=true};
            if(dialog.ShowDialog(this)!=true)return false;
            path=dialog.FileName;
        }
        ProjectSaveOperation? operation=null;
        try
        {
            operation=owner.BeginSave(path,ApplicationVersion);Status.Text="Saving project…";
            await Task.Run(operation.Write);
            owner.CompleteSave(operation);
            if(ReferenceEquals(workspace,owner))
            {
                RememberProject(path);
                if(!owner.IsDirty){DeleteActiveRecovery();activeRecoveryPath=NewRecoveryPath();}
                Title=(owner.IsDirty?"* ":"")+owner.Project.ProjectName+" — Joist Detailer";
                Status.Text=owner.IsDirty?"Saved. Changes made during the save are still unsaved.":"Project saved.";
            }
            return true;
        }
        catch(Exception ex)when(IsUserError(ex))
        {if(operation is not null)owner.AbandonSave(operation);ShowError(ex);return false;}
    }
    private async Task OpenProjectPathAsync(string path)
    {
        if(loadingProject){Status.Text="A project is already opening.";return;}
        if(projectSaveTask is {IsCompleted:false} && !await projectSaveTask)return;
        if(!ConfirmSave())return;
        var owner=workspace;var source=owner.Project;
        loadingProject=true;Status.Text="Opening project…";
        try
        {
            var candidate=await Task.Run(()=>ProjectWorkspace.Open(path));
            if(!ReferenceEquals(workspace,owner)){Status.Text="Open canceled because the active project changed.";return;}
            if(!ReferenceEquals(source,owner.Project) && !ConfirmSave())return;
            AdoptWorkspace(candidate);RememberProject(path);Refresh("Project opened. All saved properties were retained.");
        }
        catch(Exception ex)when(IsUserError(ex)){ShowError(ex);}
        finally{loadingProject=false;}
    }
    private async void WriteRecoveryIfNeeded()
    {
        if(recoveryWriting)return;
        if(!preferences.AutoSaveEnabled || !workspace.IsDirty){DeleteActiveRecovery();return;}
        var owner=workspace;var source=owner.Project;
        if(ReferenceEquals(source,recoveredSnapshot))return;
        // Recovery is a quiet background checkpoint. Explicit Save remains authoritative.
        var path=activeRecoveryPath;var generation=recoveryGeneration;
        var checkpoint=new ProjectRecovery(ProjectRecovery.CurrentSchemaVersion,DateTimeOffset.UtcNow,owner.FilePath,source);
        recoveryWriting=true;
        try
        {
            recoveryWriteTask=Task.Run(()=>ProjectRecoveryStorage.Save(path,checkpoint));
            await recoveryWriteTask;
            if(generation!=recoveryGeneration || !ReferenceEquals(owner,workspace) || !preferences.AutoSaveEnabled || !workspace.IsDirty)
            {if(File.Exists(path))File.Delete(path);}
            else recoveredSnapshot=source;
        }
        catch(Exception ex)when(IsUserError(ex))
        {App.LogNonFatal("Autosave recovery could not be written.",ex);if(ReferenceEquals(owner,workspace))Status.Text="Recovery could not be saved: "+ex.Message;}
        finally{recoveryWriting=false;}
    }
    private async void OnClosing(object? sender,System.ComponentModel.CancelEventArgs e)
    {
        if(closeApproved){recoveryTimer.Stop();DeleteActiveRecovery();return;}
        e.Cancel=true;if(closingFlow)return;closingFlow=true;
        try
        {
            if(projectSaveTask is {IsCompleted:false} && !await projectSaveTask)return;
            if(workspace.IsDirty)
            {
                var answer=MessageBox.Show(this,"Save changes to the current project?","Unsaved changes",MessageBoxButton.YesNoCancel,MessageBoxImage.Question);
                if(answer==MessageBoxResult.Cancel)return;
                if(answer==MessageBoxResult.Yes && (!await SaveProjectAsync(false) || workspace.IsDirty))return;
            }
            IsEnabled=false;recoveryTimer.Stop();
            // Finish any in-flight checkpoint before deleting recovery on a deliberate
            // close, so an old worker cannot recreate a discarded recovery file later.
            if(recoveryWriteTask is {IsCompleted:false} pendingRecovery)
            {try{await pendingRecovery;}catch(Exception ex)when(IsUserError(ex)){/* The recovery writer reports its own error. */}}
            closeApproved=true;
            // Closing can run synchronously when nothing needed saving. Re-enter only
            // after WPF has finished this canceled Closing notification.
            _=Dispatcher.BeginInvoke(new Action(Close));
        }
        finally{closingFlow=false;}
    }
}
