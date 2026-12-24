// I pascoli alti sopra Gormash: la salita con la staccionata e le pecore, poi il prato davanti alla tana (l'ingresso è a destra, nella parete).
// Le misure del prato sono quelle di Arena.Pastures: roccia da cui tirare, ragnatela, rete di sassi appesa all'albero morto, massi. Niente fossa.
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, scegli, tela, trama, legno } from './pixel.js';
const X0 = -9, X1 = 9, Z0 = -5, Z1 = 5, EX0 = -28, EX1 = 21, EZ0 = -13, EZ1 = 8;
const FOSSA = { x0: 98, x1: 98, z0: 98, z1: 98 }, PEDANA = { x1: -4.6, z1: -1.6 }, TELA = { x: -1.9, z: -2.9, r: 1.25 }, LAMPADARIO = { x: 1.6, z: -.4, r: 1.5, y: 2.4 };
const COLONNE = [[1.2, -4, .4, 4.4], [-1.9, 2.7, .42, .8], [3.9, -2.2, .42, .9], [5.2, 3.3, .42, .75]], TANA = { x: 7, z: -5.3 };
const inFossa = () => false;
/** La parete della tana, a destra, e le balze del monte in fondo. */
const parete = x => -5.35 - Math.max(0, 4.4 - x) * .75 + Math.sin(x * 1.3) * .22;
function altezza(x, z) {
  if (x > X0 && x < PEDANA.x1 && z < PEDANA.z1 && z > -6.3) return .8;
  if (x > X0 && x < PEDANA.x1 + .75 && z > -3.7 && z < -2.1) return .4;
  if (x > .5 && z < parete(x)) return Math.abs(x - TANA.x) < 1.15 && z > -7.4 ? 0 : z < parete(x) - 2.6 ? 5.2 : 3.2;
  if (z < -10.6 + Math.sin(x * .4) * .8) return 1.6;
  return 0;
}
const sentiero = x => 1.2 + Math.sin(x * .3 + 2) * .5;
export const PASCOLI = {
  X0, X1, Z0, Z1, FOSSA, PEDANA, TELA, LAMPADARIO, COLONNE, altezza, inFossa, ostacoli: [], sfondo: 0xa8c4cc, nebbia: [0xa8c4cc, .013],
  parole: { appeso: 'la rete di sassi', cade: 'La rete di sassi crolla', vuoto: 'sull’erba vuota' },
  costruisci
};
const ERBA = ['#47662c', '#577a35', '#688e40', '#7ba24e', '#93b862'].map(rgb), TERRA = ['#5c4a33', '#725d40', '#88714e', '#9d8660', '#b39c74'].map(rgb), ROCCIA = ['#33333c', '#474750', '#5e5e65', '#78777a', '#949190'].map(rgb);
const LANA = ['#a89c8c', '#c2b7a5', '#d8cfbd', '#e8e1d2', '#f4efe4'].map(rgb), FIORI = [[240, 226, 150], [232, 236, 246], [196, 160, 220]];

