#!/usr/bin/env python3
"""Package V28 after source build, native DWG verification and Windows publish."""
import hashlib,json,re,shutil,struct,zipfile
from pathlib import Path
folder=Path('dist/windows-cad-preview-v28');logs=Path('outputs/v28-verification');samples=Path('outputs/dwg-v28')
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
build=(logs/'release-build.log').read_text();assert 'Build succeeded.' in build and '0 Error(s)' in build
assert all('third-party/acadsharp-patched/' in line for line in build.splitlines() if ': warning ' in line)
tests=re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text());assert tests and tests[1]=='508' and tests[2]=='0'
publish=(logs/'windows-publish.log').read_text();assert ': error ' not in publish.lower() and 'windows-cad-preview-v28' in publish
assert all('third-party/acadsharp-patched/' in line for line in publish.splitlines() if ': warning ' in line)
assert '<Version>0.28.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()
for dll in ('JoistDetailer.dll','JoistDetailer.Core.dll','JoistDetailer.Workspace.dll','JoistDetailer.Export.dll','ACadSharp.dll'):
    assert sha(folder/dll)==sha(Path('src/JoistDetailer.Desktop/bin/Release/net10.0-windows/win-x64')/dll)
for name,source in [('additional-pages-demo.joist.json',samples/'additional-pages-demo.joist.json'),('combined-marking-demo.joist.json',samples/'baseline-v27/combined-before.joist.json'),('synthetic-title-block.dwg',samples/'synthetic-title-block.dwg')]:
    assert sha(folder/'Samples'/name)==sha(source)
exe=(folder/'JoistDetailer.exe').read_bytes();pe=struct.unpack_from('<I',exe,0x3c)[0]
assert exe[pe:pe+4]==b'PE\0\0' and struct.unpack_from('<H',exe,pe+4)[0]==0x8664
assert struct.unpack_from('<I',exe,pe+24+112+4*8+4)[0]==0
runtime=json.loads((folder/'JoistDetailer.runtimeconfig.json').read_text());assert {f['name'] for f in runtime['runtimeOptions']['includedFrameworks']}=={'Microsoft.NETCore.App','Microsoft.WindowsDesktop.App'}
assert all((folder/n).exists() for n in ('coreclr.dll','hostfxr.dll','PresentationFramework.dll'))
page=json.loads((logs/'page-check.json').read_text());baseline=json.loads((logs/'transfer-check.json').read_text())
assert page['status']=='passed' and len(page['samples'])==12
assert baseline['status']=='passed' and len(baseline['samples'])==6 and len(baseline['workbooks'])==1
independent=[]
for sub in ('AutoCad2013','AutoCad2018','AutoCad2013-ReferencesOnly','AutoCad2018-ReferencesOnly','baseline-v27','baseline-v27/drafting'):
    checks=json.loads((samples/sub/'validation/independent-checks.json').read_text())
    for check in checks:
        file=samples/sub/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(file)
        independent.append(check|{'file':str(file.relative_to(samples))})
