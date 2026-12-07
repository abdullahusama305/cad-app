#!/usr/bin/env python3
"""Independently reconcile V19 table calculations against pinned CSV facts and XLSX."""
import argparse, csv, hashlib, json
from collections import defaultdict, Counter
from decimal import Decimal as D
from pathlib import Path
import openpyxl

p=argparse.ArgumentParser(); p.add_argument('--directory',type=Path,required=True); p.add_argument('--report',type=Path,required=True); a=p.parse_args()
stem='reference-workflow-demo'; folder=a.directory
source=folder/(stem+'.joist.json'); wbfile=folder/(stem+'.xlsx'); dwg=folder/(stem+'.dwg')
project=json.loads(source.read_text(),parse_float=D)
table=defaultdict(dict)
csvfile=Path('src/JoistDetailer.Core/ReferenceData/sji-2020-asd.csv')
for r in csv.DictReader(csvfile.open()): table[r['designation']][D(r['span_inches'])]=r
wb=openpyxl.load_workbook(wbfile,data_only=False)
assert len(wb.sheetnames)==11 and 'SJI Table Inputs' in wb.sheetnames
data=list(wb['SJI Table Inputs'].values); rows=[dict(zip(data[1],r)) for r in data[2:]]
assert len(rows)==len(project['Joists'])==18
by_mark={r['Mark']:r for r in rows}
interpolated=0; weight_added=0; strict=0
def capacity(designation,span,inputs):
    spans=table[designation]; lo=max((s for s in spans if s<=span),default=None); hi=min((s for s in spans if s>=span),default=None)
    if lo is None or hi is None: return None
    assert lo==hi or hi-lo==12
    t=D(0) if lo==hi else (span-lo)/(hi-lo)
    def v(key): return D(spans[lo][key])+(D(spans[hi][key])-D(spans[lo][key]))*t
    tl=v('total_plf'); red=v('deflection_l360_plf'); weight=v('weight_plf')
    return tl,red,weight,min(tl,red*360/D(inputs['LiveDeflectionRatio'])),lo!=hi
for j in project['Joists']:
    d=j['Definition']; inputs=d['TableInputs']; span=D(d['ReferenceLength']['Inches'])+D(inputs['SpanAdjustment']['Inches'])
    tl,red,weight,allowed,between=capacity(d['Designation'],span,inputs)
    total=D(d['Loads']['TotalPlf'])+(0 if inputs['TotalIncludesSelfWeight'] else weight); live=D(d['Loads']['LivePlf'])
    assert total<=tl and live<=allowed
    candidates=[]
    for designation in table:
        if not designation.startswith('24K'): continue
        value=capacity(designation,span,inputs)
        if value:
            cap,_,wt,ll,_=value
            if D(d['Loads']['TotalPlf'])+(0 if inputs['TotalIncludesSelfWeight'] else wt)<=cap and live<=ll: candidates.append((wt,designation))
    assert d['Designation']==min(candidates)[1]
    row=by_mark[j['PieceMark']]
    for key,value in [('Published span inches',span),('Checked TL plf',total),('Table TL capacity plf',tl),('Table L360 load plf',red),('Approx weight plf',weight),('Allowed LL plf',allowed)]:
        assert D(str(row[key]))==value,(j['PieceMark'],key,row[key],value)
    assert row['Interpolated']==str(between) and row['Status']=='Valid'
    assert row['Source PDF SHA256']==project['Catalog']['SourceSha256']
    assert row['Catalog fingerprint'] and len(row['Catalog fingerprint'])==64
    assert D(d['Left']['BearingDepth']['Inches'])==D('2.5')==D(d['Right']['BearingDepth']['Inches'])
    assert j['ReferenceSelection'] and j['AutomaticMark'] and not j['IsTemporaryMark']
    interpolated+=between; weight_added+=not inputs['TotalIncludesSelfWeight']; strict+=D(inputs['LiveDeflectionRatio'])==480
assert (interpolated,weight_added,strict)==(3,15,3)
cad=json.loads((folder/'validation'/(stem+'.json')).read_text()); objects=cad['OBJECTS']; handles={o['handle'][-1]:o for o in objects}
model=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
entities=[handles[h[-1]] for h in model['entities']]
assert sum(o.get('entity')=='LINE' and handles[o['layer'][-1]]['name']=='JOISTS' for o in entities)==18
sha=lambda file:hashlib.sha256(file.read_bytes()).hexdigest()
report=dict(status='passed',members=18,workbook_sheets=11,interpolated=interpolated,self_weight_added=weight_added,stricter_deflection=strict,
    designations=dict(Counter(j['Definition']['Designation'] for j in project['Joists'])),source_rows=sum(len(v) for v in table.values()),
    csv_sha256=sha(csvfile),project_sha256=sha(source),workbook_sha256=sha(wbfile),dwg_sha256=sha(dwg),
    checks=['decimal load/deflection interpolation','self-weight treatment','lowest-weight 24K candidate within specified limits','standard seat values','workbook numeric values and source hash','independent DWG member count'])
a.report.write_text(json.dumps(report,indent=2)+'\n'); print(json.dumps(report,indent=2))
