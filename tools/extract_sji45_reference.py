#!/usr/bin/env python3
"""Reproduce the approved full-catalog extraction with visible-page clipping and ASD/LRFD crosschecks."""
from pathlib import Path
import argparse,csv,hashlib,io,json
import pdfplumber
from extract_sji_reference import extract
def main():
 p=argparse.ArgumentParser();p.add_argument('pdf',type=Path);p.add_argument('--output',type=Path,required=True);p.add_argument('--report',type=Path,required=True);a=p.parse_args()
 metadata=json.loads(Path('research/references/review-v22/sji-designations.json').read_text())
 digest=hashlib.sha256(a.pdf.read_bytes()).hexdigest();assert digest==metadata['Sha256'],'Approved PDF changed; review before extraction'
 rows=[];conflicts=[];missing=[]
 with pdfplumber.open(a.pdf) as pdf:
  for idx,printed,delta in [(i,i-5,9)for i in range(76,80)]+[(i,i-5,21)for i in range(140,149)]:
   page=pdf.pages[idx].crop((0,0,612,1100),strict=False) if idx==148 else pdf.pages[idx].crop(pdf.pages[idx].bbox);other=pdf.pages[idx-delta].crop((0,0,612,1100),strict=False) if idx==148 else pdf.pages[idx-delta].crop(pdf.pages[idx-delta].bbox)
   companions={(r['designation'],r['span_inches']):r for r in extract(other,printed-delta,1100 if idx==148 else 730)}
   for row in extract(page,printed,1100 if idx==148 else 730):
    peer=companions.get((row['designation'],row['span_inches']))
    if peer is None:missing.append(row);continue
    if float(row['weight_plf'])!=float(peer['weight_plf']) or row['deflection_l360_plf']!=peer['deflection_l360_plf'] or abs(row['total_plf']*1.5-peer['total_plf'])>1.5:conflicts.append({'asd':row,'lrfd':peer})
    else:
     if idx==148 and row['span_inches']>72*12: row['page']=144
     rows.append(row)
 old=list(csv.DictReader(a.output.open())) if a.output.exists() else []
 changes=[];index={(r['designation'],r['span_inches']):r for r in rows}
 for r in old:
  match=index.get((r['designation'],int(r['span_inches'])))
  if match is None or any(float(r[k])!=float(match[k])for k in ('total_plf','deflection_l360_plf','weight_plf')):changes.append({'previous':r,'approved':match})
 with a.output.open('w')as f:
  writer=csv.DictWriter(f,fieldnames=list(rows[0]));writer.writeheader();writer.writerows(rows)
 a.report.write_text(json.dumps({'source':metadata['Source'],'sha256':digest,'rows':len(rows),'designations':len({r['designation']for r in rows}),'missingCompanionRows':missing,'excludedConflicts':conflicts,'changesFromPreviousSource':changes},indent=2))
 print(len(rows),'rows',len(conflicts),'excluded conflicts',len(changes),'changed/removed previous rows')
if __name__=='__main__':main()
