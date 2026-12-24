// Car workshop at night: six two-post lifts, one per stage of the open orders. More orders in a stage = the lift stands higher; no order = empty lift.
// Everything here is generated (no downloaded model or picture).
import {
  AdditiveBlending, BoxGeometry, BufferAttribute, BufferGeometry, CanvasTexture, CatmullRomCurve3, Color, ConeGeometry, CylinderGeometry, DoubleSide, DynamicDrawUsage, Fog, Group, InstancedMesh, LatheGeometry, Mesh, MeshBasicMaterial,
  MeshPhysicalMaterial, MeshStandardMaterial, Object3D, PlaneGeometry, PointLight, Points, PointsMaterial, SphereGeometry, SRGBColorSpace, TorusGeometry, TubeGeometry, Vector2, Vector3,
} from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { box, clamp, dirt, noise, normalsOf, paint, pick, pixels, rnd, tint } from './stage.js';

export const STAGES = ['Chờ duyệt giá', 'Chờ phụ tùng', 'Chờ vào xưởng', 'Đang sửa', 'Chờ kiểm tra', 'Chờ giao xe'];
const TONE = ['#ffd27a', '#ffb347', '#9fd8ff', '#5fe0ff', '#c3b4ff', '#7df0b4'];
const PAINT = ['#d9dde0', '#8e1f1c', '#20415f', '#e9e4d6', '#39444b', '#0d6d86'];
const FONT = '"Barlow Condensed", "Be Vietnam Pro", sans-serif';
const BAYS = [[-3.5, -6.5], [3.5, -6.5], [-3.5, -0.2], [3.5, -0.2], [-3.5, 6.1], [3.5, 6.1]];
const lerp = (a, b, t) => a + (b - a) * t;
const curve = (pts, x, k) => { // smooth value of column k at x; pts sorted by x
  let i = 0; while (i < pts.length - 2 && x > pts[i + 1][0]) i++;
  const [a, b] = [pts[i], pts[i + 1]]; const t = clamp((x - a[0]) / (b[0] - a[0]), 0, 1); const p = pts[Math.max(0, i - 1)][k]; const q = pts[Math.min(pts.length - 1, i + 2)][k];
  return 0.5 * (2 * a[k] + (b[k] - p) * t + (2 * p - 5 * a[k] + 4 * b[k] - q) * t * t + (3 * a[k] - p - 3 * b[k] + q) * t * t * t);
};

