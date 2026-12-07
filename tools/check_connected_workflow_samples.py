#!/usr/bin/env python3
"""Independent V36 depth text, joist elevation/identity metadata and workbook checks."""
import argparse,hashlib,json
from pathlib import Path
from openpyxl import load_workbook
from check_sample_benchmark import inches
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--directory',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args()
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest();results=[]
for check in json.loads((a.directory/'validation/independent-checks.json').read_text()):
 f=a.directory/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(f)
 objects=json.loads((a.directory/'validation'/(f.stem+'.json')).read_text())['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
 block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space');model=[handles[h[-1]] for h in block['entities']]
 def role(o,name):return any(e.get('value')==name for e in o.get('eed',[]))
 joists=sorted((o for o in model if role(o,'JoistReferenceLine')),key=lambda o:o['start'][0]);assert len(joists)==3
 for i,o in enumerate(joists):
  assert o['start']==[i*60,0,0] and o['end']==[i*60,360,0]
  values=[e['value'] for e in o['eed'] if e.get('code')==0];data=json.loads(''.join(values[values.index('JD_JOIST_WORKFLOWS')+1:]))
  assert data['DesignMark']=='DJ'+str(i+1) and data['LeftElevation']['Inches']==144+i*15 and data['RightElevation']['Inches']==144
  assert data['SlopeGeometry']['Rise']['Inches']==-i*15 and data['AttachmentCount']==(2 if i==1 else 1)
  assert len(data['Signature'])==64 and len(data['BridgingFingerprint'])==64 and data['BeamSlopeLink']['LeftOffset']['Inches']==0
 texts=[o.get('text_value',o.get('text','')) for o in model if o.get('entity') in ('TEXT','MTEXT')]
 assert '(3) 24"' in texts
 for mark in ('DJ1','DJ2','DJ3'):assert any(mark in t for t in texts)
 results.append(dict(file=f.name,sha256=sha(f),status='passed',checks='native depth bar text, assigned design labels, original plan geometry, interpolated elevation/rise, bridge attachment counts and fingerprints'))
assert len(results)==2
f=a.directory/'connected-workflows.xlsx';w=load_workbook(f,data_only=False)
def entries(name):
 rows=list(w[name].values);return [dict(zip(rows[1],r)) for r in rows[2:]]
levels=entries('Joist Bearing Levels');assert len(levels)==3
for i,r in enumerate(levels):
 assert r['Mark']=='DJ'+str(i+1) and inches(r['Left bearing elevation'])==144+i*15 and inches(r['Right bearing elevation'])==144 and inches(r['Rise'])==-i*15
marks=entries('Design Marks');assert [r['Piece mark'] for r in marks]==['DJ1','DJ2','DJ3'] and all(r['Piece mark']==r['Design mark'] for r in marks)
attachments=entries('Bridging Attachments');assert len(attachments)==4
assert [r['Mark'] for r in attachments]==['DJ1','DJ2','DJ2','DJ3']
assert all(inches(r['Station'])==120 and inches(r['Adjacent bay'])==60 and r['Type']=='001' and r['Quantity']==1 for r in attachments)
assert {r['Side from start'] for r in attachments}=={'Left','Right'}
assert [w['Joist BOM Print'][f'H{i}'].value for i in range(6,9)]==['0 in/ft','-0.5 in/ft','-1 in/ft']
assert w['Joist BOM Print']['E9'].value=='=SUM(E6:E8)' and load_workbook(f,data_only=True)['Joist BOM Print']['E9'].value==3
report=dict(status='passed',samples=results,workbooks=[dict(file=f.name,sha256=sha(f),status='passed',checks='three linked bearing rows, three design marks, four linked attachments, signed rises and print total')],windows_ui='not run',autocad_acceptance='not run')
a.output.write_text(json.dumps(report,indent=2)+'\n');print('PASS: two native DWGs and one workbook; depth text, design marks, linked bearing elevations and bridging piece identity.')
