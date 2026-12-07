#!/usr/bin/env python3
"""Independently read detailing exports with openpyxl and reconcile source projects."""
from collections import Counter
from decimal import Decimal
from fractions import Fraction
from pathlib import Path
import argparse, hashlib, json
import openpyxl

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory', type=Path, default=Path('outputs/dwg-v13'))
parser.add_argument('--report', type=Path, default=Path('outputs/v13-verification/independent-excel-check.json'))
args=parser.parse_args()
folder=args.directory
results = []

def inches(text):
    text = str(text).strip().replace('−', '-')
    sign = -1 if text.startswith('-') else 1
    text = text.lstrip('-')
    feet = Fraction(0)
    if "'" in text:
        a, text = text.split("'", 1)
        feet = Fraction(a)*12
        text = text.lstrip('- ')
    text = text.rstrip('"').strip()
    value = sum((Fraction(v) for v in text.split()), Fraction(0)) if text else 0
    return sign*(feet+value)

def rows(sheet, header_row):
    data = list(sheet.values)
    return [dict(zip(data[header_row-1], row)) for row in data[header_row:] if any(v is not None for v in row)]

stems=['completion-workflow-demo','detailing-workflow-demo']
if (folder/'deliverables-workflow-demo.xlsx').exists(): stems.append('deliverables-workflow-demo')
if (folder/'assembly-workflow-demo.xlsx').exists(): stems.append('assembly-workflow-demo')
if (folder/'girder-workflow-demo.xlsx').exists(): stems.append('girder-workflow-demo')
if (folder/'markup-workflow-demo.xlsx').exists(): stems.append('markup-workflow-demo')
if (folder/'canvas-detail-workflow-demo.xlsx').exists(): stems.append('canvas-detail-workflow-demo')
if (folder/'reference-workflow-demo.xlsx').exists(): stems.append('reference-workflow-demo')
if (folder/'slope-skew-workflow-demo.xlsx').exists(): stems.append('slope-skew-workflow-demo')
if (folder/'connection-workflow-demo.xlsx').exists(): stems.append('connection-workflow-demo')
if (folder/'review-workflow-demo.xlsx').exists(): stems.append('review-workflow-demo')
for stem in stems:
    file = folder/(stem+'.xlsx')
    p = json.loads((folder/(stem+'.joist.json')).read_text(), parse_float=Decimal)
    w = openpyxl.load_workbook(file, data_only=False)
    assert w.sheetnames == ['Joist BOM','Note Library','End Detail Library','Support Schedule','Reference Checks','Issue History','Bridging Schedule','Drawing Annotations','Member Details']+(['Girder BOM','Girder Panels'] if any(s.get('GirderDetail') for s in p['Supports']) else [])+(['Detail References'] if any(a.get('IsDetailMarkup') for a in p['Annotations']) else [])+(['SJI Table Inputs'] if (p.get('Catalog') or {}).get('Calculation')==1 else [])+(['Slope and Skew'] if any(j['Definition'].get('SlopeGeometry') or j['Definition'].get('EndSkew') for j in p['Joists']) else [])+(['Seat Connections','Bolt Holes','Seat Welds','Connection Quantities'] if any(e.get('Connection') for j in p['Joists'] for e in (j['Definition']['Left'],j['Definition']['Right'])) else [])+(['Seat Depth References'] if any(e.get('DepthReference') for j in p['Joists'] for e in (j['Definition']['Left'],j['Definition']['Right'])) else [])+['Designation Audit']+(['Plan Register'] if p.get('Plans') else [])
    bom = rows(w['Joist BOM'], 3)
    counts = Counter(j['PieceMark'] for j in p['Joists'])
    assert {r['Mark']:r['Qty'] for r in bom} == counts
    for row in bom:
        d = next(j['Definition'] for j in p['Joists'] if j['PieceMark']==row['Mark'])
        expected = Fraction(d['ReferenceLength']['Inches'])+Fraction(d['Left']['TopExtension']['Inches'])+Fraction(d['Right']['TopExtension']['Inches'])
        assert inches(row['Horizontal OAL']) == expected
    supports = rows(w['Support Schedule'], 2)
    assert len(supports) == len(p['Supports'])
    by_name = {(s['PlanId'],s['Name']):s for s in p['Supports']}
    for row in supports:
        s = by_name[row['Plan'],row['Name']]
        for col, point, axis in [('Start X','Start','X'),('Start Y','Start','Y'),('End X','End','X'),('End Y','End','Y')]:
            assert inches(row[col]) == Fraction(s[point][axis]['Inches'])
        for col, field in [('Start column','StartColumn'),('End column','EndColumn')]:
            assert (s[field]['ColumnId'] in row[col]) if s.get(field) else row[col] in ('',None)
    details = rows(w['Member Details'],2)
    by_id = {j['Id']:j for j in p['Joists']}
    for row in details:
        j = by_id[row['ID']]
        assert row['Left follows current'] == str(j['FollowLeftTemplate'])
        assert row['Right follows current'] == str(j['FollowRightTemplate'])
    assert len(details) == len(p['Joists'])
    assert len(rows(w['Drawing Annotations'],2)) == len(p['Annotations'])
    assert len(rows(w['Issue History'],2)) == sum(len(i['Pieces'])+sum(s.get('GirderDetail') is not None for s in json.loads(i['SnapshotJson'])['Supports']) for i in p['Issues'])
    if stem.startswith('detailing'):
        condition = rows(w['End Detail Library'],1)[0]
        assert condition['Condition code']=='TEST-BEAM' and condition['Applicable supports']=='Beam'
        bridge = rows(w['Bridging Schedule'],2)[0]
        assert bridge['Plane']=='Both' and bridge['Division']=='01'
        assert any(r['Type']=='SupportDimensions' and 'B1' in r['Linked members'] and 'B2' in r['Linked members'] for r in rows(w['Drawing Annotations'],2))
    if p.get('Plans'):
        register = rows(w['Plan Register'],2)
        assert len(register)==len(p['Plans'])
        for row in register:
            plan=next(t for t in p['Plans'] if t['Name']==row['Plan'])
            assert row['Sheet']==plan['SheetNumber'] and row['Revision']==plan['Revision']
            if plan.get('Elevation') is not None:
                assert inches(row['Elevation'])==Fraction(plan['Elevation']['Inches'])
            else:
                assert row['Elevation'] in ('',None)
            assert int(row['Joists'])==sum(j['PlanId']==plan['Name'] for j in p['Joists'])
        assert sum(int(r['Joists']) for r in register)==len(p['Joists'])
    result = dict(file=file.name,sha256=hashlib.sha256(file.read_bytes()).hexdigest(),reader='openpyxl '+openpyxl.__version__,status='passed',sheets=len(w.sheetnames),members=sum(counts.values()),bom_groups=len(counts),support_rows=len(supports),checks=['exact BOM quantities and lengths','support coordinates and column references','follow-current metadata','annotation and archived-piece counts'])
    results.append(result)
    print('PASS',file.name, len(w.sheetnames),'sheets;',sum(counts.values()),'members; exact lengths and metadata reconcile')
args.report.write_text(json.dumps(results,indent=2)+'\n')