/* ---------- cars ---------- */
// body: [x, half width, bottom, top]; cabin: [x, top]; nose at +x, wheels at +-axle
const KIND = {
  sedan: { axle: 1.34, r: 0.33, body: [[-2.28, 0.66, 0.46, 0.86], [-2.18, 0.8, 0.34, 1.0], [-1.7, 0.9, 0.25, 1.05], [-0.8, 0.92, 0.2, 1.01], [0.4, 0.92, 0.2, 0.97], [1.2, 0.91, 0.22, 0.91], [1.85, 0.85, 0.24, 0.79], [2.18, 0.7, 0.28, 0.64], [2.28, 0.56, 0.36, 0.54]], cabin: [[-1.72, 1.02], [-1.3, 1.2], [-0.75, 1.42], [-0.2, 1.47], [0.3, 1.42], [0.75, 1.2], [1.18, 0.92]], roof: [-0.92, 0.34], posts: [-0.2] },
  suv: { axle: 1.36, r: 0.38, body: [[-2.2, 0.72, 0.5, 1.02], [-2.12, 0.86, 0.4, 1.14], [-1.6, 0.93, 0.32, 1.16], [-0.6, 0.95, 0.28, 1.12], [0.5, 0.95, 0.28, 1.09], [1.2, 0.93, 0.3, 1.05], [1.8, 0.88, 0.32, 0.96], [2.1, 0.76, 0.34, 0.8], [2.2, 0.62, 0.42, 0.66]], cabin: [[-2.02, 1.12], [-1.86, 1.42], [-1.5, 1.66], [-0.6, 1.71], [0.2, 1.65], [0.62, 1.42], [1.1, 1.04]], roof: [-1.68, 0.3], posts: [-0.22, -1.12] },
  hatch: { axle: 1.2, r: 0.31, body: [[-1.92, 0.68, 0.46, 0.9], [-1.84, 0.8, 0.34, 1.0], [-1.4, 0.86, 0.25, 1.03], [-0.5, 0.87, 0.21, 0.99], [0.5, 0.87, 0.21, 0.95], [1.15, 0.85, 0.23, 0.89], [1.65, 0.78, 0.25, 0.77], [1.88, 0.64, 0.3, 0.62], [1.96, 0.5, 0.38, 0.52]], cabin: [[-1.8, 0.98], [-1.6, 1.3], [-1.2, 1.48], [-0.4, 1.52], [0.25, 1.46], [0.65, 1.24], [1.1, 0.9]], roof: [-1.36, 0.28], posts: [-0.26] },
};
const pow = (v, e) => Math.sign(v) * Math.pow(Math.abs(v), e);
function grid(nx, ny, put) { // put(i/nx, j/ny) -> [x,y,z,color]
  const pos = []; const col = []; const idx = [];
  for (let i = 0; i <= nx; i++) for (let j = 0; j <= ny; j++) { const [x, y, z, c] = put(i / nx, j / ny); pos.push(x, y, z); col.push(c.r, c.g, c.b); }
  for (let i = 0; i < nx; i++) for (let j = 0; j < ny; j++) { const a = i * (ny + 1) + j; const b = a + ny + 1; idx.push(a, b, a + 1, b, b + 1, a + 1); }
  const g = new BufferGeometry(); g.setAttribute('position', new BufferAttribute(new Float32Array(pos), 3)); g.setAttribute('color', new BufferAttribute(new Float32Array(col), 3)); g.setIndex(idx); g.computeVertexNormals(); return g;
}
function carShell(kind, hex) { // glossy skin: panels, glass, seams and arches are painted per vertex
  const k = KIND[kind]; const [x0, x1] = [k.body[0][0], k.body.at(-1)[0]]; const skin = new Color(hex); const dark = new Color('#07090a'); const seam = skin.clone().multiplyScalar(0.28); const glass = new Color('#0a1519'); const sill = new Color('#15191b');
  const doors = kind === 'hatch' ? [0.78, -0.3, -1.12] : [0.86, -0.22, -1.18];
  const body = grid(132, 60, (u, v) => {
    const x = lerp(x0, x1, u); const w = curve(k.body, x, 1); const lo = curve(k.body, x, 2); const hi = curve(k.body, x, 3); const a = v * Math.PI * 2 - Math.PI / 2; const c = Math.cos(a); const s = Math.sin(a);
    const h = (hi - lo) / 2; let y = lo + h + h * pow(s, 0.42); let z = w * pow(c, 0.36); const t = (y - lo) / (hi - lo); z *= 1 - 0.07 * Math.max(0, t - 0.55) / 0.45 + 0.018 * Math.exp(-(((t - 0.7) / 0.07) ** 2)) - 0.05 * Math.max(0, 0.3 - t);
    let col = skin; const arch = Math.min(Math.hypot(x - k.axle, y - k.r), Math.hypot(x + k.axle, y - k.r)); const side = Math.abs(c) > 0.35 && Math.abs(z) > w * 0.6;
    if (side && arch < k.r + 0.075) { z *= 0.72; col = dark; } else if (side && arch < k.r + 0.13) z *= 1.022;
    else if (y < lo + 0.11) col = sill;
    else if (side && t > 0.18 && doors.some((d) => Math.abs(x - d) < 0.018)) col = seam;
    else if (!side && s > 0 && Math.abs(Math.abs(z) - w * 0.72) < 0.02 && x > k.cabin.at(-1)[0] && x < x1 - 0.25) col = seam; // bonnet edge
    return [x, y, z, col];
  });
  const [c0, c1] = [k.cabin[0][0], k.cabin.at(-1)[0]];
  const cabin = grid(104, 52, (u, v) => {
    const x = lerp(c0, c1, u); const base = curve(k.body, x, 3) - 0.045; const top = Math.max(base + 0.002, curve(k.cabin, x, 1)); const a = v * Math.PI; const s = Math.sin(a); const c = Math.cos(a); const y = base + (top - base) * Math.pow(s, 0.46); const high = clamp((y - base) / 0.46, 0, 1);
    const w = curve(k.body, x, 1) * lerp(0.93, 0.7, high) * (1 - 0.16 * Math.pow(clamp(Math.abs(u - 0.5) * 2 - 0.5, 0, 1), 2)); const z = w * pow(c, 0.5); const flat = Math.abs(c) < 0.72; const span = top - base; const t = (y - base) / Math.max(0.05, span);
    let col = skin;
    if (flat) { if ((x > k.roof[1] || x < k.roof[0]) && Math.abs(z) < w * 0.84 && u > 0.03 && u < 0.97) col = glass; } else if (span > 0.2 && t > 0.1 && t < 0.86 && !k.posts.some((p) => Math.abs(x - p) < 0.045)) col = glass; else if (span > 0.2 && t > 0.1 && t < 0.86) col = dark;
    return [x, y, z, col];
  });
  const caps = [0, 1].map((e) => { const x = e ? x1 : x0; const w = k.body[e ? k.body.length - 1 : 0][1]; const [, , lo, hi] = k.body[e ? k.body.length - 1 : 0]; return tint(box(0.02, (hi - lo) * 0.96, w * 1.92, x, (hi + lo) / 2, 0), e ? '#101416' : hex); });
  const strip = (g) => { const n = g.index ? g.toNonIndexed() : g; n.deleteAttribute('uv'); return n; };
  return mergeGeometries([body, cabin, ...caps].map(strip));
}
function carTrim(kind) { // matte black and chrome parts
  const k = KIND[kind]; const p = []; const add = (hex, ...a) => p.push(tint(box(...a), hex)); const nose = k.body.at(-1); const tail = k.body[0]; const cowl = k.cabin.at(-1);
  add('#0b0e0f', 0.1, 0.16, nose[1] * 1.7, nose[0] - 0.05, (nose[2] + nose[3]) / 2 + 0.02, 0); for (let i = 0; i < 4; i++) add('#6f7b80', 0.02, 0.012, nose[1] * 1.5, nose[0] + 0.012, nose[2] + 0.06 + i * 0.045, 0);
  add('#14181a', 0.14, 0.14, tail[1] * 2.05, tail[0] + 0.03, tail[2] + 0.02, 0); add('#0c0f10', k.axle * 2 - k.r * 2.4, 0.09, 1.72, 0, k.body[4][2] + 0.0, 0); add('#1a1f21', 3.3, 0.08, 1.1, 0, k.body[4][2] - 0.03, 0);
  for (const s of [-1, 1]) {
    p.push(tint(new RoundedBoxGeometry(0.2, 0.13, 0.1, 2, 0.03).translate(cowl[0] - 0.26, cowl[1] + 0.16, s * 1.0), '#20272a')); add('#15191b', 0.06, 0.03, 0.14, cowl[0] - 0.24, cowl[1] + 0.1, s * 0.93);
    for (const x of [0.02, -0.98]) add('#a9b4b8', 0.17, 0.028, 0.02, x, k.body[4][3] - 0.12, s * 0.94);
    add('#879499', 0.09, 0.05, 0.07, tail[0] + 0.02, tail[2] + 0.02, s * 0.45);
  }
  add('#c9d2d5', 0.02, 0.06, 0.13, nose[0] + 0.015, nose[3] - 0.03, 0);
  return mergeGeometries(p.map((g) => (g.index ? g.toNonIndexed() : g)));
}
function wheelGeometry() { // radius 1, axis z, outside at +z
  const p = []; const tyre = new LatheGeometry([[0.62, -0.32], [0.86, -0.36], [0.97, -0.3], [1, -0.2], [1, 0.2], [0.97, 0.3], [0.86, 0.36], [0.64, 0.32]].map(([a, b]) => new Vector2(a, b)), 40).rotateX(Math.PI / 2); p.push(tint(tyre, '#16191a'));
  p.push(tint(new CylinderGeometry(0.62, 0.62, 0.42, 32, 1, true).rotateX(Math.PI / 2), '#8f9a9f'), tint(new CylinderGeometry(0.44, 0.44, 0.05, 28).rotateX(Math.PI / 2).translate(0, 0, 0.02), '#5d666a'), tint(new TorusGeometry(0.64, 0.035, 8, 40).translate(0, 0, 0.28), '#cfd6d9'), tint(new CylinderGeometry(0.15, 0.17, 0.16, 18).rotateX(Math.PI / 2).translate(0, 0, 0.2), '#b7c0c4'));
  for (let i = 0; i < 5; i++) for (const o of [-0.13, 0.13]) p.push(tint(box(0.075, 0.5, 0.07, 0, 0.38, 0.22).rotateZ((i * Math.PI * 2) / 5 + o), '#c3ccd0'));
  return mergeGeometries(p.map((g) => (g.index ? g.toNonIndexed() : g)));
}
const plate = (text) => paint(256, 60, (g, w, h) => { g.fillStyle = '#f4f4ee'; g.fillRect(0, 0, w, h); g.strokeStyle = '#1b1f21'; g.lineWidth = 5; g.strokeRect(5, 5, w - 10, h - 10); g.fillStyle = '#14181a'; g.font = `700 44px ${FONT}`; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(text, w / 2, h / 2 + 2, w - 26); });

