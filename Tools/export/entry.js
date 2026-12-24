// Runs inside headless Chromium: builds one world (window.__world, 1 to 3) and its characters with the browser game's own code and hands every mesh,
// texture, animation and layout value to run.mjs, already mirrored from three.js (right-handed) to Unity (left-handed) space.
import * as THREE from 'three';
import { createTextures } from '@game/textures.js';
import { createRender } from '@game/render.js';
import { createPhysics } from '@game/physics.js';
import { createEvents } from '@game/events.js';
import { createWorld } from '@game/world.js';
import { createArena } from '@game/arena.js';
import { createMerchant } from '@game/merchant.js';
import { createVfx } from '@game/vfx.js';
import { createAudio, renderSound, renderLoop } from '@game/audio.js';
import { renderBossSample, renderBossTheme } from '@game/bossmusic.js';
import { createHero, classes } from '@game/hero.js'; import { createRegalia } from '@game/regalia.js';
import { minis } from './minis.js';
import { createLevel as level1 } from '@game/levels/level1.js';
import { createLevel as level2 } from '@game/levels/level2.js';
import { createLevel as level3 } from '@game/levels/level3.js';
import { createLevel as level4 } from '@game/levels/level4.js';
import { createLevel as level5 } from '@game/levels/level5.js';
import { createLevel as level6 } from '@game/levels/level6.js';
import { createLevel as level7 } from '@game/levels/level7.js';
import { createLevel as level8 } from '@game/levels/level8.js';
import { createLevel as level9 } from '@game/levels/level9.js';
import { createLevel as level10 } from '@game/levels/level10.js';
import { models as desert } from '@game/models/desert.js';
import { models as astral } from '@game/models/astral.js';
import { models as fox } from '@game/models/fox.js';
import { models as gorgon } from '@game/models/gorgon.js';
import { models as arcane } from '@game/models/arcane.js';
import { models as dragon } from '@game/models/dragon.js';
import { models as frost } from '@game/models/frost.js';
import { models as ember } from '@game/models/ember.js';
import { QUESTS } from '@game/quests.js';
import { models as forest } from '@game/models/forest.js';
import { models as brood } from '@game/models/brood.js';

const WORLD = window.__world || 1, TAG = WORLD > 1 ? String(WORLD) : ''; // files and textures of the later worlds carry their number
const b64 = (u8) => { let s = ''; for (let i = 0; i < u8.length; i += 0x8000) s += String.fromCharCode.apply(null, u8.subarray(i, i + 0x8000)); return btoa(s); };
const send = (name, u8) => window.__save(name, b64(u8 instanceof Uint8Array ? u8 : new Uint8Array(u8.buffer, u8.byteOffset, u8.byteLength)));

/* ---------- textures: raw RGBA, top row first ---------- */
const texIds = new Map();
async function texture(t, name) {
  if (!t?.isTexture || !t.image) return null; if (texIds.has(t)) return texIds.get(t);
  let { width: w, height: h, data } = t.image, flip = !t.flipY;
  if (!data) { const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d'); g.drawImage(t.image, 0, 0); data = g.getImageData(0, 0, w, h).data; }
  const n = data.length / (w * h), out = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = ((flip ? h - 1 - y : y) * w + x) * n, o = (y * w + x) * 4; for (let k = 0; k < 4; k++) out[o + k] = k < n ? data[i + k] : k === 3 ? 255 : 0; }
  let id = (name + '').replace(/[^\w-]+/g, '_'); if (TAG && /^(part|mesh|quad|tree|custom|crystal|ice|lake|ember|banner|pine|cave|frost|lava|mist)/.test(id)) id = `w${TAG}_${id}`; texIds.set(t, id);
  await send(`tex/${id}.${w}x${h}.${t.colorSpace === THREE.SRGBColorSpace ? 'srgb' : 'linear'}.${t.wrapS === THREE.RepeatWrapping ? 'repeat' : 'clamp'}.rgba`, out); return id;
}

