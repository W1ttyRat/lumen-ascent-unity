// Exports a world from the browser game. Usage: node run.mjs <path to lumen-ascent> [parts, comma separated] [world, 1 to 3]
// Set EXE to a Chromium executable when Playwright's own browser is not installed.
import { createRequire } from 'module'; import fs from 'fs'; import path from 'path'; import os from 'os'; import zlib from 'zlib'; import { fileURLToPath, pathToFileURL } from 'url';
const repo = path.resolve(process.argv[2]), here = path.dirname(fileURLToPath(import.meta.url)), out = path.resolve(here, '../../Import'), require = createRequire(path.join(repo, 'package.json'));
const esbuild = require('esbuild'), { chromium } = require('playwright');
const crcT = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; }), crc = (b) => { let c = ~0; for (const x of b) c = crcT[(c ^ x) & 255] ^ (c >>> 8); return ~c >>> 0; };
function png(w, h, rgba) { // straight alpha, so colour under transparent texels survives
  const chunk = (t, d) => { const b = Buffer.concat([Buffer.from(t), d]), o = Buffer.alloc(12 + d.length); o.writeUInt32BE(d.length); b.copy(o, 4); o.writeUInt32BE(crc(b), 8 + d.length); return o; }, head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head.set([8, 6, 0, 0, 0], 8);
  const raw = Buffer.alloc((w * 4 + 1) * h); for (let y = 0; y < h; y++) rgba.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4); return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}
// the classes only live in the Unity game: their moves and clothes are added to the browser game's hero while bundling
const more = { name: 'classes', setup: (b) => b.onLoad({ filter: /src[\\/]hero\.js$/ }, () => { const t = fs.readFileSync(path.join(repo, 'src/hero.js'), 'utf8'), old = "S0.name === 'attack3' || S0.name === 'haft3'"; if (!t.includes(old)) throw new Error('hero.js has changed'); return { contents: t.replace(old, 'CLASS_SPIN(S0.name)') + '\n' + fs.readFileSync(path.join(here, 'classes.js'), 'utf8'), resolveDir: path.join(repo, 'src') }; }) };
const r = await esbuild.build({ entryPoints: [path.join(here, 'entry.js')], bundle: true, write: false, format: 'iife', alias: { '@game': path.join(repo, 'src') }, nodePaths: [path.join(repo, 'node_modules')], logLevel: 'error', plugins: [more] });
const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'export-')), file = path.join(dir, 'i.html'); fs.writeFileSync(file, `<!doctype html><meta charset=utf8><body><div id="ui"></div><script>window.__world=${+process.argv[4] || 1};window.__only=${JSON.stringify(process.argv[3] || '')};` + r.outputFiles[0].text.replace(/<\/script/gi, '<\\/script') + '</script>');
for (const d of ['tex', 'audio']) fs.mkdirSync(path.join(out, d), { recursive: true });
const b = await chromium.launch({ executablePath: process.env.EXE, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
try {
  const p = await b.newPage(); p.on('console', (m) => ['error', 'log'].includes(m.type()) && console.log(m.text().slice(0, 1200))); p.on('pageerror', (e) => console.log('PAGEERROR', e.stack.slice(0, 1200)));
  let n = 0, size = 0; await p.exposeFunction('__save', (name, data) => { let d = Buffer.from(data, 'base64'); if (name.endsWith('.rgba')) { const [, id, w, h, kind] = name.match(/^(.*)\.(\d+)x(\d+)\.(\w+\.\w+)\.rgba$/); d = png(+w, +h, d); name = `${id}.${kind}.png`; } fs.writeFileSync(path.join(out, name), d); n++; size += d.length; });
  await p.goto(pathToFileURL(file).href); await p.waitForFunction('window.READY', null, { timeout: 1500000 }); if ((await p.evaluate('window.READY')) !== true) process.exitCode = 1; console.log(`${n} files, ${(size / 1e6).toFixed(1)} MB`);
} finally { await b.close(); fs.rmSync(dir, { recursive: true, force: true }); }
