#!/usr/bin/env python3
"""Extract numeric KCS/DLH facts from the pinned SJI 45th-edition PDF.

Companion LRFD tables independently crosscheck ASD values; differences larger
than integer rounding tolerance are excluded, never repaired or interpolated.
Source artwork/text is not redistributed. Requires pdfplumber.
"""
from pathlib import Path
import argparse,csv,hashlib,json,re
from decimal import Decimal
import pdfplumber
SHA='c5afdfb9b83b0f43941be6f3d97eaaa98efe37643e729c0b4bca9a5d72c78029'
SOURCE='https://cscsteelusa.com/wp-content/uploads/2022/11/SJI-45-Edition-120221-akbmaj.pdf'
# Visible published column headings, independently checked against SJI's standalone load tables.
SPANS={52:list(range(90,105)),56:list(range(98,113)),60:list(range(106,121)),64:list(range(114,129)),68:list(range(122,137)),72:list(range(130,145)),80:[112,115,118,121,124,127,130,133,136,139,142,145,148,151,155,160],88:[121,124,127,130,133,136,139,142,145,148,151,155,160,165,170,175],96:[130,133,136,139,142,145,148,151,155,160,165,170,175,180,185,190],104:[139,142,145,148,151,155,160,165,170,175,180,185,190,195,200,205],112:[148,151,155,160,165,170,175,180,185,190,195,200,205,210,215,220],120:[166,170,175,180,185,190,195,200,205,210,215,220,225,230,235,240]}
SAFE_START={52:62,56:67,60:71,64:76,68:81,72:85,80:81,88:89,96:97,104:105,112:113,120:121}
def dec(v):return Decimal(str(v))
def red(w):return w['non_stroking_color']==(1.0,0.0,0.0)
def kcs(page):
 result={}
 for line in page.extract_text().splitlines():
  c=line.split()
  if not c or not re.fullmatch(r'\d+KCS\d',c[0]):continue
  assert len(c)==8,c
  result[c[0]]=dict(designation=c[0],depth_inches=int(c[1]),moment_kip_inches=int(c[2]),shear_pounds=int(c[3]),weight_plf=c[4],gross_inertia_in4=int(c[5]),erection_bridge_after_inches='' if c[6]=='NA' else int(c[6].split('-')[0])*12,bridging_section=int(c[7]),page=83)
 assert len(result)==40
 return result

def dlh(page,printed):
 words=page.crop(page.bbox).extract_words(extra_attrs=['non_stroking_color'])
 anchors=sorted([w for w in words if re.fullmatch(r'\d+DLH\d+',w['text'])],key=lambda w:w['top'])
 facts=[];rules=[];seen=set()
 for a in anchors:
  designation=a['text'];depth=int(designation.split('DLH')[0]);spans=SPANS[depth];n=len(spans)
  nums=sorted([w for w in words if re.fullmatch(r'\d+',w['text']) and not red(w) and abs(w['top']-a['top'])<2 and w['x0']>a['x1']],key=lambda w:w['x0'])
  blacks=[int(w['text']) for w in nums];assert len(blacks) in (n+4,n+5),(designation,blacks)
  reds=sorted([w for w in words if re.fullmatch(r'\d+',w['text']) and 5<w['top']-a['top']<9 and w['x0']>nums[-n]['x0']-6],key=lambda w:w['x0'])
  assert len(reds)==n,(designation,reds)
  if depth not in seen:
   # Column headings occur immediately above each depth block; only the paired-load columns count.
   headers=sorted([w for w in words if re.fullmatch(r'\d+',w['text']) and not red(w) and a['top']-12<w['top']<a['top']-2 and w['x0']>nums[-n]['x0']-6],key=lambda w:w['x0'])
   assert [int(w['text']) for w in headers]==spans,(designation,[w['text'] for w in headers])
   seen.add(depth)
  weight,recorded_depth,maxload=blacks[:3];assert recorded_depth==depth
  pre=blacks[3:-n];safe=pre[-1]
  if depth not in {int(r['designation'].split('DLH')[0]) for r in rules}:
   header_range=sorted([w for w in words if re.fullmatch(r'\d+-\d+',w['text']) and a['top']-12<w['top']<a['top']-2],key=lambda w:w['x0'])
   safe_header=header_range[-1] if len(pre)==2 and pre[0]==maxload else header_range[0]
   assert int(safe_header['text'].split('-')[0])==SAFE_START[depth],(designation,safe_header)
  if len(pre)==2:assert pre[0] in (safe,maxload),(designation,pre)
  rules.append(dict(designation=designation,safe_load_starts_inches=SAFE_START[depth]*12,maximum_load_plf=maxload,safe_load_pounds=safe,first_table_span_inches=spans[0]*12,first_table_live_plf=int(reds[0]['text']),page=printed))
  for i,s in enumerate(spans):
   facts.append(dict(designation=designation,series='DLH',span_inches=s*12,total_plf=blacks[-n+i],deflection_l360_plf=int(reds[i]['text']),weight_plf=weight,page=printed,next_span_inches=spans[i+1]*12 if i+1<n else ''))
 return facts,rules

