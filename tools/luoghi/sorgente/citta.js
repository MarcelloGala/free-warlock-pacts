// Gormash: terreno, edifici, alberi, luci secondo l'ora, sprite in piedi, fili, passaggi finali.
// Stessa ricetta della cripta (prova-combattimento/scena.js): mondo 3D a texel grossi, personaggi in pixel art.
import * as THREE from './three.module.min.js';
import { INTERNI, COLORI } from './interni.js';
const T = 32;
export const X0 = -23, X1 = 23, Z0 = -17, Z1 = 14;
const W = X1 - X0, D = Z1 - Z0;

// ---------- forma del paese
const ruscelloX = z => 11 + Math.sin(z * .33) * .5;
const nelRuscello = (x, z) => Math.abs(x - ruscelloX(z)) < 1.2;
const PONTE = { x0: 9, x1: 13, z: 1.5, l: .85 };
const SCALE = [{ x: 1.5, l: 1.5 }, { x: -9.2, l: 1 }]; // salgono alla terrazza
export function altezza(x, z) {
  for (const s of SCALE) if (Math.abs(x - s.x) < s.l && z > -6.05 && z < -4) return Math.min(1.5, Math.max(0, Math.ceil((-4 - z) / .5) * .375));
  let h = z < -12.4 + Math.sin(x * .5) * .8 ? 3.2 : z < -6 - Math.max(0, Math.abs(x + 4) - 10) * .25 ? 1.5 : 0;
  if (nelRuscello(x, z)) h -= h > 0 ? .4 : .75;
  return h;
}
const sulPonte = (x, z) => x > PONTE.x0 && x < PONTE.x1 && Math.abs(z - PONTE.z) < PONTE.l;
export const quota = (x, z) => sulPonte(x, z) ? .12 + Math.sin((x - PONTE.x0) / (PONTE.x1 - PONTE.x0) * Math.PI) * .2 : altezza(x, z);

// I luoghi. porta = dove si ferma chi entra; cima = dove arriva il filo; cam = da dove si guarda la scena.
export const LUOGHI = {
  locanda:   { nome: 'Locanda',      porta: [-5.2, 1],     cima: 5.4, targa: 4.2, cam: [0, 4.6, 9.5] },
  fabbro:    { nome: 'Fabbro',       porta: [-13, .7],     cima: 4.2, targa: 3.2, cam: [2.2, 4, 7.6] },
  erborista: { nome: 'Erborista',    porta: [-12, -6.9],   cima: 5.8, targa: 4.7, cam: [2.6, 7.6, 8.6] },
  capo:      { nome: 'Casa del capo',porta: [1.5, -6.8],   cima: 7, targa: 5.4,   cam: [0, 5.6, 11] },
  bacheca:   { nome: 'Bacheca',      porta: [4.3, -.5],    cima: 2.6, targa: 2.9, cam: [-1, 4, 8.6] },
  mulino:    { nome: 'Mulino',       porta: [7.2, -.2],    cima: 7, targa: 5.6,   cam: [0, 5, 11] },
  santuario: { nome: 'Santuario',    porta: [15.8, -2.6],  cima: 4, targa: 3.8,   cam: [-1, 4.6, 9.5] },
  ortolana:  { nome: 'Ortolana',     porta: [-12.7, 8],    cima: 4, targa: 3,     cam: [0, 4.6, 8.6] }
};
export const FUOCO = [-3.2, 3.6]; // il braciere davanti alla locanda, dove ci si ritrova la sera
const BLOCCHI = [[-8.4, -5, -2, -.4], [-15.6, -4.2, -10.6, -.5], [-14.3, -11.6, -9.6, -8], [-2.6, -12, 5.6, -8.1], [3.5, -2, 5.1, -1.3], [5.2, -5, 9.2, -1.3], [13.8, -6.6, 17.8, -4.2], [-3.9, 3, -2.5, 4.2], [.6, 1.1, 1.9, 2.4], [-15, 4.4, -11.2, 7.4]];
export function libero(x, z, m = .25) {
  if (x < -16.2 || x > 18.2 || z < -11.6 || z > 9.2) return false;
  if (sulPonte(x, z)) return true;
  if (Math.abs(x - ruscelloX(z)) < 1.45) return false;
  for (const [a, b, c, d] of BLOCCHI) if (x > a - m && x < c + m && z > b - m && z < d + m) return false;
  const h = altezza(x, z); for (const [a, b] of [[.3, 0], [-.3, 0], [0, .3], [0, -.3]]) if (Math.abs(altezza(x + a, z + b) - h) > .45) return false;
  return true;
}
// ---------- la sala della locanda: una stanza a parte, aperta davanti come un palcoscenico
export const PUNTI = { // dove ci si ferma dentro, e dove sta il cartellino
  oste:      { nome: 'Oste',      porta: [-4, -1.1],  targa: [-3.4, 2.75, -2.7] },
  mercante:  { nome: 'Mercante',  porta: [-1.5, 2.3], targa: [-3.1, 1.9, 1.5] },
  viandante: { nome: 'Viandante', porta: [2.6, 2.5],  targa: [4, 1.9, 2.1] },
  camino:    { nome: 'Camino',    porta: [1.6, -2.3], targa: [1.6, 2.9, -3.4] },
  scale:     { nome: 'Stanze',    porta: [5.2, .9],   targa: [5.4, 2.4, -1.6] },
  esci:      { nome: 'Esci',      porta: [0, 3.5],    targa: [2.3, .2, 3.3] }
};
const MOBILI = [[-6.4, -2.4, -2.2, -1.6], [.2, -4, 3, -3], [-3.1, 1, -1.7, 2.2], [3, .9, 4.4, 2.1], [.9, -1.3, 2.3, -.1], [4.4, -4, 6.4, .3], [-6.4, .3, -5.4, 1.5], [-3.8, 1.2, -3.1, 1.9], [4.4, 1.5, 4.9, 2.3]];
export const liberoSala = (x, z, m = .2) => x > -6.1 && x < 6.1 && z > -3.6 && z < 3.8 && !MOBILI.some(([a, b, c, d]) => x > a - m && x < c + m && z > b - m && z < d + m);
const SENTIERI = [[1, 14, 1, 1], [1, 1, 1.5, -7], [1, 1, -5.2, .6], [-5.2, .8, -13, .9], [-9.2, 1, -9.2, -6.8], [-9.2, -7, -12, -7], [-9.2, -7.1, 1.5, -7], [1, .6, 7.2, -.2], [1, 1.5, 15.6, 1.5], [15.6, 1.5, 15.8, -3.4], [-3.2, 3.4, 1, 3], [-13, 1, -17, 2.6]];
const daSentiero = (x, z) => { let m = Math.hypot(x - 1.1, (z - .9) * 1.15) - 3.4; for (const [a, b, c, d] of SENTIERI) { const u = c - a, v = d - b, k = Math.max(0, Math.min(1, ((x - a) * u + (z - b) * v) / (u * u + v * v))); m = Math.min(m, Math.hypot(x - a - u * k, z - b - v * k) - .75); } return m; };

// il vialetto dell'ortolana: solo dipinto, così gli alberi del bosco restano dove sono
const VIALETTO = [[-12.7, 7.9, -5, 8.5], [-5, 8.5, 1, 8.1]];
const daStrada = (x, z) => { let m = daSentiero(x, z); for (const [a, b, c, d] of VIALETTO) { const u = c - a, v = d - b, k = Math.max(0, Math.min(1, ((x - a) * u + (z - b) * v) / (u * u + v * v))); m = Math.min(m, Math.hypot(x - a - u * k, z - b - v * k) - .55); } return m; };

