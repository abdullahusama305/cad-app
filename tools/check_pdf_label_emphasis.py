#!/usr/bin/env python3
"""Independently inspect V42 generated mark/bridging font emphasis in LibreDWG JSON."""
import argparse, hashlib, json
from collections import Counter
from pathlib import Path

p=argparse.ArgumentParser(description=__doc__)
p.add_argument('--directory',type=Path,default=Path('outputs/dwg-v42'))
p.add_argument('--output',type=Path,default=Path('outputs/v42-verification/pdf-label-emphasis.json'))
a=p.parse_args();results=[];totals=Counter()
def role(o,name):return any(e.get('value')==name for e in o.get('eed',[]))
def control(text):return text.replace('\\\\','\\')
for report in sorted(a.directory.rglob('validation/independent-checks.json')):
 for row in json.loads(report.read_text()):
  file=report.parent.parent/row['file']
  assert row['reader_status']=='SUCCESS 0x0' and hashlib.sha256(file.read_bytes()).hexdigest()==row['sha256'],file
  objects=json.loads((report.parent/(file.stem+'.json')).read_text())['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
  block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
  model=[handles[h[-1]] for h in block.get('entities',[])];counts=Counter()
  styles={o['name']:o for o in objects if o.get('object')=='STYLE'}
  assert styles['JD_TEXT']['font_file']=='arial.ttf' and styles['JD_SCHEDULE']['font_file']=='arial.ttf'
  assert styles['JD_MARK']['font_file']=='arialbd.ttf'
  for o in model:
   entity=o.get('entity');text=control(o.get('text',o.get('text_value','')))
   if entity=='MTEXT' and (role(o,'JoistLabel') or role(o,'SupportLabel')):
    prefix='{\\fArial|b1|i0;'
    assert text.startswith(prefix) and '}' in text,(file,text)
    stop=text.index('}',len(prefix));assert stop>len(prefix) and len(text)>stop+1,(file,text)
    assert '\\fArial|b1' not in text[stop+1:],(file,'designation became bold',text)
    assert handles[o['style'][-1]]['font_file']=='arial.ttf';counts['mixed_member_labels']+=1
   if entity=='TEXT' and (role(o,'JoistLabel') or role(o,'SupportLabel')) and handles[o['style'][-1]].get('name')=='JD_MARK':
    assert handles[o['style'][-1]]['font_file']=='arialbd.ttf';counts['mark_only_labels']+=1
   if entity=='MTEXT' and handles[o['layer'][-1]]['name']=='BRIDGING_LABELS' and any(role(o,k) for k in ('HorizontalBridging','CrossBridging','UpliftBridging')):
    assert handles[o['style'][-1]]['font_file']=='arialbd.ttf',(file,text);counts['bridging_labels']+=1
   if entity=='MTEXT' and role(o,'GroupMark') and '{\\fArial|b1|i0;' in text:
    assert handles[o['style'][-1]]['font_file']=='arial.ttf';counts['ranged_group_labels']+=1
  totals.update(counts);results.append(dict(file=str(file.relative_to(a.directory)),sha256=row['sha256'],checked=dict(counts)))
# The release fixture set uses modern styled group bars. Legacy mixed group ranges
# are round-tripped in PdfLabelEmphasisSpecs; validate them here whenever present.
assert results and totals['mixed_member_labels'] and totals['mark_only_labels'] and totals['bridging_labels'],totals
a.output.parent.mkdir(parents=True,exist_ok=True)
a.output.write_text(json.dumps(dict(status='passed',reader='GNU LibreDWG 0.14',dwgs=len(results),labels=dict(totals),checks=results,windows_autocad_execution='not run'),indent=2)+'\n')
print('PASS:',len(results),'DWGs;',dict(totals),'; regular base/dimension typography with targeted bold marks and bridging.')