/* ---------- surfaces ---------- */
const W = 20; const D = 25; const PX = 2048; // floor size in metres, texture size
function floorMaps() {
  const n = noise(512, 5, 6); const fine = noise(256, 30, 3); const tx = (x) => ((x + W / 2) / W) * PX; const tz = (z) => ((z + D / 2 + 0.5) / D) * PX; const m = PX / W; const mz = PX / D;
  const spots = Array.from({ length: 46 }, () => [rnd() * PX, rnd() * PX, 10 + rnd() * rnd() * 95, rnd()]);
  const map = paint(PX, PX, (g) => {
    g.fillStyle = '#5b6a70'; g.fillRect(0, 0, PX, PX);
    for (const [x, z] of BAYS) { g.fillStyle = '#46565d'; g.fillRect(tx(x - 2.75), tz(z - 1.9), 5.5 * m, 5.05 * mz); }
    g.fillStyle = 'rgba(20,28,31,.5)'; for (let i = -9; i <= 9; i += 4.5) g.fillRect(tx(i), 0, 3, PX); for (let i = -12; i <= 12; i += 5.9) g.fillRect(0, tz(i + 3.05), PX, 3);
    g.strokeStyle = '#e8b93a'; g.lineWidth = 11; for (const [x, z] of BAYS) g.strokeRect(tx(x - 2.75), tz(z - 1.9), 5.5 * m, 5.05 * mz);
    g.fillStyle = 'rgba(236,242,243,.82)'; for (const z of [-7.2, -0.9, 5.4]) { g.save(); g.translate(tx(0), tz(z)); g.fillRect(-9, 0, 18, 1.5 * mz); g.beginPath(); g.moveTo(-34, 1.4 * mz); g.lineTo(34, 1.4 * mz); g.lineTo(0, 2.1 * mz); g.fill(); g.restore(); }
    for (let i = 0; i < 34; i++) { const [x, z] = pick(BAYS); g.strokeStyle = `rgba(12,15,16,${0.05 + rnd() * 0.12})`; g.lineWidth = 0.2 * m; g.beginPath(); const s = (rnd() > 0.5 ? 0.78 : -0.78) + rnd() * 0.2; g.moveTo(tx(x + (rnd() - 0.5) * 4), tz(z + s)); g.bezierCurveTo(tx(x * 0.5), tz(z + s), tx(0), tz(z + s + 0.4), tx((rnd() - 0.5) * 0.8), tz(z + s + 3 + rnd() * 3)); g.stroke(); }
    for (const [x, y, r, a] of spots) { const gr = g.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, `rgba(10,13,14,${0.25 + a * 0.35})`); gr.addColorStop(0.7, `rgba(12,16,17,${0.12 + a * 0.2})`); gr.addColorStop(1, 'rgba(12,16,17,0)'); g.fillStyle = gr; g.beginPath(); g.ellipse(x, y, r, r * (0.5 + a * 0.5), a * 6, 0, 7); g.fill(); }
    const im = g.getImageData(0, 0, PX, PX); const d = im.data;
    for (let y = 0; y < PX; y++) for (let x = 0; x < PX; x++) { const i = (y * PX + x) * 4; const v = 0.66 + n[((y >> 2) * 512 + (x >> 2)) % 262144] * 0.42 + (fine[((y & 255) << 8) + (x & 255)] - 0.5) * 0.34; d[i] *= v; d[i + 1] *= v; d[i + 2] *= v; }
    g.putImageData(im, 0, 0); g.strokeStyle = 'rgba(214,226,229,.10)'; for (let i = 0; i < 420; i++) { const x = rnd() * PX; const y = rnd() * PX; const a = rnd() * 6; const l = 8 + rnd() * 50; g.lineWidth = 0.6 + rnd(); g.beginPath(); g.moveTo(x, y); g.lineTo(x + Math.cos(a) * l, y + Math.sin(a) * l); g.stroke(); }
  });
  const rough = paint(1024, 1024, (g) => {
    const im = g.createImageData(1024, 1024); for (let y = 0; y < 1024; y++) for (let x = 0; x < 1024; x++) { const v = clamp(0.22 + n[(y >> 1) * 512 + (x >> 1)] * 0.62, 0, 1) * 255; const i = (y * 1024 + x) * 4; im.data[i] = im.data[i + 1] = im.data[i + 2] = v; im.data[i + 3] = 255; } g.putImageData(im, 0, 0);
    for (const [x, y, r, a] of spots) { if (a < 0.45) continue; g.fillStyle = 'rgba(28,28,28,.8)'; g.beginPath(); g.ellipse(x / 2, y / 2, r * 0.36, r * 0.36 * (0.5 + a * 0.5), a * 6, 0, 7); g.fill(); }
  }, { color: false });
  return { map, rough, normal: normalsOf(fine, 256, 1.1, { repeat: [14, 17] }) };
}
const wallMap = (w, h) => paint(w, h, (g) => {
  g.fillStyle = '#9fb0b4'; g.fillRect(0, 0, w, h); for (let x = 0; x < w; x += 22) { g.fillStyle = 'rgba(255,255,255,.10)'; g.fillRect(x, 0, 9, h); g.fillStyle = 'rgba(20,34,38,.20)'; g.fillRect(x + 9, 0, 4, h); }
  g.fillStyle = '#036279'; g.fillRect(0, h * 0.62, w, h * 0.38); g.fillStyle = '#e8b93a'; g.fillRect(0, h * 0.6, w, h * 0.022);
  for (let i = 0; i < 90; i++) { const x = rnd() * w; const l = h * (0.1 + rnd() * 0.6); const gr = g.createLinearGradient(0, 0, 0, l); gr.addColorStop(0, `rgba(18,26,28,${0.06 + rnd() * 0.16})`); gr.addColorStop(1, 'rgba(18,26,28,0)'); g.fillStyle = gr; g.fillRect(x, 0, 2 + rnd() * 12, l); }
  for (let i = 0; i < 200; i++) { g.fillStyle = `rgba(14,18,19,${0.08 + rnd() * 0.25})`; g.fillRect(rnd() * w, h * (0.7 + rnd() * 0.3), 4 + rnd() * 34, 1 + rnd() * 3); }
  const gr = g.createLinearGradient(0, h * 0.8, 0, h); gr.addColorStop(0, 'rgba(10,14,15,0)'); gr.addColorStop(1, 'rgba(10,14,15,.6)'); g.fillStyle = gr; g.fillRect(0, h * 0.8, w, h * 0.2);
});
const pegboard = () => paint(1024, 420, (g, w, h) => {
  g.fillStyle = '#26343a'; g.fillRect(0, 0, w, h); g.fillStyle = 'rgba(0,0,0,.45)'; for (let y = 12; y < h; y += 20) for (let x = 12; x < w; x += 20) g.fillRect(x, y, 4, 4);
  const steel = ['#c6d0d4', '#9ba8ad', '#dfe6e8'];
  for (let i = 0; i < 12; i++) { const x = 40 + i * 36; const l = 90 + i * 11; g.fillStyle = pick(steel); g.fillRect(x, 60, 11, l); g.beginPath(); g.arc(x + 5, 56, 14, 0.7, 5.6); g.arc(x + 5, 56, 6, 5.6, 0.7, true); g.fill(); g.beginPath(); g.arc(x + 5, 62 + l, 12, 0, 7); g.fill(); g.fillStyle = '#26343a'; g.beginPath(); g.arc(x + 5, 62 + l, 6, 0, 7); g.fill(); }
  for (let i = 0; i < 9; i++) { const x = 520 + i * 38; g.fillStyle = pick(['#c8371f', '#e8b93a', '#0b7f9e']); g.fillRect(x, 60, 15, 58); g.fillStyle = '#c6d0d4'; g.fillRect(x + 5, 118, 5, 70 + (i % 3) * 22); }
  for (let i = 0; i < 6; i++) { const x = 540 + i * 74; g.strokeStyle = pick(steel); g.lineWidth = 12; g.beginPath(); g.moveTo(x, 260); g.lineTo(x + 14, 330); g.lineTo(x - 6, 392); g.moveTo(x + 26, 260); g.lineTo(x + 10, 330); g.lineTo(x + 30, 392); g.stroke(); }
  g.strokeStyle = '#14181a'; g.lineWidth = 16; for (let i = 0; i < 3; i++) { g.beginPath(); g.arc(110 + i * 150, 330, 50 - i * 5, 0, 7); g.stroke(); }
});

