#!/usr/bin/env python3
"""Check native MTEXT, SOLID triangles, styles and fixed layers using LibreDWG JSON."""
import argparse,hashlib,json,math
from pathlib import Path
from native_style_checks import style_argument,fixed_layers,fixed_text,resolved_lineweight
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--directory',type=Path,default=Path('outputs/dwg-v41/text-bars'))
parser.add_argument('--output',type=Path,default=Path('outputs/v41-verification/text-bar-check.json'))
style_argument(parser)
args=parser.parse_args();folder=args.directory;results=[]
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
checks=json.loads((folder/'validation/independent-checks.json').read_text())
for check in checks:
    file=folder/check['file'];assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(file)
    data=json.loads((folder/'validation'/(file.stem+'.json')).read_text());objects=data['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
    model_block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
    model=[handles[h[-1]] for h in model_block['entities']]
    texts=[o for o in model if o.get('entity')=='MTEXT'];solids=[o for o in model if o.get('entity')=='SOLID']
    assert len(texts)==7 and len(solids)==8
    def layer(o):return handles[o['layer'][-1]]['name']
    bars=[o for o in texts if layer(o)=='MEMBER_LABELS']
    assert [o['text'] for o in bars]==['(2) 24LH09','(4) 24K10','(5) 24LH09','(3) W8x18']
    assert all(o['attachment']==8 and o['text_height']==12 and o['rect_width']==0 for o in bars)
    assert bars[-1]['x_axis_dir']==[0,1,0]
    assert all(o['corner3']==o['corner4'] and layer(o)=='MEMBER_LABELS' for o in solids)
    for index,(left,right) in enumerate(zip(solids[0:6:2],solids[1:6:2])):
        assert left['corner1']==[[60,130],[180,130],[420,130]][index]
        assert right['corner1']==[[120,130],[360,130],[660,130]][index]
        assert left['corner2'][0]>left['corner1'][0] and right['corner2'][0]<right['corner1'][0]
    assert solids[-2]['corner1']==[600,480] and solids[-1]['corner1']==[600,600]
    low=next(o for o in texts if o['text']=='W14x22(LOW)');assert low['ins_pt']==[25,80,0] and low['x_axis_dir']==[0,1,0] and low['attachment']==1
    high=next(o for o in texts if o['text']=='W14x22(HIGH)');assert high['ins_pt']==[480,-24,0] and high['x_axis_dir']==[1,0,0]
    note=next(o for o in texts if 'TEST ONLY' in o['text'])
    # LibreDWG decodes Unicode escapes; MTEXT control and literal backslashes remain distinct.
    assert note['text']==r'\LTEST ONLY — NOT FOR CONSTRUCTION\PLiteral \{braces\}, \\P, 100% and %%d\l'
    assert note['text_height']==8 and handles[note['style'][-1]]['font_file']=='arialbi.ttf'
    assert handles[low['style'][-1]]['font_file']=='arial.ttf'
    if args.style=='fixed-v41':
        fixed_layers(objects,['TEXT','MEMBER_LABELS','JOISTS','BEAMS','GRID']);fixed_text(texts)
        assert all(resolved_lineweight(o,handles)==5 for o in solids), 'Text-bar arrows must use 0.18 mm.'
    else:
        for name,rgb in {'TEXT':'ffff00','JOISTS':'ff0000','BEAMS':'c000c0','GRID':'b0b0b0'}.items():
            actual=next(o for o in objects if o.get('object')=='LAYER' and o.get('name')==name)
            assert actual['color']['rgb'][-6:]==rgb
    report=json.loads((folder/'export-reports.json').read_text())[file.stem]
    assert report['PlanWidthInches']>720 and report['PlanHeightInches']>670
    results.append(dict(file=file.name,sha256=sha(file),status='passed',native_mtext=len(texts),filled_arrows=len(solids),style_contract=args.style,text_styles_rotation_attachment='passed',literal_multiline_escaping='passed',viewport_fitting='passed'))
assert len(results)==2
args.output.write_text(json.dumps(dict(status='passed',samples=results,windows_ui='not run',autocad_acceptance='not run'),indent=2)+'\n')
print('PASS: 2 native DWGs; 7 editable MTEXT entities and 8 filled arrowheads each, contiguous groups, rotation, attachment, multiline escaping, font styles and fitting.')
