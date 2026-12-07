#!/usr/bin/env python3
"""Independent exact-source/LibreDWG/openpyxl check and geometry preview for V15."""
from pathlib import Path
from decimal import Decimal
from fractions import Fraction
import argparse,hashlib,json,math
import openpyxl
from PIL import Image,ImageDraw,ImageFont

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,default=Path('outputs/dwg-v15'))
parser.add_argument('--output',type=Path,default=Path('outputs/v15-verification'))
args=parser.parse_args()
folder=args.directory; output=args.output
p=json.loads((folder/'assembly-workflow-demo.joist.json').read_text(),parse_float=Decimal)
cad=json.loads((folder/'validation/assembly-workflow-demo.json').read_text())
supports={s['Id']:s for s in p['Supports']}; joists={j['Id']:j for j in p['Joists']}
objects=cad['OBJECTS']; handles={o['handle'][-1]:o for o in objects}
block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
model=[handles[h[-1]] for h in block['entities']]
def point(v): return (Decimal(v['X']['Inches']),Decimal(v['Y']['Inches']))
def attachment(a):
    s=supports[a['SupportId']]; start,end=point(s['Start']),point(s['End'])
    if a.get('DistanceFromStart') is not None:
        d=Decimal(a['DistanceFromStart']['Inches']); delta=tuple(b-a for a,b in zip(start,end))
        return tuple(a+d*(1 if b>0 else -1 if b<0 else 0) for a,b in zip(start,delta))
    return tuple(a+(b-a)*Decimal(a_['Position']) for a,b,a_ in [(start[0],end[0],a),(start[1],end[1],a)])
def inches(text):
    text=str(text).strip(); sign=-1 if text.startswith('-') else 1; text=text.lstrip('-'); feet=Fraction(0)
    if "'" in text:
        a,text=text.split("'",1); feet=Fraction(a)*12; text=text.lstrip('- ')
    return sign*(feet+sum((Fraction(v) for v in text.rstrip('"').split()),Fraction(0)))
def layer(o): return handles[o['layer'][-1]]['name']
def near(a,b): assert math.isclose(float(a),float(b),abs_tol=1e-8),(a,b)
workbook=openpyxl.load_workbook(folder/'assembly-workflow-demo.xlsx',data_only=False)
data=list(workbook['Bridging Schedule'].values); excel=[dict(zip(data[1],row)) for row in data[2:]]
checked=[]
for a in p['Annotations']:
    if not a.get('IsLinkedBridging'): continue
    expected=[]
    for id,d in zip(a['Members'],a['BridgingStations']):
        j=joists[id]; start=attachment(j['Placement']['Start']); end=attachment(j['Placement']['End']); distance=Decimal(d['Inches'])
        expected.append(tuple(x+distance*(1 if y>x else -1 if y<x else 0) for x,y in zip(start,end)))
    expected.sort()
    lines=[o for o in model if o.get('entity')=='LINE' and any(e.get('value')==a['Id'] for e in o.get('eed',[]))]
    assert len(lines)==len(expected)-1
    for line,(x,y) in zip(lines,zip(expected,expected[1:])):
        for actual,desired in zip(line['start'][:2]+line['end'][:2],list(x)+list(y)): near(actual,desired)
    match=[r for r in excel if r['Tag']==a['Text'] and inches(r['Start X'])==expected[0][0] and inches(r['Start Y'])==expected[0][1]]
    assert len(match)==1; row=match[0]
    assert int(row['Qty'])==a['Quantity'] and row['Material']==a['Material']
    assert row['Linked joists']==', '.join(joists[id]['PieceMark'] for id in a['Members'])
    assert [inches(s) for s in row['Stations from start'].split('; ')]==[Fraction(d['Inches']) for d in a['BridgingStations']]
    assert inches(row['End X'])==expected[-1][0] and inches(row['End Y'])==expected[-1][1]
    checked.append(dict(id=a['Id'],tag=a['Text'],bay_segments=len(lines),members=len(expected)))
assert len(checked)==6 and sum(r['bay_segments'] for r in checked)==102
assert cad['SummaryInfo']['TITLE']==p['ProjectName'],cad['SummaryInfo']
result=dict(status='passed',project_sha256=hashlib.sha256((folder/'assembly-workflow-demo.joist.json').read_bytes()).hexdigest(),
    dwg_sha256=hashlib.sha256((folder/'assembly-workflow-demo.dwg').read_bytes()).hexdigest(),
    workbook_sha256=hashlib.sha256((folder/'assembly-workflow-demo.xlsx').read_bytes()).hexdigest(),
    linked_rows=checked,checks=['exact per-member stations','all 102 DWG bridging segments','Excel endpoints marks materials quantities and stations','DWG summary title preserved'])
(output/'independent-assembly-check.json').write_text(json.dumps(result,indent=2)+'\n')

# Draw model linework from the independent DWG read, preserving the original coordinates.
colors={'GRIDS':'#d4d4d4','BEAMS':'#444444','COLUMNS':'#444444','JOISTS':'#b200a5','BRIDGING':'#1265ad'}
lines=[o for o in model if o.get('entity')=='LINE' and layer(o) in colors]
points=[o[k] for o in lines for k in ('start','end')]
minx,maxx=min(v[0] for v in points),max(v[0] for v in points); miny,maxy=min(v[1] for v in points),max(v[1] for v in points)
scale=min(1500/(maxx-minx),1000/(maxy-miny)); margin=36
im=Image.new('RGB',(int((maxx-minx)*scale)+2*margin,int((maxy-miny)*scale)+100),'white'); draw=ImageDraw.Draw(im)
font=ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf',19)
draw.text((margin,10),'V15 DWG geometry: original and rotated framing | blue = linked/manual bridging',font=font,fill='#222222')
def xy(v): return (margin+(v[0]-minx)*scale,60+(maxy-v[1])*scale)
for category in colors:
    for o in lines:
        if layer(o)==category: draw.line([xy(o['start']),xy(o['end'])],fill=colors[category],width=2 if category in ('BEAMS','BRIDGING') else 1)
im.save(output/'assembly-dwg-geometry.png')
print('PASS: six linked rows / 102 bay segments; exact DWG and Excel anchors reconcile; geometry preview saved')
