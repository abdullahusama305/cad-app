#!/usr/bin/env python3
"""Package V23 after release tests, independent export checks and Windows publish."""
from pathlib import Path
import hashlib, json, re, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v23')
logs = Path('outputs/v23-verification')
source = Path('outputs/dwg-v23')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
build = (logs/'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.','0 Warning(s)','0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text())
assert tests and int(tests[1]) >= 425 and tests[2] == '0'
publish = (logs/'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v23' in publish
assert '<Version>0.23.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()

for src,dest in [
    ('docs/15-windows-preview.md','WINDOWS-REVIEW.md'),
    ('docs/16-ui-frame-parity.md','UI-FRAME-REVIEW.md'),
    ('docs/20-native-dwg-export.md','DWG-COMPATIBILITY.md'),
    ('docs/21-completion-workflows.md','V12-WORKFLOWS.md'),
    ('docs/22-detailing-tools.md','V13-DETAILING.md'),
    ('docs/23-plans-schedules-packages.md','V14-DELIVERABLES.md'),
    ('docs/24-assemblies-and-linked-bridging.md','V15-ASSEMBLIES.md'),
    ('docs/25-girder-detailing.md','V16-GIRDERS.md'),
    ('docs/26-detail-annotations.md','V17-DETAILS.md'),
    ('docs/27-canvas-detailing.md','V18-CANVAS-DETAILS.md'),
    ('docs/28-reference-backed-detailing.md','V19-REFERENCE-CHECKS.md'),
    ('docs/29-slope-skew-detailing.md','V20-SLOPE-SKEW.md'),
    ('docs/30-seat-connection-detailing.md','V21-SEAT-CONNECTIONS.md'),
    ('docs/31-review-improvements.md','V22-REVIEW-IMPROVEMENTS.md'),
    ('docs/32-reference-properties-and-acceptance.md','V23-PROPERTIES-AND-ACCEPTANCE.md'),
    ('tools/Review-AutoCAD.ps1','Review-AutoCAD.ps1'),
    ('samples/reference-catalog.schema.json','reference-catalog.schema.json'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 16
assert {r['file'] for r in independent} == {name+'.dwg' for name in reports}
for result in independent:
    assert sha(source/result['file']) == result['sha256']
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert (source/result['file']).read_bytes()[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
for stem in ('completion','detailing','deliverables','assembly','girder','markup','canvas-detail','reference','slope-skew','connection','review'):
    for suffix in ('.joist.json','.xlsx'):
        name=stem+'-workflow-demo'+suffix
        shutil.copyfile(source/name,drawings/name)
    assert (source/(stem+'-workflow-demo.joist.json')).read_bytes() == (folder/'Samples'/(stem+'-workflow-demo.joist.json')).read_bytes()
shutil.copyfile(source/'export-reports.json',drawings/'export-reports.json')
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
excel = json.loads((logs/'independent-excel-check.json').read_text())
assert len(excel) == 11 and sorted(r['sheets'] for r in excel) == [10,10,11,11,11,12,12,13,14,14,20]
for result in excel:
    assert result['status'] == 'passed' and result['sha256'] == sha(source/result['file'])
shutil.copyfile(logs/'independent-excel-check.json',drawings/'independent-excel-check.json')

package = source/'Complete-Package'
manifest = json.loads((package/'manifest.json').read_text())
packagecheck = json.loads((logs/'independent-package-check.json').read_text())
assert packagecheck['status'] == 'passed' and packagecheck['drawings'] == 2
assert packagecheck['members'] == 36 and packagecheck['workbook_sheets'] == 11
assert packagecheck['manifest_sha256'] == sha(package/'manifest.json')
assert packagecheck['source_sha256'].upper() == manifest['SourceSha256']
assert {p.name for p in package.iterdir()} == {f['Name'] for f in manifest['Files']} | {'manifest.json'}
for f in manifest['Files']:
    assert sha(package/f['Name']).upper() == f['Sha256'] and (package/f['Name']).stat().st_size == f['Bytes']
package_reads = json.loads((logs/'package-dwg/independent-checks.json').read_text())
assert len(package_reads) == 2
assert {r['file'] for r in package_reads} == {s['FileName'] for s in manifest['Sheets']}
for r in package_reads:
    assert r['reader_status'] == 'SUCCESS 0x0' and r['sha256'] == sha(package/r['file'])
metadata = source/'Metadata-Boundaries'
boundaries=json.loads((metadata/'validation/independent-checks.json').read_text())
assert len(boundaries)==128
for r in boundaries:
    assert r['reader_status']=='SUCCESS 0x0' and r['sha256']==sha(metadata/r['file'])
summarycheck=json.loads((logs/'metadata-summary-check.json').read_text())
assert summarycheck['status']=='passed' and summarycheck['samples']==128
assemblycheck=json.loads((logs/'independent-assembly-check.json').read_text())
assert assemblycheck['status']=='passed' and len(assemblycheck['linked_rows'])==6
assert assemblycheck['dwg_sha256']==sha(source/'assembly-workflow-demo.dwg')
assert assemblycheck['workbook_sha256']==sha(source/'assembly-workflow-demo.xlsx')
assert assemblycheck['project_sha256']==sha(source/'assembly-workflow-demo.joist.json')
girdercheck=json.loads((logs/'independent-girder-check.json').read_text())
assert girdercheck['status']=='passed' and girdercheck['panel_records']==36 and girdercheck['girders']==2
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert girdercheck[key]==sha(source/('girder-workflow-demo'+suffix))
markupcheck=json.loads((logs/'independent-markup-check.json').read_text())
assert markupcheck['status']=='passed' and markupcheck['annotations']==5 and markupcheck['anchors']==6
assert markupcheck['workbook_sheets']==14
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert markupcheck[key]==sha(source/('markup-workflow-demo'+suffix))
canvascheck=json.loads((logs/'independent-canvas-detail-check.json').read_text())
assert canvascheck['status']=='passed' and canvascheck['annotations']==5 and canvascheck['anchors']==6
assert canvascheck['projected_measurements']==['480','275.250'] or canvascheck['projected_measurements']==['480','275.25']
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert canvascheck[key]==sha(source/('canvas-detail-workflow-demo'+suffix))
referencecheck=json.loads((logs/'independent-reference-check.json').read_text())
assert referencecheck['status']=='passed' and referencecheck['source_rows']==6158
assert (referencecheck['interpolated'],referencecheck['self_weight_added'],referencecheck['stricter_deflection'])==(3,15,3)
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert referencecheck[key]==sha(source/('reference-workflow-demo'+suffix))
assert referencecheck['csv_sha256']==sha(Path('src/JoistDetailer.Core/ReferenceData/sji-2020-asd.csv'))
slopecheck=json.loads((logs/'independent-slope-skew-check.json').read_text())
assert slopecheck['status']=='passed' and slopecheck['members']==8 and slopecheck['diagrams']==2 and slopecheck['workbook_sheets']==12
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert slopecheck[key]==sha(source/('slope-skew-workflow-demo'+suffix))
connectioncheck=json.loads((logs/'independent-connection-check.json').read_text())
assert connectioncheck['status']=='passed' and connectioncheck['connection_ends']==8 and connectioncheck['bolt_holes']==32
assert connectioncheck['weld_inches']==32 and connectioncheck['depth_references']==8 and connectioncheck['diagrams']==4 and connectioncheck['workbook_sheets']==20
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert connectioncheck[key]==sha(source/('connection-workflow-demo'+suffix))
shutil.copytree(package,folder/'Complete-Package',dirs_exist_ok=True)
assert {p.name for p in (folder/'Complete-Package').iterdir()} == {p.name for p in package.iterdir()}
verification=folder/'Verification'
verification.mkdir(exist_ok=True)
for name in ('independent-package-check.json','independent-excel-check.json','release-build.log','regression-results.log','windows-publish.log','assembly-dwg-geometry.png','independent-assembly-check.json','metadata-summary-check.json','independent-girder-check.json','girder-reference-diagrams.png','girder-schedule.png','independent-markup-check.json','markup-1.png','markup-2.png','markup-3.png','markup-4.png','markup-5.png','independent-canvas-detail-check.json','canvas-detail-1.png','canvas-detail-2.png','canvas-detail-3.png','canvas-detail-4.png','canvas-detail-5.png','independent-reference-check.json','independent-slope-skew-check.json','slope-skew-1.png','slope-skew-2.png','independent-connection-check.json','connection-1.png','connection-2.png','connection-3.png','connection-4.png','independent-review-check.json','review-dwg-geometry.png','independent-properties-check.json','citations.log','sample-benchmark.log'):
    shutil.copyfile(logs/name,verification/name)
shutil.copyfile('research/references/review-v22/sji-row-comparison.json',verification/'sji-full-catalog-comparison.json')
shutil.copyfile(logs/'package-dwg/independent-checks.json',verification/'package-dwg-checks.json')
shutil.copyfile(metadata/'validation/independent-checks.json',verification/'metadata-boundary-checks.json')

review=json.loads((logs/'independent-review-check.json').read_text())
assert review['status']=='passed' and review['source_records']==2250 and review['audit_rows']==11
for key,suffix in [('dwg_sha256','.dwg'),('workbook_sha256','.xlsx'),('project_sha256','.joist.json')]:
    assert review[key]==sha(source/('review-workflow-demo'+suffix))
shutil.copyfile('src/JoistDetailer.Core/ReferenceData/approved-designations.json',verification/'approved-designations.json')
properties=json.loads((logs/'independent-properties-check.json').read_text())
assert properties['status']=='passed' and properties['aisc_records']==1904 and properties['numeric_properties']==14389
assert properties['source_sha256']==sha(Path('research/references/review-v22/aisc-properties.json'))
coverage=json.loads((logs/'video-review/coverage.json').read_text())
assert coverage['sessions']==51 and coverage['frames']==950 and all(not r['continuous_audiovisual_review'] for r in coverage['records'])
for r in coverage['records']:
    assert r['contact_sheet_sha256']==sha(logs/'video-review'/r['contact_sheet'])
shutil.copytree(logs/'video-review',verification/'video-review',dirs_exist_ok=True)
(folder/'BUILD-STATUS.txt').write_text(f"""Build: V23 (0.23.0), self-contained single-file win-x64, 2026-10-26
Regression checks: {tests[1]} passed; 0 failed. Release build: zero warnings/errors.
Independent LibreDWG: 16 samples + 2 package DWGs + 128 metadata boundary drawings SUCCESS 0x0.
Independent Excel: 11 workbooks plus package cell/hash reconciliation passed.
Designation snapshot: 2250 source records; 238 AISC category pages; 346 SJI names.
Published AISC properties: 14389 exact numeric values independently reconciled for 1904 selections.
Limited SJI ASD screening: 6158 K/LH rows and 228 designations.
Video review: all 51 machine transcripts and 950 sampled chronological frames inspected.
Continuous audiovisual review and exhaustive workflow acceptance: not complete.
Windows launch/UI/DPI/zoom: pending. AutoCAD AUDIT/edit/save/reopen/plot: pending.
AutoCAD helper and Windows capture harness are included but have not been run on this Mac.
Missing/ambiguous properties remain unknown. Full engineering/manufacturer suitability remains review-required.
Portable unsigned development build; not a completed engineering release.
""")
(folder/'README.txt').write_text(r"""JOIST DETAILER - WINDOWS REVIEW BUILD V23 (0.23.0)

RUN ON X64 WINDOWS
Extract the ENTIRE JoistDetailer-Windows-CAD-v23.zip to a normal folder.
Open windows-cad-preview-v23 and double-click JoistDetailer.exe.
Keep Samples and ThirdParty beside it. Do not run inside the ZIP.
The .NET 10 Windows Desktop runtime is included. This is unsigned and portable.
A Windows EXE does not run directly on macOS.
If startup fails, inspect %LOCALAPPDATA%\JoistDetailer\startup-error.log.

START WITH ? > LOAD V22 REVIEW IMPROVEMENTS DEMO
This is also the V23 property-width test project.
Tools > Approved designation library and verification
AISC records now carry published dimensions/area/weight with source evidence.
Choose W24x55: a blank section-width override resolves to published width 7 inches.
Selecting a different verified section updates the drawing width.
Support Schedule distinguishes overrides, effective drawing widths and sources.
HSS selections retain their exact A500/A1085 source contexts.
Older snapshot hashes become stale; use Verify project to refresh exact records.
Catalog existence does not establish suitability for project loads/connections.
Schema 11 saves cannot be opened by older executables; use separate copies.

SAMPLE OUTPUTS
Sample-DWG includes 16 native DWGs and 11 workbook/project examples.
Complete-Package includes the two-plan manifest/source/BOM/DWG example.
DWGs use inches at 1:1. CAD edits do not update the app project.
Every workbook includes a Designation Audit with exact names and provenance.

VERIFICATION AND REMAINING ACCEPTANCE
425 regression checks and independent native DWG/Excel/property checks passed.
Verification includes reports and independently decoded geometry renders.
These renders are not Windows or AutoCAD screenshots.
Run Review-Windows-UI.cmd for actual WPF captures and DPI metadata.
Stages 86/87 add source properties and five zoom factors.
Run separately at 100%, 150% and 200% display scaling; inspect the captures.
Review-AutoCAD.ps1 audits/saves/reopens COPIES using installed AutoCAD Core Console.
Read V23-PROPERTIES-AND-ACCEPTANCE.md for commands and interpretation.
Neither helper has been executed on the macOS build host.
Actual Windows interaction and AutoCAD acceptance remain pending.
All 51 transcripts and 950 sampled video frames were reviewed; continuous audiovisual
review and exhaustive original-workflow parity remain incomplete.
Complete engineering/manufacturer rules, customer template fidelity, installer/signing
and production qualification remain. Deck retains its Phase 2 scope.
""")
exe=folder/'JoistDetailer.exe';data=exe.read_bytes();offset=struct.unpack_from('<I',data,0x3c)[0]
assert data[:2]==b'MZ' and data[offset:offset+4]==b'PE\0\0' and struct.unpack_from('<H',data,offset+4)[0]==0x8664
for sample in (folder/'Samples').glob('*.joist.json'):
    assert sample.read_bytes()==(Path('samples')/sample.name).read_bytes()
for name in ('ACadSharp-LICENSE.txt','CSUtilities-LICENSE.txt','README.md'):
    assert (folder/'ThirdParty'/name).read_bytes()==(Path('third-party')/name).read_bytes()
sums=''.join(sha(p)+'  '+p.relative_to(folder).as_posix()+'\n' for p in sorted(folder.rglob('*')) if p.is_file() and p.name!='SHA256SUMS.txt')
(folder/'SHA256SUMS.txt').write_text(sums)
archive=Path('dist/JoistDetailer-Windows-CAD-v23.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file():z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel=line.split('  ',1);assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest()==expected
samplezip=Path('dist/JoistDetailer-DWG-Samples-v23.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for root in (drawings,folder/'Complete-Package'):
        for p in sorted(root.rglob('*')):
            if p.is_file():z.write(p,p.relative_to(folder))
with zipfile.ZipFile(samplezip) as z:assert z.testzip() is None
result=dict(version='0.23.0',architecture='PE AMD64',regressions_passed=int(tests[1]),regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='16 samples + 2 package drawings + 128 metadata-boundary samples SUCCESS 0x0; reader diagnostic warnings retained',
    independent_excel_read='11 workbooks and complete package workbook cells passed',
    independent_review='2250 source records; rotated references; full names; audit rows; finite native dimension blocks passed',
    sji_rows=6158,sji_screening_designations=228,aisc_source_records=1904,sji_name_records=346,
    published_aisc_numeric_properties=14389,video_sessions_reviewed=51,sampled_video_frames_reviewed=950,
    windows_ui_execution='pending',autocad_acceptance='pending',full_video_acceptance='continuous audiovisual and complete workflow acceptance not complete',
    archive=str(archive.resolve()),archive_bytes=archive.stat().st_size,archive_sha256=sha(archive),exe_sha256=sha(exe),
    dwg_sample_zip=str(samplezip.resolve()),dwg_sample_zip_sha256=sha(samplezip))
Path('dist/v23-package-verification.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