/* ---------- a bundle: one json and one bin of floats and indices ---------- */
class Bundle {
  constructor(name) { this.name = name; this.parts = []; this.off = 0; this.geo = new Map(); this.mat = new Map(); this.json = { meshes: [], materials: [], nodes: [], clips: [] }; }
  data(arr) { const o = this.off; this.parts.push(new Uint8Array(arr.buffer, arr.byteOffset, arr.byteLength)); this.off += arr.byteLength; return o; }
  mesh(g, name) {
    if (this.geo.has(g)) return this.geo.get(g); const id = this.json.meshes.length; this.geo.set(g, id);
    if (!g.attributes.normal) g.computeVertexNormals();
    const nv = g.attributes.position.count, attrs = [];
    for (const k in g.attributes) { const a = g.attributes[k], out = new Float32Array(nv * a.itemSize); for (let i = 0; i < nv; i++) for (let c = 0; c < a.itemSize; c++) out[i * a.itemSize + c] = a.getComponent(i, c); if (k === 'position' || k === 'normal') for (let i = 0; i < nv; i++) out[i * 3] *= -1; attrs.push({ name: k, size: a.itemSize, offset: this.data(out) }); }
    const ix = new Uint32Array(g.index ? g.index.array : Array.from({ length: nv }, (_, i) => i)); for (let i = 0; i + 2 < ix.length; i += 3) { const t = ix[i + 1]; ix[i + 1] = ix[i + 2]; ix[i + 2] = t; }
    const groups = g.groups.length ? g.groups.map((q) => ({ start: q.start, count: Math.min(q.count, ix.length - q.start) })) : [{ start: 0, count: ix.length }];
    this.json.meshes.push({ name, vertices: nv, indices: ix.length, indexOffset: this.data(ix), attrs, groups }); return id;
  }
  async material(m, name) {
    if (this.mat.has(m)) return this.mat.get(m); const id = this.json.materials.length; this.mat.set(m, id); const out = { name, key: '', values: [], textures: [], wind: '', cut: 0, color: [1, 1, 1, 1], emissive: [0, 0, 0], rough: 1, metal: 0, doubleSided: m.side === THREE.DoubleSide, transparent: !!m.transparent, additive: m.blending === THREE.AdditiveBlending, vertexColors: !!m.vertexColors }; this.json.materials.push(out);
    out.basic = !!m.isMeshBasicMaterial; if (m.isShaderMaterial && WORLD > 3) { out.frag = m.fragmentShader; out.vert = m.vertexShader; }
    if (m.isShaderMaterial) out.key = 'custom'; else { const s = { uniforms: {}, vertexShader: '#include <begin_vertex>', fragmentShader: '#include <alphatest_fragment>#include <emissivemap_fragment>' }; const a = m.customProgramCacheKey(); m.onBeforeCompile?.(s); out.key = a.length < 80 ? a : 'plain'; out.wind = s.vertexShader.length > 30 ? s.vertexShader.slice(0, 1200) : ''; out.leaf = (s.fragmentShader.match(/vec3\(1\.5,1\.25,\.5\)\*bk\*([\d.]+)/) || [])[1] || '0'; m.__u = s.uniforms; }
    if (m.color) out.color = [...m.color.toArray(), m.opacity]; if (m.emissive) out.emissive = m.emissive.clone().multiplyScalar(m.emissiveIntensity).toArray(); out.rough = m.roughness ?? 1; out.metal = m.metalness ?? 0; out.cut = m.alphaTest || 0;
    const U = { ...(m.__u || m.uniforms || {}) }; for (const k of ['map', 'normalMap', 'roughnessMap', 'aoMap', 'alphaMap']) if (m[k]) U[k] = { value: m[k] };
    for (const k in U) { const v = U[k]?.value; if (v === null || v === undefined) continue; if (v.isTexture) { const t = await texture(v, v.name || `${name}_${k}`); if (t) out.textures.push({ name: k, id: t }); } else { const a = typeof v === 'number' ? [v] : v.toArray ? v.toArray() : v.length ? [...v] : null; if (a && a.length < 5) out.values.push({ name: k, v: a.map(Number) }); } }
    return id;
  }
  matrix(m) { const e = m.toArray(); for (const i of [1, 2, 3, 4, 8, 12]) e[i] = -e[i]; return e; }
  async node(o, name, extra = {}) {
    const list = Array.isArray(o.material) ? o.material : [o.material], mats = []; for (const m of list) mats.push(await this.material(m, m.name || name));
    const n = { name, mesh: this.mesh(o.geometry, name), materials: mats, matrix: this.matrix(o.matrixWorld), cast: o.castShadow, receive: o.receiveShadow, instances: 0, instanceOffset: 0, ...extra };
    this.json.nodes.push(n); return n;
  }
  /** instances: 16 matrix floats and 4 colour floats each */
  instances(list) { const out = new Float32Array(list.length * 20); list.forEach(([m, c], i) => { out.set(this.matrix(m), i * 20); out.set([c[0], c[1], c[2], 1], i * 20 + 16); }); return this.data(out); }
  async save() { await send(`${this.name}.json`, new TextEncoder().encode(JSON.stringify(this.json))); const all = new Uint8Array(this.off); let o = 0; for (const p of this.parts) { all.set(p, o); o += p.length; } await send(`${this.name}.bin`, all); }
}

