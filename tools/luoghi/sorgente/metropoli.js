// Le città maggiori: una scena per ognuna. I dodici edifici sono disegnati qui una volta sola, ognuno riconoscibile da lontano; dove stanno, i colori,
// i tetti, il terreno, quello che c'è in mezzo e quello che c'è intorno cambiano da una città all'altra (piante.js).
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, scegli, tela, trama } from './pixel.js';
import { CITTA, EDIFICI, pianta } from './piante.js';
const EX0 = -33, EX1 = 33, EZ0 = -19, EZ1 = 14, X0 = -21, X1 = 21, Z0 = -11, Z1 = 9;
export const METROPOLI = id => ({
  X0, X1, Z0, Z1, FOSSA: { x0: -99, x1: -98, z0: -99, z1: -98 }, PEDANA: { x1: -99, z1: -99 }, TELA: { x: 99, z: 99, r: 1 }, LAMPADARIO: { x: 99, z: 99, r: 1, y: 3 }, COLONNE: [],
  altezza: () => 0, inFossa: () => false, ostacoli: [], sfondo: 0xc6cfc4, nebbia: [0xc6cfc4, .01], parole: { appeso: '', cade: '', vuoto: '' }, costruisci: K => costruisci(K, id)
});
const tav = (...h) => h.map(rgb);
const LEGNO = tav('#2f1d14', '#4a2f1e', '#66452b', '#836039');
/** I colori, dal più scuro al più chiaro: piante.js li chiama per nome. */
const TINTE = {
  pietra: tav('#4b454d', '#645c61', '#7f7573', '#9c9088', '#b5a99d'), marmo: tav('#8d8794', '#a9a3ab', '#c2bcbf', '#d8d2cd', '#eae4da'), scuro: tav('#2b2230', '#40313f', '#59434a', '#735854', '#8c6e60'), basalto: tav('#22242c', '#32353f', '#454953', '#5b606a', '#737883'), nebbia: tav('#465058', '#5e6a72', '#7a868c', '#96a2a6', '#b2bcbe'), fuliggine: tav('#17131b', '#251d29', '#362a39', '#4a3a4a', '#60505c'),
  crema: tav('#8a7050', '#a58a63', '#bfa378', '#d3b98d', '#e2cba1'), rosa: tav('#7e4a40', '#985e50', '#b07462', '#c48a75', '#d4a08a'), cielo: tav('#46586e', '#587089', '#6d88a1', '#86a0b4', '#a0b7c4'), neve: tav('#9a978f', '#b8b4aa', '#d2cec2', '#e4e0d4', '#f2efe4'), menta: tav('#4c6e5e', '#628674', '#7c9f8b', '#97b6a2', '#b3ccba'), lavanda: tav('#54486c', '#6b5e86', '#85779f', '#9f92b6', '#bab0cb'),
  sangue: tav('#38121a', '#541c22', '#722a2c', '#903c38', '#a95248'), ocra: tav('#6e4c24', '#8a6230', '#a67a3e', '#c09352', '#d5ad6c'), sabbia: tav('#8a6e4a', '#a08257', '#b59768', '#c8ab7b', '#d8bf92'), pelle: tav('#4c3324', '#66482f', '#81603e', '#9b7850', '#b39166'), legnoso: LEGNO,
  cotto: tav('#5a2a20', '#7c3b2a', '#9c5036', '#b86845', '#cf835a'), ardesia: tav('#232c40', '#33405a', '#465674', '#5c6f8c', '#7588a2'), rame: tav('#1f3a34', '#2c524a', '#3f6d61', '#56897a', '#70a593'), viola: tav('#33203f', '#4a3059', '#644374', '#7f5a8e', '#9a76a6'), giada: tav('#12403c', '#1c5a50', '#2a7766', '#3e957c', '#5cb296'), muschio: tav('#2c3a1a', '#3e5024', '#546a30', '#6c8440', '#869d56'),
  oro: tav('#6a4312', '#8c5e1a', '#b07e28', '#cf9e40', '#e6bf66'), paglia: tav('#5e4a22', '#7c652f', '#9c8240', '#b99e56', '#d2ba74'), ciottoli: tav('#575049', '#71675d', '#8a7e71', '#a29584', '#b9ac98')
};
const ERBA = tav('#34521f', '#40642a', '#4d7631', '#5b8839', '#6f9c45'), SECCA = tav('#5c5426', '#6e6530', '#81783b', '#948a48', '#a89d5a'), SPENTA = tav('#2e3a34', '#394841', '#46574d', '#54665a', '#657769');
/** Com'è fatta la gente di ogni razza quando costruisce: quanto sono ripidi i tetti, che prato c'è fuori, che alberi crescono. */
const STILI = {
  umani: { falda: 1, prato: ERBA, alberi: ['latifoglia_2', 'betulla_1', 'quercia_1', 'latifoglia_1'] }, nani: { falda: .6, prato: SPENTA, alberi: ['conifera_1', 'conifera_3', 'conifera_2', 'masso_2'] }, tiefling: { falda: 1.45, prato: SPENTA, alberi: ['morto_1', 'morto_2', 'conifera_2', 'morto_1'] },
  dragonidi: { falda: .45, prato: SECCA, alberi: ['latifoglia_4', 'cespuglio_3', 'morto_2', 'masso_1'] }, gnomi: { falda: 1.25, prato: ERBA, alberi: ['betulla_1', 'latifoglia_4', 'conifera_3', 'betulla_1'] }, halfling: { falda: .8, prato: ERBA, alberi: ['quercia_1', 'quercia_2', 'latifoglia_1', 'betulla_1'] },
  orchi: { falda: 1.15, prato: SECCA, alberi: ['morto_2', 'conifera_1', 'masso_3', 'morto_1'] }, elfi: { falda: 1.35, prato: ERBA, alberi: ['betulla_1', 'latifoglia_2', 'betulla_1', 'latifoglia_4'] }
};
const nel = (q, x, z, m = 0) => x > q[0] - m && x < q[1] + m && z > q[2] - m && z < q[3] + m;
/** Il terreno: lastre, terra battuta o prato con i sentieri; sabbia nel cortile d'armi, erba in giardino e fuori, le pietre in tondo attorno a quello che sta in mezzo. */
const suolo = (c, p, STILE) => {
  const V = TINTE[c.suolo[1]], come = c.suolo[0], [gx, gz] = p.porte.giardino, [ax, az] = p.porte.cortile, [cx, cz] = p.centro, prati = [[gx - 3.1, gx + 6.2, gz - 3.8, gz + 1.7], [EX0, p.x0 - .6, EZ0, EZ1], [p.x1 + .6, EX1, EZ0, EZ1], [EX0, EX1, 10.4, EZ1]];
  const vie = [[EX0, EX1, -6.7, -4.7], [p.x0, p.x1, .5, 2.7], [p.x0, p.x1, 7, 9]], porte = Object.values(p.porte), SAB = TINTE.sabbia;
  return tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
    const x = EX0 + px / T, z = EZ0 + py / T, mosso = (vn(px / 9, py / 9) - .5) * .5, grana = hash(px >> 1, py >> 1);
    if (p.mare !== null && (x - p.mare) * Math.sign(p.mare) > 0) return scegli(PROFONDO, vn(px / 40, py / 14) * .7 + grana * .2);
    if (p.canale !== null && Math.abs(x - p.canale) < .8) return scegli(PROFONDO, vn(px / 14, py / 40) * .7 + grana * .2);
    const fuori = prati.findIndex(q => nel(q, x + mosso, z + mosso)), d = Math.hypot(x - cx, (z - cz) * 1.1);
    const erba = () => { const n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + grana * .22; return hash(px, py + 999) > .9975 ? tav('#e8d9a0', '#d98f9a', '#cfd4ee')[px % 3] : scegli(fuori === 0 ? ERBA : STILE.prato, n); };
    if (fuori >= 0) { if (fuori === 0 && Math.abs(z - gz + 2.5 - Math.sin(x * .7) * .25) < .55) return scegli(SAB, .3 + grana * .5); return erba(); }
    if (nel([ax - 2.7, ax + 2.8, az - 2.1, az + 2.2], x + mosso * .4, z + mosso * .4)) return scegli(SAB, vn(px / 17, py / 11) * .5 + grana * .4);
    if (d < 4.2 && come !== 'terra') { const r = Math.floor(d * 2.6), a = Math.atan2(z - cz, x - cx) * (r + 1) * 1.6, fa = a - Math.floor(a), fr = d * 2.6 - r; if (fr < .12 || fa < .08) return V[0]; return scegli(V, .42 + hash(Math.floor(a) + 50, r) * .4 + (r % 4 === 3 ? -.25 : 0) + grana * .1); }
    if (come === 'terra') { const k = vn(px / 52, py / 40) * .5 + vn(px / 11 + 7, py / 9) * .22 + grana * .24, solco = Math.abs(Math.sin(z * 5 + vn(px / 60, 3) * 5)) < .12 && vie.some(q => nel(q, x, z)) ? -.18 : 0; if (hash(px >> 2, py >> 2) > .985) return TINTE.pietra[2 + (px & 1)]; return scegli(V, k + solco); }
    if (come === 'prato' && !vie.some(q => nel(q, x + mosso, z + mosso)) && !porte.some(([a, b]) => Math.abs(x - a + mosso) < .8 && Math.abs(z - b) < 1.6) && Math.abs(x - p.ingresso[0] + mosso) > .9) return erba();
    const r = Math.floor(py / 16), o = (r & 1) * 11, b = Math.floor((px + o) / 22), fx = (px + o) % 22, fy = py % 16; if (fx < 1 || fy < 1) return V[0];
    return scegli(V, .28 + hash(b, r) * .42 + (fy < 3 ? .1 : 0) + grana * .1 + (vn(px / 60, py / 60) - .5) * .4);
  });
};
const PROFONDO = tav('#1f4a5c', '#2a6074', '#37788c', '#4c93a4');
const mattoni = p => tela(64, 64, (x, y) => { const r = y >> 3, o = (r & 1) * 8, b = Math.floor((x + o) / 16), fx = (x + o) % 16, fy = y & 7; let k = .42 + hash(b % 4, r) * .3 + hash(x >> 1, y >> 1) * .12; if (!fy) k += .18; if (fy === 7 || fx === 15) k = .12; return scegli(p, k); });
const muro = p => tela(64, 64, (x, y) => { let k = .42 + vn(x / 11, y / 9) * .35 + hash(x >> 1, y >> 1) * .16; if (vn(x / 7 + 20, y / 6) > .84) k -= .3; return scegli(p, k); });
const assi = () => tela(32, 32, (x, y) => { let k = .45 + hash(0, y >> 3) * .2 + vn(x / 9, y * 1.3) * .35; if (y % 8 === 7) k = 0; return scegli(LEGNO, k); });
const tegole = p => tela(64, 64, (x, y) => { const r = Math.floor(y / 8), fx = (x + (r & 1) * 4) % 8, fy = y % 8; let k = .72 - fy * .05 + hash((x + (r & 1) * 4) >> 3, r) * .25 - Math.abs(fx - 3.5) * .06; if (fy === 7) k = .05; return scegli(p, k); });
const righe = (a, b) => tela(32, 32, (x, y) => (x >> 3) & 1 ? [...rgb(a)].map(v => v - hash(x >> 1, y >> 1) * 14) : [...rgb(b)].map(v => v - hash(x >> 1, y >> 1) * 14));

