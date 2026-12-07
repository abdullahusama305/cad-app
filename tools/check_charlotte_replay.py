#!/usr/bin/env python3
"""Independent, exact-decimal reconciliation of the observed JE3.03 placement replay.

Uses only Python's standard library. Optional local LibreDWG readback checks actual
DWG geometry independently of the application's writer/reader implementation.
"""
import argparse
from collections import Counter
from decimal import Decimal as D
import hashlib
import json
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET
import zipfile

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory', type=Path, default=Path('outputs/dwg-v38/customer-replay'))
parser.add_argument('--reader', type=Path, help='Local LibreDWG dwgread executable (verification only)')
parser.add_argument('--report', type=Path, default=Path('research/reviews/v38/charlotte/independent-replay-check.json'))
args = parser.parse_args()
folder = args.directory
source_file = folder / 'charlotte-car-wash-replay.joist.json'
project = json.loads(source_file.read_text(), parse_float=D)
stations = list(map(D, ['6', '36', '66', '127.25', '188.5', '249.75', '311', '372.25', '433.5', '494.75', '524.75', '554.75']))
marks = ['J15', 'J16', 'J17'] + ['J18'] * 6 + ['J17', 'J16', 'J15']
supports = {s['Id']: s for s in project['Supports']}
assert len(project['Joists']) == 12 and len(supports) == 4
assert project['SchemaVersion'] == 24
assert Counter(j['PieceMark'] for j in project['Joists']) == Counter(marks)

def point(p):
    return D(p['X']['Inches']), D(p['Y']['Inches'])

def endpoint(link):
    s = supports[link['SupportId']]
    ax, ay = point(s['Start'])
    bx, by = point(s['End'])
    assert ax == bx and by > ay, 'This independent oracle uses observed north-directed walls only'
    assert D(s['Thickness']['Inches']) == 8
    assert link['Position'] == 0
    return ax - D(link['NormalOffset']['Inches']), ay + D(link['DistanceFromStart']['Inches'])

for j, y, mark in zip(project['Joists'], stations, marks):
    assert j['PieceMark'] == mark and not j['IsTemporaryMark']
    assert j['AutomaticMark']['PieceMark'] == mark
    assert endpoint(j['Placement']['Start']) == (D('320.75'), y)
    assert endpoint(j['Placement']['End']) == (D(0), y)
    d = j['Definition']
    assert d['Designation'] == '18KCS2'
    assert D(d['ReferenceLength']['Inches']) == D('320.75')
    assert D(d['Left']['TopExtension']['Inches']) == D(d['Right']['TopExtension']['Inches']) == 5
    assert D(d['HorizontalOverallLength']['Inches']) == D('330.75')
    assert d.get('SlopeGeometry') is None and d.get('Slope') is None

# Verify the source dimension chain without relying on generated coordinates.
assert D(6 + 30 + 30) + 7 * D('61.25') + D(30 + 30 + 6) == D('560.75')
assert D('320.75') + 16 == D('336.75') and D('560.75') + 16 == D('576.75')

