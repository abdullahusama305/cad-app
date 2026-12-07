#!/usr/bin/env python3
"""Independently reconcile a generated package, manifest, source and workbook."""
from pathlib import Path
from collections import Counter
import argparse, hashlib, json
import openpyxl

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory', type=Path, default=Path('outputs/dwg-v14/Complete-Package'))
parser.add_argument('--source', type=Path, default=Path('outputs/dwg-v14/deliverables-workflow-demo.joist.json'))
parser.add_argument('--report', type=Path, default=Path('outputs/v14-verification/independent-package-check.json'))
args = parser.parse_args()
folder = args.directory
manifest = json.loads((folder/'manifest.json').read_text())
assert manifest['FormatVersion'] == 1
assert {f['Name'] for f in manifest['Files']} | {'manifest.json'} == {p.name for p in folder.iterdir()}
for f in manifest['Files']:
    assert Path(f['Name']).name == f['Name']
    data = (folder/f['Name']).read_bytes()
    assert len(data) == f['Bytes']
    assert hashlib.sha256(data).hexdigest().upper() == f['Sha256']
source = (folder/'Source.joist.json').read_bytes()
assert source == args.source.read_bytes()
assert hashlib.sha256(source).hexdigest().upper() == manifest['SourceSha256']
project = json.loads(source)
assert project['ProjectName'] == manifest['ProjectName']
assert {s['Plan'] for s in manifest['Sheets']} == {p['Name'] for p in project['Plans']}
for sheet in manifest['Sheets']:
    report = sheet['Report']
    assert not sheet['Options']['AllowDraft'] and report['CanExport'] and report['FitsSheet']
    assert report['UnplacedJoists'] == report['PendingMarks'] == 0
    assert report['PlacedJoists'] == sum(j['PlanId'] == sheet['Plan'] for j in project['Joists'])
w = openpyxl.load_workbook(folder/'Joist-BOM.xlsx', data_only=False)
assert len(w.sheetnames) == 11 and w.sheetnames[-1] == 'Plan Register'
data = list(w['Joist BOM'].values)
rows = [dict(zip(data[2], r)) for r in data[3:] if any(v is not None for v in r)]
assert {r['Mark']:r['Qty'] for r in rows} == Counter(j['PieceMark'] for j in project['Joists'])
# Package and individual workbook contain the identical complete-project cell data.
reference = openpyxl.load_workbook(args.source.with_suffix('').with_suffix('.xlsx'), data_only=False)
assert w.sheetnames == reference.sheetnames
for name in w.sheetnames:
    assert list(w[name].values) == list(reference[name].values), name
result = dict(status='passed',manifest_sha256=hashlib.sha256((folder/'manifest.json').read_bytes()).hexdigest(),
    source_sha256=hashlib.sha256(source).hexdigest(),files=len(manifest['Files']),drawings=len(manifest['Sheets']),
    workbook_sheets=len(w.sheetnames),members=len(project['Joists']),
    checks=['every file byte count and SHA256','complete manifest membership','exact source snapshot',
            'ordinary export readiness and per-plan member counts','full BOM quantities','all workbook cells match individual export'])
args.report.write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
