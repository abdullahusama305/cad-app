import fs from 'node:fs/promises';
import assert from 'node:assert/strict';
import {FileBlob,SpreadsheetFile} from '@oai/artifact-tool';
const wb=await SpreadsheetFile.importXlsx(await FileBlob.load('outputs/dwg-v38/connected-workflows/connected-workflows.xlsx'));
const print=wb.worksheets.getItem('Joist BOM Print');wb.recalculate();assert.equal(print.getRange('E9').values[0][0],3);
print.getRange('E6').values=[[2]];wb.recalculate();assert.equal(print.getRange('E9').values[0][0],4);
print.getRange('E6').values=[[1]];wb.recalculate();assert.equal(print.getRange('E9').values[0][0],3);
for(const [sheet,range,name] of [['Joist Bearing Levels','A1:I5','joist-bearing-levels'],['Design Marks','A1:E5','design-marks'],['Bridging Attachments','A1:J6','bridging-attachments'],['Joist BOM Print','A1:W10','connected-print']]) {
 const img=await wb.render({sheetName:sheet,range,scale:1.2,format:'png'});
 await fs.writeFile(`outputs/v38-verification/${name}-preview.png`,new Uint8Array(await img.arrayBuffer()));
 console.log(sheet,'rendered');
}
console.log('PASS: total 3 → 4 → 3 recalculates in memory; original workbook unchanged.');