/* ---------- level ---------- */
const mx = (v) => [-v.x, v.y, v.z];
const plain = (v) => JSON.parse(JSON.stringify(v, (k, x) => { if (x && x.isVector3) return mx(x); return typeof x === 'function' ? undefined : x; }));
async function exportLevel(G, level) {
  const b = new Bundle('level' + TAG), inst = new Map(); level.group.updateMatrixWorld(true); const was = new Map(); level.group.traverse((o) => was.set(o, o.matrixWorld.clone())); const at0 = level.colliders.map((c) => c.center?.clone()); level.update?.(0.1, 7, new THREE.Vector3(0, 0, 500)); level.group.updateMatrixWorld(true); const moving = new Set([...was].filter(([o, m]) => !m.equals(o.matrixWorld) && !o.isPointLight).map(([o]) => o)); level.update?.(0, 0, new THREE.Vector3(0, 0, 500)); level.group.updateMatrixWorld(true); let trees = []; let n = 0;
  const read = (im) => Array.from({ length: im.count }, (_, i) => { const m = new THREE.Matrix4(); im.getMatrixAt(i, m); const a = im.instanceColor.array; return [m, [a[i * 3], a[i * 3 + 1], a[i * 3 + 2]]]; });
  const flat = []; level.group.traverse((o) => { if (o.isMesh || o.isPoints) flat.push(o); });
  for (const o of flat) {
    const name = o.name || `part${n++}`;
    if (WORLD > 1) { const n2 = moving.has(o) ? 'mover' : name; if (o.isPoints) await b.node(o, 'sparks'); else if (o.isInstancedMesh) { const list = Array.from({ length: o.count }, (_, i) => { const m = new THREE.Matrix4(); o.getMatrixAt(i, m); const a = o.instanceColor?.array; return [m, a ? [a[i * 3], a[i * 3 + 1], a[i * 3 + 2]] : [1, 1, 1]]; }); const g = o.geometry, key = g.uuid + o.material.uuid + o.visible; if (!inst.has(key)) inst.set(key, { o, name: (o.visible ? '' : 'far_') + n2, list: [] }); inst.get(key).list.push(...list); } else await b.node(o, n2); continue; }
    if (o.isPoints) { await b.node(o, 'mist'); continue; }
    if (!o.isInstancedMesh) { await b.node(o, name); continue; }
    const many = Array.isArray(o.material);
    if (many && trees.length < 8) { trees.push(o); if (trees.length % 2 === 0) { const [near, mid] = trees.slice(-2), k = trees.length / 2 - 1, list = [...read(near), ...read(mid)]; const at = b.instances(list); await b.node(near, `tree${k}_near`, { instances: list.length, instanceOffset: at }); await b.node(mid, `tree${k}_mid`, { instances: list.length, instanceOffset: at }); } continue; }
    const key = o.geometry.uuid + (many ? '' : o.material.uuid); if (!inst.has(key)) inst.set(key, { o, name: many ? 'treefar' + n : name, list: [] }); inst.get(key).list.push(...read(o));
  }
  for (const { o, name, list } of inst.values()) if (list.length) await b.node(o, name, { instances: list.length, instanceOffset: b.instances(list) });
  const N = WORLD > 1 ? 401 : 233, H = new Float32Array(N * N); for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) H[j * N + i] = level.heightAt(Math.min(129.999, -130 + (260 * i) / (N - 1)), Math.min(129.999, -130 + (260 * j) / (N - 1)));
  await send(`heights${TAG}.bin`, H);
  const L = plain({ ...level, group: undefined }); // yaw and x change sign with the mirror
  for (const c of L.colliders) { for (const k of ['x', 'cx']) if (k in c) c[k] = -c[k]; if ('yaw' in c) c.yaw = -c.yaw; }
  L.rawCollider = plain(level.colliders[0]); L.bounds = { minX: -level.bounds.maxX, maxX: -level.bounds.minX, minZ: level.bounds.minZ, maxZ: level.bounds.maxZ };
  for (const s of [L.spawn, ...L.spawns, ...L.chests, L.merchant]) if (s && 'yaw' in s) s.yaw = -s.yaw;
  const light = []; level.group.traverse((o) => { if (o.isPointLight) light.push({ pos: mx(o.position), color: o.color.toArray(), intensity: o.intensity, distance: o.distance }); }); L.lights = light;
  if (WORLD > 1) { // the browser moves a few lamps to the nearest fires; walk the map to find them all
    const seen = new Map(), pools = []; level.group.traverse((o) => o.isPointLight && pools.push(o)); let time = 0;
    for (let x = -110; x <= 110; x += 10) for (let z = -105; z <= 110; z += 10) for (const y of [0, 20, 40, 60]) { const p = new THREE.Vector3(x, y, z); for (let i = 0; i < 4; i++) level.update(0.5, (time += 0.5), p); for (const l of pools) if (l.intensity > 0) { const key = l.position.toArray().map((v) => v.toFixed(1)).join(), old = seen.get(key); if (!old || old.intensity < l.intensity) seen.set(key, { pos: mx(l.position), color: l.color.toArray(), intensity: l.intensity, distance: l.distance }); } }
    L.lights = [...seen.values()]; level.update(0, 0, new THREE.Vector3(0, 0, 500));
  }
  { const mv = level.colliders.flatMap((c, i) => c.dynamic ? [[c, i]] : []), period = [0, 0, (Math.PI * 2) / 0.55, 26][WORLD] || 0, M = 96; L.movers = mv.map(([, index]) => ({ index, period, track: [] })); for (let k = 0; k < M && mv.length; k++) { level.update(0, (k / M) * period, new THREE.Vector3(0, 0, 500)); mv.forEach(([c], i) => L.movers[i].track.push(...mx(c.center))); } level.update?.(0, 0, new THREE.Vector3(0, 0, 500)); }
  if (WORLD > 1) { // for every spot the height under which it kills: ravines, crevasses, lava
    const Z = new Float32Array(N * N), p = new THREE.Vector3(), hit = () => level.hazards.some((h) => h.test(p)); for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { p.set(-130 + (260 * i) / (N - 1), -60, -130 + (260 * j) / (N - 1)); if (!hit()) { Z[j * N + i] = -1000; continue; } let lo = -60, hi = 80; for (let k = 0; k < 14; k++) { p.y = (lo + hi) / 2; if (hit()) lo = p.y; else hi = p.y; } Z[j * N + i] = lo; } await send(`hazards${TAG}.bin`, Z);
  }
  
  await send(`level-data${TAG}.json`, new TextEncoder().encode(JSON.stringify(L))); await b.save(); return b;
}

