#!/usr/bin/env python3
"""Independent LibreDWG/OpenXML checks of V40 sample outputs; no application assemblies."""
import argparse
from collections import Counter
from decimal import Decimal as D
import hashlib
import json
import math
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile
import openpyxl

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'tools'))
from native_symbol_checks import strings,metadata,worksheet_entries

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def number(x):return D(str(x))
def near(a,b,tolerance='0.00001'):
    assert abs(number(a)-number(b))<=D(tolerance),(a,b)
def xy(p):return (number(p['X']['Inches']),number(p['Y']['Inches']))
def pointnear(actual,expected):
    near(actual[0],expected[0]);near(actual[1],expected[1])
def hasline(entities,a,b):
    def match(actual,expected):return all(abs(number(x)-number(y))<D('.00001') for x,y in zip(actual,expected))
    return any(e.get('entity')=='LINE' and ((match(e['start'],a) and match(e['end'],b)) or (match(e['end'],a) and match(e['start'],b))) for e in entities)
def text(e):return e.get('text',e.get('text_value',e.get('user_text','')))
def arch(value):
    value=str(value).strip().replace('−','-'); sign=-1 if value.startswith('-') else 1;value=value.lstrip('-')
    if "'" not in value:return D(value.replace('"',''))
    feet,tail=value.split("'",1);tail=tail.strip('- ').replace('"','')
    parts=tail.split(); inches=D(0)
    for v in parts:
        if '/' in v:
            a,b=v.split('/');inches+=D(a)/D(b)
        else:inches+=D(v)
    return sign*(D(feet)*12+inches)

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,required=True)
parser.add_argument('--output',type=Path,required=True)
args=parser.parse_args();folder=args.directory;checks=[]
def passed(name):checks.append(name);print('PASS:',name)
def project(sub):return json.loads(next((folder/sub).glob('*.joist.json')).read_text())
def cad(sub):
    directory=folder/sub
    reports=json.loads((directory/'validation/independent-checks.json').read_text())
    for report in reports:
        f=directory/report['file'];assert report['reader_status']=='SUCCESS 0x0' and report['sha256']==sha(f)
        data=json.loads((directory/'validation'/(f.stem+'.json')).read_text())
        objs=data['OBJECTS'];h={o['handle'][-1]:o for o in objs};block=next(o for o in objs if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
        yield f,[h[x[-1]] for x in block.get('entities',[])],h
def sheet(sub,name):
    files=list((folder/sub).glob('*.xlsx'));assert len(files)==1,(sub,files)
    return worksheet_entries(files[0],name)

# Every workbook: parse every XML part, reject cached errors, and independently
# recalculate the deliberately simple exported SUM totals from numeric inputs.
workbooks=[];formula_tests=[]
for f in sorted(folder.rglob('*.xlsx')):
    before=sha(f)
    with ZipFile(f) as archive:
        assert archive.testzip() is None
        for name in archive.namelist():
            if name.endswith(('.xml','.rels')):ET.fromstring(archive.read(name))
    book=openpyxl.load_workbook(f,data_only=False);cached=openpyxl.load_workbook(f,data_only=True)
    count=0
    for sheet_ in book:
        assert sheet_.max_row>0 and sheet_.max_column>0
        for row in sheet_:
            for cell in row:
                assert cell.data_type!='e',(f,sheet_.title,cell.coordinate,cell.value)
                if cell.data_type!='f':continue
                formula=cell.value;match=re.fullmatch(r'=SUM\(([A-Z]+\d+):([A-Z]+\d+)\)',formula)
                if match:
                    values=[x.value for r in sheet_[match[1]+':'+match[2]] for x in r]
                    assert all(v is None or isinstance(v,(float,int)) for v in values),(f,formula,values)
                    expected=sum(D(str(v)) for v in values if v is not None)
                    formula_tests.append({'file':str(f.relative_to(folder)),'sheet':sheet_.title,'cell':cell.coordinate,'source_range':match[1]+':'+match[2],'expected':float(expected)})
                else:
                    assert formula=='=0',(f,sheet_.title,cell.coordinate,'New formula needs independent coverage',formula)
                    expected=D(0)
                near(cached[sheet_.title][cell.coordinate].value,expected);count+=1
        for row in cached[sheet_.title]:
            for c in row:assert c.data_type!='e',(f,sheet_.title,c.coordinate,c.value)
    assert before==sha(f)
    workbooks.append({'file':str(f.relative_to(folder)),'sha256':before,'status':'passed','sheets':len(book.sheetnames),'independently_recomputed_formulas':count})
passed('All XLSX archives and XML parts parse; all cached SUM totals independently recomputed; no cached Excel errors')

p=project('deck-schedules');pages=p['DeckSchedule']['Pages']
book=openpyxl.load_workbook(folder/'deck-schedules/deck-bundle-lists.xlsx',data_only=True)
assert book.sheetnames==['Deck 1','Deck 2 Extra','Deck 3','Deck Pages','Deck Bundles','Deck Accessories']
for index,page in enumerate(pages):
    s=book.worksheets[index];width=number(page['Width']['Inches']);total=D(0);weight=page.get('WeightPsf')
    for row,b in enumerate(page['Bundles'],9):
        area=width*number(b['Length']['Inches'])*b['Quantity']/144
        near(s.cell(row,3).value,b['Quantity']);near(s.cell(row,5).value,b['Length']['Inches']);near(s.cell(row,6).value,area/100);near(s.cell(row,7).value,area)
        if weight is None:assert s.cell(row,8).value=='Unknown'
        else:near(s.cell(row,8).value,area*number(weight))
        total+=area
    near(s.cell(9+len(page['Bundles']),7).value,total)
near(book['Deck 1']['G11'].value,D('333.90625'));near(book['Deck 1']['H11'].value,D('1090.87171875'))
assert book['Deck 2 Extra']['A9'].font.color.rgb=='FFB91C1C'
assert book['Deck 1']['A9'].font.color is None or book['Deck 1']['A9'].font.color.rgb!='FFB91C1C'
for f,entities,_ in cad('deck-schedules'):
    full='\n'.join(text(e) for e in entities)
    assert 'DECK BUNDLE LIST' in full and 'Entered supplier' in full
    assert any(e.get('entity')=='LINE' for e in entities)
passed('Entered deck schedule exact area/weight, unknown weight, extra-page styling and six native editable tables')

p=project('deck-zones');zone=next(a for a in p['Annotations'] if a.get('DeckZone'))
z=zone['DeckZone'];assert [xy(q) for q in z['Boundary']]==[(0,0),(240,0),(240,120),(0,120)]
assert number(z['MaximumSheetLength']['Inches'])==144 and number(z['Preferences']['EndLap']['Inches'])==2
bookfile=folder/'deck-zones/deck-zones.xlsx'
rows=worksheet_entries(bookfile,'Deck Zone Sheets');assert len(rows)==8
for row in rows:
    strip=int(row['Strip']);segment=int(row['Segment']);assert strip in range(4) and segment in (0,1)
    start=0 if segment==0 else 142;end=144 if segment==0 else 240
    near(row['Start X'],start);near(row['End X'],end);near(row['Start Y'],36*strip);near(row['End Y'],36*strip);near(row['Cut length inches'],end-start);near(row['Projected width inches'],36)
    assert row['Bundle']==('2' if strip in (0,1) and segment==0 else '1')
assert Counter(number(r['Cut length inches']) for r in rows)=={D(144):4,D(98):4}
links=worksheet_entries(bookfile,'Deck Takeoff Links');assert sum(int(r['Quantity']) for r in links)==8
def deck_strokes(entities,h):
    # LibreDWG lineweight codes are enumerated, not hundredths of a millimeter:
    # 8=.30mm, 5=.18mm, 29=ByLayer. Check layers and every emitted line.
    result={}
    for name,index in [('DECK',8),('DECK_RIBS',5)]:
        layer=next(o for o in h.values() if o.get('object')=='LAYER' and o.get('name')==name)
        assert layer['linewt']==index,(name,layer['linewt'])
        result[name]=[e for e in entities if e.get('entity')=='LINE' and h[e['layer'][-1]]['name']==name]
        assert all(e['linewt']==29 for e in result[name]),name
    return result

def exact_segments(entities):
    return Counter(tuple(sorted(tuple(number(v) for v in e[k]) for k in ('start','end'))) for e in entities)
def expected_segments(corners):
    return Counter(tuple(sorted((tuple(map(number,a))+(D(0),),tuple(map(number,b))+(D(0),)))) for a,b in zip(corners,corners[1:]+corners[:1]))
for f,entities,h in cad('deck-zones'):
    strokes=deck_strokes(entities,h)
    assert exact_segments(strokes['DECK'])==expected_segments([(0,0),(240,0),(240,120),(0,120)])
    expected_ribs=Counter()
    for r in rows:
        x,y=number(r['Start X']),number(r['Start Y']);end=number(r['End X'])
        expected_ribs.update(expected_segments([(x,y),(end,y),(end,y+36),(x,y+36)]))
    assert exact_segments(strokes['DECK_RIBS'])==expected_ribs
    deck=[e for e in entities if h[e['layer'][-1]]['name']=='DECK']
    assert any('PCS' in text(e) for e in deck)
    assert any('JD_DRAFTING_PROPERTIES' in strings(e) for e in deck)
passed('Deck zone: independent 4 strips × 2 segments, 2-inch overlap, 8 sheets, bundle assignments and native strip geometry')

for f,entities,h in cad('deck-drafting'):
    assert sum(e.get('entity')=='ARC' and h[e['layer'][-1]]['name']=='DECK' for e in entities)==4
    assert any('START' in text(e) for e in entities)
    dims=[e for e in entities if e.get('entity')=='DIMENSION_LINEAR'];assert len(dims)==2
    for amount,label in [(12,'EOD'),(24,'EOS')]:assert any(abs(e['act_measurement']-amount)<.00001 and label in text(e) for e in dims)
passed('Start Deck editable arcs and EOD/EOS linked dimensions retain 12/24-inch measurements')

# Final recorded canvas workflows: selected perimeter, per-bundle overrides, and live zone-edge EOD.
p=project('deck-interactions');zone=next(a for a in p['Annotations'] if a.get('DeckZone'));z=zone['DeckZone']
assert [xy(q) for q in z['Boundary']]==[(0,0),(240,0),(240,120),(0,120)]
assert [number(q['Inches']) for q in z['EdgeOffsets']]==[12,0,-6,0]
assert len(z['BoundarySources'])==4 and {r['ElementId'] for r in z['BoundarySources']}=={c['Id'] for c in p['ConstructionLines']}
assign=next(b for b in z['BundleAssignments'] if b['BundleNumber']=='B2')
assert set(assign['SheetKeys'])=={'0:0','1:0'}
assert assign['Properties']=={'Supplier':'Bundle supplier','Product':'Bundle deck type','Division':'02','ShowGauge':True,'Gauge':'22'}
bookfile=folder/'deck-interactions/deck-interactions.xlsx'
rows=worksheet_entries(bookfile,'Deck Zone Sheets');assert len(rows)==5
for row in rows:
    strip=int(row['Strip']);assert strip in range(-1,4);assert int(row['Segment'])==0
    for key,value in [('Start X',0),('End X',240),('Start Y',strip*36),('End Y',strip*36),('Cut length inches',240)]:near(row[key],value)
    selected=strip in (0,1);assert row['Bundle']==('B2' if selected else '1')
    assert row['Show gauge resolved']==('True' if selected else 'False')
    if selected:
        assert [row[k] for k in ['Supplier resolved','Product resolved','Division resolved','Gauge resolved']]==['Bundle supplier','Bundle deck type','02','22']
links=worksheet_entries(bookfile,'Deck Takeoff Links');assert len(links)==2
assert {(r['Bundle'],int(r['Quantity']),number(r['Length inches'])) for r in links}=={('B2',2,D(240)),('1',3,D(240))}
page=next(q for q in p['DeckSchedule']['Pages'] if q['Division']=='02')
assert page['Supplier']=='Bundle supplier' and page['Product']=='Bundle deck type' and page['Bundles'][0]['Quantity']==2
edges={a['EdgeOfDeck']['ZoneEdge']['EdgeIndex']:a for a in p['Annotations'] if a.get('EdgeOfDeck')};assert set(edges)=={0,1,2}
assert number(edges[0]['EdgeOfDeck']['Length']['Inches'])==4 # captured before a later offset edit
expected_edges={0:((60,0),(60,-12),12,4),1:((240,60),(240,60),0,0),2:((60,120),(60,114),6,6)}
audit=worksheet_entries(bookfile,'Deck Drafting');assert len(audit)==3
for index,edge in edges.items():
    row=next(r for r in audit if r['ID']==edge['Id']);start,end,length,captured=expected_edges[index]
    assert row['Member ID']=='' and row['Zone ID']==zone['Id'] and int(row['Zone edge index'])==index
    near(row['Length inches'],length);near(row['Captured length inches'],captured)
for f,entities,h in cad('deck-interactions'):
    strokes=deck_strokes(entities,h)
    assert exact_segments(strokes['DECK'])==expected_segments([(0,-12),(240,-12),(240,114),(0,114)])
    expected_ribs=Counter()
    for r in rows:
        x,y=number(r['Start X']),number(r['Start Y']);end=number(r['End X'])
        expected_ribs.update(expected_segments([(x,y),(end,y),(end,y+36),(x,y+36)]))
    assert exact_segments(strokes['DECK_RIBS'])==expected_ribs
    dims=[e for e in entities if e.get('entity')=='DIMENSION_LINEAR'];assert len(dims)==2
    for index,edge in edges.items():
        own=[e for e in entities if edge['Id'] in strings(e)];start,end,length,captured=expected_edges[index]
        stored=metadata(next(e for e in own if 'JD_DRAFTING_PROPERTIES' in strings(e)),'JD_DRAFTING_PROPERTIES')['EdgeOfDeck']
        assert stored['ZoneEdge']==edge['EdgeOfDeck']['ZoneEdge'];near(stored['Length']['Inches'],captured)
        if length:
            d=next(e for e in own if e.get('entity')=='DIMENSION_LINEAR');pointnear(d['xline1_pt'],start);pointnear(d['xline2_pt'],end);near(d['act_measurement'],length)
            assert text(d).endswith('EOS' if index==2 else 'EOD')
        else:
            assert not any(e.get('entity')=='DIMENSION_LINEAR' for e in own)
            t=next(e for e in own if e.get('entity')=='MTEXT');assert text(t).endswith('EOD');pointnear(t['ins_pt'],start)
    labels=[text(e) for e in entities if e.get('entity')=='MTEXT' and zone['Id'] in strings(e)]
    assert len(labels)==2 and sum('22 GA' in t for t in labels)==1
    assert any(t.startswith('2 PCS') and '22 GA' in t for t in labels)
    saved=metadata(next(e for e in entities if zone['Id'] in strings(e) and 'JD_DRAFTING_PROPERTIES' in strings(e)),'JD_DRAFTING_PROPERTIES')['DeckZone']
    assert saved['BoundarySources']==z['BoundarySources'] and saved['BundleAssignments']==z['BundleAssignments']
passed('Picked deck perimeter, five sheets, per-bundle supplier/type/division/gage, live 12/6-inch EOD/EOS and zero-offset editable witness')

p=project('circular-arcs')
curves=[a['DraftArc'] for a in p['Annotations']]+[p['ReferenceSystems'][0]['Axes'][0]['Curve'],p['ConstructionLines'][0]['Curve']]
for f,entities,h in cad('circular-arcs'):
    arcs=[e for e in entities if e.get('entity')=='ARC'];assert len(arcs)>=4
    for curve in curves:
        center=xy(curve['Center']);radius=number(curve['Radius']['Inches'])
        assert any(abs(number(e['radius'])-radius)<D('.00001') and abs(number(e['center'][0])-center[0])<D('.00001') and abs(number(e['center'][1])-center[1])<D('.00001') for e in arcs)
pointnear(xy(p['Supports'][0]['Start']),(-math.sqrt(7500),50));assert p['Supports'][0]['Intersection']['IntersectionIndex']==1
passed('Native circular annotation/grid/construction arcs and persisted second curved-grid crossing')

p=project('curved-supports');beam=p['Supports'][0];curve=beam['Curve']
# Independent circumcircle through (0,0),(60,-24),(120,0): center (60,63), radius87.
pointnear(xy(curve['Center']),(60,63));near(curve['Radius']['Inches'],87)
for f,entities,h in cad('curved-supports'):
    arcs=[e for e in entities if e.get('entity')=='ARC' and beam['Id'] in strings(e)];assert len(arcs)>=1
    assert any(abs(number(e['radius'])-87)<D('.00001') for e in arcs)
    stored=metadata(next(e for e in arcs if 'JD_CURVED_SUPPORT' in strings(e)),'JD_CURVED_SUPPORT');assert stored==curve
    near(max(number(e['center'][1]) for e in arcs),63)
assert len(sheet('curved-supports','Curved Supports'))==1
passed('Arched beam independently reconstructed from three points; native ARC and curve XData match saved geometry')

p=project('beam-continuations');supports={s['Name']:s for s in p['Supports']}
expected={'B1':((-240,0),(36,0)),'B2':((36,0),(180,0)),'B3':((180,0),(480,0))}
for name,(a,b) in expected.items():pointnear(xy(supports[name]['Start']),a);pointnear(xy(supports[name]['End']),b)
for f,entities,h in cad('beam-continuations'):
    for name,(a,b) in expected.items():assert hasline([e for e in entities if supports[name]['Id'] in strings(e)],a,b),(f,name)
    stored=metadata(next(e for e in entities if 'JD_BEAM_CONTINUATION' in strings(e)),'JD_BEAM_CONTINUATION')
    near(stored['StartContinuation']['CantileverLength']['Inches'],36);near(stored['EndContinuation']['CantileverLength']['Inches'],60)
rows=sheet('beam-continuations','Beam Continuations');assert sorted(arch(r['Cantilever length']) for r in rows)==[36,60]
passed('Positive-shortens beam continuation: controller36..180, adjoining beams follow, workbook and XData retain both datums')

p=project('split-beam');segments=[s for s in p['Supports'] if s['Kind'] in (1,'Beam') and xy(s['Start'])[1]==0]
assert sorted((xy(s['Start'])[0],xy(s['End'])[0]) for s in segments)==[(0,120),(120,240),(240,360)]
for f,entities,h in cad('split-beam'):
    for s in segments:assert hasline([e for e in entities if s['Id'] in strings(e)],xy(s['Start']),xy(s['End']))
    assert sum(e.get('entity')=='LINE' and h[e['layer'][-1]]['name']=='JOISTS' for e in entities)==4
passed('Split beam retains three120-inch physical spans and four native joists')

for f,entities,h in cad('dimension-preferences'):
    dimensions=[e for e in entities if e.get('entity')=='DIMENSION_LINEAR'];assert len(dimensions)>=4
    assert "8'-4 1/2\"" in [text(e) for e in dimensions] and '2546.35 mm' in [text(e) for e in dimensions]
    for e in dimensions:near(e['act_measurement'],100.25)
    assert hasline(entities,(50.125,-60),(50.125,-48))
passed('Dimension snapshots retain exact100.25-inch geometry with old/new imperial and metric precision, plus automatic leader')

p=project('support-elevations');col,wall=p['Supports'];levels={x['Id']:number(x['Elevation']['Inches']) for x in p['Plans']}
def resolved(reference):return levels[reference['PlanId']]+number(reference['Offset']['Inches'])
for f,entities,h in cad('support-elevations'):
    c=metadata(next(e for e in entities if 'JD_COLUMN_DETAIL' in strings(e)),'JD_COLUMN_DETAIL');w=metadata(next(e for e in entities if 'JD_WALL_DETAIL' in strings(e)),'JD_WALL_DETAIL')
    near(c['Top']['Inches'],resolved(col['ColumnDetail']['TopLevelReference']));near(c['Bottom']['Inches'],-30)
    near(w['Top']['Inches'],144);near(w['RightTop']['Inches'],168);near(w['Bottom']['Inches'],-24)
row=sheet('support-elevations','Column Elevations')[0];near(arch(row['Top elevation']),156);near(arch(row['Bottom elevation']),-30)
row=sheet('support-elevations','Wall Elevations')[0];near(arch(row['Top absolute']),144);near(arch(row['Right top elevation']),168)
passed('Column and separate wall-end elevations independently resolved from level + offset in workbook and native metadata')

p=project('axis-levels');axis=p['ReferenceSystems'][0]['Axes'][0];near(axis['Start']['Inches'],-20);near(axis['End']['Inches'],200)
for f,entities,h in cad('axis-levels'):
    lower='-Lower-' in f.name;lo,hi=(-50,250) if lower else (-20,200)
    assert hasline([e for e in entities if h[e['layer'][-1]]['name']=='GRID'],(0,lo),(0,hi)),f
    if lower:assert any(e.get('entity')=='CIRCLE' and abs(e['center'][0]+12)<.00001 and abs(e['center'][1]+44)<.00001 for e in entities)
assert len(sheet('axis-levels','Axis Level Display'))==1
passed('Shared structural axis remains unchanged; Lower and Upper DWGs use their own extents and bubble positions')

for f,entities,h in cad('drawn-length'):
    lines=[e for e in entities if e.get('entity')=='LINE' and h[e['layer'][-1]]['name']=='JOISTS'];assert len(lines)==3
    for e in lines:near(math.dist(e['start'],e['end']),288)
    assert sum('GirderPanel' in strings(e) for e in entities)==1
assert len(sheet('drawn-length','Member Drawing Length'))==4
passed('Joist80% and girder50% drawing presentation leaves physical lengths and schedules intact')

for sub,marker in [('video-detailing','JD_BRIDGING_PROPERTIES'),('bridging-materials','JD_BRIDGING_PROPERTIES'),('personalized-offset','JD_PERSONALIZED_OFFSET'),('continuous-leader','JD_LEADER_PATH')]:
    for f,entities,h in cad(sub):assert any(marker in strings(e) for e in entities),(sub,marker)
for f,entities,h in cad('draft-shapes'):assert sum(e.get('entity')=='ELLIPSE' for e in entities)==2
for f,entities,h in cad('manual-deck-labels'):
    assert any('P3615' in text(e) for e in entities) and any('P2432' in text(e) for e in entities)
for f,entities,h in cad('linked-dimensions'):
    assert any('45.0000' in text(e) for e in entities);assert any(text(e)=="4 @ 3'-0\"" for e in entities)
for f,entities,h in cad('file-workflows'):assert any('SYNTHETIC IMPORT' in text(e) for e in entities)
book=openpyxl.load_workbook(folder/'file-workflows/selected-metric.xlsx',data_only=True)
assert len(book.sheetnames)==1
allvalues=[str(c.value) for row in book.worksheets[0] for c in row];assert '7621.5875' in allvalues and '-26.9875' in allvalues
passed('Native import/selected metric list, manual deck labels, ellipses, linked dimensions, personalized offsets, leader paths and bridging metadata')

baseline={'AutoCad2013','AutoCad2018','AutoCad2013-ReferencesOnly','AutoCad2018-ReferencesOnly','baseline-v27','text-bars','bridging','smart-sections','conditions','edge-girder','phase1','beam-workflows','connected-workflows','bridging-reference','bridging-orientations','beam-symbols','customer-replay','extended-reference'}
samples=[]
for report in sorted(folder.rglob('validation/independent-checks.json')):
    if report.relative_to(folder).parts[0] in baseline:continue
    for row in json.loads(report.read_text()):
        f=report.parent.parent/row['file'];assert row['sha256']==sha(f)
        samples.append({'file':str(f.relative_to(folder)),'sha256':sha(f),'status':'passed','model_entities':row['model_entities']})
result={'status':'passed','samples':samples,'workbooks':workbooks,'checks':checks,'formula_tests':formula_tests,
        'windows_ui':'not run','autocad_acceptance':'not run','engineering_signoff':'not established by software checks'}
args.output.write_text(json.dumps(result,indent=2)+'\n')
print(f'PASS: {len(samples)} V40 native drawings; {len(workbooks)} total workbooks; {len(checks)} focused groups.')
