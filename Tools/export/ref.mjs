// Takes reference pictures of the browser game from given camera places: node ref.mjs <game folder> <out folder> "x,y,z,pitch,yaw;..." (Unity space). Needs EXE like run.mjs.
import { createRequire } from 'module'; import fs from 'fs'; import path from 'path';
const [game, out, shots] = process.argv.slice(2), require = createRequire(path.resolve(game, 'package.json')), esbuild = require('esbuild'), { chromium } = require('playwright');
const r = await esbuild.build({ entryPoints: [path.join(game, 'src/main.js')], bundle: true, write: false, format: 'iife', loader: { '.css': 'text', '.glsl': 'text' }, logLevel: 'error' });
fs.mkdirSync(out, { recursive: true }); const file = path.resolve(out, 'ref.html'); fs.writeFileSync(file, '<!doctype html><meta charset=utf8><body style="margin:0;background:#000;overflow:hidden"><div id="ui"></div><script>' + r.outputFiles[0].text.replace(/<\/script/gi, '<\\/script') + '</script>');
const b = await chromium.launch({ executablePath: process.env.EXE, args: ['--use-gl=angle', '--use-angle=d3d11', '--enable-gpu', '--ignore-gpu-blocklist'] });
try {
  const p = await b.newPage({ viewport: { width: 1600, height: 900 } }); p.on('pageerror', (e) => console.log('PAGEERROR', e.message)); await p.goto('file://' + file); await p.waitForFunction('window.READY===true', null, { timeout: 60000 });
  await p.evaluate(async () => { const G = window.__G; await G.startLevel(0); G.state = 'x'; document.getElementById('ui').style.display = 'none'; }); await p.waitForTimeout(500); let i = 0;
  for (const s of shots.split(';')) { const v = s.split(',').map(Number); await p.evaluate(async (v) => { const G = window.__G, d = Math.PI / 180, c = G.camera, pi = v[3] * d, y = v[4] * d; for (let k = 0; k < 4; k++) { c.position.set(-v[0], v[1], v[2]); c.lookAt(-v[0] - Math.sin(y) * Math.cos(pi), v[1] - Math.sin(pi), v[2] + Math.cos(y) * Math.cos(pi)); c.fov = 60; c.updateProjectionMatrix(); c.updateMatrixWorld(); await new Promise(requestAnimationFrame); } }, v); await p.screenshot({ path: path.join(out, `ref${i++}.png`) }); }
} finally { await b.close(); fs.rmSync(file, { force: true }); }
