#!/usr/bin/env python3
"""Render independent native entity readback for visual QA (not an AutoCAD screenshot)."""
import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import re
from PIL import Image,ImageDraw,ImageFont

p=argparse.ArgumentParser(description=__doc__);p.add_argument('--directory',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args()
cases=[('deck-interactions','deck-interactions-AutoCad2018'),('deck-zones','deck-zones-AutoCad2018'),('deck-drafting','deck-drafting-AutoCad2018'),('deck-schedules','deck-page-1-AutoCad2018'),('circular-arcs','circular-arcs-AutoCad2018'),('curved-supports','curved-support-demo'),('beam-continuations','beam-continuation-demo'),('split-beam','split-beam-AutoCad2018'),('dimension-preferences','dimension-preferences-AutoCad2018'),('support-elevations','support-elevation-demo'),('axis-levels','axis-levels-demo-Lower-AutoCad2018'),('axis-levels','axis-levels-demo-Upper-AutoCad2018'),('drawn-length','drawn-length-demo')]
fontpath='/System/Library/Fonts/Supplemental/Arial.ttf'
def font(size):
    try:return ImageFont.truetype(fontpath,size)
    except OSError:return ImageFont.load_default()
def pts(e):
    typ=e.get('entity')
    if typ=='LINE':return [e['start'][:2],e['end'][:2]]
    if typ in ('ARC','CIRCLE'):
        start=e.get('start_angle',0);end=e.get('end_angle',2*math.pi)
        if end<=start:end+=2*math.pi
        cx,cy=e['center'][:2];r=e['radius']
        return [(cx+r*math.cos(start+(end-start)*i/128),cy+r*math.sin(start+(end-start)*i/128)) for i in range(129)]
    if typ=='ELLIPSE':
        cx,cy=e['center'][:2];ux,uy=e['sm_axis'][:2];ratio=e['axis_ratio']
        return [(cx+ux*math.cos(t)-uy*ratio*math.sin(t),cy+uy*math.cos(t)+ux*ratio*math.sin(t)) for t in [i*2*math.pi/128 for i in range(129)]]
    return []
results=[]
for sub,stem in cases:
    source=a.directory/sub/'validation'/(stem+'.json');dwg=source.parent.parent/(stem+'.dwg')
    data=json.loads(source.read_text());objects=data['OBJECTS'];handles={o['handle'][-1]:o for o in objects};model=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
    entities=[handles[h[-1]] for h in model.get('entities',[])]
    def visible(e):
        layer=handles.get(e.get("layer",[0])[-1],{})
        return not e.get("invisible") and not (layer.get("flag0",0) & 2)
    expanded=[]
    for e in entities:
        if not visible(e):continue
        if e.get('entity')=='DIMENSION_LINEAR':
            block=handles[e['block'][-1]];expanded += [handles[h[-1]] for h in block.get('entities',[])]
        else:expanded.append(e)
    paths=[(e,pts(e)) for e in expanded];bounds=[q for e,points in paths for q in points]
    assert bounds,source
    xmin=min(x for x,y in bounds);xmax=max(x for x,y in bounds);ymin=min(y for x,y in bounds);ymax=max(y for x,y in bounds)
    width,height=1600,1000;scale=min(1400/max(xmax-xmin,1),790/max(ymax-ymin,1));cx=(xmin+xmax)/2;cy=(ymin+ymax)/2
    def screen(q):return (width/2+(q[0]-cx)*scale,510-(q[1]-cy)*scale)
    img=Image.new('RGB',(width,height),'#000000');d=ImageDraw.Draw(img)
    d.text((36,22),stem,font=font(25),fill='#ffffff')
    d.text((36,57),'Independent DWG readback • stored palette/weights • approximate text metrics',font=font(16),fill='#b0b0b0')
    def native_color(e):
        value=e.get('color',{});layer=handles.get(e.get('layer',[0])[-1],{})
        if value.get('index') in (0,256):value=layer.get('color',{})
        if value.get('index')==7 or value.get('rgb','').lower()=='c3000007':return '#ffffff'
        rgb=value.get('rgb','')
        return '#'+rgb[-6:] if len(rgb)>=6 else '#ffffff'
    def native_width(e):
        weight=e.get('linewt',29)
        if weight>=29:weight=handles.get(e.get('layer',[0])[-1],{}).get('linewt',5)
        return max(1,round({3:.13,5:.18,7:.25,8:.30,9:.35,10:.40,11:.50}.get(weight,.18)*5))
    def stroke(points,color,width,pattern):
        if not pattern:d.line(points,fill=color,width=width);return
        index=0;remaining=pattern[0]
        for first,last in zip(points,points[1:]):
            dx,dy=last[0]-first[0],last[1]-first[1];length=math.hypot(dx,dy);done=0
            if length<=1e-9:continue
            while done<length:
                step=min(remaining,length-done)
                if index%2==0:d.line([(first[0]+dx*done/length,first[1]+dy*done/length),(first[0]+dx*(done+step)/length,first[1]+dy*(done+step)/length)],fill=color,width=width)
                done+=step;remaining-=step
                if remaining<=1e-8:index=(index+1)%len(pattern);remaining=pattern[index]
    for e,points in paths:
        if len(points)<2 or not visible(e):continue
        layer=handles.get(e.get('layer',[0])[-1],{});pattern=[]
        typ=handles.get(layer.get('ltype',[0])[-1],{}).get('name')
        if typ=='JD_GRID' and not e.get('ltype_flags'):pattern=[max(.1,x*data['HEADER']['LTSCALE']*scale) for x in (.625,.125,.125,.125)]
        stroke([screen(q) for q in points],native_color(e),native_width(e),pattern)
    text_count=0
    for e in expanded:
        if e.get('entity') not in ('MTEXT','TEXT') or not visible(e):continue
        value=e.get('text',e.get('text_value',''))
        if e.get('entity')=='MTEXT':
            # Remove group syntax throughout, preserving literal escaped braces.
            value=value.replace('\\{','\u0001').replace('\\}','\u0002')
            value=re.sub(r'\\U\+([0-9A-Fa-f]{4})',lambda m:chr(int(m[1],16)),value)
            value=value.replace('\\P','\n').replace('%%d','°')
            value=re.sub(r'\\[A-Za-z][^;]*;','',value).replace('{','').replace('}','')
            value=value.replace('\u0001','{').replace('\u0002','}')
        if not value:continue
        q=e.get('alignment_pt',e.get('ins_pt',[0,0])) if e.get('entity')=='TEXT' and (e.get('horiz_alignment',0) or e.get('vert_alignment',0)) else e.get('ins_pt',e.get('insert',[0,0,0]));x,y=screen(q);height_px=max(9,min(30,round(e.get('height',e.get('text_height',8))*scale)))
        if not(0<x<width and 85<y<925):continue
        color=native_color(e)
        # Honor recorded MTEXT attachment; font metrics/rotation remain approximate.
        if e.get('entity')=='MTEXT':
            attachment=e.get('attachment',2)
            horizontal=('l','m','r')[(attachment-1)%3];vertical=('a','m','d')[(attachment-1)//3]
        else:
            horizontal={0:'l',1:'m',2:'r',3:'l',4:'m',5:'l'}.get(e.get('horiz_alignment',0),'l')
            vertical={0:'d',1:'d',2:'m',3:'a'}.get(e.get('vert_alignment',0),'d')
        d.multiline_text((x,y),value,font=font(height_px),fill=color,anchor=horizontal+vertical,align={'l':'left','m':'center','r':'right'}[horizontal],spacing=1);text_count+=1
    counts=Counter(e.get('entity') for e in entities)
    d.line((36,935,width-36,935),fill='#606060');d.text((36,952),', '.join(f'{k}: {v}' for k,v in sorted(counts.items()))[:180],font=font(16),fill='#b0b0b0')
    path=a.output/(stem+'-native-preview.png');img.save(path)
    results.append({'file':str(dwg.relative_to(a.directory)),'sha256':hashlib.sha256(dwg.read_bytes()).hexdigest(),'preview':path.name,'source_reader_json':str(source.relative_to(a.directory)),'model_entities':dict(counts),'rendered_text_entities':text_count,'visual_inspection':'pending'})
    print('Rendered',path.name)
(a.output/'native-preview-check.json').write_text(json.dumps({'status':'passed','method':'Independent LibreDWG native entities rendered with Pillow; approximate text and line patterns, not AutoCAD execution','previews':results},indent=2)+'\n')
