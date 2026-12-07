using System.IO;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private DwgFileVersion PreferredDwgVersion=>preferences.CadVersion==PreferredCadVersion.AutoCad2018?DwgFileVersion.AutoCad2018:DwgFileVersion.AutoCad2013;
    private void PopulateRecentProjects()
    {
        RecentProjectsMenu.Items.Clear();
        if(preferences.RecentProjects.IsEmpty){RecentProjectsMenu.Items.Add(new MenuItem{Header="No recent projects",IsEnabled=false});return;}
        foreach(var (path,index) in preferences.RecentProjects.Select((p,i)=>(p,i+1)))
        {
            var item=new MenuItem {Header="_"+index+" "+Path.GetFileName(path).Replace("_","__"),ToolTip=path,Tag=path};item.Click+=OpenRecentProject;RecentProjectsMenu.Items.Add(item);
        }
        RecentProjectsMenu.Items.Add(new Separator());var clear=new MenuItem{Header="Clear recent list"};clear.Click+=(_,_)=>SaveRecentPreferences(preferences with {RecentProjects=[]});RecentProjectsMenu.Items.Add(clear);
    }
    private void SaveRecentPreferences(ApplicationPreferences next)
    {
        // Failure to save convenience history must never misreport a successful project save as failed.
        preferences=next;PopulateRecentProjects();
        try{ApplicationPreferencesStorage.Save(preferencesPath,preferences);}
        catch(Exception ex)when(IsUserError(ex)){App.LogNonFatal("Recent project history could not be persisted; project data is unaffected.",ex);}
    }
    private void RememberProject(string path)=>SaveRecentPreferences(RecentProjectHistory.Remember(preferences,path));
    private async void OpenRecentProject(object sender,RoutedEventArgs e)
    {
        if(sender is not MenuItem {Tag:string path})return;
        if(!File.Exists(path))
        {
            if(MessageBox.Show(this,"This project is not currently accessible:\n"+path+"\n\nRemove it from the recent list?","Recent project",MessageBoxButton.YesNo,MessageBoxImage.Information)==MessageBoxResult.Yes)SaveRecentPreferences(RecentProjectHistory.Remove(preferences,path));
            return;
        }
        await OpenProjectPathAsync(path);
    }
}
