import fs from 'node:fs/promises';
import assert from 'node:assert/strict';
import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
for (const name of ['charlotte-sample-bom','phase1-workflows']) {
 const wb=await SpreadsheetFile.importXlsx(await FileBlob.load(`outputs/dwg-v40/phase1/${name}.xlsx`));
 const sheet=wb.worksheets.getItem('Joist BOM Print');
 const before=sheet.getRange(name.startsWith('charlotte')?'E24':'E9').values;
 wb.recalculate();
 const totalCell=name.startsWith('charlotte')?'E24':'E9';
 const total=sheet.getRange(totalCell).values[0][0];
 assert.equal(total,before[0][0]);
 const quantity=sheet.getRange('E6').values[0][0];
 sheet.getRange('E6').values=[[quantity+1]]; wb.recalculate();
 assert.equal(sheet.getRange(totalCell).values[0][0],total+1);
 sheet.getRange('E6').values=[[quantity]]; wb.recalculate();
 assert.equal(sheet.getRange(totalCell).values[0][0],total);
 const check=await wb.inspect({kind:'table',sheetId:'Joist BOM Print',range:'E4:W9',tableMaxRows:6,tableMaxCols:19,maxChars:3500});
 await fs.writeFile(`outputs/v40-verification/${name}-inspect.json`,check.ndjson);
 const img=await wb.render({sheetName:'Joist BOM Print',range:name.startsWith('charlotte')?'A1:W24':'A1:W12',scale:1.2,format:'png'});
 await fs.writeFile(`outputs/v40-verification/${name}-preview.png`,new Uint8Array(await img.arrayBuffer()));
 console.log(name,'totals',JSON.stringify(before),JSON.stringify(sheet.getRange(name.startsWith('charlotte')?'E24':'E9').values));
}
