const { chromium } = require('playwright');
(async () => {
  const b = await chromium.launch();
  const p = await b.newPage();
  p.on('console', m => { if (m.type() === 'error') console.log('console:', m.text()); });
  await p.goto('file://' + process.argv[2]);
  await p.waitForFunction(() => window.__done === true, null, { timeout: 60000 });
  const err = await p.evaluate(() => window.__err);
  if (err) console.log('MERMAID ERROR', err);
  const n = await p.evaluate(() => document.querySelectorAll('pre.mermaid svg').length);
  console.log('diagrams', n);
  await p.pdf({ path: process.argv[3], format: 'A4', printBackground: true, preferCSSPageSize: true });
  await b.close();
})();
