using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
namespace JoistDetailer.Setup;

public static class PackageInstaller
{
    public static string SafePath(string root,string relative)
    {
        if(string.IsNullOrWhiteSpace(relative) || relative.Contains('\\') || relative.Split('/').Any(p=>p is "" or "." or ".." || p.EndsWith('.') || p.EndsWith(' ') || p.Any(c=>c<32 || "<>:\"|?*".Contains(c))))throw new InvalidDataException("Invalid package path.");
        var devices=new HashSet<string>(new[]{"CON","PRN","AUX","NUL"}.Concat(Enumerable.Range(1,9).SelectMany(i=>new[]{"COM"+i,"LPT"+i})),StringComparer.OrdinalIgnoreCase);
        if(relative.Split('/').Any(p=>devices.Contains(p.Split('.')[0])))throw new InvalidDataException("Package contains a Windows device name.");
        root=Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))+Path.DirectorySeparatorChar;var full=Path.GetFullPath(Path.Combine(root,relative));
        if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Package path escapes its installation folder.");return full;
    }
    public static string Install(Stream payload,string programsFolder,string version)
    {
        using var archive=new ZipArchive(payload,ZipArchiveMode.Read,true);
        var manifest=archive.GetEntry("package-manifest.json")??throw new InvalidDataException("Package manifest is missing.");
        using var input=manifest.Open();using var document=JsonDocument.Parse(input);var root=document.RootElement;
        if(root.GetProperty("version").GetString()!=version || root.GetProperty("platform").GetString()!="win-x64")throw new InvalidDataException("Wrong package version or platform.");
        var files=root.GetProperty("files").EnumerateArray().ToArray();var paths=files.Select(f=>f.GetProperty("path").GetString()!).ToArray();
        if(paths.Length==0 || paths.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=paths.Length || !paths.Contains("JoistDetailer.exe"))throw new InvalidDataException("Invalid package file list.");
        var zipNames=archive.Entries.Select(e=>e.FullName).ToArray();
        if(zipNames.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=zipNames.Length || zipNames.Length!=paths.Length+1 || zipNames.Any(n=>n!="package-manifest.json" && !paths.Contains(n,StringComparer.Ordinal)))throw new InvalidDataException("Package files do not match the manifest.");
        if(archive.Entries.Sum(e=>e.Length)>2_000_000_000L)throw new InvalidDataException("Package exceeds the installation size limit.");
        var parent=Path.Combine(programsFolder,"JoistDetailer");var destination=SafePath(parent,version);var stage=Path.Combine(parent,".install-"+Guid.NewGuid().ToString("N"));
        foreach(var path in paths)_=SafePath(stage,path);
        if(Directory.Exists(destination))
        {
            Verify(destination,files);return Path.Combine(destination,"JoistDetailer.exe");
        }
        Directory.CreateDirectory(stage);
        try
        {
            foreach(var entry in archive.Entries)
            {
                if(((entry.ExternalAttributes>>16)&0xf000)==0xa000)throw new InvalidDataException("Package symbolic links are not allowed.");
                var path=SafePath(stage,entry.FullName);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var source=entry.Open();using var target=new FileStream(path,FileMode.CreateNew,FileAccess.Write);source.CopyTo(target);
            }
            Verify(stage,files);Directory.Move(stage,destination);return Path.Combine(destination,"JoistDetailer.exe");
        }
        finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
    }
    private static void Verify(string folder,JsonElement[] files)
    {
        foreach(var file in files)
        {
            var path=SafePath(folder,file.GetProperty("path").GetString()!);
            if(!File.Exists(path) || new FileInfo(path).Length!=file.GetProperty("bytes").GetInt64())throw new InvalidDataException("Installed files differ from this package. Install a new version or move the existing version folder first.");
            using var stream=File.OpenRead(path);var hash=Convert.ToHexString(SHA256.HashData(stream));
            if(!hash.Equals(file.GetProperty("sha256").GetString(),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Package file verification failed: "+file.GetProperty("path").GetString());
        }
    }
}
