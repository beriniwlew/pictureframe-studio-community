// Optional offline asset generation. Use the same trusted vf-draw folder as render-samples.
import { createRequire } from 'node:module';
import { pathToFileURL } from 'node:url';
import { resolve } from 'node:path';
import { strict as assert } from 'node:assert';

const modules = process.argv[2];
if (!modules) throw Error('Supply a trusted local framing renderer directory');
const load = name => import(pathToFileURL(resolve(modules, name)));
const { DEFAULTS } = await load('defaults.mjs');
const { corners } = await load('corners.mjs');
const { chromium } = createRequire(import.meta.url)('playwright');

// Match the storefront's 10 units/inch at a 2-inch profile. Leave one rail
// of transparent padding around each quadrant for overhang and shadows.
const hardware = corners({ ...DEFAULTS, uid: 'sample', rail: 20, x0: 20, y0: 20, x1: 180, y1: 180 });
const browser = await chromium.launch();
try {
  const page = await browser.newPage({ viewport: { width: 800, height: 800 }, offline: true });
  await page.setContent(`<style>body{margin:0}</style><svg xmlns="http://www.w3.org/2000/svg"
    width="800" height="800" viewBox="0 0 200 200">${hardware}</svg>`);
  assert.equal(await page.locator('.va-vf__corner').count(), 4);
  assert.equal(await page.locator('.va-vf__rivet').count(), 12);
  assert.equal(await page.locator('.va-vf__collar').count(), 8);
  await page.screenshot({ omitBackground: true, path: 'Desktop/Frames/corner-sleeves.png' });
} finally {
  await browser.close();
}
