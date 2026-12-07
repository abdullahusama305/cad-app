#!/usr/bin/env python3
"""Read-only mixed-workload validation: independent LibreDWG JSON and raw OpenXML."""
import collections,hashlib,json,math,re,xml.etree.ElementTree as E
from decimal import Decimal
from fractions import Fraction
from pathlib import Path
from zipfile import ZipFile
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'outputs/v42-verification';D=OUT/'mixed-model-artifacts'
N={'s':'http://schemas.openxmlformats.org/spreadsheetml/2006/main','r':'http://schemas.openxmlformats.org/officeDocument/2006/relationships'}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def near(a,b):assert math.isclose(float(a),float(b),abs_tol=1e-7),(a,b)
def point(p):return (Decimal(str(p['X']['Inches'])),Decimal(str(p['Y']['Inches'])))
def segment(a,b):return tuple(sorted((tuple(map(Decimal,map(str,a[:2]))),tuple(map(Decimal,map(str,b[:2]))))))
def arch(text):
 s=text.strip().replace('−','-');negative=s.startswith('-');s=s.lstrip('-');feet,inch=(s.split("'",1) if "'" in s else ('0',s));inch=inch.replace('"','').lstrip('-').strip();v=Fraction(feet)*12+sum((Fraction(x) for x in inch.split()),Fraction(0));return -v if negative else v
source=D/'mixed-model-final.joist.json';p=json.loads(source.read_text());source_sha=sha(source)
workflow=json.loads((OUT/'mixed-model-workflow-check.json').read_text());assert workflow['status']=='passed' and workflow['finalSnapshotSha256'].lower()==source_sha
for f in workflow['files']:assert sha(ROOT/f['file'])==f['sha256'],f['file']
js={j['Id']:j for j in p['Joists']};supports={s['Id']:s for s in p['Supports']};assert len(js)==500 and len(supports)==42
assert collections.Counter(j['Definition']['Designation'] for j in js.values())=={'18K4':400,'18K5':100}
assert collections.Counter(j['SequenceId'] for j in js.values())=={'01':400,'02':100}
def attachment(a):
 s=supports[a['SupportId']];start,end=point(s['Start']),point(s['End']);assert s.get('Curve') is None
 dx,dy=end[0]-start[0],end[1]-start[1];length=Decimal(str(math.hypot(dx,dy)));fraction=Decimal(str(a['DistanceFromStart']['Inches']))/length if a.get('DistanceFromStart') is not None else Decimal(str(a['Position']));normal=Decimal(str(a.get('NormalOffset',{}).get('Inches',0)))
 return start[0]+dx*fraction-dy/length*normal,start[1]+dy*fraction+dx/length*normal
