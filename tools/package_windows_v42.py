#!/usr/bin/env python3
"""Package V42 after source build, native DWG verification and Windows publish."""
import hashlib,json,re,shutil,struct,zipfile
from pathlib import Path
folder=Path('dist/windows-cad-preview-v42');logs=Path('outputs/v42-verification');samples=Path('outputs/dwg-v42')
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
build=(logs/'release-build.log').read_text();assert 'Build succeeded.' in build and '0 Error(s)' in build
assert all('third-party/acadsharp-patched/' in line for line in build.splitlines() if ': warning ' in line)
test_log=(logs/'regression-results.log').read_text()
assert 'Unhandled exception' not in test_log
tests=re.search(r'\n(\d+) passed; (\d+) failed\.',test_log);assert tests and int(tests[1])>=1330 and tests[2]=='0'
publish=(logs/'windows-publish.log').read_text();assert ': error ' not in publish.lower() and 'windows-cad-preview-v42' in publish
assert all('third-party/acadsharp-patched/' in line for line in publish.splitlines() if ': warning ' in line)
assert '<Version>0.42.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()
for dll in ('JoistDetailer.dll','JoistDetailer.Core.dll','JoistDetailer.Workspace.dll','JoistDetailer.Export.dll','ACadSharp.dll'):
    assert sha(folder/dll)==sha(Path('src/JoistDetailer.Desktop/bin/Release/net10.0-windows/win-x64')/dll)
# Verify published model/export libraries are exactly those exercised by the regression runner.
for dll in ('JoistDetailer.Core.dll','JoistDetailer.Workspace.dll','JoistDetailer.Export.dll','ACadSharp.dll'):
    assert sha(folder/dll)==sha(Path('tests/JoistDetailer.Specs/bin/Release/net10.0')/dll)
for name,source in [('charlotte-car-wash-replay.joist.json',samples/'customer-replay/charlotte-car-wash-replay.joist.json'),('extended-reference-demo.joist.json',samples/'extended-reference/extended-reference-demo.joist.json'),('beam-symbols-demo.joist.json',samples/'beam-symbols/beam-symbols-demo.joist.json'),('bridging-orientations-demo.joist.json',samples/'bridging-orientations/bridging-orientations-demo.joist.json'),('bridging-reference-demo.joist.json',samples/'bridging-reference/bridging-reference-demo.joist.json'),('connected-workflows-demo.joist.json',samples/'connected-workflows/connected-workflows-demo.joist.json'),('beam-workflows-demo.joist.json',samples/'beam-workflows/beam-workflows-demo.joist.json'),('phase1-workflows-demo.joist.json',samples/'phase1/phase1-workflows-demo.joist.json'),('edge-girder-sections-demo.joist.json',samples/'edge-girder/edge-girder-sections-demo.joist.json'),('conditions-attachments-demo.joist.json',samples/'conditions/conditions-attachments-demo.joist.json'),('smart-sections-demo.joist.json',samples/'smart-sections/smart-sections-demo.joist.json'),('bridging-drawing-demo.joist.json',samples/'bridging/bridging-drawing-demo.joist.json'),('text-bars-demo.joist.json',samples/'text-bars/text-bars-demo.joist.json'),('additional-pages-demo.joist.json',samples/'additional-pages-demo.joist.json'),('combined-marking-demo.joist.json',samples/'baseline-v27/combined-before.joist.json'),('synthetic-title-block.dwg',samples/'synthetic-title-block.dwg')]:
    assert sha(folder/'Samples'/name)==sha(source)