ns = {'s': 'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
def workbook(path):
    with zipfile.ZipFile(path) as z:
        docs = [ET.fromstring(z.read(n)) for n in z.namelist() if n.startswith('xl/worksheets/') and n.endswith('.xml')]
        print_sheet = next(doc for doc in docs if any('JOIST BILL OF MATERIAL' in (t.text or '') for t in doc.findall('.//s:t', ns)))
        quantities = [int(c.find('s:v', ns).text) for c in print_sheet.findall('.//s:c', ns)
                      if c.attrib['r'].startswith('E') and c.find('s:f', ns) is None and c.find('s:v', ns) is not None]
        assert sum(quantities) == 12 and sorted(quantities) == [2, 2, 2, 6]
        assert sum(int(c.find('s:v', ns).text) for c in print_sheet.findall('.//s:c', ns)
                   if c.attrib['r'].startswith('E') and c.find('s:f', ns) is not None) == 12
        printed = [t.text for t in print_sheet.findall('.//s:t', ns)]
        assert all(m in printed for m in set(marks))
        assert '27\'-6 3/4"' in printed
        book = ET.fromstring(z.read('xl/workbook.xml'))
        assert 'Bearing Offsets' in [s.attrib['name'] for s in book.findall('.//s:sheet', ns)]
        return len(book.findall('.//s:sheet', ns))

sheet_count = workbook(folder / 'charlotte-car-wash-bom.xlsx')
package = folder / 'Package'
manifest = json.loads((package / 'manifest.json').read_text())
assert {f['Name'] for f in manifest['Files']} | {'manifest.json'} == {p.name for p in package.iterdir() if p.is_file()}
for f in manifest['Files']:
    assert Path(f['Name']).name == f['Name']
    data = (package / f['Name']).read_bytes()
    assert len(data) == f['Bytes'] and hashlib.sha256(data).hexdigest().upper() == f['Sha256']
assert (package / 'Source.joist.json').read_bytes() == source_file.read_bytes()
assert hashlib.sha256(source_file.read_bytes()).hexdigest().upper() == manifest['SourceSha256']
assert workbook(package / 'Joist-BOM.xlsx') == sheet_count
for s in manifest['Sheets']:
    assert not s['Options']['AllowDraft'] and s['Report']['CanExport'] and s['Report']['FitsSheet']
    assert s['Report']['PlacedJoists'] == 12 and s['Report']['UnplacedJoists'] == s['Report']['PendingMarks'] == 0

dwg_checks = []
if args.reader:
    target = args.report.parent / 'libredwg'
    target.mkdir(parents=True, exist_ok=True)
    for drawing in sorted(folder.glob('charlotte-car-wash-*.dwg')):
        result_file = target / (drawing.stem + '.json')
        run = subprocess.run([str(args.reader.resolve()), '-v2', '-O', 'JSON', '-o', str(result_file), str(drawing)], capture_output=True, text=True)
        log = run.stdout + run.stderr
        (target / (drawing.stem + '.log')).write_text(log)
        assert run.returncode == 0 and 'SUCCESS 0x0' in log and 'ERROR' not in log, str(drawing)
        cad = json.loads(result_file.read_text(), parse_float=D)
        assert cad['HEADER']['INSUNITS'] == 1
        objects = cad['OBJECTS']; handles = {o['handle'][-1]: o for o in objects}
        block = next(o for o in objects if o.get('object') == 'BLOCK_HEADER' and o.get('name') == '*Model_Space')
        model = [handles[h[-1]] for h in block.get('entities', [])]
        lines = [o for o in model if o.get('entity') == 'LINE' and handles[o['layer'][-1]]['name'] == 'JOISTS']
        assert len(lines) == 12
        assert {(D(str(l['start'][0])), D(str(l['start'][1])), D(str(l['end'][0])), D(str(l['end'][1]))) for l in lines} == {(D('320.75'), y, D(0), y) for y in stations}
        dims = [D(str(o['act_measurement'])) for o in model if o.get('entity') == 'DIMENSION_LINEAR']
        assert sorted(dims) == list(map(D, ['320.75', '336.75', '560.75', '576.75']))
        dwg_checks.append({'file': drawing.name, 'reader': 'LibreDWG', 'result': 'SUCCESS 0x0', 'joists': 12, 'dimensions': 4})

report = {'status': 'passed', 'scope': 'Charlotte car-wash placed-joist subset; not complete 91-joist project acceptance',
          'source_sha256': hashlib.sha256(source_file.read_bytes()).hexdigest(), 'placed_joists': 12, 'marks': dict(Counter(marks)),
          'wall_centerline_and_entered_face_offsets': 'passed', 'source_dimension_chains': 'passed', 'workbook_sheets': sheet_count,
          'package_files': len(manifest['Files']), 'package_hashes_and_source': 'passed', 'independent_dwg': dwg_checks or 'not requested',
          'engineering_signoff': 'not established', 'windows_ui_and_autocad_acceptance': 'not established'}
args.report.parent.mkdir(parents=True, exist_ok=True)
args.report.write_text(json.dumps(report, indent=2) + '\n')
print(json.dumps(report, indent=2))