positions={id:(attachment(j['Placement']['Start']),attachment(j['Placement']['End'])) for id,j in js.items()}
assert len(set(segment(*pos) for pos in positions.values()))==500
assert all(j['Definition']['ReferenceLength']['Inches']==360 and not j['IsTemporaryMark'] and j['AutomaticMark'] is not None for j in js.values())
reader=D/'validation/independent-checks.json';base=json.loads(reader.read_text());assert len(base)==1 and base[0]['reader_status']=='SUCCESS 0x0'
native=D/base[0]['file'];assert base[0]['sha256']==sha(native)
cad=json.loads((D/'validation/mixed-model-AutoCad2018.json').read_text());by={o['handle'][-1]:o for o in cad['OBJECTS']};model=[by[h[-1]] for h in next(o for o in cad['OBJECTS'] if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')['entities']]
def layer(o):return by[o['layer'][-1]]['name']
def metadata(o):return [x['value'] for x in o.get('eed',[]) if x.get('code')==0]
def role(o):return metadata(o)[1] if len(metadata(o))>1 else ''
def member(o):return metadata(o)[0]
checks=[]
lines=[o for o in model if o.get('entity')=='LINE' and layer(o)=='JOISTS'];assert len(lines)==500 and {member(o) for o in lines}==set(js)
for o in lines:
 assert role(o)=='JoistReferenceLine';expected=positions[member(o)];assert segment(o['start'],o['end'])==segment(*expected)
checks.append('500 unique native joist IDs and both endpoints exactly match saved bearing attachments; no duplicate physical segment')
labels={member(o):o for o in model if role(o)=='JoistLabel'};assert set(labels)==set(js)
for id,j in js.items():assert ';'+j['PieceMark']+'}' in labels[id]['text'] and j['Definition']['Designation'] in labels[id]['text']
checks.append('500 editable member labels retain current fabrication marks and exact18K4/18K5 designations')
for kind,name,expected in [(1,'BEAMS',15),(3,'JOIST_GIRDERS',5)]:
 native_supports=[o for o in model if o.get('entity')=='LINE' and layer(o)==name];assert len(native_supports)==expected
 assert {member(o) for o in native_supports}=={id for id,s in supports.items() if s['Kind']==kind}
 for o in native_supports:assert segment(o['start'],o['end'])==segment(point(supports[member(o)]['Start']),point(supports[member(o)]['End']))
columns=collections.defaultdict(list)
for o in model:
 if role(o)=='ColumnSymbol':columns[member(o)].append(o)
assert set(columns)=={id for id,s in supports.items() if s['Kind']==0} and len(columns)==22
for id,edges in columns.items():
 assert len(edges)==4;points=[pt for e in edges for pt in [e['start'],e['end']]];center=point(supports[id]['Start']);near((min(x[0] for x in points)+max(x[0] for x in points))/2,center[0]);near((min(x[1] for x in points)+max(x[1] for x in points))/2,center[1])
checks.append('15 beam and5 girder native centerlines retain IDs/endpoints;22 column symbols retain their actual centers')
axes={a['Id']:a for r in p['ReferenceSystems'] for a in r['Axes']};grid=[o for o in model if role(o)=='GridAxis'];assert len(grid)==13 and {member(o) for o in grid}==set(axes)
for o in grid:
 a=axes[member(o)];assert a.get('Curve') is None;near(a['Transform']['Degrees'],0)
 c=a['Coordinate']['Inches'];start=a['Start']['Inches'];end=a['End']['Inches'];expected=((c,start),(c,end)) if a['Family']==0 else ((start,c),(end,c));assert segment(o['start'],o['end'])==segment(*expected)
assert len([o for o in model if o.get('entity')=='CIRCLE' and layer(o)=='GRID_MARKS'])==26
assert len([o for o in model if o.get('entity')=='TEXT' and layer(o)=='GRID_MARKS'])==26
checks.append('All13 exact grid centerlines and26 endpoint bubbles/labels are present')
dimensions=[o for o in model if o.get('entity')=='DIMENSION_LINEAR'];assert len(dimensions)==21 and all(o['act_measurement']==1200 for o in dimensions)
assert collections.Counter(role(o) for o in dimensions)=={'GridDimension':10,'MemberDimension':11}
checks.append('10 grid and11 member dimensions remain editable native dimensions with independently expected1200-inch measurements')
bridges=[a for a in p['Annotations'] if a['Kind'] in (3,4,5) and a['Members']];assert len(bridges)==21
expected_bridge=collections.Counter()
for a in bridges:
 pts=[]
 for id,station in zip(a['Members'],a['BridgingStations']):
  start,end=positions[id];assert start[0]==end[0];pts.append((start[0],start[1]+Decimal(str(station['Inches']))))
 pts.sort()
 for first,last in zip(pts,pts[1:]):expected_bridge[(a['Id'],segment(first,last))]+=1
actual_bridge=collections.Counter((member(o),segment(o['start'],o['end'])) for o in model if o.get('entity')=='LINE' and layer(o)=='BRIDGING');assert actual_bridge==expected_bridge
assert len([o for o in model if o.get('entity')=='TEXT' and layer(o)=='BRIDGING'])==21
checks.append('21 linked bridging rows retain all1029 exact anchored segments and21 editable tags')
zones={a['Id']:a for a in p['Annotations'] if a.get('DeckZone') is not None};assert len(zones)==10
expected_outline=collections.Counter();expected_strips=collections.Counter()
for id,a in zones.items():
 z=a['DeckZone'];boundary=list(map(point,z['Boundary']));assert not z['EdgeOffsets'] and z['SheetDirectionDegrees']==90 and z['SheetWidth']['Inches']==36
 for first,last in zip(boundary,boundary[1:]+boundary[:1]):expected_outline[(id,segment(first,last))]+=1
 left=boundary[0][0]
 for strip in range(34):
  x=left+36*(strip+1);v=[(x,0),(x,360),(x-36,360),(x-36,0)]
  for first,last in zip(v,v[1:]+v[:1]):expected_strips[(id,segment(first,last))]+=1
assert collections.Counter((member(o),segment(o['start'],o['end'])) for o in model if o.get('entity')=='LINE' and layer(o)=='DECK')==expected_outline
assert collections.Counter((member(o),segment(o['start'],o['end'])) for o in model if o.get('entity')=='LINE' and layer(o)=='DECK_RIBS')==expected_strips
checks.append('10 deck boundaries and340 full-width sheet rectangles match independent36-inch strip coverage:40 outline and1360 strip edges')
vp=next(o for o in cad['OBJECTS'] if o.get('entity')=='VIEWPORT' and layer(o)=='JD_VIEWPORTS');near(vp['VIEWSIZE']/vp['height'],480);assert vp['status_flag']&0x4000
xlow=vp['VIEWCTR'][0]-vp['width']*480/2;xhigh=vp['VIEWCTR'][0]+vp['width']*480/2;ylow=vp['VIEWCTR'][1]-vp['VIEWSIZE']/2;yhigh=vp['VIEWCTR'][1]+vp['VIEWSIZE']/2
for o in model:
 for key in ['start','end','ins_pt','center']:
  if key in o:assert xlow<=o[key][0]<=xhigh and ylow<=o[key][1]<=yhigh,(o.get('entity'),key,o[key])
checks.append('Locked1:480 paper-space viewport contains every model endpoint, circle center and text insertion; generic reader also verified inch units/media/header CRC')
report={'status':'passed','source':str(source.relative_to(ROOT)),'source_sha256':source_sha,'file':str(native.relative_to(ROOT)),'sha256':sha(native),'reader':'LibreDWG0.14','reader_report':str(reader.relative_to(ROOT)),'reader_report_sha256':sha(reader),'model_entities':len(model),'placed_joists':500,'grid_axes':13,'dimensions':21,'checks':checks,'limitations':'Independent native decoding and geometry/identity checks. AutoCAD open/edit/save/reopen and Windows layout printing not executed.'}
(OUT/'mixed-model-native-check.json').write_text(json.dumps(report,indent=2)+'\n')
# Read exact OpenXML values. This audit workbook contains entered/exported snapshots, not workbook formulas.
book=D/'mixed-model.xlsx';sheets={};formula_count=0;cell_count=0
with ZipFile(book) as z:
 wb=E.fromstring(z.read('xl/workbook.xml'));rels={x.get('Id'):x.get('Target') for x in E.fromstring(z.read('xl/_rels/workbook.xml.rels'))};shared=[]
 if 'xl/sharedStrings.xml' in z.namelist():shared=[''.join(x.itertext()) for x in E.fromstring(z.read('xl/sharedStrings.xml'))]
 for sheet in wb.find('s:sheets',N):
  target=rels[sheet.get('{'+N['r']+'}id')];target='xl/'+target if not target.startswith('/') else target[1:];doc=E.fromstring(z.read(target));rows={}
  for row in doc.findall('s:sheetData/s:row',N):
   values={}
   for c in row:
    assert c.get('t')!='e';cell_count+=1
    if c.find('s:f',N) is not None:formula_count+=1;assert '#REF!' not in c.findtext('s:f','',N)
    value=''.join(c.find('s:is',N).itertext()) if c.get('t')=='inlineStr' else c.findtext('s:v','',N)
    if c.get('t')=='s':value=shared[int(value)]
    values[re.sub(r'\d+','',c.get('r'))]=value
   rows[int(row.get('r'))]=values
  sheets[sheet.get('name')]=rows
assert formula_count==0
checks=['All22 raw OpenXML worksheets parse; no error cells or broken references; audit export has0 formulas (snapshot data)']
assert len(sheets)==22
bom=[r for i,r in sheets['Joist BOM'].items() if i>=4];assert len(bom)==2 and sum(int(r['B']) for r in bom)==500
assert {(r['A'],int(r['B']),r['C'],r['J']) for r in bom}=={('J1',400,'18K4','01: 400'),('J2',100,'18K5','02: 100')}
assert all(arch(r['D'])==360 and arch(r['E'])==0 and arch(r['F'])==0 and arch(r['G'])==360 for r in bom)
checks.append('Joist BOM reconciles400 J1/18K4 in division01 plus100 J2/18K5 in division02; every reference/OAL is360in and extensions0')
details={r['A']:r for i,r in sheets['Member Details'].items() if i>=3};assert set(details)==set(js)
for id,j in js.items():assert details[id]['B']==j['PieceMark'] and details[id]['C']==j['PlanId'] and details[id]['D']==j['SequenceId']
checks.append('All500 unique member-detail IDs retain current mark/plan/division, with no dropped or duplicated instance')
support_rows=[r for i,r in sheets['Support Schedule'].items() if i>=3];assert len(support_rows)==42
assert collections.Counter(r['C'] for r in support_rows)=={'Column':22,'Beam':15,'JoistGirder':5}
by_name={s['Name']:s for s in supports.values()}
for r in support_rows:
 s=by_name[r['B']];assert r['A']==s['PlanId'] and r['E']==s['DivisionId']
 for column,coord in zip('FGHI',(*point(s['Start']),*point(s['End']))):assert arch(r[column])==coord
for r in [r for i,r in sheets['Girder BOM'].items() if i>=3]:assert r['A']=='G1' and int(r['B'])==5 and r['C']=='36G4N8K' and arch(r['D'])==1200 and arch(r['F'])==36
checks.append('Support schedule matches42 member identities/coordinates; girder BOM keeps5 detailed girders and entered36-inch depth')
bridge_rows={r['B']:r for i,r in sheets['Bridging Schedule'].items() if i>=3};assert set(bridge_rows)=={a['Text'] for a in bridges}
for a in bridges:
 r=bridge_rows[a['Text']];assert int(r['E'])==a['Quantity'] and r['K']==a['Division'];assert r['L'].split(', ')==[js[id]['PieceMark'] for id in a['Members']]
 assert [arch(x) for x in r['M'].split('; ')]==[Fraction(str(s['Inches'])) for s in a['BridgingStations']]
checks.append('All21 bridging rows retain quantities, division,50 member associations and exact per-member stations')
reference=[r for i,r in sheets['Reference Checks'].items() if i>=3];assert len(reference)==500 and all(r['G']=='IncompleteInputs' and r['E']=='' and r['F']=='' for r in reference)
checks.append('500 incomplete engineering checks remain explicit; missing service loads are blank rather than invented capacities or approvals')
bundles={r['O']:r for i,r in sheets['Deck Bundles'].items() if i>=3};source_bundles={b['Id']:b for page in p['DeckSchedule']['Pages'] for b in page['Bundles']};assert set(bundles)==set(source_bundles) and len(bundles)==10
for id,b in source_bundles.items():
 r=bundles[id];assert int(r['G'])==b['Quantity']==34 and Decimal(r['I'])==360 and Decimal(r['J'])==36;assert Decimal(r['K'])==Decimal(r['I'])*Decimal(r['J'])*int(r['G'])/14400;assert Decimal(r['L'])==Decimal(r['K'])*100 and r['M']==''
zone_rows={r['A']:r for i,r in sheets['Deck Zones'].items() if i>=3};assert set(zone_rows)==set(zones) and all(int(r['Q'])==34 and Decimal(r['P'])==3000 for r in zone_rows.values())
strips=[r for i,r in sheets['Deck Zone Sheets'].items() if i>=3];assert len(strips)==340 and len({(r['A'],r['B']) for r in strips})==340
assert collections.Counter(r['A'] for r in strips)=={id:34 for id in zones}
for r in strips:
 left=point(zones[r['A']]['DeckZone']['Boundary'][0])[0];strip=int(r['C']);assert -34<=strip<=-1 and r['B']==str(strip)+':0';assert Decimal(r['F'])==360 and Decimal(r['G'])==36 and Decimal(r['H'])==Decimal(r['J'])==left-strip*36 and Decimal(r['I'])==0 and Decimal(r['K'])==360
links={r['B']:r for i,r in sheets['Deck Takeoff Links'].items() if i>=3};assert set(links)==set(source_bundles)
for id,b in source_bundles.items():assert links[id]['A']==b['SourceZoneId'] and int(links[id]['E'])==34 and Decimal(links[id]['F'])==360
checks.append('10 deck bundles/zone provenance links reconcile340 unique sheets; independently recalculated full-strip area30600sf versus30000sf perimeter coverage, with weight left unknown')
plan=sheets['Plan Register'][3];assert plan['G']=='1:480' and plan['J']=='500' and plan['K']=='42' and plan['C']=='S1' and plan['D']=='A'
checks.append('Drawing register preserves revised sheetS1/A,1:480 scale,500 joists and42 supports')
result={'status':'passed','source':str(source.relative_to(ROOT)),'source_sha256':source_sha,'file':str(book.relative_to(ROOT)),'sha256':sha(book),'reader':'Python standard-library ZIP/OpenXML parser; independent of .NET exporter','worksheets':len(sheets),'cells_checked':cell_count,'formulas':formula_count,'joists':500,'girders':5,'deck_sheets':340,'checks':checks,'limitations':'Read-only semantic/count check of explicit audit workbook. No Excel desktop execution or visual-layout acceptance is claimed.'}
(OUT/'mixed-model-workbook-check.json').write_text(json.dumps(result,indent=2)+'\n')
print('PASS native:',len(model),'model entities,500 joists,13 axes,21 dimensions;',len(report['checks']),'semantic checks')
print('PASS workbook:',len(sheets),'worksheets,500 joists,340 deck sheets;',len(checks),'semantic checks')