exe=(folder/'JoistDetailer.exe').read_bytes();pe=struct.unpack_from('<I',exe,0x3c)[0]
assert exe[pe:pe+4]==b'PE\0\0' and struct.unpack_from('<H',exe,pe+4)[0]==0x8664
assert struct.unpack_from('<I',exe,pe+24+112+4*8+4)[0]==0
runtime=json.loads((folder/'JoistDetailer.runtimeconfig.json').read_text());assert {f['name'] for f in runtime['runtimeOptions']['includedFrameworks']}=={'Microsoft.NETCore.App','Microsoft.WindowsDesktop.App'}
assert all((folder/n).exists() for n in ('coreclr.dll','hostfxr.dll','PresentationFramework.dll'))
reference=json.loads((logs/'bridging-reference-check.json').read_text());assert reference['status']=='passed' and len(reference['samples'])==2 and len(reference['workbooks'])==1
for check in reference['samples']+reference['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'bridging-reference'/check['file'])
connected=json.loads((logs/'connected-workflow-check.json').read_text());assert connected['status']=='passed' and len(connected['samples'])==2 and len(connected['workbooks'])==1
for check in connected['samples']+connected['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'connected-workflows'/check['file'])
beam=json.loads((logs/'beam-workflow-check.json').read_text());assert beam['status']=='passed' and len(beam['samples'])==2 and len(beam['workbooks'])==1
for check in beam['samples']+beam['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'beam-workflows'/check['file'])
phase=json.loads((logs/'phase1-check.json').read_text());assert phase['status']=='passed' and len(phase['samples'])==2 and len(phase['workbooks'])==2
for check in phase['samples']+phase['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'phase1'/check['file'])
edge=json.loads((logs/'edge-girder-check.json').read_text());assert edge['status']=='passed' and len(edge['samples'])==2 and len(edge['workbooks'])==1
for check in edge['samples']+edge['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'edge-girder'/check['file'])
conditions=json.loads((logs/'condition-attachment-check.json').read_text());assert conditions['status']=='passed' and len(conditions['samples'])==2 and len(conditions['workbooks'])==1
for check in conditions['samples']+conditions['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'conditions'/check['file'])
smart=json.loads((logs/'smart-section-check.json').read_text());assert smart['status']=='passed' and len(smart['samples'])==2 and len(smart['workbooks'])==1
for check in smart['samples']+smart['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'smart-sections'/check['file'])
bridging=json.loads((logs/'bridging-check.json').read_text());assert bridging['status']=='passed' and len(bridging['samples'])==2 and len(bridging['workbooks'])==1
for check in bridging['samples']+bridging['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'bridging'/check['file'])
textbar=json.loads((logs/'text-bar-check.json').read_text());assert textbar['status']=='passed' and len(textbar['samples'])==2
page=json.loads((logs/'page-check.json').read_text());baseline=json.loads((logs/'transfer-check.json').read_text())
assert page['status']=='passed' and len(page['samples'])==12
assert baseline['status']=='passed' and len(baseline['samples'])==6 and len(baseline['workbooks'])==1
independent=[]
for report in sorted(samples.rglob('validation/independent-checks.json')):
    sub=report.parent.parent
    for check in json.loads(report.read_text()):
        file=sub/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(file)
        independent.append(check|{'file':str(file.relative_to(samples))})
assert len(independent)>48 and len({c['file'] for c in independent})==len(independent)
video=json.loads((logs/'v40-video-features-check.json').read_text());assert video['status']=='passed'
assert json.loads((logs/'fixed-style-check.json').read_text())['status']=='passed'
assert json.loads((logs/'engineer-feedback-check.json').read_text())['status']=='passed'
assert json.loads((logs/'pdf-label-emphasis-check.json').read_text())['status']=='passed'
for check in video['samples']+video['workbooks']:assert check['sha256']==sha(samples/check['file'])
for alias in json.loads((logs/'sample-aliases.json').read_text()):
    assert sha(Path(alias['source']))==alias['sha256']==sha(folder/'Samples'/Path(alias['target']).name)
for name in set(re.findall(r'Tag="([^\"]+\.joist\.json)"',Path('src/JoistDetailer.Desktop/MainWindow.xaml').read_text())):
    assert (folder/'Samples'/name).is_file(),f'Missing menu study: {name}'
summary=json.loads((logs/'final-verification-summary.json').read_text());assert summary['status']=='passed'
assert summary['visual_review']['status']=='passed'
assert sha(Path(summary['visual_review']['report']))==summary['visual_review']['sha256']
assert summary['regression']['passed']==int(tests[1]) and summary['independent_native_dwgs']==len(independent)
for check in textbar['samples']:assert check['status']=='passed' and check['sha256']==sha(samples/'text-bars'/check['file'])
for check in page['samples']:assert check['status']=='passed' and check['sha256']==sha(samples/check['file'])
for check in baseline['samples']+baseline['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/'baseline-v27'/check['file'])
for check_name,sub in [('bridging-orientation','bridging-orientations'),('beam-symbol','beam-symbols')]:
    extra=json.loads((logs/(check_name+'-check.json')).read_text());assert extra['status']=='passed'
    for check in extra['samples']+extra['workbooks']:assert check['status']=='passed' and check['sha256']==sha(samples/sub/check['file'])
extra=json.loads((logs/'extended-reference-check.json').read_text());assert extra['status']=='passed'
for file,expected in extra['hashes'].items():assert sha(samples/'extended-reference'/file)==expected
extra=json.loads((logs/'customer-replay-check.json').read_text());assert extra['status']=='passed' and extra['placed_joists']==12 and len(extra['independent_dwg'])==2
assert extra['source_sha256']==sha(samples/'customer-replay/charlotte-car-wash-replay.joist.json')
assert 'all citations resolve' in (logs/'citations.log').read_text()
# Preserve sample subdirectories: native xref and profile paths are relative to them.
shutil.copytree(samples,folder/'Sample-DWG',dirs_exist_ok=True,ignore=shutil.ignore_patterns('validation'))
for name in ('docs','research/reviews/v38','research/reviews/v40','research/reviews/v41','research/reviews/v42'):
    shutil.copytree(name,folder/name,dirs_exist_ok=True)
references=folder/'research/references';references.mkdir(parents=True,exist_ok=True)
for name in ('engineer-revisions-2026-11.txt','engineer-workflow-revisions-2026-11.txt'):
    shutil.copyfile(Path('research/references')/name,references/name)
shutil.copyfile('tools/review_windows.cmd',folder/'Review-Windows-UI.cmd');shutil.copyfile('tools/Review-AutoCAD.ps1',folder/'Review-AutoCAD.ps1')
third=folder/'ThirdParty/acadsharp-patched';third.mkdir(parents=True,exist_ok=True)
for name in ('README.md','upstream.json','native-attributes.patch','ACadSharp-LICENSE.txt','CSMath-LICENSE.txt','CSUtilities-LICENSE.txt'):
    shutil.copyfile(Path('third-party/acadsharp-patched')/name,third/name)
provenance=json.loads(Path('outputs/v27-verification/dependency-provenance.json').read_text())
assert provenance['patch_sha256']==sha(third/'native-attributes.patch')
shutil.copyfile('outputs/v27-verification/dependency-provenance.json',third/'dependency-provenance-v27.json')
verification=folder/'Verification';verification.mkdir(exist_ok=True)
for name in ('release-build.log','regression-results.log','windows-publish.log','windows-restore.log','citations.log','page-check.json','page-check.log','transfer-check.json','transfer-check.log','text-bar-check.json','text-bar-check.log','bridging-check.json','bridging-check.log','smart-section-check.json','smart-section-check.log','condition-attachment-check.json','condition-attachment-check.log','edge-girder-check.json','edge-girder-check.log','phase1-check.json','phase1-check.log','workbook-render.log','charlotte-sample-bom-preview.png','phase1-workflows-preview.png','beam-workflow-check.json','beam-workflow-check.log','beam-workbook-render.log','beam-details-preview.png','beam-layout-preview.png','beam-studs-preview.png','connected-workflow-check.json','connected-workflow-check.log','connected-workbook-render.log','joist-bearing-levels-preview.png','design-marks-preview.png','bridging-attachments-preview.png','connected-print-preview.png','bridging-reference-check.json','bridging-reference-check.log','bridging-reference-render.log','bridging-reference-status-preview.png','bridging-reference-values-preview.png'):
    shutil.copyfile(logs/name,verification/name)
for name in ('bridging-orientation-check.json','bridging-orientation-check.log','beam-symbol-check.json','beam-symbol-check.log','extended-reference-check.json','extended-reference-check.log','customer-replay-check.json','customer-replay-check.log','v39-workbook-render.log','charlotte-car-wash-print-preview.png','charlotte-bearing-offsets-preview.png','kcs-screening-preview.png','bridging-orientations-preview.png','beam-symbols-preview.png'):
    shutil.copyfile(logs/name,verification/name)
shutil.copyfile(logs/'final-verification-summary.json',verification/'final-verification-summary.json')
for name in ('sustained-workflow-check.json','sustained-workflow-check.log'):
    shutil.copyfile(logs/name,verification/name)
assert json.loads((logs/'sustained-workflow-check.json').read_text())['status']=='passed'
mixed=json.loads((logs/'mixed-model-workflow-check.json').read_text());assert mixed['status']=='passed' and mixed['workload']['joists']==500
assert json.loads((logs/'mixed-model-native-check.json').read_text())['status']=='passed'
assert json.loads((logs/'mixed-model-workbook-check.json').read_text())['status']=='passed'
shutil.copytree(logs/'mixed-model-artifacts',folder/'Mixed-Model-Study',dirs_exist_ok=True)
shutil.copyfile(logs/'mixed-model-artifacts/mixed-model-initial.joist.json',folder/'Samples/mixed-model-500.joist.json')
for file in logs.iterdir():
    if file.is_file() and file.suffix in ('.log','.json','.png'):shutil.copyfile(file,verification/file.name)
(verification/'independent-checks.json').write_text(json.dumps(independent,indent=2)+'\n')
# The Windows executable has not run here; these notes remain explicit in the delivered package.
(folder/'README-FIRST.txt').write_text(Path('docs/v42-windows-readme.txt').read_text())

files=sorted(p for p in folder.rglob('*') if p.is_file() and p.name!='package-manifest.json')
manifest={'version':'0.42.0','platform':'win-x64','self_contained':True,'signed':False,'regression_tests_passed':int(tests[1]),'independent_native_dwgs':len(independent),'independent_workbooks':summary['independent_workbooks'],'windows_ui':'not run','autocad_acceptance':'not run','phase1_status':'detailer workflow, performance and PDF drafting revision; Windows, AutoCAD and team acceptance unverified; see docs/61-detailer-workflow-revision.md','cad_dependency':'ACadSharp 3.8.0-jd-attrib-1','files':[{'path':p.relative_to(folder).as_posix(),'bytes':p.stat().st_size,'sha256':sha(p)} for p in files]}
(folder/'package-manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
archive=Path('dist/JoistDetailer-Windows-CAD-v42.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
    for f in sorted(folder.rglob('*')):
        if f.is_file():z.write(f,f.relative_to(folder))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None and len(z.namelist())==len(files)+1
    for f in manifest['files']:assert hashlib.sha256(z.read(f['path'])).hexdigest()==f['sha256']
report={'status':'passed','zip':str(archive),'bytes':archive.stat().st_size,'sha256':sha(archive),'exe_sha256':sha(folder/'JoistDetailer.exe'),'files':len(files)+1,'version':'0.42.0','regression_tests':int(tests[1]),'independent_dwgs':len(independent),'independent_workbooks':summary['independent_workbooks'],'windows_ui':'not run','autocad_acceptance':'not run'}
Path('dist/v42-package-verification.json').write_text(json.dumps(report,indent=2)+'\n');print(json.dumps(report,indent=2))