const immagine = n => new Promise((ok, no) => { const im = new Image(); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d', { willReadFrequently: true }).drawImage(im, 0, 0); ok(c); }; im.onerror = () => no(new Error('Manca ' + n)); im.src = `natura/${n}.png`; });
async function costruisci(K, id) {
  const c = CITTA[id], p = pianta(id), STILE = STILI[c.razza], { sc, L } = K, tinta = (q, o = {}) => new THREE.MeshLambertMaterial({ color: q, side: 2, ...o }), M2 = q => L(trama(q, true), { side: 2 });
  const parete = n => n === 'legnoso' ? assi() : muro(TINTE[n]), tetto = n => tegole(TINTE[n]);
  const mat = { pietra: M2(mattoni(TINTE[c.pietra])), marmo: M2(mattoni(TINTE[c.muri[4]])), scura: M2(c.muri[3] === 'legnoso' ? assi() : mattoni(TINTE[c.muri[3]])), legno: M2(assi()), inton: M2(parete(c.muri[0])), rosa: M2(parete(c.muri[1])), cielo: M2(parete(c.muri[2])), cotto: M2(tetto(c.tetti[0])), ardesia: M2(tetto(c.tetti[1])), rame: M2(tetto(c.tetti[2])), viola: M2(tetto(c.tetti[3])),
    tendaRossa: M2(righe('#b5382f', '#ead9b8')), tendaBlu: M2(righe('#3b5f8f', '#ead9b8')), tendaVerde: M2(righe('#4c7a45', '#ead9b8')), sipario: M2(righe('#8f1f2a', '#6f1522')),
    zanna: tinta(0xe6d8b4), ferro: tinta(0x5a5866), oro: tinta(0xd6a54a), foglio: tinta(0xe8dcb8), bianco: tinta(0xf0eae0), siepe: tinta(0x47702f), foglie: tinta(0x5d8a3c), vermiglio: tinta(0xb53a2c), mela: tinta(0xc8502f), zucca: tinta(0xdb8a35), pane: tinta(0xcf9a55), seta: tinta(0x7f5a8e), acqua: tinta(0x4f9fb8, { emissive: 0x0c2a36 }),
    nero: new THREE.MeshBasicMaterial({ color: 0x0a0608 }), vetro: new THREE.MeshBasicMaterial({ color: 0x20263a }), brace: new THREE.MeshBasicMaterial({ color: 0xff7a30 }) };
  mat.brace.color.setRGB(3.2, 1.1, .3);
  // ogni pezzo finisce in una sola mesh per materiale; OX e OZ spostano l'edificio che si sta disegnando
  let OX = 0, OZ = 0;
  let pezzi = {};
  const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), E = new THREE.Euler();
  function metti(m, g, x, y, z, rx = 0, ry = 0, rz = 0, uv = 2) {
    g = g.index ? g.toNonIndexed() : g; const p = g.attributes.position, n = g.attributes.normal, u = g.attributes.uv;
    if (uv) for (let i = 0; i < p.count; i++) { const ax = Math.abs(n.getX(i)) > .6, ay = Math.abs(n.getY(i)) > .6; u.setXY(i, (ax ? p.getZ(i) + z : p.getX(i) + x) / uv, (ay ? p.getZ(i) + z : p.getY(i) + y) / uv); }
    g.applyMatrix4(M.compose(new THREE.Vector3(x + OX, y, z + OZ), Q.setFromEuler(E.set(rx, ry, rz)), new THREE.Vector3(1, 1, 1)));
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
  const camini = [], fumo = (x, y, z) => camini.push([x + OX, y, z + OZ]), fiamma = (x, y, z, s, f) => K.fiamma(sc, x + OX, y, z + OZ, s, f), camino = (x, y, z, h = 1.4) => { cassa('pietra', x, y, z, .6, h, .6); cassa('scura', x, y + h / 2, z, .76, .16, .76); fumo(x, y + h / 2 + .1, z); };
  // palazzo di città: zoccolo di pietra, cantonali, cornice tra i piani, tetto a due falde col colmo da sinistra a destra
  function casa({ x, z, w, d, h, r, m = 'inton', copri = 'cotto', travi = false, piani = 1, sp = .35 }) {
    r *= STILE.falda;
    cassa('pietra', x, .3, z, w + .16, .6, d + .16); cassa(m, x, h / 2 + .2, z, w, h - .4, d); const F = z + d / 2;
    for (const s of [-1, 1]) cassa(travi ? 'legno' : 'pietra', x + s * (w / 2 - .05), h / 2, F, .28, h, .14); cassa(travi ? 'legno' : 'pietra', x, h - .06, F, w + .2, .22, .24); if (piani > 1) cassa(travi ? 'legno' : 'pietra', x, h / 2 + .15, F, w, .16, .14);
    if (travi) for (let i = 1; i < 4; i++) cassa('legno', x - w / 2 + i * w / 4, h * .76, F, .12, h * .48, .1);
    const a = Math.atan2(r, d / 2), l = Math.hypot(r, d / 2) + sp; for (const s of [-1, 1]) cassa(copri, x, h + r - Math.sin(a) * l / 2 + .08, z + s * Math.cos(a) * l / 2, w + sp * 2, .2, l + .06, [s * a, 0, 0]); cassa(copri, x, h + r + .1, z, w + sp * 2, .18, .26);
    for (const s of [-1, 1]) { const X = x + s * (w / 2 - .02); tre(m, [X, h, z - d / 2], [X, h, z + d / 2], [X, h + r, z]); }
    colmo[c.razza]?.(x, h + r + .15, z, w + sp * 2, h, d);
  }
  const lampione = (x, z) => { tondo('ferro', x, 1.15, z, .07, .05, 2.3, 7); cassa('ferro', x, .12, z, .3, .24, .3); cassa('ferro', x, 2.62, z, .4, .06, .4); for (const a of [-1, 1]) for (const b of [-1, 1]) cassa('ferro', x + a * .15, 2.42, z + b * .15, .04, .4, .04); fiamma(x, 2.42, z + .05, .55, 9); };
  const botte = (x, z, y = 0, s = 1) => { tondo('legno', x, y + .4 * s, z, .3 * s, .3 * s, .8 * s, 9); for (const q of [.2, .6]) tondo('ferro', x, y + q * s, z, .33 * s, .33 * s, .06, 9); };
  const cesta = (x, z, y = 0, s = .6, r = 0) => { cassa('legno', x, y + s / 2, z, s, s, s, [0, r, 0]); cassa('legno', x, y + s, z, s * 1.1, .07, s * 1.1, [0, r, 0]); };
  const insegna = (x, y, z, fai) => { cassa('ferro', x, y + .5, z + .4, .07, .07, .9); cassa('legno', x, y, z + .72, .1, .72, .72); fai?.(x + .08, y, z + .72); };
  // quello che ogni razza mette in cima alle case
  const punta = (m, x, y, z, r, h, giro = 0, s = 7) => metti(m, new THREE.ConeGeometry(r, h, s), x, y, z, 0, 0, giro);
  const colmo = {
    nani: (x, y, z, w) => { for (const s of [-1, 1]) cassa('pietra', x + s * (w / 2 - .1), y, z, .34, .5, .5); },
    tiefling: (x, y, z, w) => { for (const s of [-1, 1]) { punta('ferro', x + s * (w / 2 - .1), y + .5, z, .1, 1.1, -s * .35); punta('ferro', x + s * (w / 2 - .5), y + .25, z, .07, .6); } },
    dragonidi: (x, y, z, w, h, d) => { const n = Math.round(w / .8); for (let i = 0; i <= n; i++) cassa('pietra', x - w / 2 + i * w / n, h + .25, z + d / 2 + .12, .36, .5, .24); palla('oro', x, y + .2, z, .28); },
    gnomi: (x, y, z, w) => { const X = x + w * .28; tondo('ferro', X, y + .35, z, .05, .05, .9, 6); for (const a of [0, .785, 1.571, 2.356]) cassa('oro', X, y + .85, z + .06, .9, .12, .06, [0, 0, a]); tondo('oro', X, y + .85, z + .08, .3, .3, .08, 12, [Math.PI / 2, 0, 0]); },
    halfling: (x, y, z, w) => { for (const s of [-.3, 0, .3]) palla('foglie', x + s * w, y - .05, z + .1, .22); },
    orchi: (x, y, z, w) => { for (const s of [-1, 1]) { punta('zanna', x + s * (w / 2 + .15), y + .35, z, .14, 1.1, -s * .7); cassa('legno', x + s * (w / 2 - .1), y + .1, z, .1, 1.5, .1, [.7, 0, 0]); cassa('legno', x + s * (w / 2 - .1), y + .1, z, .1, 1.5, .1, [-.7, 0, 0]); } },
    elfi: (x, y, z, w) => { for (const s of [-1, 1]) { punta('bianco', x + s * (w / 2 - .1), y + .55, z, .09, 1.3); palla('oro', x + s * (w / 2 - .1), y + 1.2, z, .1); } }
  };
  const EDILE = {
    // pietra chiara, finestre alte, due leoni che leggono
    biblioteca() {
    casa({ x: -13, z: -9.4, w: 6, d: 3.6, h: 3.9, r: 1.5, m: 'marmo', copri: 'ardesia' }); porta(-13, -7.6, 1.3, 2, true); for (const x of [-15.2, -14.3, -11.7, -10.8]) arco(x, 1.9, -7.6, .55, 1.7); for (const s of [-1, 1]) { cassa('pietra', -13 + s * 1.5, .3, -7, .7, .6, .7); cassa('vermiglio', -13 + s * 1.5, .68, -7, .6, .16, .5); cassa('foglio', -13 + s * 1.5, .8, -7, .54, .1, .44); cassa('cielo', -13 + s * 1.5, .92, -7, .56, .14, .46, [0, .3 * s, 0]); }
    tre('marmo', [-14.6, 3.95, -7.35], [-11.4, 3.95, -7.35], [-13, 5.1, -7.35]); cassa('oro', -13, 4.35, -7.3, .7, .5, .06);
    },
    // colonne, scalini, frontone, campanile
    tempio() {
    cassa('marmo', -4, .1, -7.2, 6.6, .2, 1.2); cassa('marmo', -4, 2.2, -10, 5.6, 4.4, 4); for (let i = 0; i < 6; i++) { const x = -6.6 + i * 1.04; tondo('bianco', x, 1.95, -7.35, .23, .19, 3.5, 10); cassa('marmo', x, 3.75, -7.35, .56, .2, .56); cassa('marmo', x, .28, -7.35, .56, .2, .56); } cassa('marmo', -4, 4.05, -8.6, 6.3, .4, 3.1); tre('marmo', [-7.15, 4.25, -7.05], [-.85, 4.25, -7.05], [-4, 5.75, -7.05]);
    { const a = Math.atan2(1.5, 3.2), l = 3.75; for (const s of [-1, 1]) cassa('ardesia', -4 + s * 1.65, 5.02, -9.5, l, .2, 5.1, [0, 0, -s * a]); } tondo('oro', -4, 4.8, -7, .34, .34, .08, 14, [Math.PI / 2, 0, 0]); porta(-4, -8, 1.4, 2.5, true); cassa('marmo', -.1, 3.3, -10.2, 1.8, 6.6, 1.8); cassa('nero', -.1, 5.7, -9.28, .8, 1.1, .06); tondo('oro', -.1, 5.7, -9.2, .34, .2, .55, 10); metti('ardesia', new THREE.ConeGeometry(1.5, 1.9, 4), -.1, 7.55, -10.2, 0, Math.PI / 4, 0); for (const s of [-1, 1]) { tondo('pietra', -4 + s * 3.7, .45, -6.5, .3, .2, .9, 8); fiamma(-4 + s * 3.7, 1.15, -6.45, .8, 9); }
    },
    // bassa, con le cupole, e la vasca all'aperto che fuma
    terme() {
    cassa('pietra', 6, .3, -9.7, 6.2, .6, 3.8); cassa('rosa', 6, 1.4, -9.7, 6, 2.3, 3.6); cassa('pietra', 6, 2.6, -9.7, 6.3, .25, 3.9); cupola('rame', 4.4, 2.7, -9.8, 1.35); cupola('rame', 7.6, 2.7, -9.8, 1.35); for (const x of [4.4, 7.6]) { palla('oro', x, 4.15, -9.8, .16); fumo(x, 4, -9.8); } porta(4, -7.9, 1.1, 1.8); for (const x of [6, 7.3, 8.5]) arco(x, 1.35, -7.9, .45, .8);
    cassa('marmo', 7.1, .2, -6.35, 3.2, .4, 1.9); cassa('acqua', 7.1, .37, -6.35, 2.7, .1, 1.4); fumo(6.6, .5, -6.4); fumo(7.7, .5, -6.2);
    },
    // un palco aperto col sipario, e le panche
    teatro() {
    cassa('legno', 14, .35, -8.9, 6, .7, 3.4); for (const s of [-1, 1]) { cassa('legno', 14 + s * 2.9, 2.5, -7.5, .25, 3.8, .25); cassa('legno', 14 + s * 2.9, 2.5, -10.4, .25, 3.8, .25); cassa('sipario', 14 + s * 2.2, 2.4, -7.7, 1.3, 3.2, .16); cassa('sipario', 14 + s * 2.85, 2.4, -9, .12, 3.2, 2.8); } cassa('cielo', 14, 2.4, -10.4, 5.8, 3.4, .12); cassa('oro', 14, 4.15, -7.4, 6.3, .35, .2); tre('viola', [10.9, 4.35, -7.4], [17.1, 4.35, -7.4], [14, 5.7, -7.4]); cassa('viola', 14, 4.55, -9, 6.3, .16, 3.5, [.1, 0, 0]); tondo('zucca', 15.3, 2.9, -10.3, .5, .5, .06, 14, [Math.PI / 2, 0, 0]); cassa('siepe', 12.7, 1.2, -10.1, 1.3, 1, .1); for (const [x, m] of [[12.9, 'vermiglio'], [14.6, 'seta']]) { cassa(m, x, 1.15, -9.2, .3, .5, .22); palla('pane', x, 1.55, -9.2, .16); for (const s of [-.1, .1]) cassa('foglio', x + s, 2.9, -9.2, .02, 2.4, .02); }
    for (const z of [-5.5]) for (const x of [12.2, 15.8]) { cassa('legno', x, .42, z, 2.2, .1, .4); for (const s of [-1, 1]) cassa('legno', x + s * .9, .2, z, .12, .4, .34); }
    },
    // i vasi, la fiala appesa
    speziale() {
    casa({ x: -14.6, z: -3.1, w: 4, d: 2.8, h: 2.7, r: 1.5, m: 'cielo', copri: 'viola' }); porta(-14.6, -1.7, .95, 1.7); for (const x of [-16, -13.2]) finestra(x, 1.55, -1.7, .75, .85); camino(-13.4, 4, -3.9); insegna(-12.55, 2.3, -1.9, (x, y, z) => { palla('rame', x, y - .08, z, .2); cassa('foglio', x, y + .17, z, .1, .2, .1); }); for (const [x, s] of [[-16.3, 1], [-15.75, .8], [-13.3, 1]]) { tondo('cotto', x, .18 * s, -1.25, .17, .24, .36 * s, 8); palla('foglie', x, .5 * s, -1.25, .24 * s); }
    },
    // gli stendardi, la bacheca accanto alla porta
    gilda() {
    casa({ x: -7.4, z: -3.4, w: 5.4, d: 3.2, h: 3.7, r: 1.5, m: 'scura', copri: 'ardesia', piani: 2 }); porta(-8.4, -1.8, 1.4, 2, true); for (const x of [-9.3, -7.4, -5.5]) finestra(x, 2.9, -1.8, .7, .7); for (const x of [-9.75, -7.15]) { cassa('vermiglio', x, 1.75, -1.66, .5, 1.3, .06); cassa('oro', x, 1.85, -1.61, .22, .22, .04, [0, 0, .78]); }
    for (const x of [-6.35, -4.85]) cassa('legno', x, .85, -1.35, .13, 1.7, .13); cassa('legno', -5.6, 1.15, -1.35, 1.5, .95, .1); cassa('cotto', -5.6, 1.78, -1.3, 1.9, .1, .5, [.3, 0, 0]); [[-.5, 1.35, .1], [0, 1.2, -.08], [.45, 1.38, .05], [.35, .95, -.12], [-.35, .92, -.05]].forEach(([a, y, r]) => cassa('foglio', -5.6 + a, y, -1.28, .3, .34, .03, [0, 0, r]));
    },
    // la forgia sotto la tettoia
    armaiolo() {
    casa({ x: 15.6, z: -3.2, w: 3.6, d: 3, h: 2.7, r: 1.4, m: 'scura', copri: 'cotto' }); finestra(15.6, 1.5, -1.7, .8, .8); camino(16.6, 4, -3.9, 1.6); for (const x of [11.4, 13.5]) cassa('legno', x, 1.15, -1.2, .18, 2.3, .18); cassa('cotto', 12.5, 2.5, -2.6, 2.7, .18, 3.4, [.16, 0, 0]); cassa('scura', 12.4, .5, -3.7, 1.7, 1, 1.2); cassa('brace', 12.4, 1.02, -3.55, 1.1, .1, .75); cassa('scura', 12.4, 1.9, -4.1, 1.3, 1.2, .5); cassa('legno', 12.2, .28, -2, .5, .56, .5); cassa('ferro', 12.2, .68, -2, .85, .24, .34);
    { const l = new THREE.PointLight(0xff8a3a, 14, 7); l.position.set(12.4 + OX, 1.6, -2.9 + OZ); sc.add(l); } cassa('legno', 14.9, 1, -1.5, 1.5, .1, .14); for (let i = 0; i < 4; i++) { cassa('ferro', 14.4 + i * .36, .72, -1.42, .08, 1.05, .05, [.12, 0, 0]); cassa('oro', 14.4 + i * .36, 1.22, -1.46, .26, .06, .07); } cesta(16.9, -1, 0, .6, .5);
    },
    // quattro banchi con le tende
    mercato() {
    const banco = (x, z, tenda, merci) => { cassa('legno', x, .4, z, 1.9, .8, .85); cassa('legno', x, .83, z + .05, 2.05, .08, 1.05); for (const a of [-1, 1]) for (const b of [-.5, .5]) cassa('legno', x + a * .95, 1.05, z + b, .08, 2.1, .08); cassa(tenda, x, 2.18, z + .1, 2.3, .08, 1.7, [.22, 0, 0]); cassa(tenda, x, 1.86, z + .94, 2.3, .26, .05); merci.forEach((m, i) => { const X = x - .7 + i * .47; cassa('legno', X, .92, z + .1, .4, .14, .6); for (const [a, b] of [[-.1, -.15], [.1, 0], [-.08, .18]]) palla(m, X + a, 1.05, z + .1 + b, .11); }); };
    banco(3.6, -4.6, 'tendaRossa', ['mela', 'zucca', 'foglie', 'mela']); banco(6.5, -4.6, 'tendaBlu', ['pane', 'pane', 'bianco', 'zucca']); banco(9.3, -4.4, 'tendaVerde', ['foglie', 'mela', 'seta', 'foglie']); banco(8.4, -1.3, 'tendaRossa', ['seta', 'oro', 'seta', 'vermiglio']); cesta(2.1, -4.3, 0, .55, .3); botte(5, -4.8, 0, .9);
    },
    // due piani, i tavoli fuori
    osteria() {
    casa({ x: -13, z: 4.6, w: 6.2, d: 3.4, h: 3.5, r: 1.6, travi: true, piani: 2 }); porta(-13, 6.3, 1.2, 1.8); for (const x of [-15.2, -10.8]) finestra(x, 1.25, 6.3, .95, .8); for (const x of [-15.2, -13, -10.8]) finestra(x, 2.75, 6.3, .7, .65); camino(-15, 5, 3.9, 1.6); insegna(-11.75, 2.2, 6.2, (x, y, z) => { tondo('oro', x, y, z, .15, .15, .34, 8); cassa('oro', x, y, z + .2, .05, .2, .1); }); botte(-16.4, 6.9); botte(-15.8, 7, 0, .85); 
    { const x = -9.4, z = 7.6; tondo('legno', x, .7, z, .5, .5, .08, 12); tondo('legno', x, .35, z, .1, .1, .7, 7); for (const s of [-1, 1]) tondo('legno', x + s * .8, .22, z + .1, .2, .2, .44, 8); for (const [a, b] of [[-.15, .1], [.2, -.1]]) tondo('oro', x + a, .84, z + b, .07, .07, .2, 7); }
    },
    // bassa, storta, tende tirate e il dado gigante sull'insegna
    bisca() {
    casa({ x: -4.4, z: 4.9, w: 4.4, d: 2.8, h: 2.5, r: 1.2, m: 'rosa', copri: 'viola' }); porta(-4.9, 6.3, 1, 1.7); finestra(-3.2, 1.4, 6.3, .9, .8); cassa('sipario', -3.42, 1.4, 6.38, .34, .74, .03); cassa('sipario', -2.98, 1.4, 6.38, .34, .74, .03); cassa('bianco', -4.9, 2.62, 6.75, .72, .72, .72, [.2, .5, 0]); for (const [a, b] of [[-.18, .18], [.18, -.18], [0, 0], [-.18, -.18], [.18, .18]]) cassa('nero', -4.72 + a * .88, 2.62 + b, 7.1 - a * .48, .1, .1, .06, [0, .5, 0]); botte(-6.3, 6.75, 0, .85); cesta(-2.4, 6.8, 0, .5, .4);
    },
    // steccato, fantocci, bersaglio
    cortile() {
    const steccato = (x0, z0, x1, z1) => { const l = Math.hypot(x1 - x0, z1 - z0), n = Math.round(l / .9), a = -Math.atan2(z1 - z0, x1 - x0); for (let i = 0; i <= n; i++) cassa('legno', x0 + (x1 - x0) * i / n, .42, z0 + (z1 - z0) * i / n, .14, .85, .14); for (const y of [.35, .7]) cassa('legno', (x0 + x1) / 2, y, (z0 + z1) / 2, l, .09, .07, [0, a, 0]); };
    steccato(1.8, 2.8, 7.5, 2.8); steccato(1.8, 2.8, 1.8, 5.6); steccato(7.5, 2.8, 7.5, 5.6); for (const x of [2.8, 4.3]) { tondo('legno', x, .8, 3.7, .08, .08, 1.6, 7); cassa('pane', x, 1.05, 3.7, .5, .8, .36); cassa('legno', x, 1.25, 3.7, 1.2, .1, .1); palla('pane', x, 1.7, 3.7, .22); } for (const s of [-1, 1]) cassa('legno', 6.3 + s * .4, .7, 3.4, .1, 1.5, .1, [-.12, 0, 0]); for (const [r, m, z] of [[.62, 'bianco', 3.5], [.44, 'vermiglio', 3.54], [.26, 'bianco', 3.58], [.12, 'vermiglio', 3.62]]) tondo(m, 6.3, 1.1, z, r, r, .06, 16, [Math.PI / 2 - .12, 0, 0]);
    cassa('legno', 7.05, .55, 5.1, .16, 1.1, .9); for (let i = 0; i < 3; i++) cassa('ferro', 6.92, .75, 4.8 + i * .3, .05, 1.1, .08);
    },
    // siepi, laghetto, panchina
    giardino() {
    for (const [x, z, w, d] of [[13, 2.8, 9, .5], [17.4, 5.5, .5, 5.2], [8.5, 6.9, .5, 2.4]]) cassa('siepe', x, .4, z, w, .8, d); tondo('pietra', 14.4, .1, 6.2, 1.75, 1.65, .2, 16); tondo('acqua', 14.4, .19, 6.2, 1.5, 1.5, .08, 16); for (const [x, z] of [[13.8, 6.4], [15, 5.8]]) tondo('foglie', x, .25, z, .2, .2, .03, 8); cassa('legno', 11.2, .42, 5.6, 1.6, .1, .45); cassa('legno', 11.2, .75, 5.38, 1.6, .45, .08); for (const s of [-1, 1]) cassa('legno', 11.2 + s * .65, .2, 5.6, .1, .4, .4);
    },
  };
  for (const n in EDILE) { const [x, z] = p.porte[n], [a, b] = EDIFICI[n].a; (OX = x - a, OZ = z - b); EDILE[n](); }

  // ---- in mezzo alla piazza
  const giro = (n, r, f) => { for (let i = 0; i < n; i++) { const a = i / n * 6.283; f(Math.cos(a) * r, Math.sin(a) * r, a); } };
  const CENTRO = {
    fontana() {
    tondo('marmo', 0, .25, 0, 1.55, 1.5, .5, 16); tondo('acqua', 0, .47, 0, 1.3, 1.3, .1, 16); tondo('marmo', 0, .9, 0, .3, .22, 1.3, 10); tondo('marmo', 0, 1.55, 0, .2, .75, .2, 12); tondo('acqua', 0, 1.66, 0, .62, .62, .06, 12); cassa('marmo', 0, 2.1, 0, .3, .9, .26); palla('marmo', 0, 2.68, 0, .2); for (const s of [-1, 1]) cassa('acqua', s * .72, 1.05, 0, .07, 1.1, .1);
    },
    statua() { cassa('marmo', 0, .2, 0, 2.6, .4, 2.2); cassa('marmo', 0, .9, 0, 1.4, 1.2, 1.1); cassa('oro', 0, 1, .57, .7, .4, .04); for (const s of [-1, 1]) cassa('pietra', s * .22, 1.95, 0, .28, .9, .34); cassa('pietra', 0, 2.8, 0, .85, .95, .5); palla('pietra', 0, 3.5, 0, .28); cassa('pietra', .62, 3.05, .1, .22, .8, .24, [0, 0, .5]); cassa('ferro', .95, 3.9, .1, .1, 1.7, .06, [0, 0, -.15]); cassa('pietra', -.6, 2.6, .15, .24, .9, .26); tondo('oro', -.75, 2.5, .4, .45, .45, .1, 12, [Math.PI / 2, 0, 0]); },
    pozzo() { tondo('pietra', 0, .45, 0, .95, .95, .9, 14); tondo('acqua', 0, .91, 0, .7, .7, .04, 14); for (const s of [-1, 1]) cassa('legno', s * .85, 1.5, 0, .16, 2.2, .16); for (const s of [-1, 1]) cassa('cotto', 0, 2.8, s * .45, 2.5, .12, 1.15, [s * .7, 0, 0]); tondo('legno', 0, 2.1, 0, .1, .1, 1.7, 7, [0, 0, Math.PI / 2]); tondo('legno', .1, 1.4, 0, .16, .2, .32, 8); cassa('foglio', .1, 1.8, 0, .03, .6, .03); cesta(1.7, .7, 0, .5, .3); botte(-1.6, .6, 0, .8); },
    incudine() { cassa('pietra', 0, .25, 0, 3, .5, 2.4); cassa('ferro', 0, .85, 0, 1.5, .7, 1.1); cassa('ferro', 0, 1.35, 0, 1, .5, .8); cassa('ferro', 0, 1.85, 0, 2.6, .6, 1.2); punta('ferro', -1.85, 1.9, 0, .32, 1.2, Math.PI / 2, 9); cassa('legno', .7, 2.9, 0, .16, 1.7, .16, [0, 0, -.5]); cassa('ferro', .35, 2.35, 0, .55, .5, .95, [0, 0, -.5]); for (const s of [-1, 1]) fiamma(s * 1.35, .8, 1.05, .7, 9); },
    obelisco() { tondo('pietra', 0, .2, 0, 1.6, 1.5, .4, 8); cassa('scura', 0, 2.4, 0, 1, 4, 1); metti('scura', new THREE.ConeGeometry(.72, 1.1, 4), 0, 4.95, 0, 0, Math.PI / 4, 0); for (let i = 0; i < 4; i++) cassa('brace', 0, 1.2 + i * .75, .52, .34 - (i & 1) * .16, .3, .04, [0, 0, i % 2 ? .78 : 0]); giro(4, 1.45, (x, z) => { tondo('ferro', x, .55, z, .1, .18, .6, 7); fiamma(x, 1.05, z, .6, 7); }); },
    braciere() { giro(8, 1.7, (x, z) => cassa('scura', x, .35, z, .5, .7, .5)); tondo('scura', 0, .4, 0, 1.3, 1.1, .8, 10); tondo('ferro', 0, 1.1, 0, .7, 1.3, .7, 12); tondo('brace', 0, 1.42, 0, 1.1, 1.1, .06, 12); for (const [x, z, s] of [[0, 0, 1.7], [.5, .3, 1.1], [-.55, .2, 1.2]]) fiamma(x, 1.9, z, s, 14); },
    drago() { cassa('pietra', 0, .3, 0, 3, .6, 2.4); palla('zanna', 0, 1.5, -.2, .95); cassa('zanna', 0, 1.15, .75, 1, .55, 1.3); cassa('zanna', 0, .75, .7, .85, .2, 1.1, [.12, 0, 0]); for (const s of [-1, 1]) { cassa('nero', s * .42, 1.6, .56, .36, .34, .3); cassa('nero', s * .2, 1.38, 1.41, .14, .12, .04); punta('zanna', s * .95, 2.5, -.6, .2, 1.8, -s * .55); for (let i = 0; i < 4; i++) punta('zanna', s * .42, .82, .5 + i * .26, .06, .3, Math.PI); } },
    ingranaggi() { cassa('pietra', 0, .3, 0, 2.4, .6, 1.8); cassa('cotto', 0, 1.9, -.2, 1.5, 2.8, 1.2); metti('viola', new THREE.ConeGeometry(1.3, 1.5, 4), 0, 4.05, -.2, 0, Math.PI / 4, 0); tondo('bianco', 0, 2.6, .43, .55, .55, .08, 16, [Math.PI / 2, 0, 0]); cassa('nero', .1, 2.7, .5, .06, .4, .03, [0, 0, -.5]); cassa('nero', -.08, 2.6, .5, .3, .05, .03); for (const [x, y, r, m] of [[-1.05, 1.5, .6, 'oro'], [1.1, 1.1, .5, 'ferro'], [1.05, 2.05, .42, 'oro']]) { tondo(m, x, y, .45, r, r, .14, 14, [Math.PI / 2, 0, 0]); for (let i = 0; i < 4; i++) cassa(m, x, y, .45, r * 2.35, .16, .12, [0, 0, i * .785]); tondo('nero', x, y, .54, .1, .1, .04, 8, [Math.PI / 2, 0, 0]); } },
    falo() { giro(9, 1.5, (x, z) => palla('pietra', x, .3, z, .4)); giro(6, .5, (x, z, a) => tondo('legno', x, .8, z, .14, .08, 1.8, 6, [Math.sin(a) * -.5, 0, Math.cos(a) * .5])); cassa('brace', 0, .3, 0, 1.4, .2, 1.4); for (const [x, y, z, s] of [[0, 1.4, 0, 1.9], [.4, .9, .4, 1.2], [-.45, .95, .3, 1.3]]) fiamma(x, y, z, s, 15); for (const s of [-1, 1]) { tondo('legno', s * 1.95, 1.4, -.5, .12, .08, 2.8, 7); punta('zanna', s * 1.8, 2.9, -.5, .15, 1.2, s * .5); } },
    albero() { tondo('pietra', 0, .4, 0, 1.9, 1.8, .8, 16); tondo('foglie', 0, .8, 0, 1.55, 1.55, .08, 16); pianta_(['quercia_2', 0, .4, 1.9]); },
    'albero-morto'() { giro(10, 1.75, (x, z) => cassa('scura', x, .4, z, .5, .8, .5)); tondo('scura', 0, .3, 0, 1.6, 1.6, .6, 12); pianta_(['morto_1', 0, .4, 1.7]); for (const s of [-1, 1]) fiamma(s * 1.3, 1, 1.1, .5, 6); }
  };
  const piante = {}, pianta_ = ([n, x, z, s = 1]) => (piante[n] ??= []).push([x + OX, z + OZ, s]);
  [OX, OZ] = p.centro; CENTRO[c.centro](); OX = OZ = 0;

  // ---- l'acqua: il canale con i ponti, o il porto
  if (p.canale !== null) {
    const X = p.canale, tagli = [-12.2, ...p.ponti.flatMap(z => [z - .95, z + .95]), 10.6]; cassa('acqua', X, .02, -1, 1.7, .04, 24);
    for (let i = 0; i < tagli.length; i += 2) for (const s of [-1, 1]) if (tagli[i + 1] > tagli[i]) cassa('pietra', X + s * .95, .4, (tagli[i] + tagli[i + 1]) / 2, .28, .8, tagli[i + 1] - tagli[i]);
    for (const z of p.ponti) { cassa('legno', X, .06, z, 2.4, .1, 1.9); for (const s of [-1, 1]) { cassa('legno', X, .72, z + s * .95, 2.5, .1, .1); for (const q of [-1.05, 0, 1.05]) cassa('legno', X + q, .38, z + s * .95, .12, .72, .12); } }
  }
  if (p.mare !== null) {
    const s = Math.sign(p.mare), X = p.mare; cassa('acqua', X + s * 8.6, .02, -2.5, 17, .04, 33); cassa('pietra', X, .38, -2.5, .5, .76, 33); for (let i = 0; i < 9; i++) tondo('ferro', X, .95, -10 + i * 2.4, .16, .2, .4, 8);
    const nave = (x, z, l, vela) => { cassa('legno', x, .45, z, 1.9, .9, l); cassa('legno', x, 1, z - l * .36, 2.1, .7, l * .26); punta('legno', x, .5, z + l / 2 + .5, .9, 1.2); for (const q of [-1, 1]) cassa('scura', x + q * .98, 1, z, .1, .3, l); tondo('legno', x, 3, z, .12, .08, 5, 7); cassa('legno', x, 4.6, z + .1, 3.4, .1, .1); cassa(vela, x, 3.2, z + .16, 3, 2.7, .08, [.1, 0, 0]); cassa('vermiglio', x + .35, 5.6, z, .7, .35, .04); };
    nave(X + s * 2.6, -2.6, 5.4, 'tendaRossa'); nave(X + s * 6.8, 3.4, 4.2, 'bianco'); nave(X + s * 9.5, -7, 4.6, 'tendaBlu');
    for (const z of [-6.4, 4.6]) { cassa('legno', X + s * 2, .2, z, 4, .12, 1.1); for (const a of [1, 3.6]) for (const b of [-.5, .5]) tondo('legno', X + s * a, .2, z + b, .1, .1, .9, 6); }
    tondo('pietra', X + s * 4, 2.8, -13, 1.5, 1.1, 5.6, 12); tondo('bianco', X + s * 4, 6.2, -13, 1.1, 1, 1.4, 12); tondo('ferro', X + s * 4, 7, -13, 1.4, 1.4, .16, 12); fiamma(X + s * 4, 7.7, -12.6, 1.6, 20); metti('cotto', new THREE.ConeGeometry(1.4, 1.2, 12), X + s * 4, 9, -13);
  }
  // la porta nelle mura, se si entra di lato
  if (c.ovest || c.est) { const [x, z] = p.ingresso, s = c.est ? 1 : -1; for (const q of [-1.7, 1.7]) { cassa('pietra', x + s * 1.3, 1.9, z + q, 1.3, 3.8, 1.1); for (const w of [-.4, .4]) cassa('pietra', x + s * 1.3 + w, 4, z + q, .35, .4, 1.1); } cassa('pietra', x + s * 1.3, 3.2, z, 1, .9, 2.6); }

  // ---- il resto della città: case in fila oltre le strade, e quello che la chiude
  const mura = ['inton', 'rosa', 'cielo', 'inton', 'scura'], tetti = ['cotto', 'ardesia', 'cotto', 'rame', 'cotto'], S = c.seme * 17, asciutto = (x, m = 3) => p.mare === null || (x - p.mare) * Math.sign(p.mare) < -m;
  for (let i = 0; i < 10; i++) { const x = -29 + i * 6.4 + (hash(i, 3 + S) - .5), h = 3.2 + hash(i, 8 + S) * 2.2, w = 4.4 + hash(i, 5 + S) * 1.4, z = -14.2 - hash(i, 9 + S) * .8; if (!asciutto(x)) continue; casa({ x, z, w, d: 3, h, r: 1.6, m: mura[(i + c.seme) % 5], copri: tetti[(i * 3 + c.seme) % 5], travi: (i + c.seme) % 3 === 0, piani: 2 }); for (const s of [-1, 1]) finestra(x + s * w * .24, h - .75, z + 1.5, .6, .7); if (i % 2) camino(x + 1.2, h + 1.6 * STILE.falda, z - .6, 1.3); }
  for (const s of [-1, 1]) for (let i = 0; i < 3; i++) { const x = s * (24.6 + hash(i, S) * 1.2), z = -8.4 + i * 5.7 + hash(i, S + 1), k = i + c.seme + (s > 0 ? 2 : 0); if (!asciutto(x) || (c.ovest && s < 0 || c.est && s > 0) && i === 2) continue; casa({ x, z, w: 4, d: 3.2, h: 2.8 + hash(k, 1) * 1.2, r: 1.5, m: mura[k % 5], copri: tetti[(k + 2) % 5], travi: k % 4 === 0 }); porta(x - .8, z + 1.6, .9, 1.7); finestra(x + .9, 1.6, z + 1.6, .8, .8); }
  const m0 = p.mare !== null && p.mare < 0 ? p.mare : -33, m1 = p.mare !== null && p.mare > 0 ? p.mare : 33, mm = (m0 + m1) / 2;
  if (c.fondo === 'mura') { cassa('pietra', mm, 2.6, -17.6, m1 - m0, 5.2, 1.2); for (let x = m0 + .6; x < m1; x += 1.6) cassa('pietra', x, 5.5, -17.2, .8, .7, .5); for (const q of [.12, .5, .88]) { const x = m0 + (m1 - m0) * (q + (hash(q * 50 | 0, S) - .5) * .12); tondo('pietra', x, 3.6, -17.3, 1.9, 1.7, 7.2, 12); tondo('pietra', x, 7.3, -17.3, 2, 2, .5, 12); metti('ardesia', new THREE.ConeGeometry(2.2, 2.6 * STILE.falda, 12), x, 7.5 + 1.3 * STILE.falda, -17.3); } }
  if (c.fondo === 'palizzata') { for (let x = m0 + .3, i = 0; x < m1; x += .62, i++) { const h = 4.2 + hash(i, S) * .9; tondo('legno', x, h / 2, -17.4, .3, .28, h, 6); punta('legno', x, h + .3, -17.4, .28, .6, 0, 6); } for (const q of [.2, .7]) { const x = m0 + (m1 - m0) * q; for (const [a, b] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) tondo('legno', x + a, 3.4, -16.6 + b * .8, .16, .14, 6.8, 7); cassa('legno', x, 5.6, -16.6, 2.8, .2, 2.4); metti('cotto', new THREE.ConeGeometry(2.1, 1.8, 4), x, 7.7, -16.6, 0, Math.PI / 4, 0); punta('zanna', x - 1.5, 6.4, -15.4, .16, 1.3, .6); punta('zanna', x + 1.5, 6.4, -15.4, .16, 1.3, -.6); } }
  if (c.fondo === 'rocce') { for (let x = m0, i = 0; x < m1 + 2; x += 2.3, i++) { const h = 6 + hash(i, S) * 5; metti('pietra', new THREE.IcosahedronGeometry(2.4, 0).scale(1, h / 3, .8), x, h * .28, -17.8 + hash(i, S + 2), 0, hash(i, 4) * 3, (hash(i, 7) - .5) * .3); } const x = 4 - hash(S, 1) * 10; cassa('scura', x, 3, -15.9, 5.4, 6, 1); cassa('nero', x, 2.2, -15.36, 2.6, 4.2, .08); for (const s of [-1, 1]) { cassa('pietra', x + s * 1.7, 2.8, -15.2, .7, 5.6, .6); fiamma(x + s * 1.7, 3.4, -14.7, 1, 12); } cassa('oro', x, 5, -15.3, 1, .7, .1); }

  // i lampioni, dove non danno fastidio
  for (let k = 0, n = 0; k < 90 && n < 9; k++) { const x = p.x0 + 1 + hash(k, S) * (p.x1 - p.x0 - 2), z = [-5.1, -1.4, 3.1, 7.9][k % 4] + hash(k, S + 5) * .6; if (!p.libero(x, z, .55) || Object.values(p.porte).concat([p.ingresso]).some(([a, b]) => Math.hypot(a - x, b - z) < 2) || (p.canale !== null && p.ponti.some(b => Math.abs(b - z) < 1.6) && Math.abs(x - p.canale) < 3)) continue; if (piante.lampioni?.some(([a, b]) => Math.hypot(a - x, b - z) < 5)) continue; (piante.lampioni ??= []).push([x, z]); lampione(x, z); n++; }
  delete piante.lampioni;

  // il terreno, tutto piano
  { const g = new THREE.PlaneGeometry(EX1 - EX0, EZ1 - EZ0); g.rotateX(-Math.PI / 2); const o = new THREE.Mesh(g, L(trama(suolo(c, p, STILE)))); o.position.set((EX0 + EX1) / 2, 0, (EZ0 + EZ1) / 2); o.receiveShadow = true; sc.add(o); }
  const scarica = dove => { for (const k in pezzi) { const q = pezzi[k], g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(q.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(q.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(q.u, 2)); const o = new THREE.Mesh(g, mat[k]); o.castShadow = o.receiveShadow = !['vetro', 'brace', 'nero'].includes(k); dove.add(o); } pezzi = {}; };
  scarica(sc);

  // ---- i segni della fame (Core/PhaseOne/Rivals.cs): di solito spenti, li accende chi apre la città. Stanno solo dove non si passa già: tra i banchi del mercato e dentro le vasche.
  const parte = (nome, fai) => { const g = new THREE.Group(); g.name = nome; sc.add(g); fai(); scarica(g); OX = OZ = 0; };
  const presso = n => { const [x, z] = p.porte[n], [a, b] = EDIFICI[n].a; (OX = x - a, OZ = z - b); };
  parte('fame-frutta', () => {
    presso('mercato');
    // una zucca che ha preso il posto del barile, una mela che ha preso quello del passaggio, e le mele "piccole" sul banco
    const zucca = (x, z, s) => { for (let i = 0; i < 8; i++) { const a = i * .785; metti('zucca', new THREE.IcosahedronGeometry(.42 * s, 1).scale(1, 1.4, 1), x + Math.cos(a) * .36 * s, .56 * s, z + Math.sin(a) * .36 * s); } tondo('legno', x, 1.24 * s, z, .1 * s, .06 * s, .36 * s, 7, [.2, 0, .2]); };
    zucca(5.05, -5, 1); zucca(10.35, -1.75, 1.25); palla('mela', 10.15, .44, -.75, .46); tondo('legno', 10.15, .95, -.75, .04, .03, .26, 6, [0, 0, .3]);
    palla('mela', 7.9, .52, -4.95, .52); tondo('legno', 7.9, 1.1, -4.95, .04, .03, .3, 6, [0, 0, .3]); cassa('foglie', 8.08, 1.16, -4.95, .3, .04, .16, [0, 0, .4]);
    palla('mela', 3.2, 1.18, -4.5, .3); palla('mela', 3.95, 1.16, -4.45, .28); metti('foglie', new THREE.IcosahedronGeometry(.3, 1).scale(1.5, .8, .8), 9.4, 1.14, -4.25);
  });
  parte('fame-assi', () => {
    // le assi sopra l'acqua, inchiodate da qualcuno che aveva fretta, e una pietra per sicurezza
    const chiudi = (x, y, z, l, n) => { for (let i = 0; i < n; i++) cassa('legno', x + (hash(i, 3) - .5) * .2, y + (i & 1) * .03, z + (i - (n - 1) / 2) * .46, l, .07, .36, [0, (hash(i, 5) - .5) * .16, 0]); cassa('legno', x, y + .09, z, .3, .07, n * .46, [0, .5, 0]); cassa('pietra', x + l * .2, y + .26, z - .1, .42, .34, .36, [0, .4, 0]); };
    presso('giardino'); chiudi(14.4, .3, 6.2, 3, 6); presso('terme'); chiudi(7.1, .47, -6.35, 3, 4);
    OX = p.centro[0]; OZ = p.centro[1]; if (c.centro === 'pozzo') chiudi(0, .97, 0, 1.5, 4);
    if (c.centro === 'fontana') for (const s of [-1, 1]) { cassa('legno', s * .85, .6, .1, .36, .07, 2.3, [0, s * .1, 0]); cassa('legno', s * 1.22, .62, 0, .3, .07, 1.7, [0, -s * .08, 0]); }
  });
  parte('fame-pane', () => {
    // la città ha detto di sì: pane bianco per tutti, e nessuno che lo venda
    presso('mercato'); for (const [x, z] of [[3.6, -4.6], [6.5, -4.6], [9.3, -4.4], [8.4, -1.3]]) {
      cassa('bianco', x, .52, z + .6, 1.7, .62, .04); cassa('bianco', x, .885, z + .1, 1.96, .04, 1);
      cassa('bianco', x, 2.24, z + .1, 2.36, .06, 1.76, [.22, 0, 0]); cassa('bianco', x, 1.9, z + .98, 2.38, .38, .07);
      for (let i = 0; i < 9; i++) metti('pane', new THREE.IcosahedronGeometry(.19, 1).scale(1.35, .75, .9), x - .72 + (i % 5) * .36 + (i > 4 ? .18 : 0), i > 4 ? 1.24 : 1.06, z + .28 - (i > 4 ? .06 : 0) + hash(i, 4) * .08, 0, hash(i, 2) - .5, 0);
    }
  });

  // alberi in giardino, dietro le case e fuori
  { const [x, z] = p.porte.giardino, [a, b, d, e] = STILE.alberi; OX = x - 11.4; OZ = z - 6.7;
    for (const q of [[a, 9.6, 3.7, .9], [b, 16.5, 3.8, 1], ['cespuglio_fiori_1', 12.6, 7.6, .9], ['cespuglio_fiori_2', 16.4, 7.7, .9], ['cespuglio_1', 9.4, 7.4, .8], ['felci_1', 13, 5, .6]]) pianta_(q);
    OX = OZ = 0; for (const [i, X, Z, s] of [[a, -29, 9, 1.2], [b, 28, 8.4, 1.2], [d, -31, 4, 1.2], [e, 31, 2.4, 1.2], [b, -22.6, 11.8, 1.1], [a, 23, 11.6, 1.1], ['cespuglio_2', -23.5, 8.4, 1], ['cespuglio_1', 23.6, 7.6, 1]]) if (asciutto(X, 1)) pianta_([i, X, Z, s]);
    if (c.fondo === 'bosco') for (let i = 0; i < 26; i++) { const X = -32 + i * 2.55 + hash(i, S); if (asciutto(X, 1)) pianta_([STILE.alberi[i % 4], X, -17.6 + hash(i, S + 3) * 1.6, 1.3 + hash(i, S + 4) * .7]); }
    else for (let i = 0; i < 7; i++) { const X = -26 + i * 6.4 + 3 + hash(i, S); if (asciutto(X, 1)) pianta_([STILE.alberi[i % 4], X, -12.3, .9]); } }
  const Q0 = new THREE.Quaternion(), col = new THREE.Color();
  await Promise.all(Object.keys(piante).map(async n => {
    const c = await immagine(n), dd = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let piede = c.height;
    for (let y = c.height; y--;) { let k = 0; for (let x = 0; x < c.width; x++) if (dd[(y * c.width + x) * 4 + 3] > 128) k++; if (k > 2) { piede = y + 1; break; } }
    const w = c.width / T, h = c.height / T, g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2 - (c.height - piede) / T, 0); const l = piante[n], a = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), l.length);
    l.forEach(([x, z, s], i) => { a.setMatrixAt(i, M.compose(new THREE.Vector3(x, 0, z), Q0, new THREE.Vector3(s, s, s))); a.setColorAt(i, col.setScalar(.82 + hash(i, 7) * .15)); }); sc.add(a);
  }));
  return { camini, mat };
}
