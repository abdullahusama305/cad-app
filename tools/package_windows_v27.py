#!/usr/bin/env python3
"""Package V27 with verified native template and combined marking evidence."""
import hashlib,json,re,shutil,struct,zipfile
from pathlib import Path
folder=Path('dist/windows-cad-preview-v27');logs=Path('outputs/v27-verification');samples=Path('outputs/dwg-v27')
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
build=(logs/'release-build.log').read_text();assert 'Build succeeded.' in build and '0 Error(s)' in build
warnings=[line for line in build.splitlines() if ': warning ' in line]
assert all('third-party/acadsharp-patched/' in line for line in warnings), 'Unexpected application warnings'
tests=re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text());assert tests and int(tests[1])==485 and tests[2]=='0'
publish=(logs/'windows-publish.log').read_text();assert ': error ' not in publish.lower() and 'windows-cad-preview-v27' in publish
assert '<Version>0.27.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()
assert sha(folder/'JoistDetailer.dll')==sha(Path('src/JoistDetailer.Desktop/bin/Release/net10.0-windows/win-x64/JoistDetailer.dll'))
assert sha(folder/'ACadSharp.dll')==sha(Path('src/JoistDetailer.Desktop/bin/Release/net10.0-windows/win-x64/ACadSharp.dll'))
assert sha(folder/'Samples/combined-marking-demo.joist.json')==sha(samples/'combined-before.joist.json')
assert sha(folder/'Samples/synthetic-title-block.dwg')==sha(samples/'synthetic-title-block.dwg')
exe=(folder/'JoistDetailer.exe').read_bytes();pe=struct.unpack_from('<I',exe,0x3c)[0]
assert exe[pe:pe+4]==b'PE\0\0' and struct.unpack_from('<H',exe,pe+4)[0]==0x8664
assert struct.unpack_from('<I',exe,pe+24+112+4*8+4)[0]==0
runtime=json.loads((folder/'JoistDetailer.runtimeconfig.json').read_text());assert {f['name'] for f in runtime['runtimeOptions']['includedFrameworks']}=={'Microsoft.NETCore.App','Microsoft.WindowsDesktop.App'}
assert all((folder/n).exists() for n in ('coreclr.dll','hostfxr.dll','PresentationFramework.dll'))
independent=json.loads((samples/'validation/independent-checks.json').read_text());baseline=json.loads((samples/'baseline/validation/independent-checks.json').read_text());extra=json.loads((logs/'transfer-check.json').read_text())
assert len(independent)==6 and len(baseline)==4 and extra['status']=='passed' and len(extra['samples'])==6
out=folder/'Sample-DWG';out.mkdir(exist_ok=True)
for check in independent:
    file=samples/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(file)
    result=next(r for r in extra['samples'] if r['file']==check['file']);assert result['sha256']==sha(file) and result['native_attributes']==8
    shutil.copyfile(file,out/file.name)
for check in baseline:
    file=samples/'baseline'/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(file)
    (out/'Baseline').mkdir(exist_ok=True);shutil.copyfile(file,out/'Baseline'/file.name)
for book in extra['workbooks']:
    file=samples/book['file'];assert book['status']=='passed' and book['sha256']==sha(file);shutil.copyfile(file,out/file.name)
for n in ('combined-before.joist.json','combined-marked.joist.json','synthetic-title-block.dwg','synthetic-title-block-mm.dwg','transfer-profile.json','export-reports.json'):
    shutil.copyfile(samples/n,out/n)
for name in ('docs','research/reviews/v27'):
    shutil.copytree(name,folder/name,dirs_exist_ok=True)
shutil.copyfile('tools/review_windows.cmd',folder/'Review-Windows-UI.cmd');shutil.copyfile('tools/Review-AutoCAD.ps1',folder/'Review-AutoCAD.ps1')
third=folder/'ThirdParty/acadsharp-patched';third.mkdir(parents=True,exist_ok=True)
for n in ('README.md','upstream.json','native-attributes.patch','ACadSharp-LICENSE.txt','CSMath-LICENSE.txt','CSUtilities-LICENSE.txt'):
    shutil.copyfile(Path('third-party/acadsharp-patched')/n,third/n)
verification=folder/'Verification';verification.mkdir(exist_ok=True)
for n in ('release-build.log','regression-results.log','windows-publish.log','citations.log','transfer-check.json','independent-dwg-check.log','baseline-dwg-check.log','pinned-build.log'):
    shutil.copyfile(logs/n,verification/n)