/* ---------- characters ---------- */
const PARENT = { spine: 'hips', chest: 'spine', neck: 'chest', head: 'neck', jaw: 'head', clavR: 'chest', clavL: 'chest', upR: 'chest', upL: 'chest', foR: 'upR', foL: 'upL', haR: 'foR', haL: 'foL', thR: 'hips', thL: 'hips', shR: 'thR', shL: 'thL', ftR: 'shR', ftL: 'shL', skF: 'hips', skB: 'hips', str: 'haL', arw: 'haR' };
class Baker { // records bone transforms, local to a fixed parent, eight floats a bone: position, rotation, scale
  constructor(b, object, bones, flat) {
    this.b = b; this.object = object; this.bones = bones; const ix = new Map(bones.map((o, i) => [o.name, i]));
    this.parent = bones.map((o) => { if (flat) return PARENT[o.name] ? ix.get(PARENT[o.name]) : -1; let p = o.parent; while (p && !p.isBone) p = p.parent; return p ? bones.indexOf(p) : -1; });
  }
  frame() {
    this.object.updateMatrixWorld(true); const inv = this.object.matrixWorld.clone().invert(), out = new Float32Array(this.bones.length * 8), W = this.bones.map((o) => { const p = new THREE.Vector3(), q = new THREE.Quaternion(), s = new THREE.Vector3(); inv.clone().multiply(o.matrixWorld).decompose(p, q, s); return { p, q, s: s.x }; });
    W.forEach((w, i) => { const a = this.parent[i] < 0 ? null : W[this.parent[i]], p = w.p.clone(), q = w.q.clone(); let s = w.s; if (a) { const iq = a.q.clone().invert(); p.sub(a.p).applyQuaternion(iq).divideScalar(a.s); q.premultiply(iq); s /= a.s; } out.set([-p.x, p.y, p.z, q.x, -q.y, -q.z, q.w, s], i * 8); }); return out;
  }
  /** blends the extra frames after n over the first ones, so the clip loops */
  loop(frames, n) { const extra = frames.length - n; for (let i = 0; i < extra; i++) { const k = (i + 1) / (extra + 1), A = frames[n + i], B = frames[i], o = new Float32Array(A.length); for (let j = 0; j < A.length; j += 8) { let d = 0; for (let c = 3; c < 7; c++) d += A[j + c] * B[j + c]; const s = d < 0 ? -1 : 1; let l = 0; for (let c = 0; c < 8; c++) o[j + c] = (c > 2 && c < 7 ? s : 1) * A[j + c] * (1 - k) + B[j + c] * k; for (let c = 3; c < 7; c++) l += o[j + c] ** 2; l = Math.sqrt(l); for (let c = 3; c < 7; c++) o[j + c] /= l; } frames[i] = o; } return frames.slice(0, n); }
  clip(name, frames, extra = {}) { const nb = this.bones.length, a = new Float32Array(frames.length * nb * 8); frames.forEach((f, i) => a.set(f, i * nb * 8)); this.b.json.clips.push({ name, frames: frames.length, offset: this.b.data(a), speed: 0, dir: 0, stride: 0, seconds: 1, full: 0, glow: [], ...extra }); }
  save(skeleton, extra) { this.b.json.rig = { bones: this.bones.map((o, i) => ({ name: o.name, parent: this.parent[i] })), bind: skeleton.boneInverses.map((m) => this.b.matrix(m)).flat(), ...extra }; }
}
async function exportHero(G) {
  const b = new Bundle('hero'), h = createHero(G), skel = h.meshes.body.skeleton, bk = new Baker(b, h.object, skel.bones, false);
  for (let t = 0; t < 5; t++) { h.setArmorTier(t); await b.node(h.meshes.body, `armor${t}`); for (const k of ['sword', 'axe', 'spear', 'hammer']) { h.setWeaponTier(t, k); const n = await b.node(h.meshes.sword, `${k}${t}`); n.reach = [h.weaponBase.position.z, h.weaponTip.position.z]; } }
  await b.node(h.meshes.cape, 'cape'); h.setArmorTier(0); h.setWeaponTier(0);
  const calm = () => { h.stop(); h.setLocomotion(0); h.setPose({ grounded: true, vy: 0, climbing: false, blocking: false, sprinting: false }); for (let i = 0; i < 40; i++) h.update(0.1); }, S = h.state;
  { calm(); const f = []; for (let i = 0; i < 29.32 * 10 + 15; i++) { f.push(bk.frame()); h.update(0.1); } bk.clip('idle', bk.loop(f, 293), { seconds: 29.3 }); }
  for (const v of [1.5, 3, 4.5, 6.5, 9]) for (let d = 0; d < 8; d++) { const f = []; for (let k = 0; k < 24; k++) { calm.call(); S.speed = S.target = v; S.dir = S.dirT = (d * Math.PI) / 4; S.sprint = v > 8 ? 1 : 0; S.phase = k / 24; h.setPose({ sprinting: v > 8 }); h.update(1e-5); f.push(bk.frame()); } bk.clip('loco', f, { speed: v, dir: (-d * 45 + 360) % 360 }); }
  const hold = (name, pose, n, step) => { calm(); h.setPose(pose(0)); for (let i = 0; i < 30; i++) h.update(0.1); const f = []; for (let k = 0; k < n; k++) { h.setPose(pose(k / n)); if (step) step(); f.push(bk.frame()); } bk.clip(name, f); };
  hold('block', () => ({ blocking: true }), 1); hold('airup', () => ({ grounded: false, vy: 9 }), 1); hold('airdown', () => ({ grounded: false, vy: -14 }), 1);
  hold('climb', (k) => ({ grounded: false, climbing: true, climbPhase: k }), 24, () => h.update(1e-5));
  const act = (kind, name, as) => { h.setWeaponTier(0, kind); calm(); const long = /charge/.test(as), T = long ? 30 : 8, n = long ? 300 : 80; h.play(name, T); const f = []; for (let i = 0; i <= n; i++) { h.update(i ? 0.1 : 0.0001); if (long ? i < 60 || i % 1 === 0 : i % 2 === 0) f.push(bk.frame()); } bk.clip(as, f); };
  for (const a of ['attack1', 'attack2', 'attack3', 'heavy', 'cast', 'nova', 'dodge', 'hit', 'parry', 'land', 'mantle', 'drink', 'levelup', 'die', 'charge', 'flourish']) act('sword', a, a);
  act('axe', 'attack1', 'haft1'); act('hammer', 'attack2', 'haft2'); act('axe', 'heavy', 'haft3'); for (const [a, as] of [['attack1', 'spear1'], ['attack2', 'spear2'], ['heavy', 'spear3'], ['charge', 'spearcharge']]) act('spear', a, as);
  const at = (o) => { let p = o.parent; while (!p.isBone) p = p.parent; return { bone: p.name, pos: mx(o.position) }; }; h.setWeaponTier(0); bk.save(skel, { height: h.height, radius: h.radius, muzzle: at(h.muzzle) }); await b.save(); h.object.removeFromParent();
}
/** Clothes, stances and moves of the classes, for the same skeleton as the hero. */
async function exportClasses(G) {
  const b = new Bundle('classes'), h = createHero(G), skel = h.meshes.body.skeleton, bk = new Baker(b, h.object, skel.bones, false), S = h.state, st = classes.stances;
  for (const id in classes.outfits) { const K = classes.outfits[id](); for (let t = 0; t < 3; t++) { h.meshes.body.geometry = K.build(t * 2); await b.node(h.meshes.body, `${id}${t}`); } } h.setArmorTier(0);
  const calm = () => { h.stop(); h.setLocomotion(0); h.setPose({ grounded: true, vy: 0, climbing: false, blocking: false, sprinting: false }); for (let i = 0; i < 40; i++) h.update(0.1); };
  for (const k of ['shield', 'haul', 'weaver', 'keeper']) {
    st.use(k); calm(); let f = []; for (let i = 0; i < 145 + 15; i++) { f.push(bk.frame()); h.update(0.1); } bk.clip('idle-' + k, bk.loop(f, 145), { seconds: 14.5 });
    for (const v of [1.5, 3, 4.5, 6.5, 9]) for (let d = 0; d < 8; d++) { f = []; for (let q = 0; q < 24; q++) { S.speed = S.target = v; S.dir = S.dirT = (d * Math.PI) / 4; S.sprint = v > 8 ? 1 : 0; S.phase = q / 24; h.setPose({ sprinting: v > 8 }); h.update(1e-5); f.push(bk.frame()); } bk.clip('loco-' + k, f, { speed: v, dir: (-d * 45 + 360) % 360 }); }
    calm(); h.setPose({ blocking: true }); for (let i = 0; i < 30; i++) h.update(0.1); bk.clip('block-' + k, [bk.frame()]);
  }
  st.use(null); for (const a of classes.acts) { calm(); h.play(a, 8); const f = []; for (let i = 0; i <= 80; i++) { h.update(i ? 0.1 : 0.0001); if (i % 2 === 0) f.push(bk.frame()); } bk.clip(a.replace('_spin', ''), f); }
  bk.save(skel, { height: h.height, radius: h.radius, muzzle: { bone: 'handL', pos: [0, 0, 0] } }); await b.save(); h.object.removeFromParent();
}
async function exportFoe(G, type, make) {
  const m = make(G), flat = !!m.D, b = new Bundle('foe-' + type), meshes = []; m.object.traverse((o) => o.isSkinnedMesh && meshes.push(o)); const skel = meshes[0].skeleton, bk = new Baker(b, m.object, skel.bones, flat);
  for (const [i, o] of meshes.entries()) await b.node(o, `${type}${i}`);
  const run = (n, dt = 0.1) => { for (let i = 0; i < n; i++) m.update(dt); }, L = flat ? m.S.leg : 1, idle = flat ? 20 : 8;
  run(40); { const f = []; for (let i = 0; i < idle * 10 + 15; i++) { f.push(bk.frame()); m.update(0.1); } bk.clip('idle', bk.loop(f, idle * 10), { seconds: idle }); }
  for (const v of flat ? [0.6, 1.5, 3, 5, 7.5] : [1.5, 5]) {
    m.setLocomotion(v); run(60); const f = [];
    if (flat) { for (let k = 0; k < 24; k++) { m.speed = m.tSpeed = v; m.phase = k / 24; m.update(1e-6); f.push(bk.frame()); } bk.clip('loco', f, { speed: v, stride: (1.5 + (0.3 * v) / L) * L }); }
    else { for (let i = 0; i < 70; i++) { f.push(bk.frame()); m.update(1 / 30); } bk.clip('loco', bk.loop(f, 60), { speed: v, stride: v * 2 }); }
  }
  if (type === 'dragon' || type === 'unbound') for (const [name, fall] of [['air', 0], ['dive', 24]]) { // on the wing: four full beats, and a dive with the wings folded
    m.setLocomotion(0, 1); const f = [], step = 1 / 30, n = Math.round((8 * Math.PI) / 6.2 / step), go = () => { m.object.position.y -= fall * step; m.update(step); }; for (let i = 0; i < 90; i++) go(); for (let i = 0; i < n + 12; i++) { f.push(bk.frame()); go(); } bk.clip(name, bk.loop(f, n), { seconds: n * step }); m.object.position.y = 0;
  }
  m.setLocomotion(0); run(60); const names = flat ? Object.keys(m.D.clips) : ['attack1', 'attack2', 'slam', 'charge', ...(type === 'kitsune' ? ['float'] : type === 'jotunn' ? ['leap'] : []), 'cast', 'roar', 'hit', 'stagger', 'spawn', 'die']; 
  for (const a of names) { const x = a === 'die' ? make(G) : m, B = x === m ? bk : new Baker(b, x.object, (() => { let s; x.object.traverse((o) => { if (o.isSkinnedMesh) s = o.skeleton; }); return s.bones; })(), flat); for (let i = 0; i < 40; i++) x.update(0.1); x.play(a, 8); const f = [], glow = []; for (let i = 0; i <= 80; i++) { x.update(i ? 0.1 : 1e-5); if (i % 2 === 0) { f.push(B.frame()); glow.push(flat ? x.U.glow.value : 1); } } B.clip(a, f, { full: flat && m.D.clips[a].full ? 1 : 0, glow }); }
  const mz = m.muzzle || { parent: skel.bones[0], position: new THREE.Vector3(0, m.height * 0.6, 0) }; bk.save(skel, { height: m.height, radius: m.radius, muzzle: { bone: mz.parent.name, pos: mx(mz.position) } }); await b.save(); m.dispose?.();
}

