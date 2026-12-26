// La città: una sola scena per tutte le città maggiori. Dodici edifici diversi, ognuno riconoscibile da lontano, attorno a una piazza lastricata.
// Dove ci si ferma davanti a ogni edificio, e per quali abitudini va bene, è scritto in Scripts/Core/PhaseOne/CityMap.cs: se se ne sposta uno
// va spostato da tutte e due le parti, e poi si riscrivono le mappe di StandingTests.
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, scegli, tela, trama } from './pixel.js';
const EX0 = -30, EX1 = 30, EZ0 = -19, EZ1 = 14, X0 = -18, X1 = 18, Z0 = -11, Z1 = 9;
export const METROPOLI = {
  X0, X1, Z0, Z1, FOSSA: { x0: -99, x1: -98, z0: -99, z1: -98 }, PEDANA: { x1: -99, z1: -99 }, TELA: { x: 99, z: 99, r: 1 }, LAMPADARIO: { x: 99, z: 99, r: 1, y: 3 }, COLONNE: [],
  altezza: () => 0, inFossa: () => false, ostacoli: [], sfondo: 0xc6cfc4, nebbia: [0xc6cfc4, .01], parole: { appeso: '', cade: '', vuoto: '' }, costruisci
};
const tav = (...h) => h.map(rgb);
const PIETRA = tav('#4b454d', '#645c61', '#7f7573', '#9c9088', '#b5a99d'), MARMO = tav('#8d8794', '#a9a3ab', '#c2bcbf', '#d8d2cd', '#eae4da'), SCURO = tav('#2b2230', '#40313f', '#59434a', '#735854', '#8c6e60'), LEGNO = tav('#2f1d14', '#4a2f1e', '#66452b', '#836039');
const INTON = tav('#8a7050', '#a58a63', '#bfa378', '#d3b98d', '#e2cba1'), ROSA = tav('#7e4a40', '#985e50', '#b07462', '#c48a75', '#d4a08a'), CIELO = tav('#46586e', '#587089', '#6d88a1', '#86a0b4', '#a0b7c4');
const COTTO = tav('#5a2a20', '#7c3b2a', '#9c5036', '#b86845', '#cf835a'), ARDESIA = tav('#232c40', '#33405a', '#465674', '#5c6f8c', '#7588a2'), VERDE = tav('#1f3a34', '#2c524a', '#3f6d61', '#56897a', '#70a593'), VIOLA = tav('#33203f', '#4a3059', '#644374', '#7f5a8e', '#9a76a6');
const ERBA = tav('#34521f', '#40642a', '#4d7631', '#5b8839', '#6f9c45'), CIOT = tav('#575049', '#71675d', '#8a7e71', '#a29584', '#b9ac98'), SABBIA = tav('#8a6e4a', '#a08257', '#b59768', '#c8ab7b', '#d8bf92');

