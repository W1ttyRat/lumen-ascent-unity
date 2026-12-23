// Draws the browser game's vector icons into white pictures the Unity interface can tint: node icons.mjs <game folder> <out folder>. Needs EXE like run.mjs.
import { createRequire } from 'module'; import fs from 'fs'; import path from 'path';
const [game, out] = process.argv.slice(2), require = createRequire(path.resolve(game, 'package.json')), esbuild = require('esbuild'), { chromium } = require('playwright');
const ui = fs.readFileSync(path.join(game, 'src/ui.js'), 'utf8'), a = ui.indexOf('const I = {'), I = eval('(' + ui.slice(a + 10, ui.indexOf('\n};', a) + 2) + ')'), rule = ui.match(/const RULE = '(.*?)';/s)[1].replace('<svg', '<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="40"');
const r = await esbuild.build({ stdin: { contents: "export { GEAR } from './src/icons.js'", resolveDir: game }, bundle: true, write: false, format: 'esm', platform: 'node', loader: { '.css': 'text', '.glsl': 'text' }, logLevel: 'error' });
const { GEAR } = await import('data:text/javascript;base64,' + Buffer.from(r.outputFiles[0].text).toString('base64'));
const all = {}; for (const k in I) all[k] = I[k]; for (const k in GEAR) GEAR[k].forEach((s, i) => (all[`gear_${k}_${i}`] = s));
fs.mkdirSync(out, { recursive: true }); const b = await chromium.launch({ executablePath: process.env.EXE }), p = await b.newPage({ viewport: { width: 1100, height: 200 } });
const shot = async (n, html, clip) => { await p.setContent(`<body style="margin:0;color:#fff;background:transparent">${html}`); await p.screenshot({ path: path.join(out, n + '.png'), omitBackground: true, clip: { x: 0, y: 0, ...clip } }); };
for (const n in all) await shot(n, `<svg width="112" height="112" style="margin:8px;overflow:visible;display:block" viewBox="0 0 24 24" fill="currentColor">${all[n]}</svg>`, { width: 128, height: 128 });
await shot('rule', rule, { width: 1024, height: 40 }); await b.close(); console.log(Object.keys(all).length + 1, 'pictures');
