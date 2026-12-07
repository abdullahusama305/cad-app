#!/usr/bin/env python3
"""Independent H/V corner coordinates, metadata and native workbook XML checks."""
import argparse
from collections import Counter
from pathlib import Path
from native_symbol_checks import drawings,metadata,role,seg,segment,sha,worksheet_entries,write_report

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--directory',type=Path,default=Path('outputs/dwg-v38/bridging-orientations'))
p.add_argument('--output',type=Path,default=Path('outputs/v38-verification/bridging-orientations-check.json'))
a=p.parse_args();results=[]
expected=[seg((x,50),(x,70)) for x in (0,60,120)]+[seg((x,60),(x+60,60)) for x in (0,60)]
for i in range(1,5):
    y=60+i*60;top=i<3;falling=i in (1,4)
    for x in (0,60):
        expected.extend([seg((x,y+(10 if top else -10)),(x+60,y+(10 if top else -10))),seg((x,y+(10 if falling else -10)),(x+60,y+(-10 if falling else 10)))])
for file,data,model,handles in drawings(a.directory):
    lines=[o for o in model if o.get('entity')=='LINE' and handles[o['layer'][-1]]['name']=='BRIDGING']
    labels=[o for o in model if o.get('entity')=='MTEXT' and handles[o['layer'][-1]]['name']=='BRIDGING_LABELS']
    assert len(lines)==21 and Counter(map(segment,lines))==Counter(expected)
    assert all(handles[o['ltype'][-1]]['name']=='Continuous' if 'ltype' in o else True for o in lines)
    assert {o['text'] for o in labels}=={'H1','V1','V2','V3','V4'}
    styles=[metadata(o,'JD_BRIDGING_PATTERN')['BridgingStyle'] for o in lines]
    assert Counter(s.get('SymbolPattern',0) for s in styles)=={1:5,0:16}
    assert Counter(s.get('VerticalOrientation',0) for s in styles)=={0:5,1:4,2:4,3:4,4:4}
    results.append(dict(file=file.name,sha256=sha(file),status='passed',bridging_lines=21,labels=5,checks='exact H/V coordinates, continuous lines and persisted pattern metadata'))
book=a.directory/'bridging-orientations.xlsx';entries=worksheet_entries(book,'Bridging Schedule')
assert len(entries)==5 and [r['Tag'] for r in entries]==['H1','V1','V2','V3','V4']
assert [r['Symbol pattern'] for r in entries]==['H','Standard','Standard','Standard','Standard']
assert [r['V orientation'] for r in entries]==['Regular','TopFalling','TopRising','BottomRising','BottomFalling']
assert [r['Plane'] for r in entries]==['Both','Unspecified','Unspecified','Unspecified','Unspecified']
assert all(r['Qty']=='1' and r['Linked joists']=='J1, J1, J1' and r['Material']=='Entered test material' and r['Drawing line type']=='Continuous' for r in entries)
assert [r['Stations from start'] for r in entries]==['; '.join([str(y//12)+"'-0\""]*3) for y in range(60,301,60)]
write_report(a.output,results,book,'native XML: five orientation rows, exact member stations, entered quantities/material and pattern fields')
print('PASS: 2 H/V DWGs; 21 exact lines and 5 labels each; five workbook orientation rows.')
