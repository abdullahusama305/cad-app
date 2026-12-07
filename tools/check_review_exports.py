#!/usr/bin/env python3
"""Independent source-index, rotated-reference, native DWG and workbook checks."""
import argparse,hashlib,json,math
from collections import Counter
from pathlib import Path
import openpyxl
from PIL import Image,ImageDraw,ImageFont
ap=argparse.ArgumentParser();ap.add_argument('--directory',type=Path,required=True);ap.add_argument('--output',type=Path,required=True);a=ap.parse_args();folder=a.directory;out=a.output
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
records=json.loads(Path('src/JoistDetailer.Core/ReferenceData/approved-designations.json').read_text())
assert len(records)==len({r['Id'] for r in records})==2250
byid={r['Id']:r for r in records}
ais=json.loads(Path('research/references/review-v22/aisc-tool-records.json').read_text());sji=json.loads(Path('research/references/review-v22/sji-designations.json').read_text())
assert len(ais['pages'])==238 and all(p['names'] for p in ais['pages'])
assert Counter(r['Designation'] for r in records if r['Category'].startswith('AISC '))==Counter(n for p in ais['pages'] for n in p['names'])
assert Counter(r['Designation'] for r in records if not r['Category'].startswith('AISC '))==Counter(r['Designation'] for r in sji['Records'])
assert all(r['Properties'] and r['NominalDepthInches'] is None for r in records if r['Category'].startswith('AISC '))
properties_check=json.loads((out/'independent-properties-check.json').read_text())
assert properties_check['status']=='passed' and properties_check['aisc_records']==1904
stem='review-workflow-demo';p=json.loads((folder/(stem+'.joist.json')).read_text());assert p['SchemaVersion']==11
cols=[s for s in p['Supports'] if s['Kind']==0];assert len(cols)==4
for item in p['Supports']+[j['Definition'] for j in p['Joists']]:
 e=item['DesignationEvidence'];r=byid[e['RecordId']];assert e['Status']==0 and not e['RetainedUnverified']
 assert e['Designation']==r['Designation']==item.get('Section',item.get('Designation'))
 for key in ('Source','Edition','SourceRecord','SourceSha256'): assert e[key]==r[key]
 assert len(e['SourceSha256'])==64 and e['CheckedAt']
def point(p):return [p[k]['Inches'] for k in ('X','Y')]
def near(a,b):assert math.isclose(a,b,rel_tol=0,abs_tol=2e-6),(a,b)
def transformed(axis,along):
 xy=[axis['Coordinate']['Inches'],along] if axis['Family']==0 else [along,axis['Coordinate']['Inches']]
 t=axis['Transform'];theta=math.radians(t['Degrees']);x,y=xy;tx,ty=point(t['Translation'])
 return [x*math.cos(theta)-y*math.sin(theta)+tx,x*math.sin(theta)+y*math.cos(theta)+ty]
axes={a['Id']:a for s in p['ReferenceSystems'] for a in s['Axes']}
def cross(x,y):return x[0]*y[1]-x[1]*y[0]
def intersect(a,b):
 x=transformed(a,a['Start']['Inches']);y=transformed(a,a['End']['Inches']);z=transformed(b,b['Start']['Inches']);w=transformed(b,b['End']['Inches'])
 r=[b-a for a,b in zip(x,y)];s=[b-a for a,b in zip(z,w)];t=cross([b-a for a,b in zip(x,z)],s)/cross(r,s)
 return [a+t*b for a,b in zip(x,r)]
for c in cols:
 ref=c['Intersection'];expected=intersect(axes[ref['FirstId']],axes[ref['SecondId']])
 for a,b in zip(expected,point(c['Start'])):near(a,b)
 supports={s['Id']:s for s in p['Supports']}
for s in p['Supports']:
 for end in ('Start','End'):
  if s.get(end+'Column'):assert s[end]==supports[s[end+'Column']['ColumnId']]['Start']
cad=json.loads((folder/'validation'/(stem+'.json')).read_text());objects=cad['OBJECTS'];h={o['handle'][-1]:o for o in objects}
block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space');model=[h[t[-1]] for t in block['entities']]
construction=next(o for o in objects if o.get('object')=='LAYER' and o['name']=='CONSTRUCTION');assert construction['flag0']&2 and not construction['flag0']&16
assert 'CONSTRUCTION' in p['HiddenDrawingLayers']
dims=[o for o in model if o.get('entity')=='DIMENSION_LINEAR'];assert len(dims)==1
near(dims[0]['dim_rotation'],math.pi/6);near(dims[0]['act_measurement'],600)
dimension_text=[h[t[-1]] for t in h[dims[0]['block'][-1]]['entities'] if h[t[-1]].get('entity')=='MTEXT']
assert len(dimension_text)==1 and dimension_text[0]['text']=="50'-0\""
# Inspect every dimension block, including extension lines, not just model entities.
for f in (folder/'validation').glob('*.json'):
 data=json.loads(f.read_text())
 if not isinstance(data,dict) or 'OBJECTS' not in data:continue
 for o in data['OBJECTS']:
  if o.get('entity')=='LINE':assert all(math.isfinite(v) for k in ('start','end') for v in o[k]),(f,o['handle'])