/** What the later worlds add to the props of world 1: their stranger, their rocks and the braziers of the quest. */
async function exportOwnProps(G, level, world, arena) {
  const b = new Bundle('props' + TAG), q = world.quest.state, d = QUESTS[WORLD - 1]; const add = async (o, name) => { const m = o.matrixWorld.clone(); o.matrixWorld.identity(); await b.node(o, name); o.matrixWorld.copy(m); };
  if (!q) { await add(arena.rocks[0].object, 'arena_rock'); await b.save(); await send(`props-data${TAG}.json`, new TextEncoder().encode(JSON.stringify({ kind: 'none', hermit: [0, -500, 0], hermitHere: [0, -500, 0], marks: [], prey: [], climb: -1, things: '', name: '', ask: '', end: '', rockSize: arena.rocks[0].object.scale.x, rocks: arena.rocks.map((r) => ({ pos: mx(r.pos), yaw: -r.object.rotation.y })) }))); return; }
  await add(q.man.children[0], 'hermit_cloth'); await add(q.man.children[1], 'hermit_glow'); await add(arena.rocks[0].object, 'arena_rock'); if (q.kind === 'relay') await add(q.marks[0].object, 'quest_brazier'); else if (WORLD > 3 && q.marks?.length) { let k = 0; const o = q.marks[0].object, back = o.matrixWorld.clone().invert(); o.updateMatrixWorld(true); const all = []; o.traverse((m) => m.isMesh && all.push(m)); for (const m of all) { const w = m.matrixWorld.clone(); m.matrixWorld.identity(); m.geometry = m.geometry.clone().applyMatrix4(o.matrixWorld.clone().invert().multiply(w)); await b.node(m, 'quest_mark' + k++); } if (q.kind === 'order') await add(o.parent.children.find((c) => c !== o), 'quest_pillar'); }
  await b.save(); await send(`props-data${TAG}.json`, new TextEncoder().encode(JSON.stringify({ hermit: mx(q.pos), hermitHere: q.here && mx(q.here), radius: d.radius || 0, count: d.count || 0, marks: d.kind === 'hunt' ? [] : d.kind === 'chase' ? d.spots.map((s) => [-s[0], s[1], s[2]]) : q.marks.map((m) => mx(m.pos)), prey: d.prey || [], source: q.src && mx(q.src), kind: d.kind, climb: d.climb, time: d.time || 0, name: d.name, ask: d.ask, end: d.end, things: d.things, color: d.color, rockSize: arena.rocks[0].object.scale.x, wall: plain(world.quest.wall), rocks: arena.rocks.map((r) => ({ pos: mx(r.pos), yaw: -r.object.rotation.y })) })));
}
async function exportProps(G, level, world, arena) {
  const b = new Bundle('props'), add = async (o, name) => { if (!o.isMesh) return; const m = o.matrixWorld.clone(); o.matrixWorld.identity(); await b.node(o, name); o.matrixWorld.copy(m); };
  const chest = world.chests[0]; await add(chest.object.children[0], 'chest_base'); await add(chest.hinge.children[0], 'chest_lid');
  const flask = G.scene.getObjectByProperty('__none') || null; void flask; let f, s; G.scene.traverse((o) => { if (o.isMesh && o.material.emissiveIntensity === 0.9) f = o; if (o.isMesh && o.children[0]?.isSprite) s = o; }); await add(f, 'flask'); await add(s, 'sack');
  const me = createMerchant({ pos: new THREE.Vector3() }).object; const [man, box] = me.children, lamp = man.children[2]; await add(man.children[0], 'merchant_body'); await add(man.children[1], 'merchant_glow'); await add(lamp.children[0], 'merchant_lamp'); await add(lamp.children[1], 'merchant_cage'); await add(box.children[0], 'merchant_box'); await add(box.children[1], 'merchant_sign');
  const q = world.quest.state; await add(q.man.children[0], 'hermit_cloth'); await add(q.man.children[1], 'hermit_glow'); await add(q.marks[0].object, 'petal'); await add(arena.rocks[0].object, 'arena_rock');
  await b.save(); await send('props-data.json', new TextEncoder().encode(JSON.stringify({ hermit: mx(q.pos), hermitHere: q.here && mx(q.here), marks: q.marks.map((m) => mx(m.pos)), wall: plain(world.quest.wall), rocks: arena.rocks.map((r) => ({ pos: mx(r.pos), yaw: -r.object.rotation.y })) })));
}

