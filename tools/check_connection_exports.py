#!/usr/bin/env python3
"""Independently reconcile connection schedules and LibreDWG-decoded seat geometry."""
import argparse, hashlib, json, math, re
from collections import Counter
from decimal import Decimal as D, ROUND_CEILING
from pathlib import Path
import openpyxl
from PIL import Image, ImageDraw, ImageFont
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,required=True)
parser.add_argument('--output',type=Path,required=True)
a=parser.parse_args();folder=a.directory;output=a.output;output.mkdir(parents=True,exist_ok=True)
stem='connection-workflow-demo'
p=json.loads((folder/(stem+'.joist.json')).read_text(),parse_float=D)
cad=json.loads((folder/'validation'/(stem+'.json')).read_text());objects=cad['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space');model=[handles[h[-1]] for h in block['entities']]
def tagged(o,id):return any(e.get('value')==id for e in o.get('eed',[]))
def n(v):return D(v['Inches']) if v is not None else None
def pt(v):return tuple(n(v[k]) for k in ('X','Y'))
def near(x,y):assert math.isclose(float(x),float(y),abs_tol=1e-8),(x,y)
w=openpyxl.load_workbook(folder/(stem+'.xlsx'))
def rows(name):
    data=list(w[name].values);return [dict(zip(data[1],r)) for r in data[2:]]
ends={}
for j in p['Joists']:
    for side,label in [('Left','Start'),('Right','End')]:ends[j['Id'],label]=j['Definition'][side]
for s in p['Supports']:
    if s.get('GirderDetail'):
        for side,label in [('Left','Start'),('Right','End')]:ends[s['Id'],label]=s['GirderDetail'][side]
entered={k:e['Connection'] for k,e in ends.items() if e.get('Connection')};assert len(entered)==8
seats=rows('Seat Connections');assert len(seats)==8
for r in seats:
    c=entered[r['Member ID / template'],r['End / revision']]
    for field,key in [('Length','Length in'),('Width','Width in'),('Thickness','Thickness in'),('BearingLength','Bearing in')]:
        assert (D(str(r[key])) if r[key] not in (None,'') else None)==n(c[field]),(field,r)
bolts=rows('Bolt Holes');assert len(bolts)==32
for r in bolts:
    c=entered[r['Member ID / template'],r['End / revision']];b=c['Bolts'];row,col=divmod(r['Hole']-1,b['Columns'])
    for key,val in [('X in',n(b['FirstX'])+row*n(b['Pitch'])),('Y in',n(b['FirstY'])+col*n(b['Gauge'])),('Bolt diameter in',n(b['BoltDiameter'])),('Width in',n(b['HoleWidth'])),('Length in',n(b['HoleLength']))]:assert D(str(r[key]))==val
    assert r['Hole shape']==['Round','LongitudinalSlot','TransverseSlot'][b['Shape']]
welds=rows('Seat Welds');assert len(welds)==6
for r in welds:
    c=entered[r['Member ID / template'],r['End / revision']];t=c['Weld'];count=2 if t['Sides']==2 else 1
    assert r['Lines']==count and D(str(r['Total length in']))==n(t['LengthPerSide'])*count
quantities=rows('Connection Quantities');assert len(quantities)==2
assert next(r['Quantity'] for r in quantities if r['Item']=='Bolt')==32
assert next(r['Quantity'] for r in quantities if r['Item']=='Fillet weld')==32
references=rows('Seat Depth References');assert len(references)==8
for r in references:
    j=next(j for j in p['Joists'] if j['Id']==r['Member ID']);d=j['Definition'];rise=n(d['SlopeGeometry']['Rise']);end=ends[r['Member ID'],r['End']];ref=end['DepthReference']
    if ref['Rule']==0:expected=max(D('2.5'),D('.6')*(n(ref['ReactionPosition'])+D('2.5')))
    else:
        ratio=abs(rise)/n(d['ReferenceLength']);high=(rise<0 if r['End']=='Start' else rise>0)
        expected=((D('.5')+D('2.5')*(1+ratio*ratio).sqrt()+4*ratio)*2).to_integral_value(rounding=ROUND_CEILING)/2 if high else D('2.5')
    assert D(str(r['Recorded depth in']))==D(str(r['Reference depth in']))==expected
    assert r['Status']=='Published reference depth — current inputs'
    assert 'https://cscsteelusa.com/wp-content/uploads/2022/11/SJI-45-Edition-120221-akbmaj.pdf' in r['Source'] and len(r['Input fingerprint'])==64
markups=[t for t in p['Annotations'] if t['Kind']==19];assert len(markups)==4
for t in markups:
    c=entered[t['Members'][0],'Start' if t['ConnectionAtStart'] else 'End'];b=c['Bolts'];ox,oy=pt(t['Start']);selected=[o for o in model if tagged(o,t['Id'])]
    arcs=[o for o in selected if o.get('entity')=='ARC'];assert len(arcs)==b['Rows']*b['Columns']*2
    expected=[];radius=n(b['HoleWidth'])/2;half=(n(b['HoleLength'])-n(b['HoleWidth']))/2
    for row in range(b['Rows']):
        for col in range(b['Columns']):
            x=ox+n(b['FirstX'])+row*n(b['Pitch']);y=oy+n(b['FirstY'])+col*n(b['Gauge'])
            if b['Shape']==0:expected.extend([(x,y,radius),(x,y,radius)])
            elif b['Shape']==1:expected.extend([(x+half,y,radius),(x-half,y,radius)])
            else:expected.extend([(x,y+half,radius),(x,y-half,radius)])
    for arc,(x,y,r) in zip(arcs,expected):near(arc['center'][0],x);near(arc['center'][1],y);near(arc['radius'],r)
    dims=[o for o in selected if o.get('entity')=='DIMENSION_LINEAR'];assert len(dims)==2
    for dim,value in zip(dims,(n(c['Length']),n(c['Width']))):near(dim['act_measurement'],value)
    assert any(o.get('entity')=='TEXT' and 'Bearing depth' in o['text_value'] for o in selected)
