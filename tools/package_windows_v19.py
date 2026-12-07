#!/usr/bin/env python3
"""Package V19 after release tests, independent export checks and Windows publish."""
from pathlib import Path
import hashlib, json, re, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v19')
logs = Path('outputs/v19-verification')
source = Path('outputs/dwg-v19')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
build = (logs/'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.','0 Warning(s)','0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text())
assert tests and int(tests[1]) >= 332 and tests[2] == '0'
publish = (logs/'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v19' in publish
assert '<Version>0.19.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()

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
    ('samples/reference-catalog.schema.json','reference-catalog.schema.json'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 13
assert {r['file'] for r in independent} == {name+'.dwg' for name in reports}
for result in independent:
    assert sha(source/result['file']) == result['sha256']
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert (source/result['file']).read_bytes()[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
for stem in ('completion','detailing','deliverables','assembly','girder','markup','canvas-detail','reference'):
    for suffix in ('.joist.json','.xlsx'):
        name=stem+'-workflow-demo'+suffix
        shutil.copyfile(source/name,drawings/name)
    assert (source/(stem+'-workflow-demo.joist.json')).read_bytes() == (folder/'Samples'/(stem+'-workflow-demo.joist.json')).read_bytes()
shutil.copyfile(source/'export-reports.json',drawings/'export-reports.json')
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
excel = json.loads((logs/'independent-excel-check.json').read_text())
assert len(excel) == 8 and sorted(r['sheets'] for r in excel) == [9,9,10,10,10,12,13,13]
for result in excel:
    assert result['status'] == 'passed' and result['sha256'] == sha(source/result['file'])
shutil.copyfile(logs/'independent-excel-check.json',drawings/'independent-excel-check.json')

package = source/'Complete-Package'
manifest = json.loads((package/'manifest.json').read_text())
packagecheck = json.loads((logs/'independent-package-check.json').read_text())
assert packagecheck['status'] == 'passed' and packagecheck['drawings'] == 2
assert packagecheck['members'] == 36 and packagecheck['workbook_sheets'] == 10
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
assert markupcheck['workbook_sheets']==13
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
shutil.copytree(package,folder/'Complete-Package',dirs_exist_ok=True)
assert {p.name for p in (folder/'Complete-Package').iterdir()} == {p.name for p in package.iterdir()}
verification=folder/'Verification'
verification.mkdir(exist_ok=True)
for name in ('independent-package-check.json','independent-excel-check.json','release-build.log','regression-results.log','windows-publish.log','assembly-dwg-geometry.png','independent-assembly-check.json','metadata-summary-check.json','independent-girder-check.json','girder-reference-diagrams.png','girder-schedule.png','independent-markup-check.json','markup-1.png','markup-2.png','markup-3.png','markup-4.png','markup-5.png','independent-canvas-detail-check.json','canvas-detail-1.png','canvas-detail-2.png','canvas-detail-3.png','canvas-detail-4.png','canvas-detail-5.png','independent-reference-check.json'):
    shutil.copyfile(logs/name,verification/name)
shutil.copyfile('research/references/sji-2020-extraction.json',verification/'sji-2020-extraction.json')
shutil.copyfile(logs/'package-dwg/independent-checks.json',verification/'package-dwg-checks.json')
shutil.copyfile(metadata/'validation/independent-checks.json',verification/'metadata-boundary-checks.json')

(folder/'BUILD-STATUS.txt').write_text(f'''Build: V19 (0.19.0), self-contained single-file win-x64
Build date: 2026-10-22
Runtime: .NET 10 Windows Desktop included
Core/workspace/export regression checks: {tests[1]} passed, 0 failed
Release C#/XAML build: succeeded, zero warnings/errors
Windows x64 publish: succeeded
Independent LibreDWG 0.14: 13 samples, 2 package drawings and 128 metadata-boundary samples SUCCESS 0x0
Reader diagnostic warnings retained in verification reports
Independent Excel reconciliation: 8 workbooks, plus all package workbook cells
SJI reference: 6158 ASD K/LH rows, 228 designations, source/companion-table extraction checks passed
Independent decimal reference-demo calculations: 18 members, 3 interpolated spans, 15 self-weight additions, 3 L/480 cases
Package source/manifest/file hashes: passed
Recording citations: 402 resolve across 51 sessions
Independent geometry renders are not AutoCAD or WPF captures
Windows launch / pointer / keyboard / DPI review: pending
Target AutoCAD AUDIT/open/edit/save/reopen: pending
Complete structural rules, final templates and full-job acceptance: pending
This is a development review build, not a completed engineering release.
''')
(folder/'README.txt').write_text(r'''JOIST DETAILER - WINDOWS REVIEW BUILD V19 (0.19.0)

RUN ON X64 WINDOWS
1. Extract the ENTIRE JoistDetailer-Windows-CAD-v19.zip to a normal folder.
2. Open windows-cad-preview-v19 and double-click JoistDetailer.exe.
3. Keep Samples and ThirdParty beside the EXE. Do not run inside the ZIP.
The .NET 10 Windows Desktop runtime is included. This is an unsigned portable build.
A Windows EXE does not run directly on macOS.
If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.

START WITH ? > LOAD V19 SJI REFERENCE DEMO
18 synthetic joists: 12 exact-span cases, 3 interpolated spans and 3 L/480 cases.
Open Libraries > Engineering reference catalog to inspect the source and checks.
For another project, choose Use bundled SJI 2020 ASD K/LH reference data.
Select members, enter TL/LL, then set SJI span/self-weight/deflection inputs.
Published span = drawing reference length + the explicitly recorded adjustment.
Preview batch candidates with your series and minimum/maximum nominal depth.
Candidates are ranked by approximate weight, then depth, then designation.
Preview standard bearing-seat depths for horizontal standard end conditions.
Missing depths are filled by default; replacement of existing depths is explicit.
Apply each preview as one Undo operation. Re-mark changed fabrication properties.
See V19-REFERENCE-CHECKS.md for the full exercise and stated limits.

REFERENCE SCOPE
The bundled numeric reference adopts SJI 100-2020 / 45th Edition ASD K/LH tables.
6158 span rows, 228 designations; no network is required to use the reference.
Service TL includes joist self-weight or the table weight is added explicitly.
L/360 values are scaled for the entered live-load deflection criterion, capped at
ASD total capacity. Only adjacent one-foot span rows may be interpolated.
No extrapolation, LRFD, KCS, DLH, slope, uplift, concentrated-load, connection,
extension, bridging or erection-stability pass is inferred. End and load checks
are separate; table passes are not full structural approval.
Source pages, hashes and assumptions are retained. The source PDFs are not bundled.
Project engineering approval, full rules and AISC integration remain outstanding.

SAMPLE DRAWINGS AND WORKBOOKS
Sample-DWG/reference-workflow-demo.dwg and its paired 10-sheet workbook are new.
The SJI Table Inputs worksheet exposes spans, loads, capacities and source hashes.
13 native DWGs and 8 paired workbook/project examples are included.
Complete-Package contains the two-plan deliverables example exported by V19.
File > Export > Complete drawing package saves native DWGs, Excel BOM, source
project and a hash manifest. DWGs use inches at 1:1 with locked paper-space views.
CAD edits do not update the source project or BOM.

PREVIOUS DETAILING TOOLS
V18-CANVAS-DETAILS.md: canvas placement, snapping, label/reference grips.
V17-DETAILS.md: leaders, callouts, linked dimensions, end-reference diagrams.
V16-GIRDERS.md: girder panels, ends, marks and schedules.
V15-ASSEMBLIES.md / V14-DELIVERABLES.md / V13-DETAILING.md / V12-WORKFLOWS.md:
earlier assembly, plan, annotation, reference-import and issue workflows.

PROJECT COMPATIBILITY
V19 reads schemas 1-7. New reference inputs/catalogs save as schema 8.
Older builds reject schema 8. Keep separate copies when comparing versions.
Issued snapshots remain fixed; entered engineering values remain traceable.

VERIFY ON WINDOWS
Run Review-Windows-UI.cmd for the capture suite plus five V19 stages (68-72).
Reports go to %LOCALAPPDATA%\JoistDetailer\UI-Review.
The harness has not run on the macOS build host. Check launch, menus, typing,
selection, dragging, and 100%/150% display scaling on Windows.
Review DWGs in your AutoCAD version: AUDIT, edit/save/reopen and plot.
Verification contains build reports and independent DWG/Excel checks.

REMAINING RELEASE WORK
Full structural/end/slope/skew/bridging/girder rules; fabricated chord/web/connection
details; AISC reference integration; final shop identity and rounding conventions;
customer DWG/XLSX templates; complete sample-job engineer review; Windows/AutoCAD
qualification and performance; broader drafting gestures; installer/signing.
Deck is the separately scoped Phase 2. No completed-release claim is made.
''')
exe=folder/'JoistDetailer.exe'
data=exe.read_bytes()
offset=struct.unpack_from('<I',data,0x3c)[0]
assert data[:2] == b'MZ' and data[offset:offset+4] == b'PE\0\0'
assert struct.unpack_from('<H',data,offset+4)[0] == 0x8664
for sample in (folder/'Samples').glob('*.joist.json'):
    assert sample.read_bytes() == (Path('samples')/sample.name).read_bytes()
for name in ('ACadSharp-LICENSE.txt','CSUtilities-LICENSE.txt','README.md'):
    assert (folder/'ThirdParty'/name).read_bytes() == (Path('third-party')/name).read_bytes()
sums=''.join(sha(p)+'  '+p.relative_to(folder).as_posix()+'\n' for p in sorted(folder.rglob('*')) if p.is_file() and p.name!='SHA256SUMS.txt')
(folder/'SHA256SUMS.txt').write_text(sums)
archive=Path('dist/JoistDetailer-Windows-CAD-v19.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file(): z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel=line.split('  ',1)
        assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest() == expected
samplezip=Path('dist/JoistDetailer-DWG-Samples-v19.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for root in (drawings,folder/'Complete-Package'):
        for p in sorted(root.rglob('*')):
            if p.is_file(): z.write(p,p.relative_to(folder))
with zipfile.ZipFile(samplezip) as z: assert z.testzip() is None
result=dict(version='0.19.0',architecture='PE AMD64',regressions_passed=int(tests[1]),regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='13 samples + 2 package drawings + 128 metadata-boundary samples SUCCESS 0x0; diagnostic warnings retained',
    independent_excel_read='8 workbooks; 9/9/10/10/10/12/13/13 sheets; exact BOM, detail anchors, girder panels/ends, bridging anchors and metadata reconciliation passed',
    package_consistency='passed; 36 members, 2 plans, all workbook cells and file hashes match',
    sji_reference_rows=6158,sji_designations=228,independent_reference_demo='passed, 18 members',windows_ui_execution='pending',autocad_acceptance='pending',archive=str(archive.resolve()),
    archive_bytes=archive.stat().st_size,archive_sha256=sha(archive),exe_sha256=sha(exe),
    dwg_sample_zip=str(samplezip.resolve()),dwg_sample_zip_sha256=sha(samplezip))
Path('dist/v19-package-verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