/** What flies about in a fight, with the particle and digit sheets. */
/** what the rarer skins wear: the wing of one side in two halves, and what sits still on the head and the back */
async function exportRegalia() {
  const b = new Bundle('regalia'); for (const id of ['wild', 'rime', 'dragon', 'blood', 'widow', 'foxfire', 'seraph', 'prism']) {
    const B = { chest: new THREE.Group(), head: new THREE.Group() }; createRegalia(B).set(id); const [back] = B.chest.children, [head] = B.head.children, own = (o) => o.children.filter((c) => c.isMesh);
    for (const m of own(head)) await b.node(m, id + (m.material.isMeshBasicMaterial ? '_halo' : '_head')); for (const m of own(back)) await b.node(m, id + '_back');
    const parts = back.children.filter((c) => !c.isMesh); if (id === 'widow') await b.node(own(parts[0])[0], id + '_leg'); if (id === 'foxfire') await b.node(own(parts[0])[0], id + '_tail'); if (id === 'prism') { for (const k of [0, 1]) for (const m of own(parts[6 + k])) await b.node(m, id + '_sun' + k); await b.node(own(parts[8])[0], id + '_stone'); }
    const wing = parts[0]?.children[0]; if (wing && !wing.isMesh) { await b.node(own(wing)[0], id + '_wing'); await b.node(own(wing.children.find((c) => !c.isMesh))[0], id + '_tip'); }
  } await b.save();
}
async function exportFx(G) {
  const b = new Bundle('fx'), v = createVfx({ ...G, tex: G.tex }), names = ['arrow', 'iceshard', 'fireball', 'lumenwave', 'dawnarrow', 'rock']; let atlas, glyph; v.group.traverse((o) => { const t = o.material?.uniforms?.uMap?.value; if (t) { if (t.isCanvasTexture) glyph = t; else atlas = t; } });
  await texture(atlas, 'fx_atlas'); await texture(glyph, 'fx_glyphs'); const warm = v.group.children.find((o) => !o.visible && o.isGroup);
  for (const n of ['arrow', 'fireball', 'lumenwave', 'dawnarrow', 'rock']) await b.node(warm.children[names.indexOf(n)].children[0].children[0], n); await b.save(); v.group.removeFromParent();
}