// ---------- pixel fatti dal codice
const hash = (x, y) => { let n = Math.imul(x, 374761393) + Math.imul(y, 668265263) | 0; n = Math.imul(n ^ n >>> 13, 1274126177); return ((n ^ n >>> 16) >>> 0) / 4294967296; };
const vn = (x, y) => { const a = Math.floor(x), b = Math.floor(y), f = x - a, g = y - b, u = f * f * (3 - 2 * f), v = g * g * (3 - 2 * g); return (hash(a, b) * (1 - u) + hash(a + 1, b) * u) * (1 - v) + (hash(a, b + 1) * (1 - u) + hash(a + 1, b + 1) * u) * v; };
const caso = s => () => { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
const tav = (...h) => h.map(c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16)));
const scegli = (p, k) => p[Math.max(0, Math.min(p.length - 1, Math.floor(k * p.length)))];
const ERBA = tav('#34521f', '#40642a', '#4d7631', '#5b8839', '#6f9c45'), STRADA = tav('#5e4229', '#75553a', '#8a694a', '#a17f5b', '#b8976e'), CIOT = tav('#4a443f', '#665d54', '#80756a', '#9a8f80', '#b3a893');
const ROCCIA = tav('#2c2830', '#3d3840', '#544c50', '#6d625f', '#8a7b70'), PIETRA = tav('#35313a', '#4b454d', '#645c61', '#7f7573', '#9c9088'), LEGNO = tav('#2f1d14', '#4a2f1e', '#66452b', '#836039');
const INTON = tav('#7d6446', '#957a57', '#ab906a', '#bfa67f', '#cdb791'), PAGLIA = tav('#54391f', '#7a5730', '#a07a42', '#c09a57', '#d9b873'), MUSCHIO = tav('#2f4526', '#456234', '#5e7d42', '#7a9850', '#94ad62'), SCURO = tav('#2b2230', '#40313f', '#59434a', '#735854', '#8c6e60');
function tela(w, h, fn) { const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d'), d = g.createImageData(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const p = fn(x, y), i = (y * w + x) * 4; d.data[i] = p[0]; d.data[i + 1] = p[1]; d.data[i + 2] = p[2]; d.data[i + 3] = p[3] ?? 255; } g.putImageData(d, 0, 0); return c; }
function trama(c, rip) { const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.magFilter = THREE.NearestFilter; t.minFilter = THREE.LinearMipmapLinearFilter; t.anisotropy = 8; if (rip) t.wrapS = t.wrapT = THREE.RepeatWrapping; return t; }
function suolo() {
  return tela(W * T, D * T, (px, py) => {
    const x = X0 + px / T, z = Z0 + py / T; let n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22;
    const d = daStrada(x, z) + (vn(px / 9, py / 9) - .5) * .55;
    if (d < 0) {
      const p = Math.hypot(x - 1.1, (z - .9) * 1.15) + (vn(px / 14, py / 14) - .5) * .9;
      if (p < 3.2 || SCALE.some(s => Math.abs(x - s.x) < s.l && z > -6 && z < -4)) { const r = Math.floor(py / 10), o = (r & 1) * 7, b = Math.floor((px + o) / 14), fx = (px + o) % 14, fy = py % 10; if (fx < 1 || fy < 1) return CIOT[0]; return scegli(CIOT, .3 + hash(b, r) * .5 + (fy < 3 ? .12 : 0) + hash(px >> 1, py >> 1) * .1); }
      let k = vn(px / 17, py / 11) * .55 + hash(px, py) * .25 + hash(px >> 2, py >> 1) * .25; if (d > -.09) k -= .35; if (hash(px >> 2, (py >> 2) + 77) > .955) k = .98; return scegli(STRADA, k);
    }
    if (d < .07) n -= .3;
    // orto accanto alla capanna
    if (x > -10.4 && x < -6.6 && z > 4.4 && z < 7.4) { const f = (py % 20); return scegli(STRADA, (f < 9 ? .42 : .12) + hash(px >> 1, py >> 1) * .2); }
    const r = hash(px >> 3, (py >> 3) + 500); if (r > .72) { const lx = px & 7, ly = py & 7; if ((lx === 2 && ly > 2 && ly < 6) || (lx === 4 && ly > 1 && ly < 6) || (lx === 5 && ly === 4)) n += .28; if (ly === 6 && lx > 1 && lx < 6) n -= .2; }
    if (hash(px, py + 999) > .9985) return tav('#e8d9a0', '#d98f9a', '#cfd4ee')[px % 3];
    return scegli(ERBA, n);
  });
}
const scarpata = () => tela(128, 96, (x, y) => { const fr = 5 + Math.floor(vn(x / 4, 3) * 7 + hash(x >> 1, 2) * 4); if (y < fr) return scegli(ERBA, (4.4 - y / 2.6) / 5); const w = y + vn(x / 14, y / 20) * 9, r = Math.floor(w / 13), q = x + (r % 2) * 11 + vn(r * 3, x / 9) * 4, b = Math.floor(q / 22), fy = (w % 13) / 13, fx = (q % 22) / 22; let k = .35 + hash(b, r) * .3 + (.5 - fy) * .35 + hash(x >> 1, y >> 1) * .14; if (fy > .88 || fx < .05) k = .05; if (y < fr + 3) k -= .25; if (vn(x / 9, y / 9 + 40) > .72 && hash(x, y) > .3) return scegli(ERBA, k * .6); return scegli(ROCCIA, k); });
const mattoni = p => tela(64, 64, (x, y) => { const r = y >> 3, o = (r & 1) * 8, b = Math.floor((x + o) / 16), fx = (x + o) % 16, fy = y & 7; let k = .42 + hash(b % 4, r) * .3 + hash(x >> 1, y >> 1) * .12; if (!fy) k += .18; if (fy === 7 || fx === 15) k = .07; return scegli(p, k); });
const assi = () => tela(32, 32, (x, y) => { let k = .45 + hash(0, y >> 3) * .2 + vn(x / 9, y * 1.3) * .35; if (y % 8 === 7) k = 0; return scegli(LEGNO, k); });
const intonaco = () => tela(64, 64, (x, y) => { let k = .35 + vn(x / 11, y / 9) * .4 + hash(x >> 1, y >> 1) * .18; if (vn(x / 7 + 20, y / 6) > .82) k -= .3; return scegli(INTON, k); });
const tetto = p => tela(64, 64, (x, y) => { const r = Math.floor((y + hash(x >> 1, 5) * 5) / 11), fy = ((y + hash(x >> 1, 5) * 5) % 11) / 11; let k = .72 - fy * .5 + hash(x, r * 7) * .28 + (hash(x >> 1, y >> 2) - .5) * .2; if (fy > .86) k = .04; return scegli(p, k); });

export async function creaCitta(canvas, avanzamento = () => { }) {
  const R = new THREE.WebGLRenderer({ canvas, antialias: false, powerPreference: 'high-performance' });
  R.shadowMap.enabled = true; R.shadowMap.type = THREE.PCFSoftShadowMap; R.outputColorSpace = THREE.LinearSRGBColorSpace;
  const sc = new THREE.Scene(), cam = new THREE.PerspectiveCamera(32, 16 / 9, 2, 90); sc.background = new THREE.Color(); sc.fog = new THREE.FogExp2(0xffffff, .01);
  const L = (map, o = {}) => new THREE.MeshLambertMaterial({ map, side: 2, ...o });
  const mat = { suolo: L(trama(suolo())), scarpata: L(trama(scarpata(), true)), pietra: L(trama(mattoni(PIETRA), true)), scura: L(trama(mattoni(SCURO), true)), legno: L(trama(assi(), true)), intonaco: L(trama(intonaco(), true)), paglia: L(trama(tetto(PAGLIA), true)), muschio: L(trama(tetto(MUSCHIO), true)), rosso: L(trama(tetto(tav('#4a1a1a', '#6a2521', '#8a332a', '#a64736', '#bd6147')), true)),
    zanna: new THREE.MeshLambertMaterial({ color: 0xe9dcc0 }), ferro: new THREE.MeshLambertMaterial({ color: 0x5a5866 }), nero: new THREE.MeshBasicMaterial({ color: 0x0a0608 }), vetro: new THREE.MeshBasicMaterial({ color: 0x20263a }), brace: new THREE.MeshBasicMaterial({ color: 0xff7a30 }), foglio: new THREE.MeshLambertMaterial({ color: 0xe8dcb8 }), verde: new THREE.MeshLambertMaterial({ color: 0x5d8a3c }) };
  mat.brace.color.setRGB(3.2, 1.1, .3);

  // ---------- costruttore: ogni pezzo finisce in una sola mesh per materiale
  const pezzi = {}, M = new THREE.Matrix4(), Q = new THREE.Quaternion(), E = new THREE.Euler();
  function metti(m, g, x, y, z, rx = 0, ry = 0, rz = 0, uv = null) {
    g = g.index ? g.toNonIndexed() : g; const p = g.attributes.position, n = g.attributes.normal, u = g.attributes.uv;
    if (uv) for (let i = 0; i < p.count; i++) { const ax = Math.abs(n.getX(i)) > .6, ay = Math.abs(n.getY(i)) > .6; u.setXY(i, (ax ? p.getZ(i) + z : p.getX(i) + x) / uv, (ay ? p.getZ(i) + z : p.getY(i) + y) / uv); }
    g.applyMatrix4(M.compose(new THREE.Vector3(x, y, z), Q.setFromEuler(E.set(rx, ry, rz)), new THREE.Vector3(1, 1, 1)));
    const q = pezzi[m] ??= { p: [], n: [], u: [] }; for (const [k, a] of [['p', g.attributes.position], ['n', g.attributes.normal], ['u', g.attributes.uv]]) for (const v of a.array) q[k].push(v);
  }
  const cassa = (m, x, y, z, w, h, d, r = [0, 0, 0]) => metti(m, new THREE.BoxGeometry(w, h, d), x, y, z, ...r, m === 'legno' ? 1 : 2);
  const tondo = (m, x, y, z, r0, r1, h, s = 10, r = [0, 0, 0]) => metti(m, new THREE.CylinderGeometry(r1, r0, h, s), x, y, z, ...r, 2);
  const triangolo = (m, a, b, c) => { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute([...a, ...b, ...c], 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute([...a, ...b, ...c].flatMap((v, i, t) => i % 3 ? [] : [t[i] / 2 + t[i + 2] / 2, t[i + 1] / 2]), 2)); g.computeVertexNormals(); metti(m, g, 0, 0, 0); };
  const zanna = (x, y, z, l, v) => { for (let i = 0; i < 5; i++) { const a = i / 5, r = .15 * (1 - a) + .03; tondo('zanna', x + v * Math.sin(a * 1.5) * l * .5, y + a * l, z, r, r * .75, l / 4.4, 6, [0, 0, -v * (.75 - a * .7)]); } };
  const finestra = (x, y, z, w = .7, h = .75) => { cassa('vetro', x, y, z + .03, w, h, .06); cassa('legno', x, y, z + .07, .07, h, .06); cassa('legno', x, y, z + .07, w, .07, .06); for (const s of [-1, 1]) cassa('legno', x + s * (w / 2 + .05), y, z + .05, .1, h + .2, .12); cassa('legno', x, y - h / 2 - .05, z + .09, w + .3, .1, .2); cassa('legno', x, y + h / 2 + .05, z + .05, w + .2, .1, .12); };
  const porta = (x, y, z, w = 1, h = 1.75) => { cassa('nero', x, y + h / 2, z + .02, w, h, .05); cassa('legno', x - w * .02, y + h / 2, z + .05, w * .86, h * .94, .05); for (const s of [-1, 1]) cassa('legno', x + s * (w / 2 + .08), y + h / 2, z + .08, .17, h + .1, .2); cassa('legno', x, y + h + .08, z + .08, w + .5, .2, .24); cassa('pietra', x, y + .06, z + .35, w + .5, .14, .7); cassa('ferro', x + w * .28, y + h * .48, z + .1, .09, .09, .06); };
  // casa col tetto a due falde, colmo da sinistra a destra: la falda davanti si vede bene dall'alto
  function casa({ x, z, w, d, h, r, y = 0, muro = 'intonaco', copri = 'paglia', base = .5, zanne = 1, sp = .55 }) {
    cassa('pietra', x, y + base / 2 - .2, z, w + .16, base + .4, d + .16); cassa(muro, x, y + base + (h - base) / 2, z, w, h - base, d);
    const F = z + d / 2; for (const s of [-1, 1]) for (const f of [-1, 1]) cassa('legno', x + s * w / 2, y + h / 2, z + f * d / 2, .24, h, .24);
    cassa('legno', x, y + h - .1, F, w, .2, .16); if (w > 4.5) for (const q of [-1, 1]) cassa('legno', x + q * w / 6, y + h / 2 + .2, F, .16, h - .5, .1);
    const a = Math.atan2(r, d / 2), l = Math.hypot(r, d / 2) + sp; for (const s of [-1, 1]) cassa(copri, x, y + h + r - Math.sin(a) * l / 2 + .12, z + s * Math.cos(a) * l / 2, w + sp * 2, .26, l + .1, [s * a, 0, 0]);
    for (const s of [-1, 1]) { const X = x + s * (w / 2 - .02); triangolo(muro, [X, y + h, z - d / 2], [X, y + h, z + d / 2], [X, y + h + r, z]); for (const f of [-1, 1]) cassa('legno', x + s * (w / 2 + sp), y + h + r - Math.sin(a) * l / 2 + .16, z + f * Math.cos(a) * l / 2, .16, .3, l + .2, [f * a, 0, 0]); if (zanne) zanna(x + s * (w / 2 + sp - .1), y + h + r + .1, z, 1.1 * zanne, s); }
    cassa('legno', x, y + h + r + .2, z, w + sp * 2, .16, .3);
  }
  const camini = []; const camino = (x, y, z, h = 1.6) => { cassa('pietra', x, y, z, .7, h, .7); cassa('scura', x, y + h / 2, z, .85, .16, .85); camini.push([x, y + h / 2 + .1, z]); };
  const botte = (x, z, y = 0, s = 1) => { tondo('legno', x, y + .4 * s, z, .3 * s, .3 * s, .8 * s, 9); for (const q of [.2, .6]) tondo('ferro', x, y + q * s, z, .33 * s, .33 * s, .06, 9); };
  const cesta = (x, z, y = 0, s = .6, r = 0) => { cassa('legno', x, y + s / 2, z, s, s, s, [0, r, 0]); cassa('legno', x, y + s, z, s * 1.1, .07, s * 1.1, [0, r, 0]); };
  const stendardi = [], fuochi = [];

  // la locanda: due piani, la più grande della piazza
  casa({ x: -5.2, z: -2.7, w: 6.2, d: 4.2, h: 3.5, r: 1.8 }); porta(-5.2, 0, -.6, 1.2, 1.8); for (const x of [-7.3, -3.1]) finestra(x, 1.3, -.6, .95); for (const x of [-7.3, -5.2, -3.1]) finestra(x, 2.7, -.6, .7, .6); camino(-7.2, 5.2, -3.4, 1.8);
  cassa('legno', -4, 2.15, -.1, .1, .1, 1.1); cassa('legno', -4, 1.75, .3, .08, .6, .7); botte(-8, -.05); botte(-7.4, .05, 0, .85); botte(-2.4, 0); cesta(-2, .65, 0, .5, .5);
  // il fabbro: tettoia aperta e forgia accesa
  casa({ x: -14.1, z: -2.6, w: 3, d: 3.2, h: 2.4, r: 1.5, muro: 'scura', copri: 'rosso' }); finestra(-14.1, 1.4, -1, .8); camino(-14.9, 3.9, -3.2, 1.8);
  for (const x of [-12.4, -10.5]) cassa('legno', x, 1.1, -.7, .2, 2.2, .2); cassa('rosso', -11.5, 2.45, -2.1, 2.7, .2, 3.4, [.16, 0, 0]); cassa('scura', -11.6, .5, -3, 1.7, 1, 1.3); cassa('brace', -11.6, 1.02, -2.8, 1.1, .1, .8); cassa('scura', -11.6, 1.9, -3.4, 1.4, 1.2, .6); cassa('legno', -11.3, .3, -1.1, .5, .6, .5); cassa('ferro', -11.3, .72, -1.1, .85, .24, .34); cassa('ferro', -10.8, .76, -1.1, .3, .14, .2); for (let i = 0; i < 3; i++) { cassa('ferro', -15.2 + i * .35, .7, -.85, .08, 1.1, .05, [.15, 0, 0]); cassa('legno', -15.2 + i * .35, 1.2, -.92, .3, .07, .08); }
  // l'erborista: tetto di muschio, erbe appese, sulla terrazza
  casa({ x: -12, z: -9.8, w: 4.2, d: 3.3, h: 2.2, r: 1.9, y: 1.5, copri: 'muschio', zanne: .7 }); porta(-12, 1.5, -8.15, .95, 1.6); for (const x of [-13.4, -10.6]) finestra(x, 2.8, -8.15, .65); camino(-10.6, 5.2, -10.4, 1.4); for (let i = 0; i < 7; i++) if (i !== 3) cassa('verde', -13.8 + i * .6, 3.35, -7.8, .16, .4 + hash(i, 3) * .25, .12); cassa('legno', -12, 3.6, -7.8, 4, .06, .06); for (const x of [-13.7, -13.1, -10.4]) { tondo('scura', x, 1.68, -7.5, .2, .27, .36, 8); cassa('verde', x, 1.95, -7.5, .35, .3, .35, [0, .7, 0]); }
  // la casa del capo, che è anche il municipio: lunga, zanne enormi, stendardi rossi
  casa({ x: 1.5, z: -10.1, w: 7.8, d: 3.8, h: 2.9, r: 2.3, y: 1.5, muro: 'scura', copri: 'rosso', zanne: 1.9, sp: .7 }); porta(1.5, 1.5, -8.2, 1.7, 2.1); for (const x of [-1.6, 4.6]) finestra(x, 3.1, -8.2, .9); camino(4, 6.6, -10.9, 1.8); for (const s of [-1, 1]) { cassa('pietra', 1.5 + s * 1.7, 1.9, -7.6, .7, .8, .7); zanna(1.5 + s * 1.7, 2.3, -7.6, 1.9, -s); cassa('legno', 1.5 + s * 2.6, 3.2, -8.05, .1, .5, .1); }
  // la bacheca
  for (const x of [3.6, 5]) cassa('legno', x, .95, -1.65, .16, 1.9, .16); cassa('legno', 4.3, 1.2, -1.65, 1.5, 1, .1); cassa('rosso', 4.3, 2, -1.6, 1.9, .12, .7, [.3, 0, 0]); [[-.45, 1.35, .1], [0, 1.2, -.08], [.45, 1.4, .05], [.38, .95, -.12], [-.4, .93, -.05]].forEach(([a, y, r]) => cassa('foglio', 4.3 + a, y, -1.58, .3, .36, .03, [0, 0, r]));
  // il mulino a vento
  tondo('pietra', 7.2, .5, -3.2, 1.95, 1.85, 1.2, 10); tondo('intonaco', 7.2, 2.7, -3.2, 1.8, 1.35, 3.4, 10); tondo('legno', 7.2, 4.4, -3.2, 1.5, 1.5, .2, 10); metti('paglia', new THREE.ConeGeometry(1.85, 1.9, 10), 7.2, 5.4, -3.2, 0, 0, 0, 2); porta(7.2, 0, -1.42, .95, 1.6); finestra(7.2, 2.75, -1.62, .55, .55); for (const [x, z, s] of [[5.7, -1, .5], [5.4, -.95, .4], [8.8, -1.1, .5]]) metti('foglio', new THREE.SphereGeometry(s * .7, 7, 5), x, s * .5, z);
  const pale = new THREE.Group(); pale.position.set(7.2, 4.1, -1.35); sc.add(pale); for (let i = 0; i < 4; i++) { const g = new THREE.Group(); g.rotation.z = i * Math.PI / 2 + .3; const a = new THREE.Mesh(new THREE.BoxGeometry(.13, 2.7, .1), mat.legno), b = new THREE.Mesh(new THREE.BoxGeometry(.72, 2, .04), mat.foglio); a.position.y = 1.35; b.position.set(.38, 1.65, 0); a.castShadow = b.castShadow = true; g.add(a, b); pale.add(g); for (let k = 0; k < 4; k++) { const c = new THREE.Mesh(new THREE.BoxGeometry(.78, .06, .08), mat.legno); c.position.set(.38, .75 + k * .6, .03); g.add(c); } }
  // il santuario abbandonato
  cassa('pietra', 15.8, .12, -5.2, 4.4, .24, 3.2); cassa('pietra', 15.8, .3, -5.5, 3.4, .3, 2.2); for (const [x, z, h] of [[14.1, -4.2, 2.6], [17.5, -4.2, 1.1], [14.1, -6.3, 3], [17.5, -6.3, 3]]) { tondo('pietra', x, h / 2 + .2, z, .28, .24, h, 8); cassa('pietra', x, h + .25, z, .7, .2, .7); } cassa('pietra', 15.8, 3.45, -6.3, 4.3, .34, .7); cassa('pietra', 18.1, .3, -3.4, .3, 1.6, .3, [0, .4, 1.3]); cassa('scura', 15.8, .9, -5.9, .9, 1, .7); tondo('scura', 15.8, 1.9, -5.9, .42, .2, 1.2, 7); metti('scura', new THREE.SphereGeometry(.3, 7, 6), 15.8, 2.65, -5.9, 0, 0, 0, 2); cassa('pietra', 15.8, .62, -4.7, 1.3, .34, .5);
  // pozzo, braciere con le panche, capanna, ponte, orto, staccionate
  tondo('pietra', 1.25, .35, 1.75, .72, .72, .8, 10); tondo('nero', 1.25, .76, 1.75, .52, .52, .04, 10); for (const s of [-1, 1]) cassa('legno', 1.25 + s * .66, 1, 1.75, .12, 1.7, .12); cassa('legno', 1.25, 1.55, 1.75, 1.4, .1, .1); for (const s of [-1, 1]) cassa('paglia', 1.25, 2, 1.75 + s * .32, 1.9, .12, .8, [s * .6, 0, 0]);
  tondo('pietra', ...[FUOCO[0], .15, FUOCO[1]], .62, .55, .4, 9); tondo('brace', FUOCO[0], .37, FUOCO[1], .4, .4, .04, 9); for (const [x, z, r] of [[-5, 4, 1.45], [-1.4, 4, 1.7], [-3.2, 5.2, 0]]) tondo('legno', x, .2, z, .2, .2, 1.5, 7, [0, r, Math.PI / 2]);
  casa({ x: -13.1, z: 5.9, w: 3.6, d: 2.8, h: 1.9, r: 1.4, zanne: .5 }); porta(-12.7, 0, 7.3, .8, 1.45); finestra(-14.1, 1.2, 7.3, .6, .6); cesta(-14.5, 7.75, 0, .6, .3); cesta(-14.45, 7.8, .62, .45, .7);
  for (let i = 0; i < 14; i++) cassa('legno', PONTE.x0 + .14 + i * .286, .06 + Math.sin(i / 13 * Math.PI) * .2, PONTE.z, .26, .1, PONTE.l * 2 + .1); for (const s of [-1, 1]) { for (let i = 0; i < 4; i++) cassa('legno', PONTE.x0 + .3 + i * 1.13, .45, PONTE.z + s * .92, .13, 1, .13); cassa('legno', 11, .9, PONTE.z + s * .92, 4, .1, .1); }
  for (let i = 0; i < 18; i++) for (let j = 0; j < 4; j++) if (hash(i, j + 60) > .2) cassa('verde', -10.1 + i * .2, .12, 4.75 + j * .63, .13, .2 + hash(i, j) * .2, .13, [0, hash(j, i) * 3, 0]);
  const steccato = (x0, z0, x1, z1) => { const l = Math.hypot(x1 - x0, z1 - z0), n = Math.round(l / .9), a = -Math.atan2(z1 - z0, x1 - x0); for (let i = 0; i <= n; i++) { const k = i / n; cassa('legno', x0 + (x1 - x0) * k, .38, z0 + (z1 - z0) * k, .13, .85 + hash(i, n) * .15, .13); } for (const y of [.35, .65]) cassa('legno', (x0 + x1) / 2, y, (z0 + z1) / 2, l, .09, .07, [0, a, 0]); };
  steccato(-10.6, 4.1, -6.4, 4.1); steccato(-6.4, 4.1, -6.4, 7.7); steccato(-10.6, 7.7, -6.4, 7.7);
  // porta sud del paese: due pali con zanne
  const ingresso = new THREE.Group(); ingresso.name = 'ingresso'; sc.add(ingresso); // a parte: chi combatte in piazza lo guarda da lì, e non deve coprire
  // stendardi: una zanna chiara sul rosso
  { const st = trama(tela(16, 32, (x, y) => { if (y > 31 - Math.abs(x - 7.5) * -.6 - 5 && Math.abs(x - 7.5) < (y - 26) * 1.2) return [0, 0, 0, 0]; if (x < 1 || x > 14 || y < 2) return [214, 170, 92]; const c = 8 + Math.sin((y - 8) / 5) * 2.4, w = (y - 7) * .22; return y > 7 && y < 22 && Math.abs(x - c) < w ? [238, 226, 198] : scegli(tav('#7c1f22', '#94292a', '#a93531'), hash(x >> 1, y >> 1)); })); const m = L(st, { alphaTest: .5 }); for (const [x, y, z, s] of [[-.4, 3.9, -8.02, 1.1], [3.4, 3.9, -8.02, 1.1], [1, 2.2, 8.75, .8], [-6.25, 2.9, -.4, 0]]) { if (!s) continue; const g = new THREE.PlaneGeometry(.8 * s, 1.6 * s); g.translate(0, -.8 * s, 0); const o = new THREE.Mesh(g, m); o.position.set(x, y + .6, z); o.castShadow = true; (z > 8 ? ingresso : sc).add(o); stendardi.push(o); } }
  avanzamento(.35);

  // ---------- terreno
  {
    const c = .5, ter = { p: [], n: [], u: [] }, sca = { p: [], n: [], u: [] }, H = (i, j) => altezza(X0 + (i + .5) * c, Z0 + (j + .5) * c);
    const quad = (A, n, v, t) => { for (const i of [0, 1, 2, 0, 2, 3]) { A.p.push(...v[i]); A.n.push(...n); A.u.push(...t[i]); } };
    for (let j = 0; j < D / c; j++) for (let i = 0; i < W / c; i++) {
      const x = X0 + i * c, z = Z0 + j * c, h = H(i, j), a = i * c / W, b = (i + 1) * c / W, e = 1 - j * c / D, f = 1 - (j + 1) * c / D;
      quad(ter, [0, 1, 0], [[x, h, z], [x, h, z + c], [x + c, h, z + c], [x + c, h, z]], [[a, e], [a, f], [b, f], [b, e]]);
      const lato = (k, p, q, n, s) => { if (k >= h - .01) return; const g = 1 - (h - k) / 3, sc2 = SCALE.some(s => Math.abs(x + .25 - s.x) < s.l && z >= -6 && z < -4); quad(sc2 ? (pezzi.pietra ??= { p: [], n: [], u: [] }) : sca, n, [[p[0], h, p[1]], [p[0], k, p[1]], [q[0], k, q[1]], [q[0], h, q[1]]], [[s / 4, 1], [s / 4, g], [(s + c) / 4, g], [(s + c) / 4, 1]]); };
      lato(j + 1 < D / c ? H(i, j + 1) : -3, [x, z + c], [x + c, z + c], [0, 0, 1], x + z); lato(H(i + 1, j), [x + c, z + c], [x + c, z], [1, 0, 0], z); lato(H(i - 1, j), [x, z], [x, z + c], [-1, 0, 0], z);
    }
    pezzi.suolo = ter; pezzi.scarpata = sca;
  }
  function scarica(dove) { for (const k in pezzi) { const q = pezzi[k], g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(q.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(q.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(q.u, 2)); const o = new THREE.Mesh(g, mat[k]); o.castShadow = o.receiveShadow = !['vetro', 'brace', 'nero'].includes(k); dove.add(o); delete pezzi[k]; } }
  scarica(sc);
  for (const s of [-1, 1]) { cassa('legno', 1 + s * 1.7, 1.4, 8.6, .3, 2.8, .3); zanna(1 + s * 1.7, 2.7, 8.6, 1, -s); for (let i = 0; i < 9; i++) cassa('legno', 1 + s * (2.2 + i * .42), .7 + hash(i, s + 9) * .15, 8.6, .34, 1.5, .2, [0, 0, (hash(i, 4) - .5) * .08]); } cassa('legno', 1, 2.7, 8.6, 3.9, .2, .22); scarica(ingresso);
  // quello che si vede solo quando si combatte in piazza (misure in Arena.Square): le barricate, il palo e la campana d'allarme
  { const parte = (nome, x, y, z, fai) => { const g = new THREE.Group(); g.name = nome; g.position.set(x, y, z); sc.add(g); fai(); scarica(g); };
    parte('barricate', 0, 0, 0, () => {
      botte(-.75, 5.5, 0, 1); botte(-.35, 5.85, 0, .8); cassa('legno', 6, .4, 2.4, .9, .8, .8, [0, .3, 0]); cassa('legno', 6.05, .98, 2.35, .55, .4, .5, [0, -.3, 0]); botte(5.6, 6, 0, 1.05);
      tondo('legno', 6.05, 2.1, 3.6, .13, .17, 4.2, 7); cassa('legno', 5.2, 4, 3.6, 2, .16, .16); cassa('legno', 5.65, 3.6, 3.6, .1, 1, .1, [0, 0, -.8]); zanna(6.05, 4.2, 3.6, .8, 1);
    });
    parte('lampadario', 4.6, 2.6, 3.6, () => { tondo('ferro', 0, .1, 0, .3, .5, .75, 10); tondo('ferro', 0, -.3, 0, .5, .62, .14, 10); tondo('ferro', 0, .52, 0, .12, .3, .14, 8); tondo('legno', 0, -.35, 0, .06, .1, .34, 6); });
    parte('catena', 4.6, 3.45, 3.6, () => cassa('ferro', 0, 0, 0, .05, 1, .05)); 
    // le opere di Gormash dopo la conquista (Core/PhaseOne/City.cs): ognuna finita, e il suo cantiere
    const cantiere = (x, z, w, d, h, y = 0) => { for (const a of [-1, 1]) for (const b of [-1, 1]) cassa('legno', x + a * w / 2, y + h / 2, z + b * d / 2, .13, h, .13); for (const q of [.45, .9]) { cassa('legno', x, y + h * q, z + d / 2, w + .4, .09, .09); cassa('legno', x, y + h * q, z - d / 2, w + .4, .09, .09); } cassa('legno', x, y + h * .45, z + d / 2 - .25, w, .07, .5); cassa('legno', x - w * .2, y + h * .45, z + d / 2 + .02, .09, h * 1.05, .07, [0, 0, .7]);
      cassa('pietra', x, y + .1, z, w * .9, .35, d * .9); for (let i = 0; i < 4; i++) cassa('legno', x + w * .1, y + .33 + i * .1, z + d / 2 + .75, 1.5, .09, .2, [0, .15 * i, 0]); cesta(x - w * .35, z + d / 2 + .7, y, .45, .4); };
    parte('stalla', 0, 0, 0, () => { const x = 14.4, z = 4.2;
      for (const a of [-1.9, 0, 1.9]) { cassa('legno', x + a, .95, z + 1.1, .2, 1.9, .2); cassa('legno', x + a, 1.2, z - 1.1, .2, 2.4, .2); } cassa('legno', x, .9, z - 1.15, 3.8, 1.8, .12); for (const a of [-1.9, 1.9]) cassa('legno', x + a, .6, z, .12, 1.2, 2.2); cassa('legno', x, .5, z + .1, .1, 1, 2);
      cassa('paglia', x, 2.3, z, 4.6, .24, 3.1, [.23, 0, 0]); cassa('legno', x, 1.95, z + 1.15, 4, .14, .16); zanna(x + 2.2, 2.4, z - 1.2, .8, 1); zanna(x - 2.2, 2.4, z - 1.2, .8, -1);
      cassa('paglia', x - 1, .25, z - .5, 1.3, .5, .8); cassa('paglia', x + 1, .2, z - .55, 1.2, .4, .7); cassa('legno', x + 1, .3, z + .9, 1.3, .35, .4);
      // il carro, con il telo
      const c = x - 1.1, f = z + 2.9; cassa('legno', c, .62, f, 1.9, .12, 1.05); for (const s of [-1, 1]) cassa('legno', c, .82, f + s * .5, 1.9, .35, .07); for (const a of [-.6, .6]) for (const s of [-1, 1]) { tondo('legno', c + a, .38, f + s * .62, .38, .38, .1, 10, [Math.PI / 2, 0, 0]); tondo('ferro', c + a, .38, f + s * .69, .1, .1, .04, 7, [Math.PI / 2, 0, 0]); }
      tondo('foglio', c, .95, f, .55, .55, 1.75, 12, [0, 0, Math.PI / 2]); cassa('legno', c + 1.55, .5, f, 1.3, .08, .08, [0, 0, -.12]); cesta(c + 1.9, f - .6, 0, .5, .3); botte(c - 1.5, f - .2, 0, .8); });
    parte('stalla-cantiere', 0, 0, 0, () => cantiere(14.4, 4.2, 3.8, 2.2, 2.2));
    parte('covo', 0, 0, 0, () => { const x = -1.15, z = -3.1;
      // sembra la cantina della locanda, con la bocca un po' troppo larga: il tumulo d'erba, l'arco di pietra, le due ante aperte, il buio e qualche filo
      tondo('muschio', x, .4, z - .5, .78, .9, .8, 10); tondo('muschio', x, .98, z - .5, .4, .76, .36, 10); for (const s of [-1, 1]) cassa('pietra', x + s * .6, .5, z + .4, .24, 1, .5); cassa('pietra', x, 1.08, z + .4, 1.5, .26, .55);
      cassa('nero', x, .48, z + .56, .98, .94, .1); for (const s of [-1, 1]) { cassa('legno', x + s * .7, .46, z + .82, .1, .9, .46, [0, s * .5, 0]); cassa('ferro', x + s * .76, .6, z + .84, .12, .07, .36, [0, s * .5, 0]); }
      for (const [a, b, r] of [[-.28, .85, .5], [.24, .88, -.6], [.04, .94, 0]]) cassa('foglio', x + a, b, z + .64, .42, .03, .03, [0, 0, r]); });
    parte('covo-cantiere', 0, 0, 0, () => { const x = -1.15, z = -3; for (const a of [-.65, .65]) for (const b of [-.5, .5]) cassa('legno', x + a, .55, z + b, .12, 1.1, .12); for (const y of [.5, 1]) cassa('legno', x, y, z + .5, 1.6, .09, .09); cassa('nero', x, .02, z, 1.2, .03, .9); cassa('pietra', x - .4, .15, z + .85, .5, .3, .3); for (let i = 0; i < 3; i++) cassa('legno', x + .3, .06 + i * .1, z + .95, .9, .09, .18, [0, i * .2, 0]); });
    parte('filanda', 0, 0, 0, () => { const x = 7, z = 5.4;
      casa({ x, z, w: 3, d: 2.2, h: 1.8, r: 1.1, copri: 'muschio', zanne: .5, sp: .4 }); porta(x - .6, 0, z + 1.1, .8, 1.4); finestra(x + .8, 1.05, z + 1.1, .7, .6); cassa('pietra', x + 1.15, 2.9, z - .5, .45, .9, .45);
      // la ruota e le tele stese ad asciugare
      tondo('legno', x + 1.65, .95, z - .1, .62, .62, .1, 10, [0, 0, Math.PI / 2]); tondo('ferro', x + 1.73, .95, z - .1, .1, .1, .08, 7, [0, 0, Math.PI / 2]);
      for (const a of [-1.7, 1.7]) cassa('legno', x + a, .8, z + 2.1, .1, 1.6, .1); cassa('legno', x, 1.5, z + 2.1, 3.5, .06, .06); for (const [a, m, l] of [[-1.15, 'foglio', 1], [-.35, 'rosso', .85], [.45, 'foglio', 1.1], [1.2, 'zanna', .9]]) cassa(m, x + a, 1.5 - l / 2, z + 2.1, .66, l, .04, [.05, 0, 0]); });
    parte('filanda-cantiere', 0, 0, 0, () => cantiere(7, 5.4, 3, 2.2, 2));
    parte('torre', 0, 0, 0, () => { const x = 8, z = -9, y = 1.5;
      cassa('pietra', x, y + .5, z, 1.9, 1.4, 1.9); for (const a of [-1, 1]) for (const b of [-1, 1]) cassa('legno', x + a * .72, y + 2.6, z + b * .72, .2, 3.4, .2); for (const [q, r] of [[1.9, .75], [3, -.75]]) { cassa('legno', x, y + q, z + .74, 1.85, .12, .1, [0, 0, r]); cassa('legno', x, y + q, z - .74, 1.85, .12, .1, [0, 0, -r]); }
      cassa('legno', x, y + 4.2, z, 2.3, .16, 2.3); for (const s of [-1, 1]) { cassa('legno', x, y + 4.75, z + s * 1.08, 2.3, .12, .1); cassa('legno', x + s * 1.08, y + 4.75, z, .1, .12, 2.3); } for (const a of [-1, 1]) for (const b of [-1, 1]) cassa('legno', x + a * 1.05, y + 5, z + b * 1.05, .14, 1.6, .14);
      for (const s of [-1, 1]) cassa('rosso', x, y + 6.15, z + s * .62, 2.9, .14, 1.6, [s * .6, 0, 0]); zanna(x + 1.4, y + 6.3, z, .8, 1); zanna(x - 1.4, y + 6.3, z, .8, -1); for (let i = 0; i < 9; i++) cassa('legno', x - 1.02, y + 1.3 + i * .32, z + .55, .06, .06, .5); });
    parte('torre-cantiere', 0, 0, 0, () => cantiere(8, -9, 2.1, 2, 3.4, 1.5));
    parte('orto', 0, 0, 0, () => { for (const [x, z, l] of [[-7.9, -9.6, 1.5], [-7.9, -8.5, 1.5], [-3.9, -9.8, 1.3], [-3.9, -8.7, 1.3]]) { cassa('legno', x, 1.62, z, l, .26, .72); cassa('nero', x, 1.752, z, l - .14, .01, .58); for (let i = 0; i < 7; i++) for (const s of [-1, 1]) { const h = .16 + hash(i + x * 10 | 0, s + 5) * .28; cassa(i % 3 === 1 && s > 0 ? 'zanna' : 'verde', x - l / 2 + .18 + i * (l - .36) / 6, 1.75 + h / 2, z + s * .16, .12, h, .12, [0, i, 0]); } } cassa('legno', -3.1, 1.9, -9.2, .07, 1.2, .07, [0, 0, .2]); cesta(-6.7, -9.9, 1.5, .4, .4); });
    parte('orto-cantiere', 0, 0, 0, () => { for (const [x, z, l] of [[-7.9, -9.6, 1.5], [-3.9, -9.8, 1.3]]) cassa('legno', x, 1.6, z, l, .2, .72); for (let i = 0; i < 3; i++) cassa('legno', -7.8 + i * .1, 1.58 + i * .09, -8.5, 1.4, .08, .2, [0, i * .2, 0]); cassa('legno', -4, 1.9, -8.6, .06, 1, .06, [0, 0, .4]); cesta(-3.4, -8.5, 1.5, .4, .3); });
    parte('tela', 0, 0, 0, () => { const x = 15.8, z = -5.2;
      // la colonna rotta torna intera, sopra c'è un tetto di seta, e l'altare è acceso
      tondo('pietra', 17.5, 1.9, -4.2, .25, .23, 2.2, 8); cassa('pietra', 17.5, 3.1, -4.2, .7, .2, .7); cassa('pietra', 14.1, 3.05, -4.2, .7, .3, .7); cassa('pietra', x, 3.45, -4.2, 4.3, .3, .6); for (const s of [-1, 1]) cassa('pietra', x + s * 1.7, 3.45, z, .5, .28, 2.2);
      for (const s of [-1, 1]) cassa('foglio', x, 4.15, z + s * .72, 4.5, .07, 1.75, [s * .62, 0, 0]); cassa('zanna', x, 4.68, z, 4.7, .12, .16); for (const s of [-1, 1]) zanna(x + s * 2.2, 4.6, z, 1.1, s);
      for (const s of [-1, 1]) { cassa('foglio', x + s * 1.55, 2.3, -6.15, .8, 2.2, .05, [0, 0, s * .04]); tondo('zanna', x + s * .5, .95, -4.75, .06, .06, .3, 6); tondo('zanna', x + s * 1.35, .6, -3.9, .08, .08, .35, 6); }
      for (let i = 0; i < 7; i++) cassa('zanna', x, 3.35, -4.1, .025, .025, 3.1, [0, i * Math.PI / 7, 0]); });
    parte('tela-cantiere', 0, 0, 0, () => cantiere(15.8, -5.2, 4.6, 3, 3.6, .2)); }

  // ---------- acqua
  const ac = { t: { value: 0 }, tinta: { value: new THREE.Color(1, 1, 1) } };
  const acqua = new THREE.ShaderMaterial({ uniforms: ac, side: 2, vertexShader: 'varying vec3 w;varying vec2 q;void main(){vec4 p=modelMatrix*vec4(position,1.);w=p.xyz;q=uv;gl_Position=projectionMatrix*viewMatrix*p;}', fragmentShader: `varying vec3 w;varying vec2 q;uniform float t;uniform vec3 tinta;float h(vec2 p){return fract(sin(dot(p,vec2(12.98,78.23)))*43758.5);}
    float n(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
    void main(){bool c=q.y>1.5;vec2 p=floor((c?w.xy:w.xz)*32.)/32.;float k=c?n(vec2(p.x*9.,p.y*1.3+t*3.5)):n(vec2(p.x*3.5,p.y*2.-t*1.2))*.6+n(vec2(p.x*9.,p.y*5.-t*2.))*.4;vec3 o=mix(vec3(.02,.09,.16),vec3(.07,.27,.36),floor(k*5.)/4.);if(k>(c?.6:.7))o=vec3(.45,.68,.74);gl_FragColor=vec4(o*tinta,1.);}` });
  { let prima = null; for (let z = Z0 + .25; z < Z1; z += .5) { const x = ruscelloX(z), h = altezza(x, z), y = h > 0 ? h + .2 : -.4, g = new THREE.PlaneGeometry(2.9, .5); g.rotateX(-Math.PI / 2); const o = new THREE.Mesh(g, acqua); o.position.set(x, y, z); sc.add(o); if (prima !== null && y < prima - .5) { const f = new THREE.PlaneGeometry(2.3, prima - y), u = f.attributes.uv; for (let i = 0; i < 4; i++) u.setY(i, 2); const q = new THREE.Mesh(f, acqua); q.position.set(x, (prima + y) / 2, z - .22); sc.add(q); } prima = y; } }

  // ---------- alberi e cespugli: sagome in piedi, una istanza per disegno
  const immagine = src => new Promise((ok, no) => { const im = new Image(); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d', { willReadFrequently: true }).drawImage(im, 0, 0); ok(c); }; im.onerror = () => no(new Error('Manca ' + src)); im.src = src; });
  const PIEGA = .22, boschi = [], r = caso(11), piante = {}, pianta = (n, x, z, s = 1, k = .85 + r() * .15) => { const v = n + (r() > .5 ? '|specchio' : ''); if (x > -17.5 && x < -8 && z > 8.6) return; /* davanti alla porta dell'ortolana non cresce niente */ (piante[v] ??= []).push([x, z, s, k]); };
  { const alti = ['quercia_1', 'latifoglia_1', 'latifoglia_2', 'latifoglia_4', 'conifera_1', 'conifera_2', 'conifera_3', 'quercia_2', 'betulla_1'], messi = [];
    for (let i = 0; i < 2500 && messi.length < 105; i++) { const x = X0 + 1 + r() * (W - 2), z = Z0 + .6 + r() * (D - 1.4); if (!(z < -12.9 || x < -17 || x > 19 || (z > 9.6 && Math.abs(x) > 9) || (x > 12.8 && z < -7.4) || (x < -15.4 && z < -6.6) || (x > 14 && z > 5))) continue; if ((Math.abs(x - 15) < 3 && z > 0) || Math.abs(x - ruscelloX(z)) < 2 || daSentiero(x, z) < .6 || Math.abs(altezza(x, z + .6) - altezza(x, z)) > .3) continue; if (messi.some(p => Math.hypot(p[0] - x, (p[1] - z) * 1.3) < 1.55)) continue; messi.push([x, z]); pianta(alti[Math.floor(r() * alti.length)], x, z, z > 9 ? 1 : 1.15 + r() * .4); } }
  for (const [n, x, z, s] of [['quercia_1', -5.6, -8.9, 1.15], ['betulla_1', 6.6, -11, 1.1], ['cespuglio_1', 9.3, 4.4, 1], ['cespuglio_1', 17.6, 5, 1], ['latifoglia_4', -15.6, 2.8, .95], ['conifera_2', 18.4, -1.4, 1.1], ['cespuglio_1', -9.4, -.6 + 3.2, .9], ['cespuglio_fiori_1', -1.3, -.7, .8], ['cespuglio_fiori_2', 2.8, -7.4, .8], ['cespuglio_fiori_2', .1, -7.4, .8], ['cespuglio_2', 9.1, 8.2, 1.1], ['cespuglio_1', 4.6, 6.9, 1.1], ['cespuglio_fiori_1', 5, 4, .9], ['felci_1', 13.4, -1.6, 1], ['felci_1', 18, -4, 1.1], ['felci_1', 13.2, -6.8, 1], ['masso_1', 9.2, 7.6, 1.1], ['masso_2', 13, 8.6, 1.1], ['masso_3', -3.4, 7, 1], ['sassi_1', 3.6, 5.2, 1], ['ceppo_1', 5, 9, 1], ['tronco_1', -8.6, 8.9, 1], ['cartello_1', 3.1, 7.2, 1], ['cippo_1', 14, -.4, 1.1], ['lanterna_1', 2.9, 3.9, 1], ['lanterna_1', -8.2, 1.9, 1], ['lanterna_1', 14.3, .4, 1], ['cespuglio_2', -5.8, 9.7, 1], ['cespuglio_1', 17.4, 3, 1], ['cespuglio_fiori_1', -7, -7.1, .9], ['masso_1', 5.7, -7.3, .9], ['felci_1', -15.4, -7.4, 1]]) pianta(n, x, z, s, 1);
  const nomi = Object.keys(piante); let fatti = 0;
  await Promise.all(nomi.map(async n => { const c = await immagine(`natura/${n.split('|')[0]}.png`); avanzamento(.35 + .25 * ++fatti / nomi.length); const d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let piede = c.height; for (let y = c.height; y--;) { let k = 0; for (let x = 0; x < c.width; x++) if (d[(y * c.width + x) * 4 + 3] > 128) k++; if (k > 2) { piede = y + 1; break; } }
    const w = c.width / T, h = c.height / T, g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2 - (c.height - piede) / T, 0); const nn = g.attributes.normal; for (let i = 0; i < 4; i++) nn.setXYZ(i, 0, .72, .69); if (n.includes('|')) { const u = g.attributes.uv; for (let i = 0; i < 4; i++) u.setX(i, 1 - u.getX(i)); }
    const t = trama(c), l = piante[n], a = new THREE.InstancedMesh(g, L(t, { alphaTest: .5 }), l.length), b = new THREE.InstancedMesh(g, L(t, { alphaTest: .5, colorWrite: false, depthWrite: false }), l.length); b.castShadow = true; a.frustumCulled = b.frustumCulled = false; const col = new THREE.Color();
    l.forEach(([x, z, s, k], i) => { a.setMatrixAt(i, M.compose(new THREE.Vector3(x, altezza(x, z), z), Q.setFromEuler(E.set(-PIEGA, 0, 0)), new THREE.Vector3(s, s, s))); a.setColorAt(i, col.setScalar(k)); }); sc.add(a, b); boschi.push({ b, l }); }));
  function ombreBoschi(yaw) { for (const { b, l } of boschi) { l.forEach(([x, z, s], i) => b.setMatrixAt(i, M.compose(new THREE.Vector3(x, altezza(x, z), z), Q.setFromEuler(E.set(0, yaw, 0)), new THREE.Vector3(s, s, s)))); b.instanceMatrix.needsUpdate = true; } }
  { const c = tela(16, 12, (x, y) => { const h = [0, 0, 5, 0, 8, 3, 0, 10, 6, 0, 9, 0, 7, 4, 0, 0][x]; return y >= 12 - h ? [...scegli(ERBA, .85 - (y - 12 + h) / 13), 255] : [60, 90, 40, 0]; }), g = new THREE.PlaneGeometry(.5, .375); g.translate(0, .17, 0); const n = g.attributes.normal; for (let i = 0; i < 4; i++) n.setXYZ(i, 0, 1, 0);
    const m = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5 }), 2400); let k = 0; for (let i = 0; i < 26000 && k < 2400; i++) { const x = X0 + r() * W, z = Z0 + r() * D, h = altezza(x, z); if (daSentiero(x, z) < .3 || Math.abs(x - ruscelloX(z)) < 1.5 || vn(x * .9 + 50, z * .9) < .5 || BLOCCHI.some(b => x > b[0] - .3 && x < b[2] + .3 && z > b[1] - .3 && z < b[3] + .3) || (x > -10.7 && x < -6.3 && z > 4 && z < 7.8) || altezza(x, z + .3) < h || altezza(x, z - .2) > h) continue; const s = .6 + r() * .6; m.setMatrixAt(k++, M.makeScale(s, s, s).setPosition(x, h, z)); } m.count = k; m.receiveShadow = true; m.frustumCulled = false; sc.add(m); }

  // ---------- luci
  const cielo = new THREE.HemisphereLight(0xffffff, 0xffffff, 1), sole = new THREE.DirectionalLight(0xffffff, 3); sole.castShadow = true; sole.shadow.mapSize.set(...(matchMedia('(pointer:coarse)').matches ? [2048, 2048] : [4096, 4096])); Object.assign(sole.shadow.camera, { left: -25, right: 25, top: 21, bottom: -21, near: 1, far: 80 }); sole.shadow.bias = -.0006; sole.shadow.normalBias = .04; sc.add(cielo, sole, sole.target);
  const luceA = (() => { const c = document.createElement('canvas'); c.width = c.height = 64; const g = c.getContext('2d'), q = g.createRadialGradient(32, 32, 0, 32, 32, 32); q.addColorStop(0, '#fff'); q.addColorStop(.3, 'rgba(255,255,255,.35)'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.fillRect(0, 0, 64, 64); return new THREE.CanvasTexture(c); })();
  const fiammaT = [0, 1, 2].map(f => trama(tela(12, 18, (x, y) => { const cx = 5.5 + Math.sin(y * .6 + f * 2) * (1 - y / 18) * 1.6, w = y < 3 ? 1 : y < 13 ? 1 + (y - 3) * .38 : 4.6 - (y - 13) * .6, d = Math.abs(x - cx); return d > w ? [0, 0, 0, 0] : d < w * .35 && y > 7 ? [255, 244, 210, 255] : d < w * .7 && y > 4 ? [255, 178, 86, 255] : [232, 88, 40, 255]; })));
  let qui = sc; function fiamma(x, y, z, s, forza, raggio = 9, sempre = 0) { const m = new THREE.MeshBasicMaterial({ map: fiammaT[0], alphaTest: .5, side: 2 }); m.color.setScalar(2.6); const o = new THREE.Mesh(new THREE.PlaneGeometry(.375 * s, .56 * s), m); o.position.set(x, y, z); o.rotation.x = -PIEGA; const g = new THREE.Sprite(new THREE.SpriteMaterial({ map: luceA, color: 0xffa050, blending: THREE.AdditiveBlending, depthWrite: false, transparent: true })); g.scale.setScalar(2.4 * s); g.position.set(x, y, z + .1); let l = null; if (forza) { l = new THREE.PointLight(0xffa050, 0, raggio, 1.5); l.position.set(x, y + .4, z + .5); qui.add(l); } qui.add(o, g); fuochi.push({ m, g, l, forza, sempre }); }
  fiamma(FUOCO[0], .75, FUOCO[1], 1.8, 34, 11, .25); fiamma(-11.6, 1.25, -2.6, 1, 14, 6, .8); for (const s of [-1, 1]) fiamma(1.5 + s * 2.6, 3.6, -7.95, 1, 12, 8); qui = ingresso; fiamma(1, 3.1, 8.6, .8, 10, 8); qui = sc; fiamma(-5.9, 2.3, -.35, .8, 13, 8); fiamma(15.8, 1.05, -4.7, .5, 7, 6, .5); fiamma(3, .85, 4, .45, 9, 7);
  // ---------- dentro la locanda
  const sala = new THREE.Scene(); sala.background = new THREE.Color(0x0b0710); sala.fog = new THREE.FogExp2(0x0b0710, .008);
  mat.finestrone = new THREE.MeshBasicMaterial({ color: 0xffffff }); mat.vino = new THREE.MeshLambertMaterial({ color: 0x7a2436 }); mat.vetroverde = new THREE.MeshLambertMaterial({ color: 0x4f8a6a }); mat.ambra = new THREE.MeshLambertMaterial({ color: 0xc8863a });
  mat.piancito = L(trama(tela(128, 128, (x, y) => { const f = Math.floor(y / 11), o = hash(f, 2) * 60, b = Math.floor((x + o) / 58), fx = (x + o) % 58; let k = .4 + hash(b, f) * .28 + vn(x / 16, y * 1.4) * .28; if (y % 11 === 10 || fx < 1) k = .02; if ((fx === 4 || fx === 54) && y % 11 === 5) k = .05; return scegli(tav('#3a2318', '#543422', '#6d472d', '#85593a', '#9c6d49'), k); }), true));
  mat.tappeto = L(trama(tela(96, 64, (x, y) => { const d = Math.min(x, y, 95 - x, 63 - y); if (d < 2) return hash(x, y) > .4 ? [214, 170, 92] : [150, 112, 60]; if (d === 6 || d === 7) return [214, 170, 92]; const q = (Math.abs((x % 24) - 12) + Math.abs((y % 24) - 12)); return q < 4 ? [226, 204, 160] : q < 7 ? [74, 30, 60] : scegli(tav('#6d1f26', '#832a2d', '#963733'), hash(x >> 1, y >> 1)); })));
  {
    cassa('piancito', 0, -.15, 0, 13, .3, 8.4); cassa('legno', 0, -.35, 4.25, 13.2, .7, .2); // il bordo del palcoscenico
    cassa('intonaco', 0, 2.6, -4.2, 13, 3.6, .4); cassa('pietra', 0, .4, -4.15, 13, .8, .5); for (const s of [-1, 1]) { cassa('intonaco', s * 6.6, 2.6, 0, .4, 3.6, 8.4); cassa('pietra', s * 6.55, .4, 0, .5, .8, 8.4); cassa('legno', s * 6.4, 2.2, 4.1, .4, 4.4, .4); cassa('legno', s * 6.35, 2.2, -3.95, .35, 4.4, .35); }
    for (const x of [-4.6, -.6, 3.8]) cassa('legno', x, 2.4, -3.95, .24, 4, .24); cassa('legno', 0, 3.3, -3.92, 13, .24, .28); cassa('legno', 0, 4.35, -4, 13, .3, .5); for (const x of [-4.6, 3.8]) cassa('legno', x, 4.3, -1.6, .28, .3, 5); // travi corte: il soffitto non copre la vista
    // finestre
    for (const x of [-1.6, 3.4]) { cassa('finestrone', x, 2.3, -3.97, .8, 1, .06); cassa('legno', x, 2.3, -3.92, .07, 1, .07); cassa('legno', x, 2.3, -3.92, .8, .07, .07); for (const q of [-1, 1]) cassa('legno', x + q * .46, 2.3, -3.93, .12, 1.25, .14); cassa('legno', x, 1.74, -3.86, 1.15, .12, .3); cassa('legno', x, 2.87, -3.92, 1.1, .12, .16); }
    // bancone, botti e scaffali
    cassa('legno', -4.3, .5, -2, 3.9, 1, .6); cassa('piancito', -4.3, 1.05, -1.98, 4.2, .12, .85); for (let i = 0; i < 5; i++) cassa('pietra', -5.9 + i * .8, .5, -1.68, .1, .9, .06); for (const y of [1.5, 2.2, 2.9]) { cassa('legno', -4.6, y, -3.8, 3, .1, .5); for (let i = 0; i < 11; i++) if (hash(i, y * 10 | 0) > .22) { const m = ['vetroverde', 'ambra', 'vino', 'zanna'][Math.floor(hash(i, y * 7 | 0) * 4)], h = .24 + hash(i, 5) * .16; tondo(m, -5.9 + i * .26, y + .05 + h / 2, -3.75, .08, .07, h, 6); tondo(m, -5.9 + i * .26, y + .1 + h, -3.75, .03, .03, .12, 5); } }
    for (const [x, m] of [[-5.4, 'ambra'], [-2.9, 'zanna'], [-2.6, 'ambra']]) { tondo(m, x, 1.23, -1.85, .1, .1, .24, 7); } botte(-5.9, .9, 0, 1.15); botte(-5.8, .95, .9, .8); tondo('legno', -2.05, .55, -3.4, .5, .5, .9, 10, [Math.PI / 2, 0, 0]); tondo('ferro', -2.05, .55, -2.93, .52, .52, .06, 10, [Math.PI / 2, 0, 0]);
    // camino di pietra con le zanne
    for (const s of [-1, 1]) cassa('pietra', 1.6 + s * 1.05, .9, -3.55, .6, 1.8, .9); cassa('pietra', 1.6, 2, -3.55, 2.9, .5, 1); cassa('legno', 1.6, 2.32, -3.5, 3.1, .14, 1.15); cassa('pietra', 1.6, 3.5, -3.75, 1.9, 2.3, .7); cassa('nero', 1.6, .9, -3.93, 1.5, 1.8, .06); cassa('pietra', 1.6, .06, -3.1, 2.7, .14, 1); for (const q of [-.3, .05, .3]) tondo('legno', 1.6 + q, .28, -3.5, .11, .11, .95, 7, [0, q * 2, Math.PI / 2]); cassa('brace', 1.6, .18, -3.45, 1, .08, .4); zanna(.7, 2.4, -3.3, 1, -1); zanna(2.5, 2.4, -3.3, 1, 1);
    // tavoli, sgabelli, candele
    for (const [x, z] of [[-2.4, 1.6], [3.7, 1.5], [1.6, -.7]]) { tondo('legno', x, .36, z, .16, .13, .72, 7); tondo('piancito', x, .76, z, .72, .72, .1, 12); tondo('zanna', x + .12, .9, z - .1, .05, .05, .2, 6); tondo('ambra', x - .3, .89, z + .1, .09, .09, .18, 7); tondo('pietra', x + .32, .83, z + .22, .17, .19, .05, 8); }
    for (const [x, z] of [[-3.45, 1.55], [-1.4, 1.2], [4.65, 1.9], [2.7, 1.2], [.35, -.55], [2.85, -.55], [1.6, -1.65]]) { tondo('legno', x, .22, z, .27, .24, .1, 8); for (const q of [-1, 1]) cassa('legno', x + q * .14, .1, z, .07, .24, .07); }
    // scale per le stanze
    for (let i = 0; i < 9; i++) cassa('piancito', 5.4, .17 + i * .17, -.15 - i * .42, 1.8, .34 + i * .34, .42); for (let i = 0; i < 5; i++) cassa('legno', 4.5, .75 + i * .72, -.1 - i * .86, .12, 1.3, .12); cassa('legno', 4.5, 2.75, -1.85, .12, .12, 4.5, [Math.atan2(.34, .42), 0, 0]);
    metti('tappeto', new THREE.PlaneGeometry(3.4, 1.9), 0, .015, 2.75, -Math.PI / 2, 0, 0); cassa('ferro', 0, 3.9, .6, .05, 1.4, .05); for (let i = 0; i < 3; i++) cassa('legno', 0, 3.2, .6, 1.9, .1, .12, [0, i * Math.PI / 3, 0]);
    scarica(sala); qui = sala; fiamma(1.6, .66, -3.3, 1.9, 30, 10, 1); for (let i = 0; i < 6; i++) { const a = i / 6 * 6.283; fiamma(Math.cos(a) * .9, 3.42, .6 + Math.sin(a) * .9, .42, i ? 0 : 13, 11, .75); } for (const [x, z] of [[-2.4, 1.6], [3.7, 1.5], [1.6, -.7]]) fiamma(x + .12, 1.08, z - .1, .32, 3.5, 4, .8); fiamma(-5.2, 1.36, -1.95, .4, 6, 5, .8); qui = sc;
    const st = stendardi[0].clone(); st.position.set(-1.6 + 1, 3.05, -3.72); st.scale.setScalar(.62); sala.add(st);
    const rt = new THREE.Mesh(new THREE.PlaneGeometry(1.3, 1.3), new THREE.MeshLambertMaterial({ map: trama((() => { const c = document.createElement('canvas'); c.width = c.height = 48; const g = c.getContext('2d'); g.strokeStyle = 'rgba(224,214,246,.9)'; for (let i = 0; i < 7; i++) { const a = i / 6 * Math.PI / 2; g.beginPath(); g.moveTo(47, 0); g.lineTo(47 - Math.cos(a) * 46, Math.sin(a) * 46); g.stroke(); } for (let q = 10; q < 46; q += 8) { g.beginPath(); for (let i = 0; i < 7; i++) { const a = i / 6 * Math.PI / 2; g.lineTo(47 - Math.cos(a) * q, Math.sin(a) * q); } g.stroke(); } return c; })()), transparent: true, depthWrite: false, emissive: 0x2a1c4a })); rt.position.set(3.05, 3.55, -3.7); sala.add(rt);
  }
  // le altre case: ognuna una scena a parte, arredata in interni.js
  const sale = { locanda: sala }; Object.assign(mat, COLORI);
  for (const [nome, arreda] of Object.entries(INTERNI)) {
    const s = sale[nome] = new THREE.Scene(); qui = s;
    const stendardo = (x, y, z, k) => { const o = stendardi[s.children.filter(q => q.name.startsWith('stendardo')).length].clone(); o.position.set(x, y, z); o.scale.multiplyScalar(k); s.add(o); };
    const gira = (nome, x, y, z, fai) => { const messi = { ...pezzi }, g = new THREE.Group(); for (const q in pezzi) delete pezzi[q]; g.name = nome; g.position.set(x, y, z); s.add(g); fai(); scarica(g); Object.assign(pezzi, messi); };
    arreda({ cassa, tondo, metti, zanna, botte, cesta, fiamma, hash, stendardo, gira }); scarica(s);
  }
  qui = sc;
  const cieloSala = new THREE.HemisphereLight(0xffffff, 0x3a2418, 1), luceSala = new THREE.DirectionalLight(0xffffff, 1); luceSala.position.set(-5, 11, 8); luceSala.castShadow = true; luceSala.shadow.mapSize.set(2048, 2048); Object.assign(luceSala.shadow.camera, { left: -9, right: 9, top: 8, bottom: -8, near: 1, far: 30 }); luceSala.shadow.bias = -.0008; luceSala.shadow.normalBias = .03; sala.add(cieloSala, luceSala);

  // fumo e pulviscolo
  const fumi = []; for (const c of camini) for (let i = 0; i < 5; i++) { const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: luceA, transparent: true, depthWrite: false })); sc.add(s); fumi.push({ s, c, k: i / 5 }); }
  const NP = 150, pp = new Float32Array(NP * 3), ps = Array.from({ length: NP }, () => [-18 + r() * 36, .4 + r() * 4, -10 + r() * 20, r() * 6.3, .3 + r()]), pg = new THREE.BufferGeometry(); pg.setAttribute('position', new THREE.BufferAttribute(pp, 3)); const pm = new THREE.PointsMaterial({ size: .13, map: luceA, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }), punti = new THREE.Points(pg, pm); punti.frustumCulled = false; sc.add(punti);

  // ---------- personaggi
  const cache = {}, vivi = new Set(); let yawOmbra = -.8;
  const carica = file => cache[file] ??= immagine('sprites/' + file).then(c => { const w = +file.match(/_(\d+)x\d+/)[1], h = c.height, d = c.getContext('2d').getImageData(0, 0, w, h).data; const pieni = y => { let n = 0; for (let x = 0; x < w; x++) if (d[(y * w + x) * 4 + 3] > 128) n++; return n > 2; }; let piede = h, testa = 0; while (piede > 1 && !pieni(piede - 1)) piede--; while (testa < h && !pieni(testa)) testa++; const t = trama(c); t.minFilter = THREE.LinearFilter; t.generateMipmaps = false; return { c, w, h, n: Math.round(c.width / w), piede: h - piede, testa, t }; });
  async function attore(anim) {
    const s = {}; for (const k in anim) s[k] = await carica(anim[k]);
    const m = new THREE.MeshLambertMaterial({ alphaTest: .5, side: 2, emissive: 0xffffff, emissiveIntensity: .12 }), geo = new THREE.PlaneGeometry(1, 1); geo.translate(0, .5, 0); const n = geo.attributes.normal; for (let i = 0; i < 4; i++) n.setXYZ(i, 0, .72, .69);
    const o = new THREE.Mesh(geo, m), mo = new THREE.MeshLambertMaterial({ alphaTest: .5, side: 2, colorWrite: false, depthWrite: false }), om = new THREE.Mesh(geo, mo), g = new THREE.Group(); om.castShadow = true; g.add(o, om); sc.add(g);
    const a = { g, s, dentro: false, dir: 1, nome: '', t0: Math.random() * 1000, alto: 1.5, x: 0, z: 0, y: 0,
      metti(k) { if (a.nome === k) return; a.nome = k; const q = s[k] ?? s.idle; a.q = q; a.tex?.dispose(); a.tex = q.t.clone(); a.tex.needsUpdate = true; m.map = m.emissiveMap = mo.map = a.tex; m.needsUpdate = mo.needsUpdate = true; for (const e of [o, om]) { e.scale.set(q.w / T, q.h / T, 1); e.position.y = -q.piede / T; } a.alto = (q.h - q.piede - q.testa) / T; },
      disegna(now) { const q = a.q, f = Math.floor((now + a.t0) / 1000 * (a.nome === 'walk' ? 10 : 5)) % q.n, sp = a.dir < 0; a.tex.repeat.x = (sp ? -1 : 1) / q.n; a.tex.offset.x = (sp ? f + 1 : f) / q.n; const y = a.dentro ? a.pedana || 0 : quota(a.x, a.z); a.y += (y - a.y) * .3; g.position.set(a.x, a.y, a.z); o.rotation.x = -vista.piega; om.rotation.y = a.dentro ? Math.atan2(-5, 8) : yawOmbra; } };
    a.metti('idle'); vivi.add(a); return a;
  }

  // ---------- fili della Tessitrice
  const SEG = 26, NF = 24, cil = new THREE.CylinderGeometry(1, 1, 1, 5), filoM = new THREE.MeshBasicMaterial({ fog: false }); filoM.color.setRGB(2.4, 1.25, 4.2);
  const fili = new THREE.InstancedMesh(cil, filoM, SEG * NF); fili.frustumCulled = false; sc.add(fili); const elencoFili = new Set();
  // filo = { x, y, z, forza (0-1 quanto vibra), r (spessore), su (altezza), molle }
  const va = new THREE.Vector3(), vb = new THREE.Vector3(), vd = new THREE.Vector3(), vs = new THREE.Vector3(), su = new THREE.Vector3(0, 1, 0), fermo = matchMedia('(prefers-reduced-motion:reduce)').matches;
  function disegnaFili(t) { let k = 0; for (const f of elencoFili) { if (!!f.dentro !== vista.dentro) continue; if (k + SEG > SEG * NF) break; const pt = (u, v) => { const o = Math.sin(u * Math.PI) * f.forza * (fermo ? 0 : 1); return v.set(f.x + Math.sin(t * 31 + u * 9) * .09 * o + Math.sin(u * 5 + t * .9) * (f.molle || 0) * u, f.y + u * f.su, f.z + Math.cos(t * 27 + u * 7) * .05 * o - u * 1.2); }; for (let i = 0; i < SEG; i++) { pt(i / SEG, va); pt((i + 1) / SEG, vb); vd.subVectors(vb, va); const l = vd.length(), p = 1 + 1.6 * Math.max(0, Math.sin(i / SEG * 9 + t * 5) - .7) * f.forza; Q.setFromUnitVectors(su, vd.divideScalar(l)); vs.set(f.r * p, l, f.r * p); va.add(vb).multiplyScalar(.5); fili.setMatrixAt(k++, M.compose(va, Q, vs)); } } fili.count = k; fili.instanceMatrix.needsUpdate = true; }
  // cerchio a terra dove sta andando Fosco
  const meta = new THREE.Mesh(new THREE.RingGeometry(.28, .38, 20), new THREE.MeshBasicMaterial({ transparent: true, opacity: .9, depthWrite: false })); meta.material.color.setRGB(1.6, .9, 2.6); meta.rotation.x = -Math.PI / 2; meta.visible = false; sc.add(meta);

  // ---------- l'ora del giorno: sole, colori, finestre
  //          ora  sole (x,y,z)      colore    forza cielo     terra     forza nebbia    esp  ombre            luci             notte
  const ORE = [[7.5, [-13, 7, 6], 0xffc890, 3.1, 0xb8c8ea, 0x7d7048, 1.35, 0xdcc9b4, .95, [.88, .93, 1.12], [1.07, 1, .9], .25], [10, [-10, 13, 8], 0xffe6c0, 3.8, 0xb9d0f0, 0x7d7048, 1.6, 0xc6cfc4, .86, [.9, .95, 1.08], [1.04, 1, .93], 0], [14, [5, 15, 9], 0xfff0d4, 3.9, 0xb9d0f0, 0x7d7048, 1.65, 0xc6cfc4, .84, [.9, .95, 1.08], [1.03, 1, .94], 0], [17, [12, 9, 7], 0xffc27c, 3.8, 0xb4b8e0, 0x7d6448, 1.4, 0xe0bd94, .88, [.88, .9, 1.14], [1.1, 1, .86], .15], [18.6, [14, 5.5, 5], 0xff8c56, 3, 0x9a90cc, 0x5a4654, 1.2, 0xc88a86, .95, [.9, .86, 1.18], [1.1, .97, .88], .6], [19.8, [-9, 13, 8], 0x8ea4ff, 1.35, 0x5a6cb4, 0x2c2a40, 1, 0x1f2856, 1.12, [.84, .92, 1.18], [1.04, 1, .92], 1], [24, [-6, 14, 8], 0x8ea4ff, 1.3, 0x5a6cb4, 0x2c2a40, 1, 0x1f2856, 1.12, [.84, .92, 1.18], [1.04, 1, .92], 1]];
  const ca = new THREE.Color(), cb = new THREE.Color(), mix = (a, b, k) => a + (b - a) * k, mixC = (o, a, b, k) => o.copy(ca.set(a).lerp(cb.set(b), k)), aria = { esp: 1, om: [1, 1, 1], lu: [1, 1, 1], notte: 0 }; let yawBoschi = 99;
  function ora(h) { let i = 0; while (i < ORE.length - 2 && h > ORE[i + 1][0]) i++; const a = ORE[i], b = ORE[i + 1], k = Math.max(0, Math.min(1, (h - a[0]) / (b[0] - a[0]))); sole.position.set(...a[1].map((v, j) => mix(v, b[1][j], k))).multiplyScalar(2); mixC(sole.color, a[2], b[2], k); sole.intensity = mix(a[3], b[3], k); mixC(cielo.color, a[4], b[4], k); mixC(cielo.groundColor, a[5], b[5], k); cielo.intensity = mix(a[6], b[6], k); mixC(sc.fog.color, a[7], b[7], k); sc.background.copy(sc.fog.color); aria.esp = mix(a[8], b[8], k); aria.om = a[9].map((v, j) => mix(v, b[9][j], k)); aria.lu = a[10].map((v, j) => mix(v, b[10][j], k)); const n = aria.notte = mix(a[11], b[11], k);
    mat.finestrone.color.setRGB(mix(1.5, .06, n), mix(1.4, .09, n), mix(1.15, .24, n)); cieloSala.color.setRGB(mix(1, .5, n), mix(.86, .46, n), mix(.74, .66, n)); cieloSala.intensity = mix(1.5, .8, n); luceSala.intensity = mix(1.7, .7, n); luceSala.color.set(n > .8 ? 0xb9a4e8 : 0xffe2b8);
    mat.vetro.color.setRGB(mix(.03, 2.1, n), mix(.045, 1.05, n), mix(.08, .34, n)); ac.tinta.value.setRGB(mix(1.1, .16, n), mix(1.02, .24, n), mix(.95, .46, n)); pm.color.set(n > .7 ? 0xc8ff90 : 0xffd89a); pm.opacity = mix(.5, .95, n); yawOmbra = Math.atan2(sole.position.x, sole.position.z); if (Math.abs(yawOmbra - yawBoschi) > .04) { yawBoschi = yawOmbra; ombreBoschi(yawOmbra); } }

  // ---------- passaggi finali: miniatura sfocata ai bordi, bagliore, colore
  const O = { type: THREE.HalfFloatType, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter }; let rt, d1, b1, b2;
  const quad = new THREE.Mesh(new THREE.PlaneGeometry(2, 2)), qs = new THREE.Scene(), qc = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1); quad.frustumCulled = false; qs.add(quad);
  const mk = (u, f) => new THREE.ShaderMaterial({ uniforms: Object.fromEntries(Object.entries(u).map(([k, v]) => [k, { value: v }])), vertexShader: 'varying vec2 v;void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}', fragmentShader: 'varying vec2 v;' + f, depthTest: false, depthWrite: false });
  const mD = mk({ a: null, d: null, px: new THREE.Vector2(), foc: 30, lar: 6, amt: 1 }, `uniform sampler2D a,d;uniform vec2 px;uniform float foc,lar,amt;float lin(vec2 p){float z=texture2D(d,p).x*2.-1.;return 360./(92.-z*88.);}
    float coc(float z){float q=z-foc;return clamp((abs(q)-lar)*(q>0.?.13:.17),0.,1.)*amt;}void main(){float z0=lin(v),c0=coc(z0);vec4 s=vec4(texture2D(a,v).rgb,1.);for(int i=1;i<40;i++){float f=float(i),r=sqrt(f/40.);vec2 p=v+vec2(cos(f*2.39996),sin(f*2.39996))*r*8.*px;float z=lin(p),c=coc(z);if(z>z0+.6)c=min(c,c0);float w=smoothstep(r-.12,r+.02,c);s+=vec4(min(texture2D(a,p).rgb,vec3(6.)),1.)*w;}gl_FragColor=vec4(s.rgb/s.a,1.);}`);
  const mB = mk({ a: null }, `uniform sampler2D a;void main(){vec3 c=texture2D(a,v).rgb;float l=max(c.r,max(c.g,c.b));gl_FragColor=vec4(min(c*smoothstep(1.,1.9,l),vec3(4.)),1.);}`);
  const mG = mk({ a: null, dir: new THREE.Vector2() }, `uniform sampler2D a;uniform vec2 dir;void main(){vec3 s=vec3(0.);float w=0.;for(int i=-10;i<=10;i++){float f=float(i),k=exp(-f*f/40.);s+=texture2D(a,v+dir*f).rgb*k;w+=k;}gl_FragColor=vec4(s/w,1.);}`);
  const mF = mk({ a: null, b: null, esp: 1, om: new THREE.Vector3(), lu: new THREE.Vector3() }, `uniform sampler2D a,b;uniform float esp;uniform vec3 om,lu;vec3 aces(vec3 x){return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.);}void main(){vec3 k=texture2D(a,v).rgb+texture2D(b,v).rgb*.85;k=aces(k*esp);float l=dot(k,vec3(.3,.59,.11));k=mix(vec3(l),k,1.1);k*=mix(om,lu,smoothstep(0.,.6,l));vec2 q=v-.5;k*=1.-smoothstep(.35,.9,length(q))*.6;gl_FragColor=vec4(pow(clamp(k,0.,1.),vec3(1./2.2)),1.);}`);
  const passa = (m, t) => { quad.material = m; R.setRenderTarget(t); R.render(qs, qc); };
  let LW = 1, LH = 1, scala = 1, VW = 1, VH = 1;
  function misura(w = VW, h = VH) { VW = w; VH = h; const k = Math.min(devicePixelRatio || 1, 1920 / w, 1.5) * scala; LW = Math.max(2, Math.round(w * k)); LH = Math.max(2, Math.round(h * k)); R.setSize(LW, LH, false); [rt, d1, b1, b2].forEach(x => x?.dispose()); rt = new THREE.WebGLRenderTarget(LW, LH, O); rt.depthTexture = new THREE.DepthTexture(LW, LH, THREE.UnsignedIntType); d1 = new THREE.WebGLRenderTarget(LW, LH, O); b1 = new THREE.WebGLRenderTarget(Math.max(1, LW >> 2), Math.max(1, LH >> 2), O); b2 = b1.clone(); cam.aspect = w / h; }

  // ---------- telecamera: tetti (tutto il paese), segui (dietro un personaggio), scena (bassa, da Octopath)
  const vista = { modo: 'tetti', dentro: false, p: new THREE.Vector3(3, 5, 19), g: new THREE.Vector3(1, 1, 4), piega: .1, lar: 5, sf: 1, pan: { x: 0, z: 0 }, zoom: 1, chi: null, luogo: null, passo: .035 };
  const tp = new THREE.Vector3(), tg = new THREE.Vector3();
  function mira(dt) {
    const stretto = Math.max(1, 1.7 / cam.aspect); let piega, lar, sf;
    if (vista.modo === 'sala') { const k = Math.min(1.7, stretto), x = Math.max(-3.4, Math.min(3.4, vista.chi.a.x)) * (stretto > 1.15 ? .9 : .3); tg.set(x, 1.2, -.7); tp.set(x, 1.2 + 6 * k, -.7 + 12.6 * k); piega = .15; lar = 3.6; sf = .8; }
    else if (vista.modo === 'scena') { const l = vista.luogo, [x, z] = l.porta, y = l.dentro ? 0 : quota(x, z), k = Math.min(1.5, Math.max(1, 1.2 / cam.aspect)); tg.set(x, y + 1.15, z - .4); tp.set(x + l.cam[0] * k, y + l.cam[1] * k, z + l.cam[2] * k); piega = .12; lar = 2.6; sf = 1; }
    else if (vista.modo === 'segui' && vista.chi) { const a = vista.chi.a, k = Math.min(1.6, stretto) * vista.zoom; tg.set(a.x, a.y + .8, a.z - .6); tp.set(a.x, a.y + 9.6 * k, a.z + 13.2 * k); piega = .25; lar = 3.6; sf = 1; }
    else { const k = Math.min(1.45, stretto) * vista.zoom; tg.set(.6 + vista.pan.x, 0, -2.4 + vista.pan.z); tp.set(.6 + vista.pan.x, 25.5 * k, -1.9 + vista.pan.z + 25.5 * k); piega = .34; lar = 6.5; sf = .85; }
    const q = fermo ? 1 : 1 - Math.pow(1 - vista.passo, dt * 60); vista.p.lerp(tp, q); vista.g.lerp(tg, q); vista.piega += (piega - vista.piega) * q; vista.lar += (lar - vista.lar) * q; vista.sf += (sf - vista.sf) * q;
    cam.position.copy(vista.p); cam.lookAt(vista.g); cam.updateProjectionMatrix(); cam.updateMatrixWorld();
  }
  const salta = () => { const p = vista.passo; vista.passo = 1; mira(1); vista.passo = p; };
  function disegna(now, dt) {
    const t = now / 1000; ac.t.value = t; mira(dt); pale.rotation.z = -t * .55; stendardi.forEach((s, i) => { s.rotation.x = Math.sin(t * 1.7 + i) * .06 + .03; });
    const n = aria.notte; fuochi.forEach((x, i) => { const w = 1 + Math.sin(t * 13 + i * 2) * .08 + Math.sin(t * 7.3 + i) * .07, k = Math.max(x.sempre, n); x.m.map = fiammaT[Math.floor(t * 9 + i) % 3]; x.g.material.opacity = (.08 + .26 * k) * w; if (x.l) x.l.intensity = x.forza * w * k; });
    fumi.forEach(f => { const k = (f.k + t * .09) % 1, [x, y, z] = f.c; f.s.position.set(x + k * k * 1.6 + Math.sin(t + f.k * 9) * .1, y + k * 2.6, z); f.s.scale.setScalar(.5 + k * 1.5); f.s.material.opacity = .3 * Math.sin(k * Math.PI) * (1 - n * .6); });
    ps.forEach((p, i) => { pp[i * 3] = p[0] + Math.sin(t * .3 * p[4] + p[3]) * .7; pp[i * 3 + 1] = p[1] + Math.sin(t * .5 * p[4] + p[3] * 2) * .35; pp[i * 3 + 2] = p[2]; }); pg.attributes.position.needsUpdate = true;
    if (meta.visible) meta.scale.setScalar(1 + Math.sin(t * 6) * .12); for (const a of vivi) a.disegna(now); disegnaFili(t); sc.fog.density = vista.modo === 'tetti' ? .006 : .012;
    const scena = vista.dentro ? sala : sc; scena.add(fili, meta); R.setRenderTarget(rt); R.render(scena, cam);
    let u = mD.uniforms; u.a.value = rt.texture; u.d.value = rt.depthTexture; u.px.value.set(LH / 1080 / LW, 1 / 1080); u.foc.value = vista.p.distanceTo(vista.g); u.lar.value = vista.lar; u.amt.value = vista.sf; passa(mD, d1);
    mB.uniforms.a.value = d1.texture; passa(mB, b1); u = mG.uniforms; for (let i = 0; i < 2; i++) { u.a.value = b1.texture; u.dir.value.set((1 + i) / b1.width, 0); passa(mG, b2); u.a.value = b2.texture; u.dir.value.set(0, (1 + i) / b1.height); passa(mG, b1); }
    u = mF.uniforms; u.a.value = d1.texture; u.b.value = b1.texture; u.esp.value = aria.esp; u.om.value.set(...aria.om); u.lu.value.set(...aria.lu); passa(mF, null);
  }
  const raggio = new THREE.Raycaster(), punto = new THREE.Vector2(), pro = new THREE.Vector3();
  function aTerra(nx, ny) { raggio.setFromCamera(punto.set(nx, ny), cam); const o = raggio.ray.origin, d = raggio.ray.direction; if (vista.dentro) { const k = -o.y / d.y; return k > 0 ? { x: o.x + d.x * k, z: o.z + d.z * k } : null; } for (const h of [1.5, 0]) { const k = (h - o.y) / d.y, x = o.x + d.x * k, z = o.z + d.z * k; if (k > 0 && (h ? altezza(x, z) > .7 : altezza(x, z) < .7 || sulPonte(x, z))) return { x, z }; } return null; }
  const aSchermo = (x, y, z) => { pro.set(x, y, z).project(cam); return [(pro.x + 1) / 2, (1 - pro.y) / 2, pro.z < 1]; };
  const sposta = (a, dentro) => { if (a.dentro !== dentro) { a.dentro = dentro; (dentro ? sala : sc).add(a.g); } };
  return { misura, disegna, attore, sposta, carica, elencoFili, ora, vista, salta, aTerra, aSchermo, meta, info: () => R.info.render, qualita(k) { scala = Math.max(.5, Math.min(1, scala * k)); misura(); return scala; } };
}