shutil.copyfile(samples/'validation/independent-checks.json',verification/'independent-checks.json');shutil.copyfile(samples/'baseline/validation/independent-checks.json',verification/'baseline-independent-checks.json')
(folder/'README-FIRST.txt').write_text('''Joist Detailer V27 (0.27.0) — Windows x64 development build

Extract the entire ZIP. Run JoistDetailer.exe from the extracted folder.
Keep all DLLs, Samples and ThirdParty folders beside the EXE.
The .NET desktop runtime is included. This EXE cannot run directly on macOS.

NEW: combined joist/girder marking and native DWG template transfer.

1. Open ? > Load combined marking and template study.
2. Tools > Joists and girders piecemarker. Preview and apply both kinds.
   Expected: 18 joists in eight J/TJ groups; two identical girders as G1.
   Try selected scope, division/sequence, level order, scan corners and replacement.
   Ctrl+Z restores both joist and girder marks together.
3. File > CAD software transfer. Choose an existing directory and a NEW output
   folder name. The app preserves previous transfer folders.
4. Template File / Title Block Name: choose Samples/synthetic-title-block.dwg,
   then StudyTitle. The synthetic template is 24 x 36 inches. Keep the matching
   sheet size; edit viewport margins to suit your own title strip.
5. Choose a row and Selected sheet template to try AlternateTitle. Edit its title,
   sheet number or revision. Preview and transfer. Every selected row produces
   one DWG with model space plus Layout1. Save/load profiles to retain settings.
6. In AutoCAD inspect Layout1, edit the native attributes, save/reopen and plot.
   Sample-DWG includes both DWG formats and inch/mm template examples, plus the
   marked project, a combined workbook and a reusable transfer profile.
   These are synthetic test fixtures, not engineered customer deliverables.

Single drawing export also offers a DWG template picker. Unknown template units
require an explicit inches-per-unit value. Static blocks and nested standard
geometry are supported. Dynamic blocks, xrefs, proxies/images and unsupported
entities reject explicitly. The template dialog identifies attributes; unknown
fields retain defaults unless overridden. Exact customer mappings remain open.

Guide: docs/36-combined-marking-template-transfer.md.
Current feature inventory: docs/33-sample2-feature-audit.md.
Reviewed video frames: research/reviews/v27.
Project schema remains 13; transfer profiles use their own format 1.

485 regression checks passed. Six template DWGs and four prior drafting DWGs
passed independent LibreDWG verification. Attribute values, WCS placement, styles,
nested geometry, inch/mm conversion and combined workbook quantities checked.
The pinned MIT CAD library source has a small native ATTRIB writer/reader fix.
Its original source emits 35 compiler/analyzer warnings (see Verification logs);
application projects retain warnings-as-errors. Provenance is in ThirdParty.
Windows rendering/input/DPI and AutoCAD acceptance have NOT run on this Mac.
Review-Windows-UI.cmd adds captures 99-103. Review-AutoCAD.ps1 is also included.
This is an unsigned development package. Design-mark mapping, original template
layout conventions and other inventory gaps remain open. Older docs describe
older releases and may reference evidence outside this ZIP.
''')
files=sorted(p for p in folder.rglob('*') if p.is_file() and p.name!='package-manifest.json')
manifest={'version':'0.27.0','platform':'win-x64','self_contained':True,'signed':False,'regression_tests_passed':485,'independent_template_dwgs':6,'independent_baseline_dwgs':4,'independent_workbooks':1,'windows_ui':'not run','autocad_acceptance':'not run','cad_dependency':'ACadSharp 3.8.0-jd-attrib-1','files':[{'path':p.relative_to(folder).as_posix(),'bytes':p.stat().st_size,'sha256':sha(p)} for p in files]}
(folder/'package-manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
archive=Path('dist/JoistDetailer-Windows-CAD-v27.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
    for f in sorted(folder.rglob('*')):
        if f.is_file():z.write(f,f.relative_to(folder))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None and len(z.namelist())==len(files)+1
    for f in manifest['files']:assert hashlib.sha256(z.read(f['path'])).hexdigest()==f['sha256']
report={'status':'passed','zip':str(archive),'bytes':archive.stat().st_size,'sha256':sha(archive),'exe_sha256':sha(folder/'JoistDetailer.exe'),'files':len(files)+1,'version':'0.27.0','regression_tests':485,'independent_dwgs':10,'independent_workbooks':1,'windows_ui':'not run','autocad_acceptance':'not run'}
Path('dist/v27-package-verification.json').write_text(json.dumps(report,indent=2)+'\n');print(json.dumps(report,indent=2))
