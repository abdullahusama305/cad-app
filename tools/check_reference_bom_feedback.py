#!/usr/bin/env python3
"""Independent V41 reference BOM layout checks against raw OpenXML and transcribed Charlotte PDF rows."""
import argparse,hashlib,json,re,xml.etree.ElementTree as E
from fractions import Fraction
from pathlib import Path
from zipfile import ZipFile
N={'s':'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
p=argparse.ArgumentParser();p.add_argument('--directory',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args();root=Path(__file__).resolve().parents[1]
head=['QTY','MARK','TYPE','ELEV. / SLOPE','EXTL','C/C OR CLEAR','EXTR','FL / TYPE','CL','FR / TYPE','CR','BDL','BDR','SHL','SHR','BCXL','BCXR','OAL','NOTES']
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def col(n):return chr(64+n)
def read(f):
 with ZipFile(f) as z:
  names=[s.get('name') for s in E.fromstring(z.read('xl/workbook.xml')).findall('s:sheets/s:sheet',N)]
  styles=E.fromstring(z.read('xl/styles.xml'));fonts=styles.find('s:fonts',N);xfs=styles.find('s:cellXfs',N)
  sheets=[]
  for i,name in enumerate(names,1):
   doc=E.fromstring(z.read(f'xl/worksheets/sheet{i}.xml'));cells={c.get('r'):c for c in doc.findall('.//s:c',N)}
   values={k:''.join(t.text or '' for t in c.findall('.//s:t',N)) if c.get('t')=='inlineStr' else c.findtext('s:v',default='',namespaces=N) for k,c in cells.items()}
   for cell in cells.values():
    assert cell.get('t')!='e',(f,cell.attrib)
    style=xfs[int(cell.get('s','0'))];font=fonts[int(style.get('fontId'))]
    assert font.find('s:name',N).get('val')=='Arial',(f,name,cell.get('r'),'font')
    fill=int(style.get('fillId'));assert fill==0,(f,name,'nonreference fill')
   sheets.append((name,doc,cells,values))
  return sheets

def arch(s):
 if s is None or s=='----':return None
 s=s.replace('−','-').strip();sign=-1 if s.startswith('-') else 1;s=s.lstrip('-')
 feet,tail=s.split("'",1) if "'" in s else ('0',s)
 return sign*(Fraction(feet)*12+sum((Fraction(v) for v in tail.strip('- ').replace('"','').split()),Fraction(0)))
checks=[];books=[];formula_tests=[];current_file=None
def check_file(filename):
 global current_file
 f=a.directory/filename;current_file=str(f.relative_to(a.directory.parent)); sheets=read(f);books.append({'file':str(f.relative_to(a.directory.parent)),'sha256':sha(f),'sheets':[s[0] for s in sheets]});return sheets

def standard(sheet,total):
 name,doc,cells,v=sheet
 assert v['A1']=='NOTES:'
 assert [v[col(i+5)+'7'] for i in range(19)]==head
 assert v['A7']=='SEQUENCE'
 assert doc.find('s:pageSetup',N).get('orientation')=='landscape'
 assert doc.find('s:pageSetup',N).get('paperSize')=='5'
 assert not ''.join(doc.find('s:headerFooter',N).itertext()).strip()
 assert not any(x in '\n'.join(v.values()) for x in ['SECRET-JOB','engineering review required','Recorded uniform-load','SELECTED JOIST LIST.'])
 sums=[]
 for addr,c in cells.items():
  formula=c.findtext('s:f',namespaces=N)
  if formula is None:continue
  m=re.fullmatch(r'SUM\(E(\d+):E(\d+)\)',formula);assert m,(name,formula)
  actual=sum(int(v.get('E'+str(row),'0') or 0) for row in range(int(m[1]),int(m[2])+1))
  assert int(v[addr])==actual;sums.append(actual)
  formula_tests.append({"file":current_file,"sheet":name,"cell":addr,"source_range":"E"+m[1]+":E"+m[2],"expected":actual})
  row=re.sub(r'^[A-Z]+','',addr);merges={m.get('ref') for m in doc.findall('s:mergeCells/s:mergeCell',N)};assert 'F'+row+':G'+row in merges and 'H'+row+':W'+row in merges
 assert sum(sums)==total,(name,sums,total)
 assert all(c.get('t')!='e' for c in cells.values())
 return v

s=check_file('reference-joist-list.xlsx');assert [x[0] for x in s]==['Joist BOM Print'];v=standard(s[0],4)
assert v['F9']=='J1' and v['E9']=='3' and v['F10']=='J2' and v['E10']=='1'
assert v['A9']=='1' and v['B9']=='2' and v['C10']=='1'
assert arch(v['I9'])==Fraction(-17,16) and arch(v['J9'])==Fraction(4801,16)
assert v['M9']=='----' and v['P9']=='----'
assert v['A2']=='SHOP PAINT PER CONTRACT DOCUMENTS' and v['A3']=='(N1) Note for selected joists'
checks.append('Reference default is one plain Arial table; 23 columns, six-row notes, natural mark order, signed exact length, blank/unknown data and cached total4')
s=check_file('selected-division.xlsx');assert [x[0] for x in s]==['Division B'];v=standard(s[0],2);assert v['E9']=='2' and v['F9']=='J1' and v['A9']=='----';assert not any('Unselected note' in x for x in v.values());checks.append('Selected division B has exactly2 joists and only applicable notes')
s=check_file('separate-notes.xlsx');assert [x[0] for x in s]==['Division A','Notes'];v=standard(s[0],1);assert v['A2']=='Refer to joist notes list';assert s[1][3]['A1']=='NOTES' and s[1][3]['A18']=='Typical note 17';assert all('Revision' not in x and 'TYP17' not in x for x in s[1][3].values());checks.append('Seventeen-note overflow is a plain notes page with descriptions and no internal revision fields')
s=check_file('charlotte-reference-list.xlsx');assert len(s)==1;v=standard(s[0],91);assert v['A8']=='01'
source=json.loads((root/'research/benchmarks/charlotte-observed.json').read_text())
for row,observed in enumerate(source['rows'],9):
 assert all(v[c+str(row)]=='----' for c in ['A','B','C','D']);assert v['F'+str(row)]==observed['mark'];assert int(v['E'+str(row)])==observed['quantity'];assert v['G'+str(row)]==observed['designation']
 for column,key in [('I','extension_left'),('J','reference_length'),('K','extension_right'),('V','overall_length')]:assert arch(v[column+str(row)])==arch(observed[key]),(observed['mark'],key)
 for side,columns in [('left_detail',['L','M','P','R','T']),('right_detail',['N','O','Q','S','U'])]:
  detail=observed[side];assert v[columns[0]+str(row)]==detail['type']
  for c,key in zip(columns[1:],['clearance','bearing_depth','shoe_hole','bottom_chord_extension']):assert arch(v[c+str(row)])==arch(detail[key]),(observed['mark'],key,v[c+str(row)],detail[key])
 assert set(re.findall(r'\(([^)]+)\)',v['W'+str(row)]))|({'DT'} if 'DT' in v['W'+str(row)] else set())==set(observed['note_codes'])
checks.append('All18 Charlotte printed rows and91 joists match independently transcribed PDF quantities, designations, signed lengths, end fields and note codes')
a.output.parent.mkdir(parents=True,exist_ok=True);a.output.write_text(json.dumps({'status':'passed','checks':checks,'workbooks':books,'formula_tests':formula_tests,'source_benchmark_sha256':sha(root/'research/benchmarks/charlotte-observed.json'),'visual_review':'pending generated previews'},indent=2)+'\n')
print('PASS:',len(books),'reference workbooks;',len(checks),'independent evidence checks')
