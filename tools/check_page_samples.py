#!/usr/bin/env python3
"""Independent V28 page metadata, detached dimensions and portable native xref checks."""
import argparse,hashlib,json,math
from pathlib import Path
parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--directory',default='outputs/dwg-v28',type=Path);parser.add_argument('--output',default='outputs/v28-verification/page-check.json',type=Path);args=parser.parse_args();folder=args.directory;results=[]
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def near(a,b): assert math.isclose(a,b,abs_tol=1e-6),(a,b)
def read(path):
    data=json.loads(path.read_text());objects=data['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
    def members(name):
        block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')==name)
        return [handles[h[-1]] for h in block.get('entities',[])]
    return data,handles,members('*Model_Space'),members('*Paper_Space')
for directory in sorted(folder.iterdir()):
    if not directory.is_dir() or not directory.name.startswith('AutoCad') or not (directory/'export-reports.json').exists():continue
    reports=json.loads((directory/'export-reports.json').read_text())
    checks=json.loads((directory/'validation/independent-checks.json').read_text())
    profile=json.loads((directory/'transfer-profile.json').read_text())
    for name,report in reports.items():
        path=directory/(name+'.dwg');check=next(c for c in checks if c['file']==path.name)
        assert check['sha256']==sha(path) and check['reader_status']=='SUCCESS 0x0'
        data,handles,model,paper=read(directory/'validation'/(name+'.json'))
        text='\n'.join(o.get('text_value','') for o in paper if o.get('entity')=='TEXT')
        if name=='TB1':
            assert not model
            for term in ['JOIST SECTIONS','JE4.0','Page 3 of 5','FOR APPROVAL','NOT FOR FIELD USE','Checked: 2026-10-27','Sent for use: 2026-10-28','100 Sample Street']:assert term in text,term
            assert 'PLAN SIZE:' not in text
        elif name=='TB2':
            assert not model
            insert=next(o for o in paper if o.get('entity')=='INSERT')
            attrs={handles[h[-1]]['tag']:handles[h[-1]] for h in insert['attribs']}
            assert attrs['TITLE']['text_value']=='TEMPLATE PAGE' and attrs['PAGE']['text_value']=='4' and attrs['PAGES']['text_value']=='5'
            assert all(a['style'][-1] in handles and a['keep_duplicate_records']==0 for a in attrs.values())
        else:
            assert 'PLAN SIZE:' in text
            dims=[o for o in model if o.get('entity')=='DIMENSION_LINEAR']
            # Member labels can be rich MTEXT (bold marks with regular designations).
            # Detached dimension text is identified by the writer's existing role tag.
            def detached(o):return o.get('entity')=='MTEXT' and any(e.get('value')=='DetachedDimensionLabel' for e in o.get('eed',[]))
            if name=='Plan-Above':
                labels=[o for o in model if detached(o)];assert len(labels)==len(dims)==2
                assert any(t['text']=='EQ.' for t in labels)
                for dim,label in zip(dims,labels):
                    assert dim['user_text']==' ';near(dim['act_measurement'],120)
                    block=handles[dim['block'][-1]];assert not any(handles[h[-1]].get('entity')=='MTEXT' for h in block['entities'])
                    assert label['ins_pt'][1]>dim['def_pt'][1]
            elif name=='Plan-Grouped':
                assert not any(detached(o) for o in model)
                assert dims[0]['user_text']=='EQ.' and dims[0]['text_midpt'][1]<dims[0]['def_pt'][1]
        references=[o for o in model if o.get('entity')=='INSERT' and handles[o['block_header'][-1]].get('blkisxref')]
        assert len(references)==len(report['ExternalReferences'])
        for insert,reference in zip(references,report['ExternalReferences']):
            block=handles[insert['block_header'][-1]];assert block['xrefoverlaid']==1 and block['base_pt']==[0,0,0]
            # LibreDWG JSON escapes path separators twice; the native C# reader checks the exact single-separator value.
            path_text=block['xref_pname'].replace('\\\\','\\').replace('\\','/')
            assert path_text==reference['StoredPath'].replace('\\','/') and not Path(path_text).is_absolute()
            copied=directory/path_text;assert copied.is_file() and sha(copied)==reference['Sha256']==sha(folder/'source-reference.dwg')
            for scale in insert['scale']:near(scale,.5)
            if name=='Only-References':
                assert len(model)==1 and not report['Dimensions']
                for actual,expected in zip(insert['ins_pt'],[120,-30,0]):near(actual,expected)
                near(insert['rotation'],math.pi/2)
            else:
                for actual,expected in zip(insert['ins_pt'],[24,12,0]):near(actual,expected)
                near(insert.get('rotation',0),0)
            row=next(r for r in profile['Sheets'] if r['FileName']==name)
            assert (directory/row['ExternalReferences'][0]['File']).resolve()==copied.resolve()
        results.append(dict(file=str(path.relative_to(folder)),sha256=sha(path),status='passed',kind=report['OutputKind'],model_entities=len(model),native_xrefs=len(references),page_metadata='passed',dimension_labels='passed'))
assert len(results)==12 and sum(r['native_xrefs'] for r in results)==4
out=dict(status='passed',samples=results,windows_ui='not run',autocad_acceptance='not run')
args.output.write_text(json.dumps(out,indent=2)+'\n')
print('PASS: 12 DWGs across both formats; blank pages, native title attributes, page numbering/status/address, grouped/above labels, 4 relocated native xrefs and unchanged copied source files.')
