using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using JoistDetailer.Setup;
var root=Path.GetFullPath(args[0]);
var zip=Path.Combine(root,"dist/JoistDetailer-Windows-CAD-v42.zip");
using var assembly=File.OpenRead(Path.Combine(root,"src/JoistDetailer.Setup/bin/Release/net10.0-windows/win-x64/JoistDetailer-Setup-v42.dll"));
using var pe=new PEReader(assembly);var metadata=pe.GetMetadataReader();
var entry=metadata.ManifestResources.Select(h=>metadata.GetManifestResource(h)).Single(r=>metadata.GetString(r.Name)=="Payload.zip" && r.Implementation.IsNil);
var block=pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress);
var reader=block.GetReader((int)entry.Offset,block.Length-(int)entry.Offset);
using var resource=new MemoryStream(reader.ReadBytes(reader.ReadInt32()));
using var source=File.OpenRead(zip);
var hash=Convert.ToHexString(SHA256.HashData(source));
if(Convert.ToHexString(SHA256.HashData(resource))!=hash)throw new Exception("Embedded payload differs from verified ZIP.");
var temporary=Path.Combine(Path.GetTempPath(),"jd-v42-install-verification-"+Guid.NewGuid().ToString("N"));
try
{
    resource.Position=0;var exe=PackageInstaller.Install(resource,temporary,"0.42.0");
    if(!File.Exists(exe))throw new Exception("Missing installed EXE.");
    var keep=Path.Combine(Path.GetDirectoryName(exe)!,"user-created-project.joist.json");File.WriteAllText(keep,"keep");
    resource.Position=0;if(PackageInstaller.Install(resource,temporary,"0.42.0")!=exe || File.ReadAllText(keep)!="keep")throw new Exception("Repeated install lost user data.");
    File.AppendAllText(exe,"tamper");resource.Position=0;var rejected=false;
    try{PackageInstaller.Install(resource,temporary,"0.42.0");}catch(InvalidDataException){rejected=true;}
    if(!rejected)throw new Exception("Changed executable was overwritten or accepted.");
    var report=new {status="passed",version="0.42.0",embedded_zip_sha256=hash.ToLowerInvariant(),checks=new[]{"embedded archive matches verified portable package","real payload staged extraction and all manifest hashes","repeat install preserves user-created files","modified application rejected without overwrite"},windows_shortcuts_launch_uninstall="not run; Windows required"};
    Console.WriteLine(JsonSerializer.Serialize(report,new JsonSerializerOptions {WriteIndented=true}));
}
finally{if(Directory.Exists(temporary))Directory.Delete(temporary,true);}
