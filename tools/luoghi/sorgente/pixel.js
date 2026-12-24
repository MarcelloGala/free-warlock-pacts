// Pixel fatti dal codice: rumore, tavolozze, trame. Usati da tutti i luoghi.
import * as THREE from './three.module.min.js';
const T = 32;
const hash = (x, y) => { let n = Math.imul(x, 374761393) + Math.imul(y, 668265263) | 0; n = Math.imul(n ^ n >>> 13, 1274126177); return ((n ^ n >>> 16) >>> 0) / 4294967296; };
const vn = (x, y) => { const a = Math.floor(x), b = Math.floor(y), f = x - a, g = y - b, u = f * f * (3 - 2 * f), v = g * g * (3 - 2 * g); return (hash(a, b) * (1 - u) + hash(a + 1, b) * u) * (1 - v) + (hash(a, b + 1) * (1 - u) + hash(a + 1, b + 1) * u) * v; };
const rgb = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
const PIETRA = ['#211d2b', '#322c3d', '#484050', '#5f5562', '#7a6d74'].map(rgb), MURO = ['#1c1a28', '#2b2838', '#3f3a4b', '#575061', '#706776'].map(rgb);
const LEGNO = ['#2c1c14', '#472d1d', '#5f4028', '#795538'].map(rgb);
const scegli = (p, k) => p[Math.max(0, Math.min(p.length - 1, Math.floor(k * p.length)))];
function tela(w, h, fn) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d'), d = g.createImageData(w, h);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const p = fn(x, y), i = (y * w + x) * 4; d.data[i] = p[0]; d.data[i + 1] = p[1]; d.data[i + 2] = p[2]; d.data[i + 3] = p[3] ?? 255; }
  g.putImageData(d, 0, 0); return c;
}
function trama(c, ripeti) { const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.magFilter = THREE.NearestFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.anisotropy = 8; if (ripeti) t.wrapS = t.wrapT = THREE.RepeatWrapping; return t; }
function pavimento(w, h) {
  return tela(w * T, h * T, (x, y) => {
    const r = Math.floor(y / 32), o = (r % 2) * 20, b = Math.floor((x + o) / 40), fx = (x + o) % 40, fy = y % 32;
    let k = .38 + hash(b, r) * .26 + hash(x >> 1, y >> 1) * .13 + (vn(x / 30, y / 30) - .5) * .35;
    if (fx < 1 || fy < 1) k += .12; if (fx > 38 || fy > 30) k = .06;
    if (hash(b + 9, r) > .8 && Math.abs(fx - 20 - Math.sin(fy / 3) * 4) < 1) k = .08;
    if (vn(x / 13 + 40, y / 13) > .76) return [44, 58 + hash(x, y) * 18, 48];
    return scegli(PIETRA, k);
  });
}
const mattoni = () => tela(64, 64, (x, y) => { const r = y >> 3, o = (r & 1) * 8, b = Math.floor((x + o) / 16), fx = (x + o) % 16, fy = y & 7; let k = .42 + hash(b % 4, r) * .3 + hash(x >> 1, y >> 1) * .12; if (!fy) k += .18; if (fy === 7 || fx === 15) k = .07; return scegli(MURO, k); });
/** La parete di una buca nella terra: strati e radici in alto, poi sempre più buio. Va stesa una volta sola in altezza. */
const PARETE = ['#120c0b', '#241812', '#3a281b', '#523a27', '#6a4d34'].map(rgb);
const buca = () => tela(128, 128, (x, y) => {
  const giu = y / 128, radice = giu < .2 && Math.abs((x + Math.sin(y / 3) * 2) % 21 - 9) < 1;
  const k = radice ? .95 : .62 + (vn(x / 11, y / 3) - .5) * .5 + hash(x >> 1, y >> 1) * .18, luce = Math.max(0, 1 - giu * 2.3);
  return scegli(PARETE, k).map(c => c * luce * luce);
});
const legno = () => tela(32, 32, (x, y) => { let k = .45 + hash(0, y >> 3) * .2 + vn(x / 9, y * 1.3) * .35; if (y % 8 === 7) k = 0; return scegli(LEGNO, k); });
// ragnatela: raggi e anelli su fondo trasparente
function ragnatela(n = 96, buchi = .12) {
  const c = document.createElement('canvas'); c.width = c.height = n; const g = c.getContext('2d'), m = n / 2; g.strokeStyle = 'rgba(214,204,240,.85)'; g.lineWidth = 1;
  const K = 11; for (let i = 0; i < K; i++) { const a = i / K * 6.283; g.beginPath(); g.moveTo(m, m); g.lineTo(m + Math.cos(a) * m * .97, m + Math.sin(a) * m * .97); g.stroke(); }
  for (let q = 1; q < 8; q++) for (let i = 0; i < K; i++) { if (hash(q, i) < buchi) continue; const a = i / K * 6.283, b = (i + 1) / K * 6.283, r = q / 8 * m, e = (a + b) / 2; g.beginPath(); g.moveTo(m + Math.cos(a) * r, m + Math.sin(a) * r); g.quadraticCurveTo(m + Math.cos(e) * r * .86, m + Math.sin(e) * r * .86, m + Math.cos(b) * r, m + Math.sin(b) * r); g.stroke(); }
  return c;
}
function alone() { const c = document.createElement('canvas'); c.width = c.height = 64; const g = c.getContext('2d'), q = g.createRadialGradient(32, 32, 0, 32, 32, 32); q.addColorStop(0, '#fff'); q.addColorStop(.3, 'rgba(255,255,255,.35)'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.fillRect(0, 0, 64, 64); return new THREE.CanvasTexture(c); }
export { T, hash, vn, rgb, PIETRA, MURO, LEGNO, scegli, tela, trama, pavimento, mattoni, legno, buca, ragnatela, alone };
