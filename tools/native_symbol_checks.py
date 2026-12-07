"""Small native DWG-JSON / XLSX-XML readers for independent symbol checks."""
import hashlib,json,posixpath,xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()

def drawings(directory):
    checks=json.loads((directory/'validation/independent-checks.json').read_text())
    assert len(checks)==2
    for check in checks:
        path=directory/check['file']
        assert check['reader_status']=='SUCCESS 0x0' and check['sha256']==sha(path)
        data=json.loads((directory/'validation'/(path.stem+'.json')).read_text())
        objects=data['OBJECTS'];handles={o['handle'][-1]:o for o in objects}
        block=next(o for o in objects if o.get('object')=='BLOCK_HEADER' and o.get('name')=='*Model_Space')
        yield path,data,[handles[h[-1]] for h in block.get('entities',[])],handles

def strings(obj):return [e['value'] for e in obj.get('eed',[]) if e.get('code')==0]
def role(obj,name):return name in strings(obj)
def metadata(obj,marker):
    values=strings(obj);start=values.index(marker)+1;end=next((i for i in range(start,len(values)) if str(values[i]).startswith('JD_')),len(values))
    return json.loads(''.join(values[start:end]))
def segment(obj):return tuple(sorted((tuple(obj['start']),tuple(obj['end']))))
def seg(a,b):return tuple(sorted((tuple(a)+(0,),tuple(b)+(0,))))

def worksheet_entries(path,sheet_name):
    ns={'s':'http://schemas.openxmlformats.org/spreadsheetml/2006/main','r':'http://schemas.openxmlformats.org/officeDocument/2006/relationships'}
    with ZipFile(path) as archive:
        workbook=ET.fromstring(archive.read('xl/workbook.xml'))
        sheet=next(s for s in workbook.findall('s:sheets/s:sheet',ns) if s.attrib['name']==sheet_name)
        rels=ET.fromstring(archive.read('xl/_rels/workbook.xml.rels'))
        target=next(r.attrib['Target'] for r in rels if r.attrib['Id']==sheet.attrib['{'+ns['r']+'}id'])
        target=target.lstrip('/') if target.startswith('/') else posixpath.normpath('xl/'+target)
        root=ET.fromstring(archive.read(target));shared=[]
        if 'xl/sharedStrings.xml' in archive.namelist():shared=[''.join(s.itertext()) for s in ET.fromstring(archive.read('xl/sharedStrings.xml'))]
        rows=[]
        for row in root.findall('s:sheetData/s:row',ns):
            cells={}
            for c in row.findall('s:c',ns):
                assert c.find('s:f',ns) is None,'Unexpected formula in symbol schedule'
                column=''.join(x for x in c.attrib['r'] if x.isalpha());value=c.find('s:v',ns)
                value='' if value is None else value.text or ''
                if c.attrib.get('t')=='s':value=shared[int(value)]
                elif c.attrib.get('t')=='inlineStr':value=''.join(c.find('s:is',ns).itertext())
                cells[column]=value
            rows.append(cells)
        headers=rows[1]
        return [{label:row.get(column,'') for column,label in headers.items()} for row in rows[2:]]

def write_report(output,results,workbook,checks):
    output.parent.mkdir(parents=True,exist_ok=True)
    output.write_text(json.dumps(dict(status='passed',samples=results,workbooks=[dict(file=workbook.name,sha256=sha(workbook),status='passed',checks=checks)],windows_ui='not run',autocad_acceptance='not run'),indent=2)+'\n')
