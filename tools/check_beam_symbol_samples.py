#!/usr/bin/env python3
"""Independent beam glyph coordinates, U cues and native XLSX metadata checks."""
import argparse
from collections import Counter
from pathlib import Path
from native_symbol_checks import drawings,metadata,role,seg,segment,sha,worksheet_entries,write_report

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--directory',type=Path,default=Path('outputs/dwg-v38/beam-symbols'))
p.add_argument('--output',type=Path,default=Path('outputs/v38-verification/beam-symbols-check.json'))
a=p.parse_args();results=[]
names=['Legacy','Circle','Cross','CircleCross','Tick','None']
for file,data,model,handles in drawings(a.directory):
    layer=lambda o:handles[o['layer'][-1]]['name']
    lines=[o for o in model if o.get('entity')=='LINE' and layer(o)=='BEAMS'];circles=[o for o in model if o.get('entity')=='CIRCLE' and layer(o)=='BEAMS']
    assert len(lines)==51 and len(circles)==9
    beams=[o for o in model if role(o,'Beam')];assert len(beams)==6
    for i,beam in enumerate(sorted(beams,key=lambda o:o['start'][1])):
        assert beam['start']==[0,i*60,0] and beam['end']==[120,i*60,0]
        detail=metadata(beam,'JD_BEAM_DETAIL');assert detail.get('StudGlyph',0)==i and detail['StudSymbol']=='TAG'+str(i)
        assert detail.get('StudSymbolRadius')==(None if i==0 else {'Inches':3})
        assert metadata(beam,'JD_BEAM_RESOLVED')['Count']==3
    assert Counter((tuple(o['center']),o['radius']) for o in circles)==Counter(((x,y,0),r) for y,r in ((0,2.4),(60,3),(180,3)) for x in (20,60,100))
    expected=[]
    for i in (0,2,3,4):
        y=i*60;r=2.4 if i==0 else 3
        for x in (20,60,100):
            if i!=4:expected.append(seg((x-r,y),(x+r,y)))
            expected.append(seg((x,y-r),(x,y+r)))
    assert Counter(segment(o) for o in model if role(o,'BeamStudCross'))==Counter(expected)
    cue_points=[[(54,-6),(54,6),(66,6),(66,-6)],[(54,66),(54,54),(66,54),(66,66)],[(66,114),(54,114),(54,126),(66,126)],[(54,174),(66,174),(66,186),(54,186)]]
    assert Counter(segment(o) for o in model if role(o,'BeamChannelOrientation'))==Counter(seg(a,b) for points in cue_points for a,b in zip(points,points[1:]))
    results.append(dict(file=file.name,sha256=sha(file),status='passed',beam_lines=51,stud_circles=9,checks='all glyph coordinates/radii, four U cues, six beam details and eighteen stations'))
book=a.directory/'beam-symbols.xlsx';entries=worksheet_entries(book,'Beam Details')
assert len(entries)==6 and [r['Stud glyph'] for r in entries]==names
assert [r['Symbol radius'] for r in entries]==['']+['3"']*5
assert [r['U orientation'] for r in entries]==['Near','Far','Top','Bottom','Unspecified','Unspecified']
assert all(r['Stud quantity']=='3' for r in entries) and [r['Stud symbol'] for r in entries]==['TAG'+str(i) for i in range(6)]
stations=worksheet_entries(book,'Beam Stud Layout');assert len(stations)==18
for i in range(6):
    rows=stations[i*3:i*3+3];assert [r['Mark'] for r in rows]==['GS_'+names[i]]*3 and [r['Symbol'] for r in rows]==['TAG'+str(i)]*3
    assert [r['Number'] for r in rows]==['1','2','3']
write_report(a.output,results,book,'native XML: six glyph/radius/orientation records, tags and eighteen calculated stations including hidden None')
print('PASS: 2 beam-symbol DWGs; 51 lines and 9 circles each; 18 scheduled stud stations.')
