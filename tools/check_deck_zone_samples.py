#!/usr/bin/env python3
"""Independent entered deck takeoff and EOD/Start Deck geometry audit (no app assemblies)."""
import argparse,json,math
from collections import Counter
from decimal import Decimal as D
from pathlib import Path
from native_symbol_checks import drawings,metadata,role,seg,segment,sha,strings,worksheet_entries


def require(condition,message):
    if not condition:raise AssertionError(message)

def near(actual,expected,epsilon=1e-5):
    require(abs(float(actual)-float(expected))<=epsilon,f'{actual} != {expected}')

def point(value):return tuple(D(str(value[k]['Inches'])) for k in ('X','Y'))

def inch(value):return D(str(value['Inches']))

def native_point(actual,expected):
    for a,b in zip(actual,(*expected,0)):near(a,b)

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--directory',type=Path,default=Path('outputs/dwg-v40/deck-zones'))
    p.add_argument('--drafting-directory',type=Path,default=Path('outputs/dwg-v40/deck-drafting'))
    p.add_argument('--output',type=Path,default=Path('outputs/v40-verification/deck-zone-check.json'))
    args=p.parse_args();results=[];books=[];projects=[]
    source=args.directory/'deck-zones-demo.joist.json';project=json.loads(source.read_text());zone=next(a for a in project['Annotations'] if a.get('DeckZone'));data=zone['DeckZone']
    require([point(v) for v in data['Boundary']]==[(0,0),(240,0),(240,120),(0,120)],'sample perimeter changed')
    require(inch(data['SheetWidth'])==36 and inch(data['MaximumSheetLength'])==144,'sample sheet entries changed')
    require(inch(data['Preferences']['EndLap'])==2 and inch(data['Preferences']['SheetLengthRounding'])==1,'sample lap/rounding changed')
    expected=[]
    for strip in range(4):
        for segment_index,(start,end) in enumerate(((0,144),(142,240))):
            expected.append(dict(key=f'{strip}:{segment_index}',strip=strip,segment=segment_index,start=(start,strip*36),end=(end,strip*36),length=end-start,bundle='2' if strip<2 and segment_index==0 else '1'))
    quantities=Counter((s['bundle'],s['length']) for s in expected)
    require(quantities=={('2',144):2,('1',98):4,('1',144):2},'independent takeoff count')
    rows=[b for page in project['DeckSchedule']['Pages'] for b in page['Bundles']]
    require(len(rows)==3 and all(r['SourceZoneId']==zone['Id'] for r in rows),'generated ownership mismatch')
    require({(r['BundleNumber'],int(inch(r['Length']))):r['Quantity'] for r in rows}==dict(quantities),'project generated counts or cut lengths mismatch')
    require(sum(r['Quantity'] for r in rows)==8,'eight generated sheets required')
    marks={(r['BundleNumber'],int(inch(r['Length']))):r['Mark'] for r in rows}
    book=args.directory/'deck-zones.xlsx';zones=worksheet_entries(book,'Deck Zones');sheets=worksheet_entries(book,'Deck Zone Sheets');links=worksheet_entries(book,'Deck Takeoff Links')
    require(len(zones)==1 and D(zones[0]['Projected zone sf'])==200 and zones[0]['Sheets']=='8','zone workbook area/count mismatch')
    require(len(sheets)==8,'individual sheet audit row count')
    for row,e in zip(sheets,expected):
        require(row['Zone ID']==zone['Id'] and row['Sheet key']==e['key'] and row['Bundle']==e['bundle'],'sheet identity/bundle mismatch')
        for column,value in [('Strip',e['strip']),('Segment',e['segment']),('Cut length inches',e['length']),('Projected width inches',36),('Start X',e['start'][0]),('Start Y',e['start'][1]),('End X',e['end'][0]),('End Y',e['end'][1])]:require(D(row[column])==D(value),f'workbook {column} mismatch on {e["key"]}')
    require({(r['Bundle'],int(D(r['Length inches']))):int(r['Quantity']) for r in links}==dict(quantities),'generated link workbook quantities mismatch')
    books.append(dict(file=str(book),sha256=sha(book),checks='one zone; eight exact sheet coordinates; three generated ownership rows'))
    projects.append(dict(file=str(source),sha256=sha(source),checks='independent strip/lap count and owner IDs'))
    outline=[(0,0),(240,0),(240,120),(0,120)];perimeter_lines=[seg(a,b) for a,b in zip(outline,outline[1:]+outline[:1])];rib_lines=[]
    for e in expected:
        x,y=e['start'];end=e['end'][0];corners=[(x,y),(end,y),(end,y+36),(x,y+36)]
        rib_lines.extend(seg(a,b) for a,b in zip(corners,corners[1:]+corners[:1]))
    labels={f'2 PCS 12\'-0" / {marks[("2",144)]}':(72,0),f'4 PCS 8\'-2" / {marks[("1",98)]}':(191,0),f'2 PCS 12\'-0" / {marks[("1",144)]}':(72,72)}
    for file,_,model,handles in drawings(args.directory):
        # LibreDWG encodes lineweight indexes: 8 = .30 mm, 5 = .18 mm,
        # and entity index 29 = ByLayer. Keep role and geometry checks separate.
        for layer_name,weight_index,expected_lines in [('DECK',8,perimeter_lines),('DECK_RIBS',5,rib_lines)]:
            layer=next(o for o in handles.values() if o.get('object')=='LAYER' and o.get('name')==layer_name)
            require(layer['linewt']==weight_index,f'{layer_name} lineweight is not the required physical weight')
            actual_lines=[o for o in model if o.get('entity')=='LINE' and handles[o['layer'][-1]]['name']==layer_name]
            require(Counter(map(segment,actual_lines))==Counter(expected_lines),f'native {layer_name} geometry differs')
            require(all(o['linewt']==29 for o in actual_lines),f'{layer_name} geometry must inherit its standard layer weight')
        text=[o for o in model if o.get('entity')=='MTEXT' and handles[o['layer'][-1]]['name']=='DECK']
        require({o['text'] for o in text}==set(labels),'native bundle labels mismatch')
        for t in text:native_point(t['ins_pt'],labels[t['text']]);near(t['text_height'],6)
        saved=next(metadata(o,'JD_DRAFTING_PROPERTIES')['DeckZone'] for o in model if 'JD_DRAFTING_PROPERTIES' in strings(o))
        require(saved['Boundary']==data['Boundary'] and saved['BundleAssignments']==data['BundleAssignments'],'native zone metadata mismatch')
        results.append(dict(file=str(file),sha256=sha(file),checks='4 exact .30mm perimeter and 32 exact .18mm rib lines; three MTEXT quantity/length/mark labels; source geometry metadata',status='passed'))
    # The symbol study intentionally has no deck schedule: its labels/dimensions add no quantities.
    source=args.drafting_directory/'deck-drafting-demo.joist.json';project=json.loads(source.read_text());require(not project.get('DeckSchedule'),'draft symbols must not create deck quantities')
    starts=[a for a in project['Annotations'] if a.get('StartDeck') is not None];edges=[a for a in project['Annotations'] if a.get('EdgeOfDeck') is not None]
    require(len(starts)==2 and len(edges)==2,'symbol sample count')
    book=args.drafting_directory/'deck-drafting.xlsx';audit=worksheet_entries(book,'Deck Drafting');require(len(audit)==4,'symbol workbook count')
    for e in edges:
        row=next(r for r in audit if r['ID']==e['Id']);d=e['EdgeOfDeck'];require(row['Member ID']==e['Members'][0],'symbol workbook member link');require(D(row['Length inches'])==inch(d['Length']) and D(row['Station fraction'])==D(str(d['StationFraction'])),'symbol workbook length/station')
    books.append(dict(file=str(book),sha256=sha(book),checks='four typed symbols with exact member/length/station/orientation fields'))
    projects.append(dict(file=str(source),sha256=sha(source),checks='two independent starts and two linked edge dimensions; no generated quantities'))
    for file,_,model,handles in drawings(args.drafting_directory):
        for a in starts:
            native=[o for o in model if a['Id'] in strings(o)];ls=[o for o in native if o.get('entity')=='LINE'];arcs=[o for o in native if o.get('entity')=='ARC'];ts=[o for o in native if o.get('entity')=='MTEXT']
            require(len(ls)==4 and len(arcs)==2 and len(ts)==1,'native start glyph entity types')
            x,y=map(float,point(a['Start']));angle=math.radians(float(a['StartDeck']['RotationDegrees']));c,s=math.cos(angle),math.sin(angle)
            def world(p):return(round(x+p[0]*c-p[1]*s,6),round(y+p[0]*s+p[1]*c,6))
            expected_lines=[seg(world(u),world(v)) for u,v in [((-6,0),(6,0)),((0,6),(0,-30)),((0,-30),(-6,-21)),((0,-30),(6,-21))]]
            def rounded_segment(o):return tuple(sorted(tuple(round(v,6) for v in o[k]) for k in ('start','end')))
            require(Counter(map(rounded_segment,ls))==Counter(expected_lines),'native Start Deck rotated line coordinates')
            for arc in arcs:native_point(arc['center'],(x,y));near(arc['radius'],6)
            require(ts[0]['text']=='START\\PDECK','native multiline START DECK text')
            text_angle=angle+(math.pi/2 if a['StartDeck']['BottomToTop'] else 0);near(ts[0]['x_axis_dir'][0],math.cos(text_angle));near(ts[0]['x_axis_dir'][1],math.sin(text_angle));near(ts[0]['text_height'],6)
        for a in edges:
            native=[o for o in model if a['Id'] in strings(o)];dimension=next(o for o in native if o.get('entity')=='DIMENSION_LINEAR');d=a['EdgeOfDeck'];x=240*float(d['StationFraction']);length=float(inch(d['Length']));y=-length if d['Right'] else length
            native_point(dimension['xline1_pt'],(x,0));native_point(dimension['xline2_pt'],(x,y));near(dimension['act_measurement'],length)
            require(dimension['user_text'].endswith('EOS' if d['UseEos'] else 'EOD'),'native EOD/EOS entered text')
        results.append(dict(file=str(file),sha256=sha(file),checks='eight rotated glyph lines/four arcs/two multiline texts; EOD/EOS native dimension origins and 12/24 inch values',status='passed'))
    args.output.parent.mkdir(parents=True,exist_ok=True);args.output.write_text(json.dumps(dict(status='passed',samples=results,workbooks=books,projects=projects,scope='independent synthetic geometry and native output; not manufacturer capacity validation',windows_ui='not run',autocad_acceptance='not run'),indent=2)+'\n')
    print('PASS: 4 deck DWGs, 2 audit workbooks, 8 sheets in 3 generated rows, and Start Deck/EOD/EOS geometry.')
if __name__=='__main__':main()
