#!/usr/bin/env python3
"""Package V16 after release tests, independent export checks and Windows publish."""
from pathlib import Path
import hashlib, json, re, shutil, struct, zipfile

folder = Path('dist/windows-cad-preview-v16')
logs = Path('outputs/v16-verification')
source = Path('outputs/dwg-v16')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
build = (logs/'release-build.log').read_text()
assert all(s in build for s in ('Build succeeded.','0 Warning(s)','0 Error(s)'))
tests = re.search(r'\n(\d+) passed; (\d+) failed\.',(logs/'regression-results.log').read_text())
assert tests and int(tests[1]) >= 274 and tests[2] == '0'
publish = (logs/'windows-publish.log').read_text()
assert 'error ' not in publish.lower() and 'windows-cad-preview-v16' in publish
assert '<Version>0.16.0</Version>' in Path('src/JoistDetailer.Desktop/JoistDetailer.Desktop.csproj').read_text()

for src,dest in [
    ('docs/15-windows-preview.md','WINDOWS-REVIEW.md'),
    ('docs/16-ui-frame-parity.md','UI-FRAME-REVIEW.md'),
    ('docs/20-native-dwg-export.md','DWG-COMPATIBILITY.md'),
    ('docs/21-completion-workflows.md','V12-WORKFLOWS.md'),
    ('docs/22-detailing-tools.md','V13-DETAILING.md'),
    ('docs/23-plans-schedules-packages.md','V14-DELIVERABLES.md'),
    ('docs/24-assemblies-and-linked-bridging.md','V15-ASSEMBLIES.md'),
    ('docs/25-girder-detailing.md','V16-GIRDERS.md'),
    ('samples/reference-catalog.schema.json','reference-catalog.schema.json'),
    ('tools/review_windows.cmd','Review-Windows-UI.cmd')]:
    shutil.copyfile(src,folder/dest)

drawings = folder/'Sample-DWG'
drawings.mkdir(exist_ok=True)
reports = json.loads((source/'export-reports.json').read_text())
independent = json.loads((source/'validation/independent-checks.json').read_text())
assert len(reports) == len(independent) == 10
assert {r['file'] for r in independent} == {name+'.dwg' for name in reports}
for result in independent:
    assert sha(source/result['file']) == result['sha256']
    assert result['reader_status'] == 'SUCCESS 0x0'
    assert (source/result['file']).read_bytes()[:6] in (b'AC1027',b'AC1032')
    shutil.copyfile(source/result['file'],drawings/result['file'])
for stem in ('completion','detailing','deliverables','assembly','girder'):
    for suffix in ('.joist.json','.xlsx'):
        name=stem+'-workflow-demo'+suffix
        shutil.copyfile(source/name,drawings/name)
    assert (source/(stem+'-workflow-demo.joist.json')).read_bytes() == (folder/'Samples'/(stem+'-workflow-demo.joist.json')).read_bytes()
shutil.copyfile(source/'export-reports.json',drawings/'export-reports.json')
shutil.copyfile(source/'validation/independent-checks.json',drawings/'independent-checks.json')
excel = json.loads((logs/'independent-excel-check.json').read_text())
assert len(excel) == 5 and sorted(r['sheets'] for r in excel) == [9,9,10,10,12]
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
shutil.copytree(package,folder/'Complete-Package',dirs_exist_ok=True)
assert {p.name for p in (folder/'Complete-Package').iterdir()} == {p.name for p in package.iterdir()}
verification=folder/'Verification'
verification.mkdir(exist_ok=True)
for name in ('independent-package-check.json','independent-excel-check.json','release-build.log','regression-results.log','windows-publish.log','assembly-dwg-geometry.png','independent-assembly-check.json','metadata-summary-check.json','independent-girder-check.json','girder-reference-diagrams.png','girder-schedule.png'):
    shutil.copyfile(logs/name,verification/name)
shutil.copyfile(logs/'package-dwg/independent-checks.json',verification/'package-dwg-checks.json')
shutil.copyfile(metadata/'validation/independent-checks.json',verification/'metadata-boundary-checks.json')

