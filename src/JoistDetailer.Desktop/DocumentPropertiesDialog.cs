using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class DocumentPropertiesDialog : Window
{
    public DocumentPropertiesDialog(ProjectWorkspace workspace,string version)
    {
        Title="Document properties";Width=690;Height=550;MaxHeight=SystemParameters.WorkArea.Height-40;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        var root=new StackPanel {Margin=new Thickness(12)};Content=new ScrollViewer {Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        void Field(string label,string value){root.Children.Add(new TextBlock {Text=label,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,4,0,0)});root.Children.Add(new TextBox {Text=value,IsReadOnly=true,BorderThickness=new Thickness(0),Background=Brushes.Transparent,TextWrapping=TextWrapping.Wrap});}
        Field("File name:",workspace.FilePath is {} p?Path.GetFileName(p):"Not saved");Field("Location:",workspace.FilePath is {} path?Path.GetDirectoryName(path)??"":"Not saved");
        Field("Creation version:",workspace.Project.DocumentHistory?.CreatedApplicationVersion??"Unknown — not recorded when this project was created");
        Field("Last saved version:",workspace.Project.DocumentHistory?.LastSavedApplicationVersion??(workspace.FilePath is null?"Not yet saved by a recorded application version":"Unknown — not recorded by the previous save"));Field("Current application / project schema:",version+" / "+workspace.Project.SchemaVersion);
        if(workspace.FilePath is {} saved && File.Exists(saved))Field("File modified (UTC):",File.GetLastWriteTimeUtc(saved).ToString("u")+(workspace.IsDirty?" · unsaved changes in this session":""));
        var message=new TextBox {AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MinHeight=100,MaxLength=20000};root.Children.Add(new GroupBox {Header="Trace message — insert your comments here",Content=message,Margin=new Thickness(0,10,0,4)});
        root.Children.Add(new TextBlock {Text="Export or copy a local diagnostic trace, or open a draft in your email application. The trace contains object counts, schema and your message; review it before sending. The project is not attached.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray});
        var recipient=new TextBox {MaxLength=254};root.Children.Add(new TextBlock {Text="Send Trace Email To (optional; your chosen recipient)",Margin=new Thickness(0,6,0,0)});root.Children.Add(recipient);
        var status=new TextBlock {Foreground=Brushes.Firebrick,TextWrapping=TextWrapping.Wrap};root.Children.Add(status);var buttons=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};root.Children.Add(buttons);
        var copy=new Button {Content="Copy trace",MinWidth=100};copy.Click+=(_,_)=>{try {Clipboard.SetText(ProjectDocumentTrace.Create(workspace.Project,version,message.Text));status.Text="Trace copied.";}catch(Exception ex)when(MainWindow.IsUserError(ex)){status.Text=ex.Message;}};buttons.Children.Add(copy);
        var compose=new Button {Content="Compose email…",MinWidth=110};compose.Click+=(_,_)=>{try{var uri=ProjectDocumentTrace.EmailUri(workspace.Project,version,message.Text,recipient.Text);Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});status.Text="Draft requested in your email application. Review the recipient and contents there before sending.";}catch(Exception ex)when(MainWindow.IsUserError(ex)||ex is System.ComponentModel.Win32Exception){status.Text="Could not open your email application. Copy or export the trace instead. "+ex.Message;}};buttons.Children.Add(compose);
        var export=new Button {Content="Export trace…",MinWidth=100};export.Click+=(_,_)=>{try {var save=new SaveFileDialog {Filter="Text trace (*.txt)|*.txt",FileName="Joist-Detailer-trace.txt"};if(save.ShowDialog(this)!=true)return;File.WriteAllText(save.FileName,ProjectDocumentTrace.Create(workspace.Project,version,message.Text));status.Text="Trace saved.";}catch(Exception ex)when(MainWindow.IsUserError(ex)){status.Text=ex.Message;}};buttons.Children.Add(export);buttons.Children.Add(new Button {Content="OK",IsCancel=true,MinWidth=75});
    }
}