def write(path,rows):
 with path.open('w',newline='') as f:
  w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
def main():
 a=argparse.ArgumentParser();a.add_argument('pdf',type=Path);a.add_argument('--output-directory',type=Path,required=True);a.add_argument('--report',type=Path,required=True);args=a.parse_args()
 assert hashlib.sha256(args.pdf.read_bytes()).hexdigest()==SHA,'Pinned source changed: review before extracting'
 excluded=[]
 with pdfplumber.open(args.pdf) as p:
  kc=kcs(p.pages[88]);kl=kcs(p.pages[85])
  for d,r in kc.items():
   peer=kl[d]
   assert abs(dec(r['moment_kip_inches'])*dec('1.5')-peer['moment_kip_inches'])<=1,(d,r,peer)
   assert dec(r['shear_pounds'])*dec('1.5')==peer['shear_pounds'],d
   assert all(r[k]==peer[k] for k in ['depth_inches','weight_plf','gross_inertia_in4','erection_bridge_after_inches','bridging_section']),d
  asd=[];lrfd=[];ar=[];lr=[]
  for ai,li,printed in [(166,161,157),(167,162,158)]:
   f,r=dlh(p.pages[ai],printed);asd+=f;ar+=r
   f,r=dlh(p.pages[li],printed-5);lrfd+=f;lr+=r
  li={(r['designation'],r['span_inches']):r for r in lrfd};valid=[]
  for r in asd:
   peer=li[(r['designation'],r['span_inches'])]
   if r['weight_plf']!=peer['weight_plf'] or r['deflection_l360_plf']!=peer['deflection_l360_plf'] or abs(dec(r['total_plf'])*dec('1.5')-peer['total_plf'])>dec('1.5'):
    excluded.append(dict(asd=r,lrfd=peer))
   else:valid.append(r)
  short=[];lr={r['designation']:r for r in lr}
  for r in ar:
   peer=lr[r['designation']]
   assert r['safe_load_starts_inches']==peer['safe_load_starts_inches'] and r['first_table_span_inches']==peer['first_table_span_inches'] and r['first_table_live_plf']==peer['first_table_live_plf']
   assert abs(dec(r['maximum_load_plf'])*dec('1.5')-peer['maximum_load_plf'])<=dec('1.5'),(r,peer)
   assert dec(r['safe_load_pounds'])*dec('1.5')==peer['safe_load_pounds'],(r,peer)
   short.append(r)
  assert len(kc)==40 and len(short)==78 and len(asd)==1206
  args.output_directory.mkdir(parents=True,exist_ok=True)
  write(args.output_directory/'sji-2020-kcs-asd.csv',list(kc.values()));write(args.output_directory/'sji-2020-dlh-asd.csv',valid);write(args.output_directory/'sji-2020-dlh-short-spans.csv',short)
  args.report.write_text(json.dumps(dict(source=SOURCE,sha256=SHA,reviewDate='2026-11-02',kcsDesignations=len(kc),dlhDesignations=len(short),dlhRows=len(valid),dlhExtractedRows=len(asd),excludedConflicts=excluded,companionCheck='ASD/LRFD strength 1.5x within integer rounding tolerance; identical deflection, weight, gross inertia and span metadata',standaloneVisualCheck=dict(source='https://steeljoist.org/wp-content/uploads/2021/05/LoadTables_K_LH_DLH-Series_0820.pdf',sha256='a644ba245373a6d4b02c0171006bdf7bcd4051345680767676d1d46eff88e2d1',pages=[82,83,156,157,158])),indent=2)+'\n')
  print(f'{len(kc)} KCS designations; {len(short)} DLH designations; {len(valid)} DLH cells; {len(excluded)} conflicts excluded')
if __name__=='__main__':main()
