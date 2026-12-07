#!/usr/bin/env python3
"""Extract numeric K/LH ASD reference facts from the official, pinned SJI PDF.

No OCR and no reconstructed missing cells. Text position, font color, row count,
column count and the matching LRFD table are checked before writing anything.
The source PDF is a research input and is not redistributed in the Windows build.
"""
import argparse, csv, hashlib, io, json, re
from pathlib import Path
import pdfplumber

SOURCE = 'https://steeljoist.org/wp-content/uploads/2021/05/LoadTables_K_LH_DLH-Series_0820.pdf'

def extract(page, printed_page, span_bottom=730):
    words = page.extract_words(x_tolerance=1, y_tolerance=1, extra_attrs=['non_stroking_color'])
    headers = sorted((w for w in words if re.fullmatch(r'\d+(?:K|LH)\d+', w['text'])), key=lambda w:w['x0'])
    assert headers
    middle = lambda w:(w['x0']+w['x1'])/2
    centers = [middle(w) for w in headers]
    span_label = next(w for w in words if w['text']=='Span')
    spans = sorted((w for w in words if w['text'].isdigit() and w['x1'] < headers[0]['x0'] and w['top'] > span_label['bottom'] and w['bottom']<span_bottom),key=lambda w:w['top'])
    assert spans and all(int(b['text'])==int(a['text'])+1 for a,b in zip(spans,spans[1:]))
    row_step = spans[1]['top']-spans[0]['top']
    weight_label = next(w for w in words if w['text']=='Approx.')
    weights = [w for w in words if re.fullmatch(r'\d+(?:\.\d+)?',w['text']) and weight_label['top']<=w['top']<span_label['top'] and w['x0']>=headers[0]['x0']]
    assert len(weights)==len(headers)
    weights.sort(key=middle)
    rows=[]
    used=set()
    for span in spans:
        for col, head in enumerate(headers):
            candidates=[(i,w) for i,w in enumerate(words) if abs(middle(w)-centers[col])<3 and span['top']-2<=w['top']<span['top']+row_step-2 and re.fullmatch(r'\d+',w['text']) and w['non_stroking_color'] in ((0,0,0),(0,),0,(1,0,0))]
            if not candidates: continue
            assert len(candidates)==2, (printed_page,span['text'],head['text'],candidates)
            candidates.sort(key=lambda p:p[1]['top'])
            black,red = [w for _,w in candidates]
            assert black['non_stroking_color'] in ((0,0,0),(0,),0) and red['non_stroking_color']==(1,0,0), (printed_page,black,red)
            used.update(i for i,_ in candidates)
            rows.append(dict(designation=head['text'],series='LH' if 'LH' in head['text'] else 'K',span_inches=int(span['text'])*12,
                total_plf=int(black['text']),deflection_l360_plf=int(red['text']),weight_plf=weights[col]['text'],page=printed_page))
    # Every numeric load cell must have been assigned exactly once.
    cells=[i for i,w in enumerate(words) if w['x0']>=headers[0]['x0']-3 and spans[0]['top']-2<=w['top']<spans[-1]['top']+row_step-2 and re.fullmatch(r'\d+',w['text']) and w['non_stroking_color'] in ((0,0,0),(0,),0,(1,0,0))]
    assert set(cells)==used,(printed_page,len(cells),len(used))
    return rows

def main():
    p=argparse.ArgumentParser(); p.add_argument('pdf',type=Path); p.add_argument('--output',type=Path,required=True); p.add_argument('--report',type=Path,required=True); a=p.parse_args()
    assert hashlib.sha256(a.pdf.read_bytes()).hexdigest()=='a644ba245373a6d4b02c0171006bdf7bcd4051345680767676d1d46eff88e2d1','Source edition changed; review extraction before accepting new values'
    result=[]; conflicts=[]
    with pdfplumber.open(a.pdf) as pdf:
        assert len(pdf.pages)==93
        for asd,lrfd,printed in [(i,i-9,i+61) for i in range(10,14)]+[(i,i-19,i+79) for i in range(54,63)]:
            rows=extract(pdf.pages[asd],printed)
            companion={(r['designation'],r['span_inches']):r for r in extract(pdf.pages[lrfd],printed-(9 if asd<20 else 19))}
            for row in rows:
                other=companion[(row['designation'],row['span_inches'])]
                assert float(row['weight_plf'])==float(other['weight_plf'])
                if row['deflection_l360_plf']!=other['deflection_l360_plf'] or abs(row['total_plf']*1.5-other['total_plf'])>1.5:
                    conflicts.append(dict(asd=row,lrfd=other))
            result.extend(rows)
    # Ambiguous source cells stay absent; interpolation must not bridge these gaps.
    bad={(r['asd']['designation'],r['asd']['span_inches']) for r in conflicts}
    result=[r for r in result if (r['designation'],r['span_inches']) not in bad]
    out=io.StringIO(); writer=csv.DictWriter(out,fieldnames=list(result[0])); writer.writeheader(); writer.writerows(result)
    a.output.parent.mkdir(parents=True,exist_ok=True); a.output.write_text(out.getvalue())
    report=dict(source=SOURCE,source_sha256=hashlib.sha256(a.pdf.read_bytes()).hexdigest(),edition='SJI 100-2020 / 45th Edition, 2020 ASD tables',
        rows=len(result),designations=len({r['designation'] for r in result}),pages=[71,72,73,74,*range(133,142)],
        excluded_conflicting_cells=conflicts,csv_sha256=hashlib.sha256(a.output.read_bytes()).hexdigest(),
        scope='K/LH numerical load and approximate weight reference only. Not engineering approval; no source PDF or prose redistributed.')
    a.report.parent.mkdir(parents=True,exist_ok=True); a.report.write_text(json.dumps(report,indent=2)+'\n')
    print(json.dumps({k:v for k,v in report.items() if k!='excluded_conflicting_cells'},indent=2)); print('Excluded conflicting cells:',len(conflicts))

if __name__=='__main__': main()