(folder/'BUILD-STATUS.txt').write_text(f'''Build: V16 (0.16.0), self-contained single-file win-x64
Build date: 2026-10-17
Runtime: .NET 10 Windows Desktop included
Core/workspace/export regression checks: {tests[1]} passed, 0 failed
Release C#/XAML build: succeeded, zero warnings/errors
Windows x64 publish: succeeded
Independent LibreDWG 0.14: ten samples, two package drawings and 128 metadata-boundary samples SUCCESS 0x0
Reader diagnostic warnings retained in verification reports
Independent Excel reconciliation: five workbooks, plus all package workbook cells
Package source/manifest/file hashes: passed
Recording citations: 395 resolve across 51 sessions
Assembly/girder images: independent DWG geometry renders inspected; not an AutoCAD capture
Windows execution / pointer / keyboard / WPF visual review: pending
Target AutoCAD AUDIT/open/edit/save/reopen: pending
Production engineering data/rules, final templates and full-job acceptance: pending
This is a development review build, not a completed engineering release.
''')
(folder/'README.txt').write_text(r'''JOIST DETAILER - WINDOWS REVIEW BUILD V16 (0.16.0)

RUN ON X64 WINDOWS
1. Extract the ENTIRE JoistDetailer-Windows-CAD-v16.zip to a normal folder.
2. Open windows-cad-preview-v16 and double-click JoistDetailer.exe.
3. Keep Samples and ThirdParty beside the EXE. Do not run inside the ZIP.
The .NET 10 Windows Desktop runtime is included. This is an unsigned portable build.
A Windows EXE does not run directly on macOS.
If startup fails, check %LOCALAPPDATA%\JoistDetailer\startup-error.log.

START WITH ? > LOAD V16 GIRDER DEMO
18 synthetic joists and two detailed girders; 18 stations per girder.
G1 retains the originally issued values; G2 has one changed total load.
Tools > Girder detailing and marks: edit recorded depth, end details, panel
stations, optional TL/LL kips and fixed note revisions. Preview before applying.
Read attached joist bearing stations proposes locations only, with unknown loads.
Tools > Mark / re-mark girders: choose scope, prefix and start; preview/apply.
Changed records require re-marking. Issued labels and joist labels are reserved.
Place live girder schedules and reference diagrams from the girder manager.
Diagrams show recorded span/depth/stations/loads/end values, not fabricated webs.
See V16-GIRDERS.md for the test exercise, limits and remaining engineering work.

SAMPLE DRAWINGS AND WORKBOOKS
Sample-DWG/girder-workflow-demo.dwg and its paired 12-sheet workbook are new.
Ten individual native DWGs and five workbook/project examples are included.
Complete-Package contains the two-plan deliverables demo exported by V16.
File > Export > Complete drawing package saves separate native DWGs, complete
Excel BOM, editable project source and a file hash manifest in a new folder.
The DWGs use inches at 1:1 with locked paper-space viewports.
CAD edits do not update the source project or BOM.

EARLIER TOOLS
? > Load V15 assembly demo: rotation/mirroring, reversed ends, linked bridging.
? > Load V14 deliverables demo: plans, sheet settings and live schedules.
V15-ASSEMBLIES.md, V14-DELIVERABLES.md, V13-DETAILING.md and V12-WORKFLOWS.md
cover earlier editing, end-template, catalog, annotation and issue workflows.

PROJECT COMPATIBILITY
Schema 6 stores detailed girders and their drawing annotations. V16 reads 1-5.
Older builds reject schema 6. Save separate copies when comparing releases.
Issued snapshots remain fixed. Loads and dimensions are entered, not designed.
No approved production engineering catalog is bundled.

VERIFY ON WINDOWS
Run Review-Windows-UI.cmd for 56 WPF captures and workflow checks.
Reports go to %LOCALAPPDATA%\JoistDetailer\UI-Review.
The harness has not run on the macOS build host. Check launch, menus, typing,
selection and dragging at 100% and 150% display scaling on Windows.
Review the DWGs in your AutoCAD version: AUDIT, edit/save/reopen and plot.
Verification contains build/export reports and independently rendered geometry.
These images are not Windows or AutoCAD screenshots.

REMAINING RELEASE WORK
Approved engineering tables and end/slope/skew/bridging/girder rules; fabricated
chord/web/connection details; final shop identity and rounding conventions;
customer DWG/XLSX templates; full-job engineer acceptance; Windows/AutoCAD
qualification; installer/signing. Deck is Phase 2. This is a test build.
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
archive=Path('dist/JoistDetailer-Windows-CAD-v16.zip')
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for p in sorted(folder.rglob('*')):
        if p.is_file(): z.write(p,p.relative_to(folder.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for line in sums.splitlines():
        expected,rel=line.split('  ',1)
        assert hashlib.sha256(z.read(folder.name+'/'+rel)).hexdigest() == expected
samplezip=Path('dist/JoistDetailer-DWG-Samples-v16.zip')
with zipfile.ZipFile(samplezip,'w',zipfile.ZIP_DEFLATED) as z:
    for root in (drawings,folder/'Complete-Package'):
        for p in sorted(root.rglob('*')):
            if p.is_file(): z.write(p,p.relative_to(folder))
with zipfile.ZipFile(samplezip) as z: assert z.testzip() is None
result=dict(version='0.16.0',architecture='PE AMD64',regressions_passed=int(tests[1]),regressions_failed=0,
    release_build='passed, zero warnings/errors',publish='passed',zip_crc='passed',packaged_hashes='passed',
    independent_dwg_reads='10 samples + 2 package drawings + 128 metadata-boundary samples SUCCESS 0x0; diagnostic warnings retained',
    independent_excel_read='5 workbooks; 9/9/10/10/12 sheets; exact BOM, girder panels/ends, bridging anchors and metadata reconciliation passed',
    package_consistency='passed; 36 members, 2 plans, all workbook cells and file hashes match',
    windows_ui_execution='pending',autocad_acceptance='pending',archive=str(archive.resolve()),
    archive_bytes=archive.stat().st_size,archive_sha256=sha(archive),exe_sha256=sha(exe),
    dwg_sample_zip=str(samplezip.resolve()),dwg_sample_zip_sha256=sha(samplezip))
Path('dist/v16-package-verification.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