const PRATI = [[8.3, 17.6, 2.9, 8.4], [-30, -18.6, -19, 14], [18.6, 30, -19, 14], [-30, 30, 10.4, 14]];
const nel = (q, x, z, m = 0) => x > q[0] - m && x < q[1] + m && z > q[2] - m && z < q[3] + m;
/** Lastre in piazza e nelle vie, sabbia nel cortile d'armi, prato in giardino e fuori. */
const suolo = () => tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
  const x = EX0 + px / T, z = EZ0 + py / T, mosso = (vn(px / 9, py / 9) - .5) * .5, erba = PRATI.some(q => nel(q, x + mosso, z + mosso));
  if (erba) { let n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22; if (hash(px, py + 999) > .9975) return tav('#e8d9a0', '#d98f9a', '#cfd4ee')[px % 3];
    if (nel(PRATI[0], x, z) && Math.abs(z - 4.2 - Math.sin(x * .7) * .25) < .55) return scegli(SABBIA, .3 + hash(px >> 1, py >> 1) * .5); return scegli(ERBA, n); }
  if (nel([1.9, 7.4, 2.9, 7.2], x + mosso * .4, z + mosso * .4)) return scegli(SABBIA, vn(px / 17, py / 11) * .5 + hash(px >> 1, py >> 1) * .4);
  const d = Math.hypot(x, (z - .4) * 1.1), giro = d < 4.6; // attorno alla fontana le pietre girano in tondo
  if (giro) { const r = Math.floor(d * 2.6), a = Math.atan2(z - .4, x) * (r + 1) * 1.6, fa = a - Math.floor(a), fr = d * 2.6 - r; if (fr < .12 || fa < .08) return CIOT[0]; return scegli(CIOT, .42 + hash(Math.floor(a) + 50, r) * .4 + (r % 4 === 3 ? -.25 : 0) + hash(px >> 1, py >> 1) * .1); }
  const r = Math.floor(py / 16), o = (r & 1) * 11, b = Math.floor((px + o) / 22), fx = (px + o) % 22, fy = py % 16; if (fx < 1 || fy < 1) return CIOT[0];
  return scegli(CIOT, .28 + hash(b, r) * .42 + (fy < 3 ? .1 : 0) + hash(px >> 1, py >> 1) * .1 + (vn(px / 60, py / 60) - .5) * .4);
});
const mattoni = p => tela(64, 64, (x, y) => { const r = y >> 3, o = (r & 1) * 8, b = Math.floor((x + o) / 16), fx = (x + o) % 16, fy = y & 7; let k = .42 + hash(b % 4, r) * .3 + hash(x >> 1, y >> 1) * .12; if (!fy) k += .18; if (fy === 7 || fx === 15) k = .12; return scegli(p, k); });
const muro = p => tela(64, 64, (x, y) => { let k = .42 + vn(x / 11, y / 9) * .35 + hash(x >> 1, y >> 1) * .16; if (vn(x / 7 + 20, y / 6) > .84) k -= .3; return scegli(p, k); });
const assi = () => tela(32, 32, (x, y) => { let k = .45 + hash(0, y >> 3) * .2 + vn(x / 9, y * 1.3) * .35; if (y % 8 === 7) k = 0; return scegli(LEGNO, k); });
const tegole = p => tela(64, 64, (x, y) => { const r = Math.floor(y / 8), fx = (x + (r & 1) * 4) % 8, fy = y % 8; let k = .72 - fy * .05 + hash((x + (r & 1) * 4) >> 3, r) * .25 - Math.abs(fx - 3.5) * .06; if (fy === 7) k = .05; return scegli(p, k); });
const righe = (a, b) => tela(32, 32, (x, y) => (x >> 3) & 1 ? [...rgb(a)].map(v => v - hash(x >> 1, y >> 1) * 14) : [...rgb(b)].map(v => v - hash(x >> 1, y >> 1) * 14));
const immagine = n => new Promise((ok, no) => { const im = new Image(); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d', { willReadFrequently: true }).drawImage(im, 0, 0); ok(c); }; im.onerror = () => no(new Error('Manca ' + n)); im.src = `natura/${n}.png`; });

async function costruisci(K) {
  const { sc, L } = K, tinta = (c, o = {}) => new THREE.MeshLambertMaterial({ color: c, side: 2, ...o }), M2 = c => L(trama(c, true), { side: 2 });
  const mat = { pietra: M2(mattoni(PIETRA)), marmo: M2(mattoni(MARMO)), scura: M2(mattoni(SCURO)), legno: M2(assi()), inton: M2(muro(INTON)), rosa: M2(muro(ROSA)), cielo: M2(muro(CIELO)), cotto: M2(tegole(COTTO)), ardesia: M2(tegole(ARDESIA)), rame: M2(tegole(VERDE)), viola: M2(tegole(VIOLA)),
    tendaRossa: M2(righe('#b5382f', '#ead9b8')), tendaBlu: M2(righe('#3b5f8f', '#ead9b8')), tendaVerde: M2(righe('#4c7a45', '#ead9b8')), sipario: M2(righe('#8f1f2a', '#6f1522')),
    ferro: tinta(0x5a5866), oro: tinta(0xd6a54a), foglio: tinta(0xe8dcb8), bianco: tinta(0xf0eae0), siepe: tinta(0x47702f), foglie: tinta(0x5d8a3c), vermiglio: tinta(0xb53a2c), mela: tinta(0xc8502f), zucca: tinta(0xdb8a35), pane: tinta(0xcf9a55), seta: tinta(0x7f5a8e), acqua: tinta(0x4f9fb8, { emissive: 0x0c2a36 }),
    nero: new THREE.MeshBasicMaterial({ color: 0x0a0608 }), vetro: new THREE.MeshBasicMaterial({ color: 0x20263a }), brace: new THREE.MeshBasicMaterial({ color: 0xff7a30 }) };
  mat.brace.color.setRGB(3.2, 1.1, .3);
  // ogni pezzo finisce in una sola mesh per materiale
  const pezzi = {}, M = new THREE.Matrix4(), Q = new THREE.Quaternion(), E = new THREE.Euler();
  function metti(m, g, x, y, z, rx = 0, ry = 0, rz = 0, uv = 2) {
    g = g.index ? g.toNonIndexed() : g; const p = g.attributes.position, n = g.attributes.normal, u = g.attributes.uv;
    if (uv) for (let i = 0; i < p.count; i++) { const ax = Math.abs(n.getX(i)) > .6, ay = Math.abs(n.getY(i)) > .6; u.setXY(i, (ax ? p.getZ(i) + z : p.getX(i) + x) / uv, (ay ? p.getZ(i) + z : p.getY(i) + y) / uv); }
    g.applyMatrix4(M.compose(new THREE.Vector3(x, y, z), Q.setFromEuler(E.set(rx, ry, rz)), new THREE.Vector3(1, 1, 1)));
    const q = pezzi[m] ??= { p: [], n: [], u: [] }; for (const [k, a] of [['p', g.attributes.position], ['n', g.attributes.normal], ['u', g.attributes.uv]]) for (const v of a.array) q[k].push(v);
  }
  const cassa = (m, x, y, z, w, h, d, r = [0, 0, 0]) => metti(m, new THREE.BoxGeometry(w, h, d), x, y, z, ...r, m === 'legno' ? 1 : 2);
  const tondo = (m, x, y, z, r0, r1, h, s = 10, r = [0, 0, 0]) => metti(m, new THREE.CylinderGeometry(r1, r0, h, s), x, y, z, ...r);
  const palla = (m, x, y, z, r) => metti(m, new THREE.IcosahedronGeometry(r, 1), x, y, z);
  const cupola = (m, x, y, z, r, s = 14) => metti(m, new THREE.SphereGeometry(r, s, 6, 0, Math.PI * 2, 0, Math.PI / 2), x, y, z);
  const tre = (m, a, b, c) => { const g = new THREE.BufferGeometry(), t = [...a, ...b, ...c]; g.setAttribute('position', new THREE.Float32BufferAttribute(t, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute([a, b, c].flatMap(p => [p[0] / 2 + p[2] / 2, p[1] / 2]), 2)); g.computeVertexNormals(); metti(m, g, 0, 0, 0, 0, 0, 0, null); };
  const finestra = (x, y, z, w = .7, h = .9) => { cassa('vetro', x, y, z + .03, w, h, .06); cassa('legno', x, y, z + .07, .06, h, .05); cassa('legno', x, y, z + .07, w, .06, .05); for (const s of [-1, 1]) cassa('legno', x + s * (w / 2 + .05), y, z + .05, .1, h + .16, .1); cassa('pietra', x, y - h / 2 - .06, z + .1, w + .34, .12, .22); cassa('pietra', x, y + h / 2 + .07, z + .06, w + .24, .12, .14); };
  const arco = (x, y, z, w, h) => { cassa('vetro', x, y, z + .03, w, h, .06); tondo('vetro', x, y + h / 2, z + .03, w / 2, w / 2, .06, 12, [Math.PI / 2, 0, 0]); for (const s of [-1, 1]) cassa('marmo', x + s * (w / 2 + .07), y, z + .05, .14, h, .14); };
  const porta = (x, z, w = 1, h = 1.8, due = false) => { cassa('nero', x, h / 2, z + .02, w, h, .05); cassa('legno', x, h / 2, z + .05, w * .9, h * .95, .05); if (due) cassa('nero', x, h / 2, z + .085, .05, h * .95, .02); for (const s of [-1, 1]) cassa('pietra', x + s * (w / 2 + .1), h / 2, z + .08, .2, h + .1, .2); cassa('pietra', x, h + .1, z + .08, w + .6, .24, .26); cassa('pietra', x, .05, z + .3, w + .6, .12, .6); cassa('oro', x + (due ? .1 : w * .28), h * .48, z + .11, .08, .08, .05); };
  const camini = [], camino = (x, y, z, h = 1.4) => { cassa('pietra', x, y, z, .6, h, .6); cassa('scura', x, y + h / 2, z, .76, .16, .76); camini.push([x, y + h / 2 + .1, z]); };
  // palazzo di città: zoccolo di pietra, cantonali, cornice tra i piani, tetto a due falde col colmo da sinistra a destra
  function casa({ x, z, w, d, h, r, m = 'inton', copri = 'cotto', travi = false, piani = 1, sp = .35 }) {
    cassa('pietra', x, .3, z, w + .16, .6, d + .16); cassa(m, x, h / 2 + .2, z, w, h - .4, d); const F = z + d / 2;
    for (const s of [-1, 1]) cassa(travi ? 'legno' : 'pietra', x + s * (w / 2 - .05), h / 2, F, .28, h, .14); cassa(travi ? 'legno' : 'pietra', x, h - .06, F, w + .2, .22, .24); if (piani > 1) cassa(travi ? 'legno' : 'pietra', x, h / 2 + .15, F, w, .16, .14);
    if (travi) for (let i = 1; i < 4; i++) cassa('legno', x - w / 2 + i * w / 4, h * .76, F, .12, h * .48, .1);
    const a = Math.atan2(r, d / 2), l = Math.hypot(r, d / 2) + sp; for (const s of [-1, 1]) cassa(copri, x, h + r - Math.sin(a) * l / 2 + .08, z + s * Math.cos(a) * l / 2, w + sp * 2, .2, l + .06, [s * a, 0, 0]); cassa(copri, x, h + r + .1, z, w + sp * 2, .18, .26);
    for (const s of [-1, 1]) { const X = x + s * (w / 2 - .02); tre(m, [X, h, z - d / 2], [X, h, z + d / 2], [X, h + r, z]); }
  }
  const lampione = (x, z) => { tondo('ferro', x, 1.15, z, .07, .05, 2.3, 7); cassa('ferro', x, .12, z, .3, .24, .3); cassa('ferro', x, 2.62, z, .4, .06, .4); for (const a of [-1, 1]) for (const b of [-1, 1]) cassa('ferro', x + a * .15, 2.42, z + b * .15, .04, .4, .04); K.fiamma(sc, x, 2.42, z + .05, .55, 9); };
  const botte = (x, z, y = 0, s = 1) => { tondo('legno', x, y + .4 * s, z, .3 * s, .3 * s, .8 * s, 9); for (const q of [.2, .6]) tondo('ferro', x, y + q * s, z, .33 * s, .33 * s, .06, 9); };
  const cesta = (x, z, y = 0, s = .6, r = 0) => { cassa('legno', x, y + s / 2, z, s, s, s, [0, r, 0]); cassa('legno', x, y + s, z, s * 1.1, .07, s * 1.1, [0, r, 0]); };
  const insegna = (x, y, z, fai) => { cassa('ferro', x, y + .5, z + .4, .07, .07, .9); cassa('legno', x, y, z + .72, .1, .72, .72); fai?.(x + .08, y, z + .72); };

  // ---- fila in fondo
  // la biblioteca: pietra chiara, finestre alte, tetto di ardesia, due leoni che leggono
  casa({ x: -13, z: -9.4, w: 6, d: 3.6, h: 3.9, r: 1.5, m: 'marmo', copri: 'ardesia' }); porta(-13, -7.6, 1.3, 2, true); for (const x of [-15.2, -14.3, -11.7, -10.8]) arco(x, 1.9, -7.6, .55, 1.7); for (const s of [-1, 1]) { cassa('pietra', -13 + s * 1.5, .3, -7, .7, .6, .7); cassa('vermiglio', -13 + s * 1.5, .68, -7, .6, .16, .5); cassa('foglio', -13 + s * 1.5, .8, -7, .54, .1, .44); cassa('cielo', -13 + s * 1.5, .92, -7, .56, .14, .46, [0, .3 * s, 0]); }
  tre('marmo', [-14.6, 3.95, -7.35], [-11.4, 3.95, -7.35], [-13, 5.1, -7.35]); cassa('oro', -13, 4.35, -7.3, .7, .5, .06);
  // il tempio: colonne, scalini, frontone, campanile
  cassa('marmo', -4, .1, -7.2, 6.6, .2, 1.2); cassa('marmo', -4, 2.2, -10, 5.6, 4.4, 4); for (let i = 0; i < 6; i++) { const x = -6.6 + i * 1.04; tondo('bianco', x, 1.95, -7.35, .23, .19, 3.5, 10); cassa('marmo', x, 3.75, -7.35, .56, .2, .56); cassa('marmo', x, .28, -7.35, .56, .2, .56); } cassa('marmo', -4, 4.05, -8.6, 6.3, .4, 3.1); tre('marmo', [-7.15, 4.25, -7.05], [-.85, 4.25, -7.05], [-4, 5.75, -7.05]);
  { const a = Math.atan2(1.5, 3.2), l = 3.75; for (const s of [-1, 1]) cassa('ardesia', -4 + s * 1.65, 5.02, -9.5, l, .2, 5.1, [0, 0, -s * a]); } tondo('oro', -4, 4.8, -7, .34, .34, .08, 14, [Math.PI / 2, 0, 0]); porta(-4, -8, 1.4, 2.5, true); cassa('marmo', -.1, 3.3, -10.2, 1.8, 6.6, 1.8); cassa('nero', -.1, 5.7, -9.28, .8, 1.1, .06); tondo('oro', -.1, 5.7, -9.2, .34, .2, .55, 10); metti('ardesia', new THREE.ConeGeometry(1.5, 1.9, 4), -.1, 7.55, -10.2, 0, Math.PI / 4, 0); for (const s of [-1, 1]) { tondo('pietra', -4 + s * 3.7, .45, -6.5, .3, .2, .9, 8); K.fiamma(sc, -4 + s * 3.7, 1.15, -6.45, .8, 9); }
  // le terme: bassa, cupole di rame, la vasca all'aperto che fuma
  cassa('pietra', 6, .3, -9.7, 6.2, .6, 3.8); cassa('rosa', 6, 1.4, -9.7, 6, 2.3, 3.6); cassa('pietra', 6, 2.6, -9.7, 6.3, .25, 3.9); cupola('rame', 4.4, 2.7, -9.8, 1.35); cupola('rame', 7.6, 2.7, -9.8, 1.35); for (const x of [4.4, 7.6]) { palla('oro', x, 4.15, -9.8, .16); camini.push([x, 4, -9.8]); } porta(4, -7.9, 1.1, 1.8); for (const x of [6, 7.3, 8.5]) arco(x, 1.35, -7.9, .45, .8);
  cassa('marmo', 7.1, .2, -6.35, 3.2, .4, 1.9); cassa('acqua', 7.1, .37, -6.35, 2.7, .1, 1.4); camini.push([6.6, .5, -6.4], [7.7, .5, -6.2]);
  // il teatro: un palco aperto col sipario, e le panche
  cassa('legno', 14, .35, -8.9, 6, .7, 3.4); for (const s of [-1, 1]) { cassa('legno', 14 + s * 2.9, 2.5, -7.5, .25, 3.8, .25); cassa('legno', 14 + s * 2.9, 2.5, -10.4, .25, 3.8, .25); cassa('sipario', 14 + s * 2.2, 2.4, -7.7, 1.3, 3.2, .16); cassa('sipario', 14 + s * 2.85, 2.4, -9, .12, 3.2, 2.8); } cassa('cielo', 14, 2.4, -10.4, 5.8, 3.4, .12); cassa('oro', 14, 4.15, -7.4, 6.3, .35, .2); tre('viola', [10.9, 4.35, -7.4], [17.1, 4.35, -7.4], [14, 5.7, -7.4]); cassa('viola', 14, 4.55, -9, 6.3, .16, 3.5, [.1, 0, 0]); tondo('zucca', 15.3, 2.9, -10.3, .5, .5, .06, 14, [Math.PI / 2, 0, 0]); cassa('siepe', 12.7, 1.2, -10.1, 1.3, 1, .1); for (const [x, m] of [[12.9, 'vermiglio'], [14.6, 'seta']]) { cassa(m, x, 1.15, -9.2, .3, .5, .22); palla('pane', x, 1.55, -9.2, .16); for (const s of [-.1, .1]) cassa('foglio', x + s, 2.9, -9.2, .02, 2.4, .02); }
  for (const z of [-5.5]) for (const x of [12.2, 15.8]) { cassa('legno', x, .42, z, 2.2, .1, .4); for (const s of [-1, 1]) cassa('legno', x + s * .9, .2, z, .12, .4, .34); }

  // ---- fila di mezzo
  // lo speziale: tetto viola, vasi, la fiala appesa
  casa({ x: -14.6, z: -3.1, w: 4, d: 2.8, h: 2.7, r: 1.5, m: 'cielo', copri: 'viola' }); porta(-14.6, -1.7, .95, 1.7); for (const x of [-16, -13.2]) finestra(x, 1.55, -1.7, .75, .85); camino(-13.4, 4, -3.9); insegna(-12.55, 2.3, -1.9, (x, y, z) => { palla('rame', x, y - .08, z, .2); cassa('foglio', x, y + .17, z, .1, .2, .1); }); for (const [x, s] of [[-16.3, 1], [-15.75, .8], [-13.3, 1]]) { tondo('cotto', x, .18 * s, -1.25, .17, .24, .36 * s, 8); palla('foglie', x, .5 * s, -1.25, .24 * s); }
  // la gilda: pietra scura, stendardi, la bacheca accanto alla porta
  casa({ x: -7.4, z: -3.4, w: 5.4, d: 3.2, h: 3.7, r: 1.5, m: 'scura', copri: 'ardesia', piani: 2 }); porta(-8.4, -1.8, 1.4, 2, true); for (const x of [-9.3, -7.4, -5.5]) finestra(x, 2.9, -1.8, .7, .7); for (const x of [-9.75, -7.15]) { cassa('vermiglio', x, 1.75, -1.66, .5, 1.3, .06); cassa('oro', x, 1.85, -1.61, .22, .22, .04, [0, 0, .78]); }
  for (const x of [-6.35, -4.85]) cassa('legno', x, .85, -1.35, .13, 1.7, .13); cassa('legno', -5.6, 1.15, -1.35, 1.5, .95, .1); cassa('cotto', -5.6, 1.78, -1.3, 1.9, .1, .5, [.3, 0, 0]); [[-.5, 1.35, .1], [0, 1.2, -.08], [.45, 1.38, .05], [.35, .95, -.12], [-.35, .92, -.05]].forEach(([a, y, r]) => cassa('foglio', -5.6 + a, y, -1.28, .3, .34, .03, [0, 0, r]));
  // il fabbro: la forgia sotto la tettoia
  casa({ x: 15.6, z: -3.2, w: 3.6, d: 3, h: 2.7, r: 1.4, m: 'scura', copri: 'cotto' }); finestra(15.6, 1.5, -1.7, .8, .8); camino(16.6, 4, -3.9, 1.6); for (const x of [11.4, 13.5]) cassa('legno', x, 1.15, -1.2, .18, 2.3, .18); cassa('cotto', 12.5, 2.5, -2.6, 2.7, .18, 3.4, [.16, 0, 0]); cassa('scura', 12.4, .5, -3.7, 1.7, 1, 1.2); cassa('brace', 12.4, 1.02, -3.55, 1.1, .1, .75); cassa('scura', 12.4, 1.9, -4.1, 1.3, 1.2, .5); cassa('legno', 12.2, .28, -2, .5, .56, .5); cassa('ferro', 12.2, .68, -2, .85, .24, .34);
  { const l = new THREE.PointLight(0xff8a3a, 14, 7); l.position.set(12.4, 1.6, -2.9); sc.add(l); } cassa('legno', 14.9, 1, -1.5, 1.5, .1, .14); for (let i = 0; i < 4; i++) { cassa('ferro', 14.4 + i * .36, .72, -1.42, .08, 1.05, .05, [.12, 0, 0]); cassa('oro', 14.4 + i * .36, 1.22, -1.46, .26, .06, .07); }
  // il mercato: quattro banchi con le tende
  const banco = (x, z, tenda, merci) => { cassa('legno', x, .4, z, 1.9, .8, .85); cassa('legno', x, .83, z + .05, 2.05, .08, 1.05); for (const a of [-1, 1]) for (const b of [-.5, .5]) cassa('legno', x + a * .95, 1.05, z + b, .08, 2.1, .08); cassa(tenda, x, 2.18, z + .1, 2.3, .08, 1.7, [.22, 0, 0]); cassa(tenda, x, 1.86, z + .94, 2.3, .26, .05); merci.forEach((m, i) => { const X = x - .7 + i * .47; cassa('legno', X, .92, z + .1, .4, .14, .6); for (const [a, b] of [[-.1, -.15], [.1, 0], [-.08, .18]]) palla(m, X + a, 1.05, z + .1 + b, .11); }); };
  banco(3.6, -4.6, 'tendaRossa', ['mela', 'zucca', 'foglie', 'mela']); banco(6.5, -4.6, 'tendaBlu', ['pane', 'pane', 'bianco', 'zucca']); banco(9.3, -4.4, 'tendaVerde', ['foglie', 'mela', 'seta', 'foglie']); banco(8.4, -1.3, 'tendaRossa', ['seta', 'oro', 'seta', 'vermiglio']); cesta(2.1, -4.3, 0, .55, .3); cesta(16.9, -1, 0, .6, .5); botte(5, -4.8, 0, .9);

  // la fontana
  tondo('marmo', 0, .25, .4, 1.55, 1.5, .5, 16); tondo('acqua', 0, .47, .4, 1.3, 1.3, .1, 16); tondo('marmo', 0, .9, .4, .3, .22, 1.3, 10); tondo('marmo', 0, 1.55, .4, .2, .75, .2, 12); tondo('acqua', 0, 1.66, .4, .62, .62, .06, 12); cassa('marmo', 0, 2.1, .4, .3, .9, .26); palla('marmo', 0, 2.68, .4, .2); for (const s of [-1, 1]) cassa('acqua', s * .72, 1.05, .4, .07, 1.1, .1);

  // ---- fila davanti
  // la locanda: due piani a travi, i tavoli fuori
  casa({ x: -13, z: 4.6, w: 6.2, d: 3.4, h: 3.5, r: 1.6, travi: true, piani: 2 }); porta(-13, 6.3, 1.2, 1.8); for (const x of [-15.2, -10.8]) finestra(x, 1.25, 6.3, .95, .8); for (const x of [-15.2, -13, -10.8]) finestra(x, 2.75, 6.3, .7, .65); camino(-15, 5, 3.9, 1.6); insegna(-11.75, 2.2, 6.2, (x, y, z) => { tondo('oro', x, y, z, .15, .15, .34, 8); cassa('oro', x, y, z + .2, .05, .2, .1); }); botte(-16.4, 6.9); botte(-15.8, 7, 0, .85); 
  { const x = -9.4, z = 7.6; tondo('legno', x, .7, z, .5, .5, .08, 12); tondo('legno', x, .35, z, .1, .1, .7, 7); for (const s of [-1, 1]) tondo('legno', x + s * .8, .22, z + .1, .2, .2, .44, 8); for (const [a, b] of [[-.15, .1], [.2, -.1]]) tondo('oro', x + a, .84, z + b, .07, .07, .2, 7); }
  // la bisca: bassa, storta, tende tirate e il dado gigante sull'insegna
  casa({ x: -4.4, z: 4.9, w: 4.4, d: 2.8, h: 2.5, r: 1.2, m: 'rosa', copri: 'viola' }); porta(-4.9, 6.3, 1, 1.7); finestra(-3.2, 1.4, 6.3, .9, .8); cassa('sipario', -3.42, 1.4, 6.38, .34, .74, .03); cassa('sipario', -2.98, 1.4, 6.38, .34, .74, .03); cassa('bianco', -4.9, 2.62, 6.75, .72, .72, .72, [.2, .5, 0]); for (const [a, b] of [[-.18, .18], [.18, -.18], [0, 0], [-.18, -.18], [.18, .18]]) cassa('nero', -4.72 + a * .88, 2.62 + b, 7.1 - a * .48, .1, .1, .06, [0, .5, 0]); botte(-6.3, 6.75, 0, .85); cesta(-2.4, 6.8, 0, .5, .4);
  // il cortile d'armi: steccato, fantocci, bersaglio
  const steccato = (x0, z0, x1, z1) => { const l = Math.hypot(x1 - x0, z1 - z0), n = Math.round(l / .9), a = -Math.atan2(z1 - z0, x1 - x0); for (let i = 0; i <= n; i++) cassa('legno', x0 + (x1 - x0) * i / n, .42, z0 + (z1 - z0) * i / n, .14, .85, .14); for (const y of [.35, .7]) cassa('legno', (x0 + x1) / 2, y, (z0 + z1) / 2, l, .09, .07, [0, a, 0]); };
  steccato(1.8, 2.8, 7.5, 2.8); steccato(1.8, 2.8, 1.8, 5.6); steccato(7.5, 2.8, 7.5, 5.6); for (const x of [2.8, 4.3]) { tondo('legno', x, .8, 3.7, .08, .08, 1.6, 7); cassa('pane', x, 1.05, 3.7, .5, .8, .36); cassa('legno', x, 1.25, 3.7, 1.2, .1, .1); palla('pane', x, 1.7, 3.7, .22); } for (const s of [-1, 1]) cassa('legno', 6.3 + s * .4, .7, 3.4, .1, 1.5, .1, [-.12, 0, 0]); for (const [r, m, z] of [[.62, 'bianco', 3.5], [.44, 'vermiglio', 3.54], [.26, 'bianco', 3.58], [.12, 'vermiglio', 3.62]]) tondo(m, 6.3, 1.1, z, r, r, .06, 16, [Math.PI / 2 - .12, 0, 0]);
  cassa('legno', 7.05, .55, 5.1, .16, 1.1, .9); for (let i = 0; i < 3; i++) cassa('ferro', 6.92, .75, 4.8 + i * .3, .05, 1.1, .08);
  // il giardino: siepi, laghetto, panchina
  for (const [x, z, w, d] of [[13, 2.8, 9, .5], [17.4, 5.5, .5, 5.2], [8.5, 6.9, .5, 2.4]]) cassa('siepe', x, .4, z, w, .8, d); tondo('pietra', 14.4, .1, 6.2, 1.75, 1.65, .2, 16); tondo('acqua', 14.4, .19, 6.2, 1.5, 1.5, .08, 16); for (const [x, z] of [[13.8, 6.4], [15, 5.8]]) tondo('foglie', x, .25, z, .2, .2, .03, 8); cassa('legno', 11.2, .42, 5.6, 1.6, .1, .45); cassa('legno', 11.2, .75, 5.38, 1.6, .45, .08); for (const s of [-1, 1]) cassa('legno', 11.2 + s * .65, .2, 5.6, .1, .4, .4);

  // ---- il resto della città: case in fila oltre le strade, e le mura con due torri
  const mura = ['inton', 'rosa', 'cielo', 'inton', 'scura'], tetti = ['cotto', 'ardesia', 'cotto', 'rame', 'cotto'];
  for (let i = 0; i < 9; i++) { const x = -26 + i * 6.4 + (hash(i, 3) - .5), h = 3.4 + hash(i, 8) * 1.8, w = 4.6 + hash(i, 5) * 1.2, z = -14.2 - hash(i, 9) * .8; casa({ x, z, w, d: 3, h, r: 1.6, m: mura[i % 5], copri: tetti[(i * 3 + 1) % 5], travi: i % 3 === 0, piani: 2 }); for (const s of [-1, 1]) finestra(x + s * w * .24, h - .75, z + 1.5, .6, .7); if (i % 2) camino(x + 1.2, h + 1.6, z - .6, 1.3); }
  for (const [x, z, i] of [[-21.4, -8, 1], [-21.8, -2.4, 0], [-21.2, 3.2, 3], [21.6, -8.4, 2], [21.8, -2.6, 0], [21.4, 3, 1]]) { casa({ x, z, w: 4, d: 3.2, h: 3 + hash(i, 1), r: 1.5, m: mura[i], copri: tetti[(i + 2) % 5], travi: i === 0 }); porta(x - .8, z + 1.6, .9, 1.7); finestra(x + .9, 1.6, z + 1.6, .8, .8); }
  cassa('pietra', 0, 2.6, -17.6, 60, 5.2, 1.2); for (let i = 0; i < 38; i++) cassa('pietra', -29.4 + i * 1.6, 5.5, -17.2, .8, .7, .5); for (const x of [-18, 0, 18]) { tondo('pietra', x, 3.6, -17.3, 1.9, 1.7, 7.2, 12); tondo('pietra', x, 7.3, -17.3, 2, 2, .5, 12); metti('ardesia', new THREE.ConeGeometry(2.2, 2.6, 12), x, 8.8, -17.3); }
  for (const [x, z] of [[-9.9, .9], [3.6, .9], [-3.4, -4.6], [10.4, 1.4], [-17.4, .6], [-7.5, 7.9], [1.2, 7.6], [17.4, -.2]]) lampione(x, z);

  // il terreno, tutto piano
  { const g = new THREE.PlaneGeometry(EX1 - EX0, EZ1 - EZ0); g.rotateX(-Math.PI / 2); const o = new THREE.Mesh(g, L(trama(suolo()))); o.position.set((EX0 + EX1) / 2, 0, (EZ0 + EZ1) / 2); o.receiveShadow = true; sc.add(o); }
  for (const k in pezzi) { const q = pezzi[k], g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(q.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(q.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(q.u, 2)); const o = new THREE.Mesh(g, mat[k]); o.castShadow = o.receiveShadow = !['vetro', 'brace', 'nero'].includes(k); sc.add(o); }

  // alberi in giardino e fuori
  const piante = {}, pianta = (n, x, z, s = 1) => (piante[n] ??= []).push([x, z, s]);
  for (const [n, x, z, s] of [['betulla_1', 9.6, 3.7, .9], ['latifoglia_2', 16.5, 3.8, 1], ['cespuglio_fiori_1', 12.6, 7.6, .9], ['cespuglio_fiori_1', 16.4, 7.7, .9], ['cespuglio_1', 9.4, 7.4, .8], ['felci_1', 13, 5, .6], ['quercia_1', -24, 9, 1.2], ['latifoglia_1', 24, 8.4, 1.2], ['conifera_1', -27.5, 5, 1.2], ['conifera_3', 27, 3.4, 1.2], ['latifoglia_2', -19.6, 11.8, 1.1], ['latifoglia_1', 20, 11.6, 1.1], ['cespuglio_2', -20.5, 7.4, 1], ['cespuglio_1', 20.6, 6.6, 1]]) pianta(n, x, z, s);
  const Q0 = new THREE.Quaternion(), col = new THREE.Color();
  await Promise.all(Object.keys(piante).map(async n => {
    const c = await immagine(n), d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let piede = c.height;
    for (let y = c.height; y--;) { let k = 0; for (let x = 0; x < c.width; x++) if (d[(y * c.width + x) * 4 + 3] > 128) k++; if (k > 2) { piede = y + 1; break; } }
    const w = c.width / T, h = c.height / T, g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2 - (c.height - piede) / T, 0); const l = piante[n], a = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), l.length);
    l.forEach(([x, z, s], i) => { a.setMatrixAt(i, M.compose(new THREE.Vector3(x, 0, z), Q0, new THREE.Vector3(s, s, s))); a.setColorAt(i, col.setScalar(.82 + hash(i, 7) * .15)); }); sc.add(a);
  }));
  return { camini, mat };
}