/** Every sound of world 1 as a wav, and the music mixed down to loops: the forest calm and in a fight, and the boss theme with its opening. */
const SOUNDS = { swing: 4, swing_heavy: 3, hit_flesh: 4, hit_metal: 4, hit_stone: 4, crit: 3, parry: 3, block: 3, shield_break: 1, dodge: 3, jump: 3, land: 3, climb: 4, hurt: 3, player_death: 1, heartbeat: 1, growl_goblin: 3, growl_brute: 3, enemy_attack: 3, enemy_hurt: 3, enemy_death: 3, enemy_death_big: 3, enemy_spawn: 2, boss_roar: 2, boss_death: 1, slam: 3, stone_crumble: 2, arrow_shoot: 3, arrow_hit: 3, fire_cast: 3, explosion: 3, ice_cast: 3, ice_hit: 3, wave: 2, nova: 2, aegis: 1, heal: 1, potion: 1, levelup: 1, gold: 4, pickup: 2, loot_common: 1, loot_uncommon: 1, loot_rare: 1, loot_epic: 1, loot_legendary: 1, equip: 2, chest: 1, checkpoint: 1, ui_click: 1, ui_open: 1, ui_close: 1, ui_error: 1, skill_learn: 1, amb_bird: 7, amb_leaves: 3, step_grass: 4, step_stone: 4, step_dirt: 4, step_wood: 4 };
function wav(chs, from = 0, to = chs[0].length) {
  const n = to - from, c = chs.length, d = new DataView(new ArrayBuffer(44 + n * c * 2)), S = (o, t) => { for (let i = 0; i < 4; i++) d.setUint8(o + i, t.charCodeAt(i)); }; S(0, 'RIFF'); d.setUint32(4, 36 + n * c * 2, true); S(8, 'WAVE'); S(12, 'fmt '); d.setUint32(16, 16, true); d.setUint16(20, 1, true); d.setUint16(22, c, true); d.setUint32(24, 44100, true); d.setUint32(28, 44100 * c * 2, true); d.setUint16(32, c * 2, true); d.setUint16(34, 16, true); S(36, 'data'); d.setUint32(40, n * c * 2, true);
  for (let i = 0; i < n; i++) for (let k = 0; k < c; k++) d.setInt16(44 + (i * c + k) * 2, Math.max(-1, Math.min(1, chs[k][from + i])) * 32767, true); return new Uint8Array(d.buffer);
}
const SOUNDS2 = { hit_ice: 4, hit_spirit: 4, growl_wolf: 3, growl_wraith: 3, growl_imp: 3, growl_hound: 3, growl_knight: 3, enemy_death_small: 3, wraith_death: 2, howl: 2, lava_burn: 1, amb_ice: 3, amb_lava: 3, step_snow: 4 };
async function song(name) {
  const bars = 4, bpm = { forest: 84, frost: 70, ember: 92, desert: 88, abyss: 44, silk: 72, astral: 62 }[name], pass = (20 * bars * 60) / bpm, two = (b) => [b.getChannelData(0), b.getChannelData(1)];
  await Promise.all([0, 1].map(async (hot) => {
    const len = pass * 3 + 1, ctx = new OfflineAudioContext(2, Math.ceil(len * 44100), 44100), A = createAudio({ events: null, state: 'mix', settings: { master: 1, music: 1, sfx: 1 } }, { context: ctx }); A.music(name); A.intensity = hot; A.update(0);
    for (let t = 0.4; t < len - 0.1; t += 0.4) ctx.suspend(t).then(() => { A.intensity = hot; A.update(0); ctx.resume(); });
    const out = two(await ctx.startRendering()), a = Math.round((0.12 + pass) * 44100); await send(`audio/music_${name}_${hot}.wav`, wav(out, a, a + Math.round(pass * 2 * 44100)));
  }));
}
async function exportAudio2() { for (const n in SOUNDS2) for (let i = 0; i < SOUNDS2[n]; i++) { const s = renderSound(n, i); if (s) await send(`audio/${n}_${i}.wav`, wav([s])); } for (const k of ['frost', 'ember']) await send(`audio/bed_${k}_0.wav`, wav([renderLoop('bed_' + k)])); await Promise.all(['frost', 'ember'].map(song)); }
const SOUNDS3 = { horror_call: 2, worm_call: 2, worm_hole: 1, amb_whisper: 4, amb_groan: 3 };
async function exportAudio3() { for (const n in SOUNDS3) for (let i = 0; i < SOUNDS3[n]; i++) await send(`audio/${n}_${i}.wav`, wav([renderSound(n, i)])); await send('audio/bed_abyss_0.wav', wav([renderLoop('bed_abyss')])); for (const k of ['desert', 'abyss', 'silk', 'astral']) await song(k); }
async function exportAudio() {
  for (const n in SOUNDS) for (let i = 0; i < SOUNDS[n]; i++) await send(`audio/${n}_${i}.wav`, wav([renderSound(n, i)])); await send('audio/bed_forest_0.wav', wav([renderLoop('bed_forest')]));
  const two = (b) => [b.getChannelData(0), b.getChannelData(1)], pass = (20 * 4 * 60) / 84;
  await Promise.all([0, 1].map(async (hot) => {
    const len = pass * 3 + 1, ctx = new OfflineAudioContext(2, Math.ceil(len * 44100), 44100), A = createAudio({ events: null, state: 'mix', settings: { master: 1, music: 1, sfx: 1 } }, { context: ctx }); A.music('forest'); A.intensity = hot; A.update(0);
    for (let t = 0.4; t < len - 0.1; t += 0.4) ctx.suspend(t).then(() => { A.intensity = hot; A.update(0); ctx.resume(); });
    const out = two(await ctx.startRendering()), a = Math.round((0.12 + pass) * 44100); await send(`audio/music_forest_${hot}.wav`, wav(out, a, a + Math.round(pass * 2 * 44100)));
  }));
  const t = await renderBossTheme(renderBossSample); await send('audio/music_boss_0.wav', wav(two(t.buffer), 0, Math.round(t.end * 44100))); await send('audio/music.json', new TextEncoder().encode(JSON.stringify({ bossLoop: t.loop, bossEnd: t.end })));
}