/* ---------- scene ---------- */
export function build({ scene, gl, key, lamp, redraw }) {
  scene.children.filter((o) => o.material?.type === 'ShadowMaterial').forEach((o) => { o.visible = false; });
  scene.background = new Color('#06141a'); scene.fog = new Fog('#06141a', 36, 60); scene.environmentIntensity = 0.42; gl.toneMappingExposure = 1.16;
  key.color.set('#dcefff'); key.intensity = 2.3; key.position.set(-5, 17, 5); Object.assign(key.shadow.camera, { left: -12, right: 12, top: 14, bottom: -14, near: 2, far: 40 }); key.shadow.mapSize.set(2048, 2048); key.shadow.radius = 4;
  scene.children.filter((o) => o.isHemisphereLight).forEach((o) => { o.color.set('#9fc9d8'); o.groundColor.set('#1c2a2e'); o.intensity = 0.85; });
  const matte = new MeshStandardMaterial({ vertexColors: true, roughness: 0.62, metalness: 0.12 }); const metal = new MeshStandardMaterial({ vertexColors: true, roughness: 0.34, metalness: 0.75, envMapIntensity: 2.2 });
  const solid = (g, mat, parent = scene, cast = true) => { const o = new Mesh(g, mat); o.castShadow = cast; o.receiveShadow = true; parent.add(o); return o; };
  const merge = (list) => mergeGeometries(list.map((g) => (g.index ? g.toNonIndexed() : g)));

  const f = floorMaps(); const floor = solid(new PlaneGeometry(W, D).rotateX(-Math.PI / 2).translate(0, 0, -0.5), new MeshStandardMaterial({ map: f.map, roughnessMap: f.rough, normalMap: f.normal, normalScale: new Vector2(0.32, 0.32), roughness: 1, metalness: 0.1, envMapIntensity: 1.5 }), scene, false); floor.receiveShadow = true;

  // shell: back and left wall, steel columns, trusses, night windows, roller door
  const back = solid(new PlaneGeometry(15.4, 5.4).translate(0, 2.7, -10.2), new MeshStandardMaterial({ map: wallMap(2048, 700), roughness: 0.8 }), scene, false); back.receiveShadow = true;
  solid(new PlaneGeometry(22, 5.4).rotateY(Math.PI / 2).translate(-7.7, 2.7, 0.8), new MeshStandardMaterial({ map: wallMap(2048, 500), roughness: 0.8 }), scene, false);
  const steel = []; const S = '#7b8b91'; for (const x of [-7.5, -2.5, 2.5, 7.5]) { steel.push(tint(box(0.1, 5.4, 0.34, x - 0.12, 2.7, -10), S), tint(box(0.1, 5.4, 0.34, x + 0.12, 2.7, -10), S), tint(box(0.24, 5.4, 0.06, x, 2.7, -10), '#64747a')); }
  for (const z of [-5, 0.3, 5.6]) steel.push(tint(box(0.3, 5.4, 0.1, -7.55, 2.7, z - 0.12), S), tint(box(0.3, 5.4, 0.1, -7.55, 2.7, z + 0.12), S), tint(box(0.06, 5.4, 0.24, -7.55, 2.7, z), '#64747a'));
  steel.push(tint(box(15.4, 0.16, 0.2, 0, 5.3, -9.9), S), tint(box(15.4, 0.1, 0.16, 0, 4.7, -9.9), S)); for (let i = 0; i < 25; i++) steel.push(tint(box(0.05, 0.72, 0.05, -7.4 + i * 0.62, 5, -9.9, i % 2 ? 0.7 : -0.7), S));
  const pipe = (pts, r, hex) => tint(new TubeGeometry(new CatmullRomCurve3(pts.map((p) => new Vector3(...p)), false, 'catmullrom', 0.06), 60, r, 8), hex);
  steel.push(pipe([[-7.4, 4.4, 10], [-7.4, 4.4, -9.8], [7.4, 4.4, -9.95]], 0.07, '#c0392b'), pipe([[-7.45, 4.1, 10], [-7.45, 4.1, -9.85], [7.4, 4.1, -10]], 0.045, '#3f8fb0')); solid(merge(steel), new MeshStandardMaterial({ vertexColors: true, roughness: 0.55, metalness: 0.45 }));
  const night = paint(512, 256, (g, w, h) => { const gr = g.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, '#0a2440'); gr.addColorStop(1, '#2d5f7c'); g.fillStyle = gr; g.fillRect(0, 0, w, h); for (let i = 0; i < 17; i++) { const x = i * 32; const t = 60 + rnd() * 130; g.fillStyle = '#071722'; g.fillRect(x, t, 28, h); for (let y = t + 8; y < h; y += 11) for (let k = 4; k < 24; k += 7) if (rnd() > 0.5) { g.fillStyle = pick(['#ffd98f', '#ffc46a', '#bfe6ff']); g.fillRect(x + k, y, 4, 6); } } });
  solid(new PlaneGeometry(4.6, 3.2).translate(-5, 1.6, -10.12), new MeshBasicMaterial({ map: night, fog: false }), scene, false); // the yard behind the half open door
  const door = []; for (let i = 0; i < 15; i++) door.push(tint(new CylinderGeometry(0.075, 0.075, 4.6, 10).rotateZ(Math.PI / 2).translate(-5, 3.25 - i * 0.12, -10.05), i % 2 ? '#a7b5ba' : '#96a5ab')); door.push(tint(box(4.8, 0.36, 0.4, -5, 3.45, -9.95), '#2b3a40'), tint(box(0.14, 3.4, 0.2, -7.35, 1.7, -10), '#2b3a40'), tint(box(0.14, 3.4, 0.2, -2.66, 1.7, -10), '#2b3a40'), tint(box(4.6, 0.12, 0.14, -5, 1.5, -10.02), '#e8b93a')); solid(merge(door), metal);
  const winMat = new MeshBasicMaterial({ map: night }); for (const z of [-7.4, -2.3, 3, 8.2]) solid(new PlaneGeometry(3, 1).rotateY(Math.PI / 2).translate(-7.66, 3.35, z), winMat, scene, false); const frames = []; for (const z of [-7.4, -2.3, 3, 8.2]) { for (const o of [-1.5, -0.5, 0.5, 1.5]) frames.push(tint(box(0.08, 1.1, 0.05, -7.62, 3.35, z + o), '#24343a')); for (const y of [2.83, 3.87]) frames.push(tint(box(0.1, 0.07, 3.1, -7.62, y, z), '#24343a')); } solid(merge(frames), matte);

  // roofs next door and the yard, so no corner of the picture is empty
  const roof = paint(512, 512, (g) => { g.fillStyle = '#4a626b'; g.fillRect(0, 0, 512, 512); for (let x = 0; x < 512; x += 32) { g.fillStyle = 'rgba(255,255,255,.10)'; g.fillRect(x, 0, 6, 512); g.fillStyle = 'rgba(6,18,24,.38)'; g.fillRect(x + 6, 0, 7, 512); } dirt(g, 512, 512, 1.4); }, { repeat: [7, 5] }); const roofMat = new MeshStandardMaterial({ map: roof, roughness: 0.75, metalness: 0.2 });
  solid(new PlaneGeometry(26, 46).rotateX(-Math.PI / 2).translate(-20.9, 5.4, 0), roofMat, scene, false); solid(new PlaneGeometry(56, 16).rotateX(-Math.PI / 2).translate(20.1, 5.4, -18.4), roofMat, scene, false);
  solid(merge([tint(box(0.34, 0.3, 46, -7.86, 5.45, 0), '#8fa0a6'), tint(box(40, 0.3, 0.34, 12, 5.45, -10.3), '#8fa0a6')]), matte); solid(new PlaneGeometry(70, 60).rotateX(-Math.PI / 2).translate(0, -0.03, 8), new MeshStandardMaterial({ color: '#2b383d', roughness: 0.95 }), scene, false);

  // benches, racks and clutter along the walls
  solid(new PlaneGeometry(4.2, 1.5).translate(0.6, 2.35, -10.1), new MeshStandardMaterial({ map: pegboard(), roughness: 0.5, metalness: 0.25 }), scene, false);
  const odd = []; const shiny = [];
  const chest = (x, z, hex, ry = 0, n = 6) => { const p = [tint(new RoundedBoxGeometry(1.05, 1, 0.52, 2, 0.03).translate(0, 0.62, 0), hex), tint(box(1.09, 0.05, 0.56, 0, 1.14, 0), '#1c2326')]; for (let i = 0; i < n; i++) p.push(tint(box(0.95, 0.012, 0.02, 0, 0.22 + i * 0.155, 0.262), '#0d1011')); for (const a of [-0.42, 0.42]) for (const b of [-0.18, 0.18]) p.push(tint(new CylinderGeometry(0.065, 0.065, 0.05, 12).rotateX(Math.PI / 2).translate(a, 0.065, b), '#121516')); const g = merge(p); g.rotateY(ry).translate(x, 0, z); odd.push(g); const q = []; for (let i = 0; i < n; i++) q.push(tint(box(0.7, 0.025, 0.03, 0, 0.3 + i * 0.155, 0.275), '#d5dde0')); q.push(tint(box(0.3, 0.05, 0.07, -0.2, 1.19, 0.05, 0, 0), '#c6d0d4'), tint(new CylinderGeometry(0.03, 0.03, 0.34, 8).rotateZ(1.57).translate(0.2, 1.19, -0.05), '#aab6ba')); const s = merge(q); s.rotateY(ry).translate(x, 0, z); shiny.push(s); };
  chest(-7.2, -3.0, '#b3261e', Math.PI / 2); chest(-7.2, 3.1, '#0b7f9e', Math.PI / 2); chest(0.1, -2.95, '#b3261e', 0.2, 5); chest(0.15, 3.05, '#0b7f9e', -0.25, 5);
  odd.push(tint(box(4.4, 0.09, 0.8, 0.6, 0.95, -9.65), '#8a6238')); for (const x of [-1.4, 0.6, 2.6]) odd.push(tint(box(0.09, 0.92, 0.7, x, 0.46, -9.65), '#2b3a40')); odd.push(tint(box(4.2, 0.05, 0.66, 0.6, 0.3, -9.65), '#3a4a50')); shiny.push(tint(box(0.34, 0.2, 0.2, 2.2, 1.1, -9.5), '#4d86a0'), tint(box(0.12, 0.16, 0.34, 2.32, 1.16, -9.5), '#4d86a0'));
  for (let i = 0; i < 9; i++) { const h = 0.12 + rnd() * 0.2; odd.push(tint(box(0.16 + rnd() * 0.3, h, 0.22, -1.2 + i * 0.4, 1 + h / 2, -9.65), pick(['#b78a52', '#c8371f', '#e8b93a', '#d9dde0', '#0b7f9e', '#39444b']))); if (i < 7) { const b = 0.2 + rnd() * 0.22; odd.push(tint(box(0.42, b, 0.4, -1.1 + i * 0.58, 0.33 + b / 2, -9.65), pick(['#b78a52', '#a97f49', '#c39a63']))); } }
  for (const [x, z, c] of [[7.0, -9.4, '#0b5d86'], [6.35, -9.5, '#0b5d86'], [6.75, -8.8, '#b3261e']]) { odd.push(tint(new CylinderGeometry(0.29, 0.29, 0.86, 26).translate(x, 0.43, z), c)); for (const y of [0.03, 0.3, 0.57, 0.84]) shiny.push(tint(new TorusGeometry(0.29, 0.016, 6, 26).rotateX(Math.PI / 2).translate(x, y, z), '#9aa6ab')); }
  odd.push(tint(new CylinderGeometry(0.34, 0.34, 1.5, 24).rotateZ(Math.PI / 2).translate(4.6, 0.62, -9.4), '#c8371f'), tint(box(0.5, 0.4, 0.4, 4.4, 1.14, -9.4), '#20272a')); shiny.push(tint(new CylinderGeometry(0.16, 0.16, 0.34, 14).rotateX(1.57).translate(4.85, 1.12, -9.35), '#aab6ba')); // compressor
  for (const [x, z] of [[-1.35, -8.2], [1.4, 8.4], [-6.9, 8.9], [-1.15, 2.6]]) { odd.push(tint(new ConeGeometry(0.15, 0.58, 18, 1).translate(x, 0.31, z), '#e2571b'), tint(new CylinderGeometry(0.085, 0.11, 0.11, 18).translate(x, 0.33, z), '#eef2f2'), tint(box(0.4, 0.03, 0.4, x, 0.015, z), '#1a1d1e')); }
  odd.push(tint(new CylinderGeometry(0.09, 0.09, 0.5, 14).translate(-7.45, 1.2, 0.95), '#d11f1a'), tint(box(0.03, 0.8, 0.5, -7.66, 1.25, 0.95), '#e9eef0'));
  odd.push(pipe([[-7.4, 2.4, -0.6], [-7.1, 1.4, -0.7], [-7.0, 0.05, -0.2], [-6.5, 0.05, 1], [-6.9, 0.05, 1.7]], 0.03, '#e8b93a'), pipe([[1.0, 0.03, -3.1], [0.9, 0.03, -1.8], [-0.6, 0.03, -1.3], [-0.9, 0.03, 0.1]], 0.022, '#d8472a'), pipe([[0.4, 0.03, 3.4], [1.0, 0.03, 4.4], [0.4, 0.03, 5.2], [1.1, 0.03, 6]], 0.022, '#16191a'));
  for (const s of [-1, 1]) for (const y of [0.12, 1.06, 2]) odd.push(tint(box(0.05, 0.05, 3.4, -7.35 + s * 0.24, y, 6.9), '#2b3a40')); for (const z of [5.2, 8.6]) for (const s of [-1, 1]) odd.push(tint(box(0.06, 2.5, 0.06, -7.35 + s * 0.24, 1.25, z), '#2b3a40'));
  solid(merge(odd), matte); solid(merge(shiny), metal);
  const tyreGeo = new LatheGeometry([[0.2, -0.1], [0.3, -0.115], [0.345, -0.09], [0.35, 0], [0.345, 0.09], [0.3, 0.115], [0.2, 0.1], [0.19, 0], [0.2, -0.1]].map(([a, b]) => new Vector2(a, b)), 30); const rubber = new MeshStandardMaterial({ color: '#1d2122', roughness: 0.78 }); const o3 = new Object3D(); const tyres = new InstancedMesh(tyreGeo, rubber, 44); let n = 0; tyres.castShadow = tyres.receiveShadow = true;
  const put = (x, y, z, rx, ry, s = 1) => { o3.position.set(x, y, z); o3.rotation.set(rx, ry, 0); o3.scale.setScalar(s); o3.updateMatrix(); tyres.setMatrixAt(n++, o3.matrix); };
  for (const y of [0.49, 1.43, 2.37]) for (let i = 0; i < 12; i++) put(-7.35, y, 5.4 + i * 0.27, Math.PI / 2, 0, 0.97 + rnd() * 0.05); for (let i = 0; i < 4; i++) put(3.35 + rnd() * 0.05, 0.12 + i * 0.23, -9.45, 0, rnd()); for (let i = 0; i < 4; i++) put(6.9 + rnd() * 0.05, 0.12 + i * 0.23, 2.95, 0, rnd()); tyres.count = n;
  scene.add(tyres);

  /* ---- six bays ---- */
  const lampGeo = new LatheGeometry([[0.03, 0.34], [0.07, 0.3], [0.1, 0.2], [0.42, 0], [0.4, -0.01]].map(([a, b]) => new Vector2(a, b)), 28); const shade = new MeshStandardMaterial({ color: '#0c5f75', roughness: 0.35, metalness: 0.4, side: DoubleSide }); const haze = paint(32, 128, (g, w, h) => { const gr = g.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, 'rgba(255,255,255,.75)'); gr.addColorStop(0.5, 'rgba(255,255,255,.16)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = gr; g.fillRect(0, 0, w, h); });
  const pool = paint(128, 128, (g) => { const r = g.createRadialGradient(64, 64, 0, 64, 64, 64); r.addColorStop(0, 'rgba(255,255,255,.7)'); r.addColorStop(0.55, 'rgba(255,255,255,.22)'); r.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = r; g.fillRect(0, 0, 128, 128); });
  const stripes = paint(64, 256, (g) => { g.fillStyle = '#e8b93a'; g.fillRect(0, 0, 64, 256); g.fillStyle = '#15191a'; for (let y = -64; y < 256; y += 64) { g.beginPath(); g.moveTo(0, y + 64); g.lineTo(64, y); g.lineTo(64, y + 32); g.lineTo(0, y + 96); g.fill(); } }); const stripeMat = new MeshStandardMaterial({ map: stripes, roughness: 0.6 });
  const wheels = new InstancedMesh(wheelGeometry(), metal.clone(), 24); wheels.material.metalness = 0.35; wheels.material.roughness = 0.5; wheels.instanceMatrix.setUsage(DynamicDrawUsage); wheels.castShadow = true; wheels.frustumCulled = false; scene.add(wheels);
  const kinds = ['sedan', 'hatch', 'suv', 'suv', 'hatch', 'sedan']; const coat = new MeshPhysicalMaterial({ vertexColors: true, roughness: 0.3, metalness: 0.28, clearcoat: 1, clearcoatRoughness: 0.06, envMapIntensity: 2.6 }); const glow = { head: new MeshBasicMaterial({ color: '#f4fbff' }), tail: new MeshBasicMaterial({ color: '#ff2a1c' }), off: new MeshStandardMaterial({ color: '#cfdadd', roughness: 0.15, metalness: 0.2, envMapIntensity: 2 }) };
  const post = (() => { const p = []; const T = '#0b7f9e'; for (const s of [-1, 1]) { p.push(tint(box(0.3, 1.9, 0.07, 0, 0.95, s * 1.42), T), tint(box(0.07, 1.9, 0.2, -0.13, 0.95, s * 1.35), T), tint(box(0.07, 1.9, 0.2, 0.13, 0.95, s * 1.35), T), tint(box(0.36, 0.05, 0.3, 0, 1.92, s * 1.37), '#0a5468'), tint(box(0.74, 0.035, 0.52, 0, 0.018, s * 1.42), '#2b3a40')); for (const x of [-0.3, 0.3]) for (const z of [-0.18, 0.18]) p.push(tint(new CylinderGeometry(0.026, 0.026, 0.05, 6).translate(x, 0.055, s * 1.42 + z), '#aab6ba')); } p.push(tint(new RoundedBoxGeometry(0.2, 0.42, 0.18, 2, 0.02).translate(0.27, 1.45, 1.42), '#20272a'), tint(new CylinderGeometry(0.075, 0.075, 0.24, 14).translate(0.27, 1.12, 1.42), '#c8d0d3')); return merge(p); })();
  const arms = (() => { const p = []; for (const s of [-1, 1]) { p.push(tint(box(0.24, 0.5, 0.2, 0, 0.06, s * 1.28), '#e8b93a')); for (const x of [-1, 1]) { p.push(tint(box(1.02, 0.09, 0.13, 0, 0, 0).rotateY(x * s * 0.42).translate(x * 0.47, -0.05, s * 1.04), '#e8b93a'), tint(new CylinderGeometry(0.09, 0.09, 0.07, 16).translate(x * 0.94, 0.02, s * 0.84), '#1a1e20')); } } return merge(p); })();

  // the cord fades out above the lamp so it never crosses the words of the bay behind
  const cord = new CylinderGeometry(0.012, 0.012, 1.1, 6).translate(0, -1.45, 0); cord.setAttribute('color', new BufferAttribute(new Float32Array(Array.from({ length: cord.attributes.position.count }, (_, i) => [0.05, 0.28, 0.35, cord.attributes.position.getY(i) > -1.45 ? 0 : 1]).flat()), 4)); const cordMat = new MeshBasicMaterial({ vertexColors: true, transparent: true, depthWrite: false });
  const bays = BAYS.map(([x, z], i) => {
    const g = new Group(); g.position.set(x, 0, z); scene.add(g); const dir = x < 0 ? 1 : -1; // noses meet at the aisle
    solid(post, matte, g); for (const s of [-1, 1]) solid(new BoxGeometry(0.31, 0.7, 0.08).translate(0, 0.4, s * 1.425), stripeMat, g, false); const lift = new Group(); g.add(lift); solid(arms, matte, lift);
    const car = new Group(); car.rotation.y = dir > 0 ? 0 : Math.PI; lift.add(car); const k = KIND[kinds[i]]; solid(carShell(kinds[i], PAINT[i]), coat, car); solid(carTrim(kinds[i]), matte, car);
    const nose = k.body.at(-1); const tail = k.body[0]; const lit = i >= 4 || i === 2; for (const s of [-1, 1]) { solid(new SphereGeometry(1, 18, 12).scale(0.13, 0.06, 0.19).translate(nose[0] - 0.13, nose[3] + 0.03, s * (nose[1] + 0.03)), lit ? glow.head : glow.off, car, false); solid(new SphereGeometry(1, 16, 10).scale(0.07, 0.07, 0.19).translate(tail[0] + 0.07, tail[3] - 0.04, s * (tail[1] - 0.02)), glow.tail, car, false); if (lit) lamp(nose[0] + 0.02, nose[3] + 0.03, s * nose[1], 0.8, '#bfe6ff', car).material.opacity = 0.5; }
    const plates = new MeshBasicMaterial({ color: '#b9c0c0' }); for (const e of [0, 1]) { const q = solid(new PlaneGeometry(0.5, 0.115).rotateY(e ? Math.PI / 2 : -Math.PI / 2).translate(e ? nose[0] + 0.03 : tail[0] - 0.035, e ? nose[2] + 0.05 : tail[2] + 0.2, 0), plates, car, false); q.receiveShadow = false; }
    const words = document.createElement('canvas'); words.width = 1024; words.height = 300; const tex = new CanvasTexture(words); tex.colorSpace = SRGBColorSpace; tex.anisotropy = 8; const sign = new MeshStandardMaterial({ map: tex, transparent: true, roughness: 0.55, polygonOffset: true, polygonOffsetFactor: -2, emissive: '#ffffff', emissiveMap: tex, emissiveIntensity: 0.5, depthWrite: false }); solid(new PlaneGeometry(5.1, 1.494).rotateX(-Math.PI / 2).translate(0, 0.012, 2.1), sign, g, false);
    const hang = new Group(); hang.position.set(x, 5.5, z + 0.35); scene.add(hang); solid(lampGeo, shade, hang, false).position.y = -2.2; solid(cord, cordMat, hang, false).castShadow = false; solid(new SphereGeometry(0.16, 16, 10).translate(0, -2.16, 0), new MeshBasicMaterial({ color: '#fff4dc' }), hang, false);
    const beam = solid(new CylinderGeometry(0.38, 1.9, 3.1, 36, 1, true).translate(0, -3.75, 0), new MeshBasicMaterial({ map: haze, color: '#cfeaf2', transparent: true, opacity: 0.075, blending: AdditiveBlending, depthWrite: false, side: DoubleSide, fog: false }), hang, false); beam.receiveShadow = false; lamp(0, -2.2, 0, 1.5, '#ffe9c4', hang).material.opacity = 0.6;
    const spot = solid(new PlaneGeometry(8.4, 7.4).rotateX(-Math.PI / 2).translate(0, 0.006, 0.7), new MeshBasicMaterial({ map: pool, color: '#ffe6bd', transparent: true, blending: AdditiveBlending, depthWrite: false }), g, false); // light on the floor is painted: six real spot lights halve the frame rate
    const halo = solid(new PlaneGeometry(6.4, 5).rotateX(-Math.PI / 2).translate(0, 0.008, 0.5), new MeshBasicMaterial({ map: pool, color: TONE[i], transparent: true, opacity: 0, blending: AdditiveBlending, depthWrite: false }), g, false);
    const beacon = lamp(0, 2.03, 1.4, 0.55, '#ffab2e', g); solid(new CylinderGeometry(0.05, 0.06, 0.09, 12).translate(0, 1.99, 1.4), new MeshBasicMaterial({ color: '#ffb03a' }), g, false);
    const hit = new Mesh(new BoxGeometry(5.5, 2.4, 4.6).translate(0, 1.0, 0.7), new MeshBasicMaterial({ colorWrite: false, depthWrite: false })); hit.userData.i = i; g.add(hit);
    return { g, lift, car, plates, words, tex, sign, halo, beacon, spot, hang, hit, k, dir, x, z, has: false, base: 0.12, y: 0.12, on: 0, lean: 0, lv: 0, lz: 0, vz: 0, phase: i * 1.7 };
  });

  // what each stage looks like
  const prop = (i, list, mat = matte) => { const o = solid(merge(list), mat, bays[i].g); return o; };
  prop(0, [tint(box(0.07, 1.05, 0.07, 2.25, 0.52, 1.0), '#2b3a40'), tint(new CylinderGeometry(0.24, 0.27, 0.04, 20).translate(2.25, 0.02, 1.0), '#20272a')]); const tablet = solid(new RoundedBoxGeometry(0.5, 0.36, 0.035, 2, 0.015), new MeshBasicMaterial({ map: paint(256, 184, (g) => { g.fillStyle = '#e9f6fa'; g.fillRect(0, 0, 256, 184); g.fillStyle = '#036279'; g.fillRect(0, 0, 256, 34); g.fillStyle = '#7d98a3'; for (let y = 52; y < 150; y += 20) { g.fillRect(16, y, 90 + rnd() * 50, 7); g.fillRect(190, y, 48, 7); } g.fillStyle = '#e8b93a'; g.fillRect(150, 156, 90, 18); }) }), bays[0].g); tablet.position.set(2.25, 1.16, 1.02); tablet.rotation.x = -0.65;
  { const p = []; for (const [x, y, z, s] of [[-1.9, 0, 1.15, 0.6], [-1.3, 0, 1.2, 0.5], [-1.75, 0.46, 1.15, 0.45], [-2.3, 0, 1.2, 0.36]]) { p.push(tint(new RoundedBoxGeometry(s, s * 0.76, s * 0.8, 1, 0.01).translate(x, y + s * 0.38, z), pick(['#b78a52', '#c39a63', '#a97f49'])), tint(box(s * 1.004, 0.004, 0.06, x, y + s * 0.762, z), '#e7d6b2'), tint(box(0.13, 0.1, 0.004, x + 0.08, y + s * 0.4, z + s * 0.402), '#eef2f2')); } prop(1, p); }
  { const p = []; for (const x of [-2.2, 2.2]) p.push(tint(new CylinderGeometry(0.03, 0.03, 0.95, 10).translate(x, 0.48, 1.25), '#e2571b'), tint(new CylinderGeometry(0.17, 0.19, 0.05, 18).translate(x, 0.025, 1.25), '#20272a')); p.push(pipe([[-2.2, 0.9, 1.25], [0, 0.62, 1.3], [2.2, 0.9, 1.25]], 0.02, '#e8b93a')); prop(2, p); }
  const bonnet = new Group(); { const b = bays[3]; const c = b.k.cabin.at(-1); bonnet.position.set(c[0] + 0.02, c[1] - 0.0, 0); bonnet.rotation.z = 0.95; b.car.add(bonnet); solid(new RoundedBoxGeometry(0.98, 0.04, 1.42, 3, 0.02).translate(0.5, 0.02, 0), new MeshPhysicalMaterial({ color: PAINT[3], roughness: 0.3, metalness: 0.25, clearcoat: 1, clearcoatRoughness: 0.08 }), bonnet); solid(box(0.86, 0.01, 1.28, 0.5, -0.005, 0), new MeshStandardMaterial({ color: '#2a3134', roughness: 0.9 }), bonnet);
    const e = [tint(box(0.86, 0.05, 1.3, c[0] + 0.46, 0.99, 0), '#0a0c0d'), tint(new RoundedBoxGeometry(0.5, 0.14, 0.62, 2, 0.03).translate(c[0] + 0.46, 1.06, -0.05), '#2f383c'), tint(box(0.22, 0.13, 0.28, c[0] + 0.24, 1.05, 0.46), '#17191a'), tint(new CylinderGeometry(0.08, 0.08, 0.12, 14).translate(c[0] + 0.66, 1.06, 0.48), '#d8dee0'), tint(new CylinderGeometry(0.05, 0.05, 0.05, 12).translate(c[0] + 0.5, 1.15, 0.1), '#e8b93a'), pipe([[c[0] + 0.2, 1.08, -0.5], [c[0] + 0.5, 1.16, -0.42], [c[0] + 0.76, 1.07, -0.2]], 0.035, '#111415')]; solid(merge(e), matte, b.car); }
  { const p = [tint(new RoundedBoxGeometry(0.62, 0.85, 0.5, 2, 0.03).translate(2.2, 0.5, 1.05), '#c8371f'), tint(box(0.66, 0.05, 0.54, 2.2, 0.95, 1.05), '#20272a'), tint(new CylinderGeometry(0.11, 0.11, 0.75, 16).translate(1.72, 0.4, 1.12), '#d8b02e'), tint(new CylinderGeometry(0.03, 0.06, 0.12, 12).translate(1.72, 0.82, 1.12), '#aab6ba'), pipe([[1.95, 0.5, 1.2], [1.5, 0.04, 1.5], [0.3, 0.04, 1.62], [-0.8, 0.2, 1.3], [-1.05, 0.55, 1.02]], 0.02, '#16191a')]; prop(3, p); }
  { const p = [tint(box(0.6, 0.9, 0.44, -2.15, 0.45, 1.1), '#39444b'), tint(box(0.66, 0.05, 0.5, -2.15, 0.92, 1.1), '#20272a'), tint(new RoundedBoxGeometry(0.72, 0.5, 0.06, 2, 0.02).translate(-2.15, 1.28, 1.06), '#14181a'), pipe([[-1.85, 0.8, 1.1], [-1.2, 0.3, 1.35], [0.4, 0.04, 1.5], [1.2, 0.5, 1.0]], 0.018, '#16191a')]; prop(4, p); }
  const scan = document.createElement('canvas'); scan.width = 256; scan.height = 160; const sg = scan.getContext('2d'); const scanTex = new CanvasTexture(scan); scanTex.colorSpace = SRGBColorSpace; const screen = solid(new PlaneGeometry(0.66, 0.44).translate(-2.15, 1.28, 1.095), new MeshBasicMaterial({ map: scanTex }), bays[4].g, false); screen.receiveShadow = false;
  solid(new BoxGeometry(5.2, 0.02, 2.4).translate(0, 0.01, 0), new MeshStandardMaterial({ color: '#14506a', roughness: 0.95 }), bays[5].g, false);

  // grinding sparks at the car under repair
  const N = 150; const sp = new Float32Array(N * 3); const sv = Array.from({ length: N }, () => [0, 0, 0, 0]); const sGeo = new BufferGeometry(); sGeo.setAttribute('position', new BufferAttribute(sp, 3).setUsage(DynamicDrawUsage)); const sparks = new Points(sGeo, new PointsMaterial({ color: '#ffd08a', size: 0.055, transparent: true, blending: AdditiveBlending, depthWrite: false })); sparks.frustumCulled = false; bays[3].g.add(sparks); const weld = new PointLight('#bfe4ff', 0, 1.8, 1.8); weld.position.set(-1.1, 0.75, 1.15); bays[3].g.add(weld); const arc = lamp(-1.1, 0.62, 1.12, 1, '#cfeaff', bays[3].g);
  // slow wall fan
  const fan = new Group(); fan.position.set(5.2, 3.5, -10); scene.add(fan); { const p = []; for (let i = 0; i < 5; i++) p.push(tint(box(0.2, 0.62, 0.02, 0, 0.36, 0, 0, 0.35).rotateZ((i * Math.PI * 2) / 5), '#20303a')); solid(merge(p), metal, fan); } solid(mergeGeometries([new TorusGeometry(0.78, 0.05, 10, 44), new TorusGeometry(0.42, 0.012, 6, 40).translate(0, 0, 0.1), new TorusGeometry(0.6, 0.012, 6, 40).translate(0, 0, 0.1)]).translate(5.2, 3.5, -9.98), new MeshStandardMaterial({ color: '#8fa0a6', roughness: 0.4, metalness: 0.6 }), scene, false);

  const worn = Array.from({ length: 260 }, () => [rnd() * 1024, rnd() * 300, 1 + rnd() * rnd() * 9, rnd() * 3]);
  let data = [];
  const draw = () => {
    const most = Math.max(1, ...data.map((d) => d?.count || 0));
    bays.forEach((b, i) => {
      const d = data[i]; const c = d?.count; b.has = c > 0; b.car.visible = b.has; b.base = b.has ? 0.24 + 0.62 * (c / most) : 0.12; const g = b.words.getContext('2d'); g.clearRect(0, 0, 1024, 300); g.textBaseline = 'alphabetic'; g.fillStyle = '#f3f8fa';
      const num = c === undefined ? '' : String(c); g.font = `700 ${num.length > 3 ? 190 : 268}px ${FONT}`; const nw = num ? g.measureText(num).width : 0; g.font = `600 128px ${FONT}`; const tw = g.measureText(STAGES[i]).width; const gap = num ? 38 : 0; const s = Math.min(1, 984 / (nw + gap + tw)); const x0 = (1024 - (nw + gap + tw) * s) / 2;
      g.save(); g.translate(x0, 0); g.scale(s, 1); if (num) { g.fillStyle = TONE[i]; g.font = `700 ${num.length > 3 ? 190 : 268}px ${FONT}`; g.fillText(num, 0, 238); } g.fillStyle = '#f3f8fa'; g.font = `600 128px ${FONT}`; g.fillText(STAGES[i], nw + gap, 226); g.restore();
      g.globalCompositeOperation = 'destination-out'; for (const [x, y, r, a] of worn) { g.fillStyle = `rgba(0,0,0,${0.35 + (a % 1) * 0.5})`; g.beginPath(); g.ellipse(x, y, r * 1.6, r * 0.7, a, 0, 7); g.fill(); } g.globalCompositeOperation = 'source-over'; b.tex.needsUpdate = true;
      if (b.has && d.plate && d.plate !== b.text) { b.text = d.plate; b.plates.map?.dispose(); b.plates.map = plate(d.plate); b.plates.needsUpdate = true; }
    });
  };
  const letters = STAGES.join('') + '0123456789'; Promise.all([700, 600].map((w) => document.fonts?.load(`${w} 128px "Barlow Condensed"`, letters))).then(() => { draw(); redraw(); }, () => {});

  const m = new Object3D(); let tick = 0; let burst = 0; let old = 0;
  return {
    eye: [5.6, 27, 22.6], look: [0.1, 0, 1.45], fov: 28, aspect: 1.02, sway: 1.7, hot: bays.map((b) => b.hit),
    setData(v) { data = v || []; draw(); },
    update(t, dt, { open, live, mouse }) {
      const e = 1 - Math.pow(0.95, dt); const push = clamp((mouse.x - old) / dt, -0.08, 0.08); old = mouse.x; let w = 0;
      bays.forEach((b, i) => {
        const hot = open === i; b.on += ((hot ? 1 : 0) - b.on) * (1 - Math.pow(0.88, dt)); const cycle = Math.sin(t * 0.42 + b.phase); const goal = b.base + (b.has ? clamp(cycle * 1.7, -1, 1) * 0.13 : 0) + (b.has ? b.on * 0.42 : 0); const step = goal - b.y; b.y += clamp(step * e, -0.012 * dt, 0.02 * dt); b.lift.position.y = b.y;
        const moving = b.has && Math.abs(step) > 0.012; b.beacon.material.opacity = moving ? 0.35 + 0.65 * Math.max(0, Math.sin(t * 9 + i)) : 0.12;
        b.lv += (push * 1.6 + (live ? mouse.x * 0.05 : Math.sin(t * 0.8 + b.phase) * 0.035) - b.lean) * 0.02 * dt; b.lv *= Math.pow(0.985, dt); b.lean += b.lv * dt; b.vz += ((live ? mouse.y * 0.05 : Math.cos(t * 0.63 + b.phase) * 0.02) - b.lz) * 0.02 * dt; b.vz *= Math.pow(0.985, dt); b.lz += b.vz * dt; b.hang.rotation.set(b.lz, 0, clamp(b.lean, -0.3, 0.3)); // lamps swing when the mouse pulls them
        b.spot.material.opacity = 0.3 + b.on * 0.2; b.spot.position.x = Math.sin(b.lean) * 3; b.halo.material.opacity = b.on * 0.42; b.sign.emissiveIntensity = 0.5 + b.on * 0.75;
        for (const s of [1, -1]) for (const f of [1, -1]) { const r = b.k.r; m.position.set(b.x + b.dir * f * b.k.axle, b.y + r - Math.min(0.07, b.y * 0.12) - 0.005, b.z + s * 0.79); m.rotation.set(0, s > 0 ? 0 : Math.PI, 0); m.rotateZ(f * 0.4 + i); m.scale.setScalar(b.has ? r : 0.0001); if (i === 3 && f > 0 && s > 0 && b.has) { m.position.set(b.x - 2.35, 0.12, b.z + 1.35); m.rotation.set(-Math.PI / 2, 0, 0.4); } m.updateMatrix(); wheels.setMatrixAt(w++, m.matrix); } // the car under repair has one wheel off
      });
      wheels.instanceMatrix.needsUpdate = true; fan.rotation.z -= 0.05 * dt;
      const fix = bays[3]; const busy = fix.has && (Math.sin(t * 1.1) > -0.25 || fix.on > 0.5); const flick = busy ? 0.45 + 0.55 * Math.abs(Math.sin(t * 61) * Math.sin(t * 37.7)) : 0; const ay = fix.y + 0.42; weld.intensity = flick * 34; weld.position.y = ay + 0.2; arc.position.y = ay; arc.material.opacity = flick; arc.scale.setScalar(0.5 + flick * 0.9); burst = busy ? burst + dt * 2.4 : 0;
      for (let i = 0; i < N; i++) { const v = sv[i]; v[3] -= 0.02 * dt; if (v[3] <= 0) { if (burst >= 1) { burst -= 1; const a = Math.random() * 6.28; const q = 0.02 + Math.random() * 0.045; v[0] = -0.012 - Math.abs(Math.cos(a)) * q; v[1] = 0.01 + Math.random() * 0.05; v[2] = Math.sin(a) * q * 0.35; v[3] = 0.5 + Math.random() * 0.6; sp[i * 3] = -1.1; sp[i * 3 + 1] = ay; sp[i * 3 + 2] = 1.1; } else sp[i * 3 + 1] = -9; } else { v[1] -= 0.0026 * dt; for (let k = 0; k < 3; k++) sp[i * 3 + k] += v[k] * dt; if (sp[i * 3 + 1] < 0.02 && sp[i * 3 + 1] > -1) { sp[i * 3 + 1] = 0.02; v[1] *= -0.35; } } }
      sGeo.attributes.position.needsUpdate = true;
      if ((tick = (tick + 1) % 6) === 0) { sg.fillStyle = '#04231c'; sg.fillRect(0, 0, 256, 160); sg.strokeStyle = 'rgba(80,240,180,.18)'; sg.lineWidth = 1; for (let i = 0; i < 9; i++) { sg.beginPath(); sg.moveTo(i * 32, 0); sg.lineTo(i * 32, 160); sg.moveTo(0, i * 20); sg.lineTo(256, i * 20); sg.stroke(); } sg.strokeStyle = '#6dffc4'; sg.lineWidth = 4; sg.beginPath(); for (let x = 0; x <= 256; x += 4) { const q = (x / 256) * 9 - t * 3; const y = 84 - Math.sin(q) * 20 - Math.exp(-(((q % 6.28) + 3) ** 2) * 6) * 46; if (x) sg.lineTo(x, y); else sg.moveTo(x, y); } sg.stroke(); scanTex.needsUpdate = true; }
      if (tick % 3 === 0) redraw();
    },
  };
}