assert len(independent)==22
for check in page['samples']:assert check['status']=='passed' and check['sha256']==sha(samples/check['file'])
for check in baseline['samples']+baseline['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'baseline-v27'/check['file'])
assert 'all citations resolve' in (logs/'citations.log').read_text()
# Preserve sample subdirectories: native xref and profile paths are relative to them.
shutil.copytree(samples,folder/'Sample-DWG',dirs_exist_ok=True,ignore=shutil.ignore_patterns('validation'))
for name in ('docs','research/reviews/v28'):
    shutil.copytree(name,folder/name,dirs_exist_ok=True)
shutil.copyfile('tools/review_windows.cmd',folder/'Review-Windows-UI.cmd');shutil.copyfile('tools/Review-AutoCAD.ps1',folder/'Review-AutoCAD.ps1')
third=folder/'ThirdParty/acadsharp-patched';third.mkdir(parents=True,exist_ok=True)
for name in ('README.md','upstream.json','native-attributes.patch','ACadSharp-LICENSE.txt','CSMath-LICENSE.txt','CSUtilities-LICENSE.txt'):
    shutil.copyfile(Path('third-party/acadsharp-patched')/name,third/name)
provenance=json.loads(Path('outputs/v27-verification/dependency-provenance.json').read_text())
assert provenance['patch_sha256']==sha(third/'native-attributes.patch')
shutil.copyfile('outputs/v27-verification/dependency-provenance.json',third/'dependency-provenance-v27.json')
verification=folder/'Verification';verification.mkdir(exist_ok=True)
for name in ('release-build.log','regression-results.log','windows-publish.log','windows-restore.log','citations.log','page-check.json','page-check.log','transfer-check.json','transfer-check.log'):
    shutil.copyfile(logs/name,verification/name)
for file in logs.glob('*-dwg-check.log'):shutil.copyfile(file,verification/file.name)
(verification/'independent-checks.json').write_text(json.dumps(independent,indent=2)+'\n')
# The Windows executable has not run here; these notes remain explicit in the delivered package.
(folder/'README-FIRST.txt').write_text('''Joist Detailer V28 (0.28.0) — Windows x64 development build

EXTRACT THE ENTIRE ZIP, then run JoistDetailer.exe on Windows.
Keep all DLLs, Samples and ThirdParty folders beside the EXE.
The .NET desktop runtime is included. This EXE cannot run directly on macOS.

NEW: additional TB pages, remaining CAD transfer controls and dialog polish.

1. Open ? > Load additional drawing pages study.
2. General Info > Additional Title Boxes starts at 2. Set the count, save/reopen
   or Undo. The project also has a synthetic drawing office address.
3. File > CAD software transfer. Set an existing directory and a new output
   folder. Edit the TB titles, Page #, Erec. #, revision, size and template.
   Blank Page # follows selected row order. Blank Total of Pages is automatic.
   Add/remove/reorder TB pages, select all/none, then Preview and Transfer.
4. Compare Grouped / Above dimension labels. Above makes independent text that
   does not update when its dimension is edited in CAD. Try Show Plan Size,
   office address, dates and title-block status switches.
5. For templates, choose Samples/synthetic-title-block.dwg > StudyTitle.
   This is a synthetic 24 x 36-inch example. Exact customer tags remain unverified.
6. Select a model row > External references > attach Sample-DWG/source-reference.dwg.
   Edit offsets/angle/scale; compare normal transfer with references-only.
   Keep the exported References folder with the drawings. References are linked
   overlays and may require reload in CAD. They are not WPF canvas underlays.
7. Save/load the transfer profile. The exported profile points at copied refs.
   Custom source template files must still be available when rerunning profiles.
8. Open output folder after Transfer. Sample-DWG includes 12 new drawing cases
   and 10 prior template/drafting cases in both DWG formats. Inspect Layout1,
   native text/attributes/xrefs, edit/save/reopen and plot in AutoCAD.

TB pages have blank drawing areas; titles do not generate sections automatically.
One selected row produces one DWG. Nested xrefs/images/underlays in referenced
DWGs require a self-contained source. Reference colors/fonts stay in the source.
Show Plan Size reports drawing extents, not structural dimensions. Original
option semantics not demonstrated in the footage are documented assumptions.
All studies are synthetic and are not engineered customer deliverables.

Polish: aligned compact fields, calendar dates, readable sizes, row ordering,
file-specific errors, scrollable results, background preview/export with Stop,
fixed dialog buttons, next output-folder suggestion and saved auto-open preference.
The previous transfer remains intact on errors or cancellation. Stop completes
its current file operation before cleaning up staging.

Guide: docs/37-additional-pages-cad-options.md.
Feature inventory: docs/33-sample2-feature-audit.md.
Reviewed video frames: research/reviews/v28.
Project schema 14; transfer profiles format 2. Older supported files still load.

508 regression checks passed. 22 DWGs passed independent LibreDWG verification;
native page fields, detached text, copied reference paths/transforms and baseline
combined BOM quantities have additional independent checks. See Verification.
The pinned ACadSharp native ATTRIB correction is retained with MIT notices.
Windows UI/input/DPI and actual AutoCAD acceptance have NOT run on this Mac.
Review-Windows-UI.cmd prepares captures through 105. Review-AutoCAD.ps1 preserves
reference folders while auditing copies; interactive plot/xref checks remain manual.
This is an unsigned development package. Exact pixel parity, engineering approval
and all other remaining video features are not claimed complete.
''')
files=sorted(p for p in folder.rglob('*') if p.is_file() and p.name!='package-manifest.json')
manifest={'version':'0.28.0','platform':'win-x64','self_contained':True,'signed':False,'regression_tests_passed':508,'independent_new_dwgs':12,'independent_baseline_dwgs':10,'independent_workbooks':1,'windows_ui':'not run','autocad_acceptance':'not run','cad_dependency':'ACadSharp 3.8.0-jd-attrib-1','files':[{'path':p.relative_to(folder).as_posix(),'bytes':p.stat().st_size,'sha256':sha(p)} for p in files]}
(folder/'package-manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
archive=Path('dist/JoistDetailer-Windows-CAD-v28.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
    for f in sorted(folder.rglob('*')):
        if f.is_file():z.write(f,f.relative_to(folder))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None and len(z.namelist())==len(files)+1
    for f in manifest['files']:assert hashlib.sha256(z.read(f['path'])).hexdigest()==f['sha256']
report={'status':'passed','zip':str(archive),'bytes':archive.stat().st_size,'sha256':sha(archive),'exe_sha256':sha(folder/'JoistDetailer.exe'),'files':len(files)+1,'version':'0.28.0','regression_tests':508,'independent_dwgs':22,'independent_workbooks':1,'windows_ui':'not run','autocad_acceptance':'not run'}
Path('dist/v28-package-verification.json').write_text(json.dumps(report,indent=2)+'\n');print(json.dumps(report,indent=2))