const suolo = () => tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
  const x = EX0 + px / T, z = EZ0 + py / T, h = altezza(x, z);
  let n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22;
  if (h > 0 && h < 1) { const k = .5 + (vn(px / 12, py / 12) - .5) * .7 + hash(px >> 1, py >> 1) * .16; return vn(px / 15 + 7, py / 15) > .62 ? scegli(ERBA, n) : scegli(ROCCIA, k); }
  // il sentiero, e la terra raspata davanti alla tana
  const tana = Math.hypot((x - TANA.x) / 1.5, z + 3.9) - 1.7, d = Math.min(x < 1 ? Math.abs(z - sentiero(x)) - .5 : 9, tana) + (vn(px / 9, py / 9) - .5) * .9;
  if (d < 0) { let k = vn(px / 17, py / 11) * .55 + hash(px, py) * .25 + hash(px >> 2, py >> 1) * .25; if (d > -.09) k -= .35; return scegli(TERRA, k); }
  if (d < .07) n -= .3;
  // fiori a macchie
  if (hash(px >> 1, (py >> 1) + 321) > .985 && vn(px / 40 + 3, py / 40) > .5) return FIORI[(px >> 5) % 3];
  const r = hash(px >> 3, (py >> 3) + 500);
  if (r > .72) { const lx = px & 7, ly = py & 7; if ((lx === 2 && ly > 2 && ly < 6) || (lx === 4 && ly > 1 && ly < 6)) n += .24; if (ly === 6 && lx > 1 && lx < 6) n -= .18; }
  return scegli(ERBA, n);
});
const roccia = () => tela(128, 96, (x, y) => {
  const w = y + vn(x / 14, y / 20) * 9, r = Math.floor(w / 13), q = x + (r % 2) * 11 + vn(r * 3, x / 9) * 4, b = Math.floor(q / 22), fy = (w % 13) / 13, fx = (q % 22) / 22;
  let k = .35 + hash(b, r) * .3 + (.5 - fy) * .35 + hash(x >> 1, y >> 1) * .14; if (fy > .88 || fx < .05) k = .05;
  return vn(x / 9, y / 9 + 40) > .76 && hash(x, y) > .3 ? scegli(ERBA, k * .6) : scegli(ROCCIA, k);
});
const lana = () => tela(32, 32, (x, y) => scegli(LANA, .35 + vn(x / 4, y / 4) * .5 + hash(x, y) * .15));
const immagine = n => new Promise((ok, no) => { const im = new Image(); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d', { willReadFrequently: true }).drawImage(im, 0, 0); ok(c); }; im.onerror = () => no(new Error('Manca ' + n)); im.src = `natura/${n}.png`; });

/** Piani uniti per riga, e facce verticali dove cambia l'altezza (come sulla strada). */
function terreno(sc, mat) {
  const c = .1, NX = Math.round((EX1 - EX0) / c), NZ = Math.round((EZ1 - EZ0) / c), A = { p: [], n: [], u: [] }, B = { p: [], n: [], u: [] };
  const H = (i, j) => { const x = EX0 + (i + .5) * c, z = EZ0 + (j + .5) * c; return inFossa(x, z) ? -4 : altezza(x, z); };
  const faccia = (D, n, v, t) => { for (const i of [0, 1, 2, 0, 2, 3]) { D.p.push(...v[i]); D.n.push(...n); D.u.push(...t[i]); } };
  const u = x => (x - EX0) / (EX1 - EX0), w = z => 1 - (z - EZ0) / (EZ1 - EZ0);
  for (let j = 0; j < NZ; j++) {
    const z0 = EZ0 + j * c, z1 = z0 + c; let da = 0, h = H(0, j), sotto = j + 1 < NZ ? H(0, j + 1) : -3;
    for (let i = 1; i <= NX; i++) {
      const q = i < NX ? H(i, j) : 99, s = i < NX && j + 1 < NZ ? H(i, j + 1) : -3, x = EX0 + i * c;
      if (q !== h && i < NX) { const alto = Math.max(h, q), basso = Math.min(h, q); faccia(B, [h > q ? 1 : -1, 0, 0], [[x, alto, z0], [x, basso, z0], [x, basso, z1], [x, alto, z1]], [[z0 / 4, alto / 3], [z0 / 4, basso / 3], [z1 / 4, basso / 3], [z1 / 4, alto / 3]]); }
      if (q === h && s === sotto) continue;
      const xa = EX0 + da * c;
      if (h > -4) faccia(A, [0, 1, 0], [[xa, h, z0], [xa, h, z1], [x, h, z1], [x, h, z0]], [[u(xa), w(z0)], [u(xa), w(z1)], [u(x), w(z1)], [u(x), w(z0)]]);
      if (sotto < h) faccia(B, [0, 0, 1], [[xa, h, z1], [xa, sotto, z1], [x, sotto, z1], [x, h, z1]], [[xa / 4, h / 3], [xa / 4, sotto / 3], [x / 4, sotto / 3], [x / 4, h / 3]]);
      da = i; h = q; sotto = s;
    }
  }
  for (const [D, m] of [[A, mat.terra], [B, mat.roccia]]) {
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(D.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(D.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(D.u, 2));
    const o = new THREE.Mesh(g, m); o.receiveShadow = true; o.castShadow = D === B; sc.add(o);
  }
}

/** L'ingresso della tana: il buio, gli stipiti e l'architrave di roccia. */
function tana(K, mat) {
  const { sc } = K, { x, z } = TANA, sasso = (...p) => K.scatola(mat.roccia, ...p);
  K.scatola(mat.nero, x, 1.2, -6.4, 2.3, 2.4, .1);
  sasso(x - 1.35, .95, z + .1, .8, 1.9, .9).rotation.y = .2; sasso(x + 1.35, 1.05, z + .05, .8, 2.1, .9).rotation.y = -.25;
  const su = sasso(x, 2.45, z + .1, 3.5, .8, 1.1); su.rotation.z = .05; sasso(x + .7, 3, z - .1, 1.7, .6, .9).rotation.y = .3;
  // ossa, e la terra buttata fuori
  const osso = L => { const o = new THREE.Mesh(new THREE.CylinderGeometry(.045, .045, .5, 6), mat.lana); o.position.set(...L); o.rotation.set(Math.PI / 2, 0, L[0] * 3); o.castShadow = true; sc.add(o); };
  for (const p of [[5.1, .05, -4.2], [8.7, .05, -3.4], [8.9, .05, -4], [5.6, .05, -3.7]]) osso(p);
}

/** Una pecora: ciuffi di lana, la testa scura, quattro zampe. Rovesciata su un fianco se è una di quelle sfortunate. */
function pecora(K, mat, x, z, giro, morta) {
  const { sc } = K, g = new THREE.Group(), metti = (o, px, py, pz) => { o.position.set(px, py, pz); o.castShadow = o.receiveShadow = true; g.add(o); return o; };
  const ciuffo = (r, px, py, pz) => metti(new THREE.Mesh(new THREE.IcosahedronGeometry(r, 1), mat.lana), px, py, pz), pezzo = (w, h, d, px, py, pz) => metti(new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat.muso), px, py, pz);
  ciuffo(.27, -.2, .48, 0); ciuffo(.29, .06, .5, 0); ciuffo(.24, .27, .52, 0); ciuffo(.2, -.05, .56, .14); ciuffo(.2, .12, .56, -.14); ciuffo(.12, .44, .74, 0);
  pezzo(.26, .2, .18, .54, .6, 0); for (const b of [-.15, .15]) pezzo(.07, .05, .13, .44, .66, b);
  for (const [a, b] of [[-.24, -.12], [-.24, .12], [.24, -.12], [.24, .12]]) pezzo(.07, .3, .07, a, .15, b);
  g.position.set(x, morta ? .24 : 0, z); g.rotation.set(morta ? -Math.PI / 2 : 0, giro, 0, 'YXZ'); sc.add(g);
}

async function costruisci(K) {
  const { sc, L } = K, mat = { terra: L(trama(suolo())), roccia: L(trama(roccia(), true), { side: 2 }), legno: L(trama(legno(), true)), lana: L(trama(lana(), true)), morto: L(trama(legno(), true), { color: 0x8c8880 }), tela: new THREE.MeshLambertMaterial({ color: 0xa08a62 }), muso: new THREE.MeshLambertMaterial({ color: 0x3a302c }), nero: new THREE.MeshBasicMaterial({ color: 0x07040d }) };
  const tronco = (x, y, z, r, h, giro, m = mat.legno) => { const t = new THREE.Mesh(new THREE.CylinderGeometry(r * .75, r, h, 8), m); t.position.set(x, y, z); if (giro) t.rotation.set(...giro); t.castShadow = t.receiveShadow = true; sc.add(t); return t; };
  terreno(sc, mat); tana(K, mat);
  for (const [x, z, r, h] of COLONNE) if (h < 3) { K.scatola(mat.roccia, x, h / 2, z, r * 1.8, h, r * 1.6).rotation.y = .3; K.scatola(mat.roccia, x + .3, h * .3, z + .3, r * 1.3, h * .6, r).rotation.y = -.5; }
  // l'albero morto, con il ramo che arriva sopra il prato e la rete di sassi che i pastori ci hanno appeso
  const ramo = (...p) => tronco(...p, mat.morto); ramo(1.2, 2.7, -4, .4, 5.4, [0, 0, 0]); ramo(1.4, 5.1, -2.2, .17, 4.2, [Math.PI / 2 - .06, 0, -.1]); ramo(.4, 4.7, -4.1, .13, 2, [0, 0, .9]); ramo(1.9, 5.7, -4.3, .12, 1.8, [0, 0, -.7]);
  const lamp = new THREE.Group(); lamp.name = 'lampadario';
  for (const [x, y, z, s, a] of [[-.3, .1, .1, .62, .4], [.34, .05, -.12, .7, -.3], [.02, .2, .38, .5, 1], [.05, .55, 0, .6, .7]]) { const o = new THREE.Mesh(new THREE.DodecahedronGeometry(s * .62, 0), mat.roccia); o.position.set(x, y, z); o.rotation.set(a, a * 2, 0); o.castShadow = true; lamp.add(o); }
  for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3, o = new THREE.Mesh(new THREE.CylinderGeometry(.022, .022, 1.5), mat.legno); o.position.set(Math.cos(a) * .42, .75, Math.sin(a) * .42); o.rotation.set(-Math.sin(a) * .6, 0, Math.cos(a) * .6); lamp.add(o); }
  lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp);
  const catena = new THREE.Mesh(new THREE.CylinderGeometry(.03, .03, 1.5), mat.legno); catena.name = 'catena'; catena.position.set(LAMPADARIO.x, LAMPADARIO.y + 2.1, LAMPADARIO.z); sc.add(catena);
  K.appendi(TELA.x, .04, TELA.z, TELA.r * 2, 0, -Math.PI / 2); K.appendi(-20.5, .8, 3.7, 1.2, .2);
  // i sacchi e le casse che il garzone sorveglia, quando la tana è rimasta vuota
  { const roba = new THREE.Group(); roba.name = 'refurtiva'; const cassa = (x, y, z, l, a) => { const o = K.scatola(mat.legno, x, y, z, l, l * .8, l * .9); K.gruppo.remove(o); o.rotation.y = a; roba.add(o); };
    const sacco = (x, z, r) => { const o = new THREE.Mesh(new THREE.IcosahedronGeometry(r, 1), mat.tela); o.scale.set(1, 1.2, .9); o.position.set(x, r, z); o.castShadow = o.receiveShadow = true; roba.add(o); const n = new THREE.Mesh(new THREE.ConeGeometry(r * .4, r * .6, 6), mat.tela); n.position.set(x, r * 2.3, z); n.rotation.x = Math.PI; roba.add(n); };
    cassa(4.85, .28, -4.5, .7, .2); cassa(4.95, .78, -4.5, .5, -.3); sacco(4.25, -4.35, .3); sacco(5.4, -4.25, .24); cassa(8.95, .3, -4.45, .75, -.2); sacco(8.5, -4.3, .27); sacco(9.2, -3.75, .3); sc.add(roba); }
  // la staccionata, rotta in due punti
  for (let i = 0; i < 17; i++) { const x = -27.5 + i * 1.15, rotto = i === 8 || i === 9 || i === 14; tronco(x, rotto ? .22 : .5, -2.4, .08, rotto ? .45 : 1, rotto ? [.3, 0, .35] : undefined); if (!rotto && i % 17 < 16 && i !== 7 && i !== 13) for (const y of [.42, .78]) K.scatola(mat.legno, x + .57, y, -2.4, 1.2, .09, .06); }
  for (const [x, z, a] of [[-19.4, -1.2, .5], [-19.9, -.9, 2.1]]) K.scatola(mat.legno, x, .05, z, 1.1, .08, .08).rotation.y = a;
  // le pecore: il gregge stretto di là dalla staccionata, e una che non ce l'ha fatta
  for (const [x, z, a] of [[-25.4, -4, 3], [-24.4, -4.6, 3.4], [-24.2, -3.5, 2.8], [-23.2, -4.2, 3.1], [-25.1, -5.3, 2.6], [-22.9, -5.2, 3.5], [-23.9, -5.7, 3]]) pecora(K, mat, x, z, a);
  pecora(K, mat, -15.9, -.5, .5, true);
  // il sangue fra i sassi e la mezza freccia
  { const rosso = new THREE.MeshLambertMaterial({ color: 0x5e1416 }); for (const [x, z, r] of [[-16.6, .35, .2], [-16.2, .15, .12], [-15.2, .7, .09], [-13.9, .9, .08], [-12.2, .7, .09], [-10.4, .8, .07]]) { const o = new THREE.Mesh(new THREE.CircleGeometry(r, 7), rosso); o.rotation.x = -Math.PI / 2; o.position.set(x, .012, z); o.receiveShadow = true; sc.add(o); }
    tronco(-16.75, .1, .6, .03, .62, [0, .4, 1.4]); K.scatola(mat.lana, -17.05, .13, .55, .14, .1, .03).rotation.y = .4; }

  let seme = 41; const r = () => { seme = seme + 0x6D2B79F5 | 0; let t = Math.imul(seme ^ seme >>> 15, 1 | seme); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const piante = {}, pianta = (n, x, z, s = 1) => (piante[n] ??= []).push([x, z, s]), alti = ['conifera_1', 'conifera_2', 'conifera_3', 'conifera_1', 'masso_1', 'masso_2'], messi = [];
  // lassù gli alberi sono pochi, e solo in fondo
  for (let i = 0; i < 1500 && messi.length < 34; i++) {
    const x = EX0 + 1 + r() * (EX1 - EX0 - 2), z = -12.5 + r() * 5.4;
    if (Math.abs(altezza(x, z + .7) - altezza(x, z)) > .3 || Math.abs(altezza(x + .6, z) - altezza(x - .6, z)) > .3 || messi.some(p => Math.hypot(p[0] - x, (p[1] - z) * 1.4) < 1.9)) continue;
    messi.push([x, z]); const n = alti[Math.floor(r() * alti.length)]; pianta(n, x, z, (n[0] === 'c' ? 1.15 : .9) + r() * .5);
  }
  for (const [n, x, z, s] of [['masso_2', -21.6, 3.9, 1.1], ['cespuglio_fiori_1', -26, 3, 1], ['sassi_1', -15.4, .2, 1], ['masso_1', -14.6, -1, 1.1], ['cespuglio_fiori_2', -12.4, 3.8, 1], ['sassi_2', -10.8, -.4, 1], ['masso_3', -11.6, -3.6, 1.2], ['cespuglio_1', -8.3, 4.5, .9], ['sassi_1', 2.7, 4.4, 1], ['cespuglio_fiori_1', 8.2, 4.4, .9], ['masso_3', 10.7, -3.6, 1.3], ['masso_1', 11.4, 1.6, 1.2], ['conifera_2', 13.6, -.6, 1.3], ['cespuglio_fiori_2', 10.4, 3.9, 1], ['masso_2', 3.6, -4.6, .9], ['morto_2', 15, 3, 1.2]]) pianta(n, x, z, s);
  const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), col = new THREE.Color();
  await Promise.all(Object.keys(piante).map(async n => {
    const c = await immagine(n), d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let piede = c.height;
    for (let y = c.height; y--;) { let k = 0; for (let x = 0; x < c.width; x++) if (d[(y * c.width + x) * 4 + 3] > 128) k++; if (k > 2) { piede = y + 1; break; } }
    const w = c.width / T, h = c.height / T, g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2 - (c.height - piede) / T, 0);
    const l = piante[n], a = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), l.length);
    l.forEach(([x, z, s], i) => { a.setMatrixAt(i, M.compose(new THREE.Vector3(x, altezza(x, z), z), Q.identity(), new THREE.Vector3(s, s, s))); a.setColorAt(i, col.setScalar(.72 + r() * .2)); }); sc.add(a);
  }));
  // ciuffi d'erba
  { const c = tela(16, 12, (x, y) => { const h = [0, 0, 5, 0, 8, 3, 0, 10, 6, 0, 9, 0, 7, 4, 0, 0][x]; return y >= 12 - h ? [...scegli(ERBA, .85 - (y - 12 + h) / 13), 255] : [40, 70, 40, 0]; }), g = new THREE.PlaneGeometry(.5, .375); g.translate(0, .17, 0); const n = g.attributes.normal; for (let i = 0; i < 4; i++) n.setXYZ(i, 0, 1, 0);
    const m = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), 2600); let k = 0;
    for (let i = 0; i < 9000 && k < 2600; i++) { const x = EX0 + r() * (EX1 - EX0), z = EZ0 + r() * (EZ1 - EZ0); if (Math.abs(z - sentiero(x)) < .9 && x < 1 || Math.hypot((x - TANA.x) / 1.5, z + 3.9) < 2.1 || (x > -9.2 && x < -3.7 && z < -1.4 && z > -6.4) || (x > .3 && z < parete(x) + .3) || vn(x * .7 + 50, z * .7) < .46) continue; const s = .6 + r() * .7; m.setMatrixAt(k++, M.makeScale(s, s, s).setPosition(x, altezza(x, z), z)); }
    m.count = k; m.receiveShadow = true; m.frustumCulled = false; sc.add(m); }
  return { lamp, catena };
}
