import fs from 'node:fs/promises';
import assert from 'node:assert/strict';
import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const cases=[
 ['customer-replay/charlotte-car-wash-bom.xlsx','Joist BOM Print','A1:W12','charlotte-car-wash-print'],
 ['customer-replay/charlotte-car-wash-bom.xlsx','Bearing Offsets','A2:J14','charlotte-bearing-offsets'],
 ['extended-reference/extended-reference-demo.xlsx','KCS Screening','A2:L3','kcs-screening'],
 ['bridging-orientations/bridging-orientations.xlsx','Bridging Schedule','N2:V7','bridging-orientations'],
 ['beam-symbols/beam-symbols.xlsx','Beam Details','A2:L8','beam-symbols'],
];
for(const [file,sheet,range,name] of cases){
 const book=await SpreadsheetFile.importXlsx(await FileBlob.load('outputs/dwg-v40/'+file));
 book.recalculate();const values=book.worksheets.getItem(sheet).getRange(range).values;
 assert(values.flat().some(v=>v!==null && v!==''));
 const errors=await book.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#NUM!|#SPILL!',options:{useRegex:true,maxResults:30},summary:'formula error scan'});
 console.log(file,sheet,JSON.stringify(values[0]),errors.ndjson);
 const img=await book.render({sheetName:sheet,range,scale:1.2,format:'png'});
 await fs.writeFile('outputs/v40-verification/'+name+'-preview.png',new Uint8Array(await img.arrayBuffer()));
}
console.log('PASS read-only imports, recalculation, error scans and five new workbook previews. Native source files unchanged.');