sha=lambda suffix:hashlib.sha256((folder/(stem+suffix)).read_bytes()).hexdigest()
report=dict(status='passed',members=5,connection_ends=8,bolt_holes=32,weld_inches=32,depth_references=8,diagrams=4,workbook_sheets=len(w.sheetnames),project_sha256=sha('.joist.json'),workbook_sha256=sha('.xlsx'),dwg_sha256=sha('.dwg'),checks=['Exact hole centers and slot orientation','Native DWG arc centers/radii and dimensions','Bolt/weld quantity reconciliation','Independent SJI reference equations','Unknown thickness retained'])
(output/'independent-connection-check.json').write_text(json.dumps(report,indent=2)+'\n')
for index,a in enumerate(markups,1):
    selected=[o for o in model if tagged(o,a['Id'])]
    for d in list(selected):
        if d.get('entity')=='DIMENSION_LINEAR':
            selected.extend(handles[h[-1]] for h in handles[d['block'][-1]].get('entities',[]))
    lines=[o for o in selected if o.get('entity')=='LINE']; labels=[o for o in selected if o.get('entity')=='TEXT']+[dict(o,text_value=o['text'],height=o['text_height']) for o in selected if o.get('entity')=='MTEXT']; arcs=[o for o in selected if o.get('entity')=='ARC']; solids=[o for o in selected if o.get('entity')=='SOLID']
    points=[o[k] for o in lines for k in ('start','end')]+[o['ins_pt'] for o in labels]
    for o in arcs: points.extend([[o['center'][0]-o['radius'],o['center'][1]-o['radius']],[o['center'][0]+o['radius'],o['center'][1]+o['radius']]])
    # Include text width and height using the chosen render font for a readable crop.
    fontpath='/System/Library/Fonts/Supplemental/Courier New.ttf'; scale=12
    fonts={id(o):ImageFont.truetype(fontpath,max(1,round(o['height']*scale/.6))) for o in labels}
    tiles={}
    for o in labels:
        if o.get('entity')=='MTEXT':
            # Display stacked fractions inline; honor native text direction. This
            # is a geometry preview, not an AutoCAD font/MTEXT layout engine.
            text=re.sub(r'\\S([^;]+);',r' \1',o['text_value'])
            text=re.sub(r'\\[AH][^;]*;','',text).replace('{','').replace('}','')
            box=fonts[id(o)].getbbox(text); tile=Image.new('RGBA',(box[2]-box[0]+4,box[3]-box[1]+4))
            ImageDraw.Draw(tile).text((2-box[0],2-box[1]),text,font=fonts[id(o)],fill='#202020')
            direction=o['x_axis_dir']; tile=tile.rotate(math.degrees(math.atan2(direction[1],direction[0])),expand=True,resample=Image.Resampling.BICUBIC)
            tiles[id(o)]=tile; x,y=o['ins_pt'][:2]
            points.extend([[x-tile.width/(2*scale),y-tile.height/(2*scale)],[x+tile.width/(2*scale),y+tile.height/(2*scale)]])
        else: points.append([o['ins_pt'][0]+fonts[id(o)].getlength(o['text_value'])/scale,o['ins_pt'][1]+o['height']*2])
    left,right=min(v[0] for v in points),max(v[0] for v in points); bottom,top=min(v[1] for v in points)-4,max(v[1] for v in points)+4
    margin=24; im=Image.new('RGB',(int((right-left)*scale)+2*margin,int((top-bottom)*scale)+2*margin),'white'); draw=ImageDraw.Draw(im)
    def xy(v): return (margin+(v[0]-left)*scale,margin+(top-v[1])*scale)
    for o in lines: draw.line([xy(o['start']),xy(o['end'])],fill='#444444',width=1)
    for o in arcs:
        angles=[o['start_angle']+(o['end_angle']-o['start_angle'] if o['end_angle']>o['start_angle'] else o['end_angle']-o['start_angle']+2*math.pi)*n/60 for n in range(61)]
        draw.line([xy([o['center'][0]+o['radius']*math.cos(t),o['center'][1]+o['radius']*math.sin(t)]) for t in angles],fill='#444444',width=1)
    for o in solids: draw.polygon([xy(o['corner'+str(i)]) for i in range(1,5)],fill='#444444')
    for o in labels:
        if id(o) in tiles:
            tile=tiles[id(o)]; x,y=xy(o['ins_pt']); im.paste(tile,(round(x-tile.width/2),round(y-tile.height/2)),tile)
        else: draw.text(xy(o['ins_pt']),o['text_value'],font=fonts[id(o)],fill='#202020',anchor='ls')
    im.save(output/f'connection-{index}.png')
print('PASS: 8 seat records, 32 bolts, 32 inches weld, 8 depth references and 4 native connection diagrams')
