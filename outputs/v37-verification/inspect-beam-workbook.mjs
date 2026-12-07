import fs from 'node:fs/promises';
import assert from 'node:assert/strict';
import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const wb=await SpreadsheetFile.importXlsx(await FileBlob.load('outputs/dwg-v37/beam-workflows/beam-workflows.xlsx'));
const print=wb.worksheets.getItem('Joist BOM Print');wb.recalculate();assert.equal(print.getRange('E7').values[0][0],3);
print.getRange('E6').values=[[4]];wb.recalculate();assert.equal(print.getRange('E7').values[0][0],4);
print.getRange('E6').values=[[3]];wb.recalculate();assert.equal(print.getRange('E7').values[0][0],3);
for(const [sheet,range,name] of [['Beam Details','A1:J4','beam-details'],['Beam Layout','A1:Q4','beam-layout'],['Beam Stud Layout','A1:G12','beam-studs']]) {
 const img=await wb.render({sheetName:sheet,range,scale:1.2,format:'png'});
 await fs.writeFile(`outputs/v37-verification/${name}-preview.png`,new Uint8Array(await img.arrayBuffer()));
 const result=await wb.inspect({kind:'table',sheetId:sheet,range,tableMaxRows:12,tableMaxCols:17,maxChars:4500});
 await fs.writeFile(`outputs/v37-verification/${name}-inspect.json`,result.ndjson);
 console.log(sheet,'rendered and inspected');
}
console.log('PASS: print total 3 → 4 → 3 recalculates in an in-memory inspection copy; original XLSX unchanged.');
