#!/usr/bin/env python3
"""Independently read V37 native row geometry, saved reference records and XLSX results."""
import argparse, hashlib, json
from pathlib import Path
from openpyxl import load_workbook
from check_sample_benchmark import inches
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--directory',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args()
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest();results=[]
for check in json.loads((a.directory/'validation/independent-checks.json').read_text()):
 f=a.directory/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(f)
 objects=json.loads((a.directory/'validation'/(f.stem+'.json')).read_text())['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
 block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space');model=[handles[h[-1]] for h in block['entities']]
 rows=[]
 for o in model:
  values=[e['value'] for e in o.get('eed',[]) if e.get('code')==0]
  if o.get('entity')!='LINE' or 'JD_BRIDGING_REFERENCE' not in values:continue
  d=json.loads(''.join(values[values.index('JD_BRIDGING_REFERENCE')+1:]));r=d['Reference'];v=r['Result']
  assert d['Status'].startswith('CURRENT') and r['RowCount']==4 and r['Designation']=='24K10' and r['Span']['Inches']==360
  assert r['Inputs']['TopChordRy']['Inches']==.5 and 'Synthetic' in r['Inputs']['PropertySource'] and r['Inputs']['ConfirmLevel']
  assert v['TableRows']==2 and v['Rows']==4 and v['MaximumSpacing']['Inches']==81.24 and v['DrawingSpacing']['Inches']==72
  assert v['HorizontalForcePounds']==450 and v['DiagonalForcePounds']==113 and len(r['Fingerprint'])==64
  assert 'a84bcb969d277e78a78fa30b6eed00b61888c8c601416483f2e948d7649695c9' in r['Source']
  rows.append((o['start'],o['end'],r['RunId']))
 assert len(rows)==4 and len({r[2] for r in rows})==1
 assert {r[0][1] for r in rows}=={72,144,216,288}
 assert all(s[2]==e[2]==0 and s[1]==e[1] and abs(s[0]-e[0])==120 for s,e,_ in rows)
 results.append(dict(file=f.name,sha256=sha(f),status='passed',checks='four editable transverse rows at four stations, pinned source hash, exact spacing/counts/force demands, explicit property source and current run metadata'))
assert len(results)==2
f=a.directory/'bridging-reference.xlsx';w=load_workbook(f,data_only=False);rows=list(w['Bridging References'].values);records=[dict(zip(rows[1],row)) for row in rows[2:]]
assert len(records)==4 and {r['Tag'] for r in records}=={'BR-1','BR-2','BR-3','BR-4'}
for r in records:
 assert r['Status'].startswith('CURRENT') and r['Saved row count']==4 and r['Table minimum rows']==2
 assert inches(r['Top chord ry'])==.5 and inches(r['Saved span'])==360 and r['Maximum spacing']=='81.24\"' and inches(r['Regular spacing'])==72
 assert r['Quantity']==4 and r['Table horizontal force lb']==450 and r['Table diagonal force lb']==113 and r['Designation']=='24K10'
 assert r['Reference weld']=='1/8 x 1 in' and len(r['Fingerprint'])==64 and 'Synthetic' in r['Property source']
assert any('a84bcb969d277e78a78fa30b6eed00b61888c8c601416483f2e948d7649695c9' in str(row[1]) for row in w['Bridging Sources'].values)
assert w['Joist BOM Print']['E9'].value=='=SUM(E6:E8)' and load_workbook(f,data_only=True)['Joist BOM Print']['E9'].value==3
report=dict(status='passed',samples=results,workbooks=[dict(file=f.name,sha256=sha(f),status='passed',checks='four saved reference records, exact row/spacing/force values, quantity four per row and print total three')],windows_ui='not run',autocad_acceptance='not run')
a.output.write_text(json.dumps(report,indent=2)+'\n');print('PASS: two DWGs and one workbook; bridging geometry, reference calculations, source and status.')