(async () => {
  const canvas = document.createElement('canvas'); document.body.append(canvas); const renderer = new THREE.WebGLRenderer({ canvas }), nop = () => {}, any = new Proxy({}, { get: (_, k) => (k === 'shakeOffset' ? new THREE.Vector3() : nop) });
  const G = { scene: new THREE.Scene(), camera: new THREE.PerspectiveCamera(60, 1.7, 0.1, 1200), renderer, events: createEvents(), physics: createPhysics(), settings: { quality: 'high' }, state: 'playing', time: 0, level: null, levelIndex: 0, vfx: any, ui: any, audio: any, rpg: any, player: { pos: new THREE.Vector3(0, 0, -100) }, enemies: { list: [] } };
  G.tex = createTextures(renderer); G.tex.setSize(1024); G.render = createRender(G);
  const only = window.__only || ''; const want = (n) => !only || only.split(',').includes(n);
  G.levelIndex = WORLD - 1; const level = await [level1, level2, level3, level4, level5, level6, level7, level8, level9, level10][WORLD - 1](G); G.level = level; G.scene.add(level.group); G.physics.setLevel(level);
  if (want('sky')) { G.render.applyEnv(level.env); G.render.update(0.016); const out = {}; G.scene.traverse((o) => { if (o.name === 'sky') for (const k in o.material.uniforms) { const v = o.material.uniforms[k].value; if (v?.isTexture) out[k] = v; else out[k] = v.toArray ? v.toArray() : v.length ? [...v] : v; } if (o.isLight && !o.isPointLight) out['light_' + o.type] = { color: o.color.toArray(), ground: o.groundColor?.toArray(), intensity: o.intensity }; }); out.tNoise = await texture(out.tNoise, 'skynoise'); await send(`sky${TAG}.json`, new TextEncoder().encode(JSON.stringify(out))); for (const n of G.tex.spriteNames) await texture(G.tex.sprite(n), 'sprite_' + n); }
  if (want('level')) await exportLevel(G, level);
  if (want('props')) { G.scene.remove(level.group); const world = createWorld(G), arena = createArena(G); G.rpg = { restock: nop }; world.load(level); arena.load(level); await (WORLD > 1 ? exportOwnProps : exportProps)(G, level, world, arena); }
  if (want('hero')) await exportHero(G);
  if (want('classes')) await exportClasses(G);
  for (const t of ['goblin', 'archer', 'brute', 'mossking']) if (want(t)) await exportFoe(G, t, forest[t]); for (const [set, names] of [[frost, ['wolf', 'wraith', 'frostguard', 'jotunn']], [ember, ['imp', 'hellhound', 'alphahound', 'emberknight', 'warlord']]]) for (const t of names) if (want(t) && only && set[t]) await exportFoe(G, t, set[t]); for (const set of [desert, astral, brood, fox, gorgon, arcane, dragon]) for (const t in set) if (only && want(t) && t !== 'mimic') await exportFoe(G, t, set[t]); if (want('mimic')) await exportFoe(G, 'mimic', brood.mimic); for (const t in minis) if (only && want(t)) await exportFoe(G, t, minis[t]);
  if (want('regalia')) await exportRegalia(); if (want('fx')) await exportFx(G); if (want('audio')) await exportAudio(); if (only && want('audio2')) await exportAudio2(); if (only && want('audio3')) await exportAudio3();
  window.READY = true;
})().catch((e) => { console.error('EXPORT FAILED ' + e.stack); window.READY = 'failed'; });