labels=[o.get('text_value','') for o in model if o.get('entity')=='TEXT']
for name in ('W24x55','HSS8x8x3/8','24K8'):assert any(name in t for t in labels)
w=openpyxl.load_workbook(folder/(stem+'.xlsx'));data=list(w['Designation Audit'].values);rows=[dict(zip(data[1],r)) for r in data[2:]]
assert len(rows)==11 and all(r['Catalog status']=='VERIFIED' and r['Project suitability']=='ENGINEERING REVIEW REQUIRED' for r in rows)
assert Counter(r['Exact designation'] for r in rows)==Counter([s['Section'] for s in p['Supports']]+[j['Definition']['Designation'] for j in p['Joists']])
for row in rows:
 assert ('Published AISC' in row['Published properties']) if row['Category']=='STEEL' else ('Published' in row['Published properties'])
schedule=list(w['Support Schedule'].values);schedule_rows=[dict(zip(schedule[1],r)) for r in schedule[2:]]
for row in schedule_rows:
 assert row['Section width override'] in ('',None)
 assert row['Drawing section width']==('8"' if row['Kind']=='Column' else '7"')
 assert 'steeldetail.aisc.org' in row['Width source']
result=dict(status='passed',source_records=2250,aisc_pages=238,aisc_records=1904,sji_records=346,columns=4,joists=5,workbook_sheets=len(w.sheetnames),audit_rows=11,
 project_sha256=sha(folder/(stem+'.joist.json')),workbook_sha256=sha(folder/(stem+'.xlsx')),dwg_sha256=sha(folder/(stem+'.dwg')),
 checks=['complete captured source-name multiplicities','independently reconciled published AISC physical properties','exact source hashes and names','independently rotated intersections','beam-column linkage','600-inch dimension at 30 degrees','finite geometry in all sample dimension blocks','off/nonplot construction layer','full-name labels and audit rows','published widths and manual overrides remain separate'],windows_ui_execution='pending',autocad_acceptance='pending')
(out/'independent-review-check.json').write_text(json.dumps(result,indent=2)+'\n')
# Geometry visualization from the independent native DWG decoder; not a WPF capture.
lines=[o for o in model if o.get('entity')=='LINE' and h[o['layer'][-1]]['name']!='CONSTRUCTION']
for d in dims:lines.extend(h[t[-1]] for t in h[d['block'][-1]]['entities'] if h[t[-1]].get('entity')=='LINE')
pts=[o[k] for o in lines for k in ('start','end')];xmin=min(p[0] for p in pts);xmax=max(p[0] for p in pts);ymin=min(p[1] for p in pts);ymax=max(p[1] for p in pts)
im=Image.new('RGB',(1300,1000),'#101318');dr=ImageDraw.Draw(im);font=ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Narrow.ttf',18);scale=min(1100/(xmax-xmin),800/(ymax-ymin))
def xy(p):return (80+(p[0]-xmin)*scale,890-(p[1]-ymin)*scale)
colors={'JOISTS':'#e968dc','BEAMS':'#68dc80','GRID':'#545e6c','DIMENSIONS':'#e8cf62','COLUMNS':'#68dc80'}
for o in lines:dr.line([xy(o['start']),xy(o['end'])],fill=colors.get(h[o['layer'][-1]]['name'],'#e8cf62'),width=2)
for o in model:
 if o.get('entity')=='TEXT' and h[o['layer'][-1]]['name']=='MEMBER_LABELS':dr.text(xy(o['ins_pt']),o['text_value'],font=font,fill='#eeeef4')
for t in dimension_text:dr.text(xy(t['ins_pt']),t['text'],font=font,fill='#e8cf62')
dr.text((40,22),'Independent DWG geometry check — 30° grid, linked framing, 600 in dimension',font=font,fill='#eeeef4')
dr.text((40,960),'Decoded from DWG with LibreDWG. This is not a Windows or AutoCAD screenshot.',font=font,fill='#a6b5cb')
im.save(out/'review-dwg-geometry.png');print(json.dumps(result,indent=2))
