using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;
namespace JoistDetailer.Setup;
internal static class Program
{
    private const string Version="0.42.0";
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]private static extern int MessageBox(nint owner,string text,string caption,uint type);
    [STAThread]private static void Main()
    {
        try
        {
            if(MessageBox(0,"Install Joist Detailer "+Version+" for this Windows account?\n\nThe runtime is included. Your projects and older versions are preserved. Desktop and Start menu shortcuts will be created.","Joist Detailer Setup",0x24)!=6)return;
            using var payload=Assembly.GetExecutingAssembly().GetManifestResourceStream("Payload.zip")??throw new InvalidDataException("The application payload is missing.");
            var exe=PackageInstaller.Install(payload,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs"),Version);
            var folder=Path.GetDirectoryName(exe)!;var startMenu=Environment.GetFolderPath(Environment.SpecialFolder.Programs);var desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            Shortcut(Path.Combine(startMenu,"Joist Detailer.lnk"),exe);Shortcut(Path.Combine(desktop,"Joist Detailer.lnk"),exe);
            File.WriteAllText(Path.Combine(folder,"Uninstall.ps1"),Uninstaller);
            using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\JoistDetailer-"+Version))
            {key.SetValue("DisplayName","Joist Detailer "+Version);key.SetValue("DisplayVersion",Version);key.SetValue("InstallLocation",folder);key.SetValue("DisplayIcon",exe);key.SetValue("UninstallString","powershell.exe -NoProfile -ExecutionPolicy Bypass -File \""+Path.Combine(folder,"Uninstall.ps1")+"\"");key.SetValue("NoModify",1);key.SetValue("NoRepair",1);}
            if(MessageBox(0,"Installed successfully.\n\nLaunch Joist Detailer now?","Joist Detailer Setup",0x24)==6)Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,WorkingDirectory=folder});
        }
        catch(Exception ex){MessageBox(0,ex.Message,"Joist Detailer Setup",0x10);}
    }
    private static void Shortcut(string path,string exe)
    {
        var type=Type.GetTypeFromProgID("WScript.Shell")??throw new InvalidOperationException("Windows shortcut service is unavailable.");
        dynamic shell=Activator.CreateInstance(type)!;dynamic link=shell.CreateShortcut(path);link.TargetPath=exe;link.WorkingDirectory=Path.GetDirectoryName(exe);link.Description="Joist Detailer";link.Save();Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);
    }
    private const string Uninstaller="""
Add-Type -AssemblyName PresentationFramework
if ([System.Windows.MessageBox]::Show('Remove this version of Joist Detailer? Projects and changed files will be kept.','Uninstall','YesNo') -ne 'Yes') { exit }
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$manifest = Get-Content -LiteralPath (Join-Path $root 'package-manifest.json') -Raw | ConvertFrom-Json
$targetExe = Join-Path $root 'JoistDetailer.exe'
Get-Process JoistDetailer -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $targetExe } | ForEach-Object { throw 'Close Joist Detailer before uninstalling.' }
$shell = New-Object -ComObject WScript.Shell
foreach ($place in @([Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('DesktopDirectory'))) {
  $shortcut = Join-Path $place 'Joist Detailer.lnk'
  if ((Test-Path -LiteralPath $shortcut) -and $shell.CreateShortcut($shortcut).TargetPath -eq $targetExe) { Remove-Item -LiteralPath $shortcut }
}
foreach ($file in $manifest.files) {
  $path = [IO.Path]::GetFullPath((Join-Path $root $file.path))
  if (-not $path.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid uninstall path.' }
  if ((Test-Path -LiteralPath $path -PathType Leaf) -and (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -eq $file.sha256) { Remove-Item -LiteralPath $path }
}
Remove-Item -LiteralPath ('HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\JoistDetailer-' + $manifest.version) -ErrorAction SilentlyContinue
Remove-Item -LiteralPath (Join-Path $root 'package-manifest.json')
Remove-Item -LiteralPath $PSCommandPath
Get-ChildItem -LiteralPath $root -Directory -Recurse | Sort-Object FullName -Descending | Where-Object { @(Get-ChildItem -LiteralPath $_.FullName -Force).Count -eq 0 } | Remove-Item
if (@(Get-ChildItem -LiteralPath $root -Force).Count -eq 0) { Remove-Item -LiteralPath $root }
[System.Windows.MessageBox]::Show('This version was removed. Any projects or modified files were kept.','Joist Detailer')
""";
}
