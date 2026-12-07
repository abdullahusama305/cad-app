#!/usr/bin/env python3
"""Independent V35 beam reference/display geometry, studs, levels and workbook checks."""
import argparse,hashlib,json
from pathlib import Path
from openpyxl import load_workbook
from check_sample_benchmark import inches
p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--directory',type=Path,default=Path('outputs/dwg-v35/beam-workflows'))
p.add_argument('--output',type=Path,default=Path('outputs/v35-verification/beam-workflow-check.json'))
a=p.parse_args();folder=a.directory;sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest();results=[]
for check in json.loads((folder/'validation/independent-checks.json').read_text()):
 f=folder/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(f)
 objects=json.loads((folder/'validation'/(f.stem+'.json')).read_text())['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
 block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space');model=[handles[h[-1]] for h in block['entities']]
 def role(o,name):return any(e.get('value')==name for e in o.get('eed',[]))
 beams=[o for o in model if role(o,'Beam')];assert len(beams)==2
 first=next(o for o in beams if o['start'][1]==0);assert first['start']==[12,0,0] and first['end']==[108,0,0]
 second=next(o for o in beams if o['start'][1]==360);assert second['start']==[0,360,0] and second['end']==[120,360,0]
 values=[e['value'] for e in first['eed'] if e.get('code')==0];split=values.index('JD_BEAM_RESOLVED')
 detail=json.loads(''.join(values[values.index('JD_BEAM_DETAIL')+1:split]));resolved=json.loads(''.join(values[split+1:]))
 assert detail['DrawnLengthPercent']==80 and detail['StudLayout']['Spacing']['Inches']==12
 assert resolved['Count']==10 and resolved['LeftLevel']['Inches']==144 and resolved['RightLevel']['Inches']==174
 assert resolved['Start']=={'X':{'Inches':0},'Y':{'Inches':0}} and resolved['End']=={'X':{'Inches':120},'Y':{'Inches':0}}
 circles=[o for o in model if role(o,'BeamStudSymbol')];assert len(circles)==8
 assert [o['center'] for o in circles]==[[x,0,0] for x in range(18,103,12)]
 assert all(o['entity']=='CIRCLE' and o['radius']==2.4 for o in circles)
 assert len([o for o in model if role(o,'BeamStudCross')])==16
 edges=[o for o in model if o.get('entity')=='LINE' and handles[o['layer'][-1]]['name']=='BEAMS' and not o.get('eed')]
 assert any(o['start']==[0,365,0] and o['end']==[120,365,0] for o in edges)
 assert any(o['start']==[0,355,0] and o['end']==[120,355,0] for o in edges)
 joists=[o for o in model if role(o,'JoistReferenceLine')];assert len(joists)==3 and all(o['end'][1]-o['start'][1]==360 for o in joists)
 results.append(dict(file=f.name,sha256=sha(f),status='passed',studs_total=10,stud_symbols_visible=8,checks='shortened display / full references, stud centers, linked levels, inverted HSS edges and unchanged joists'))
assert len(results)==2
f=folder/'beam-workflows.xlsx';w=load_workbook(f,data_only=False)
def entries(name):
 rows=list(w[name].values);return [dict(zip(rows[1],r)) for r in rows[2:]]
details=entries('Beam Details');b1,b2=details
assert b1['Gauge']=='2 3/4"' and b1['Stud quantity']==10 and b1['Left level']=='12\'-0"' and b1['Right level']=='14\'-6"'
assert b2['HSS invert dimensions']=='True' and b2['Gauge']=='' and b2['Stud quantity']==''
layout=entries('Beam Layout');assert len(layout)==2
assert layout[0]['Drawn percent']==80 and layout[0]['Drawn start X']=='1\'-0"' and layout[0]['Drawn end X']=='9\'-0"'
assert layout[0]['Left level reference']=='Beam study' and layout[0]['Right level reference']=='High level' and layout[0]['Right offset']=='-6"'
assert layout[0]['Gauge source']=='Published Gage' and layout[1]['Displayed width']=='10"'
stations=entries('Beam Stud Layout');assert len(stations)==10 and [r['Number'] for r in stations]==list(range(1,11))
assert [inches(r['Station']) for r in stations]==list(range(6,115,12))
assert all(inches(r['Global X'])==inches(r['Station']) and inches(r['Global Y'])==0 and r['Symbol']=='S1' for r in stations)
assert w['Joist BOM Print']['E7'].value=='=SUM(E6:E6)' and load_workbook(f,data_only=True)['Joist BOM Print']['E7'].value==3
report=dict(status='passed',samples=results,workbooks=[dict(file=f.name,sha256=sha(f),status='passed',checks='published gauge, manual/derived quantity, all ten stations, linked absolute elevations, reference names/offsets, inverted width and print total')],windows_ui='not run',autocad_acceptance='not run')
a.output.write_text(json.dumps(report,indent=2)+'\n');print('PASS: two native DWGs and one workbook; 10 calculated studs / 8 visible, linked elevations, exact display endpoints, HSS width and quantity conservation.')
