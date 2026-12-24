// Il santuario vecchio, di notte: il viottolo fra le lapidi, poi la navata senza tetto con la pedana dell'altare a destra.
// Le misure della navata sono quelle di Arena.Shrine: scala crollata al posto della fossa, ragnatela, una campana appesa a mezzo arco, colonne rotte.
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, PIETRA, scegli, tela, trama, legno, mattoni, buca } from './pixel.js';
const X0 = -9, X1 = 9, Z0 = -5, Z1 = 5, EX0 = -28, EX1 = 21, EZ0 = -13, EZ1 = 8;
const FOSSA = { x0: -2.4, x1: .6, z0: -4.2, z1: -2.2 }, PEDANA = { x0: 4, z1: -1.8 }, TELA = { x: -5.8, z: -2.9, r: 1.25 }, LAMPADARIO = { x: 2.1, z: .9, r: 1.5, y: 2.4 };
const COLONNE = [[-3.6, -1.1, .45, 4.4], [1.4, -1.5, .45, 1.2], [5, 1.7, .45, .9], [7.7, .9, .42, 4.4], [-2.4, 3.9, .42, .8]], ALTARE = { x: 7.1, z: -4.3 };
const inFossa = (x, z) => x > FOSSA.x0 && x < FOSSA.x1 && z > FOSSA.z0 && z < FOSSA.z1;
function altezza(x, z) {
  if (x > PEDANA.x0 && x < X1 && z < PEDANA.z1 && z > -6.3) return .6;
  if (x > PEDANA.x0 - .75 && x < X1 && z > -3.8 && z < -2.2) return .3;
  if (z < -8.6 + Math.sin(x * .5) * .6) return 1.2;
  return 0;
}
const sentiero = x => 1.3 + Math.sin(x * .35) * .4;
export const SANTUARIO = {
  X0, X1, Z0, Z1, FOSSA, PEDANA: { x1: -99, z1: -99 }, TELA, LAMPADARIO, COLONNE, altezza, inFossa, ostacoli: [], sfondo: 0x141a3a, nebbia: [0x141a3a, .018],
  parole: { appeso: 'la campana', cade: 'La campana crolla', vuoto: 'sulla pietra vuota' },
  costruisci
};
const ERBA = ['#2c4524', '#38562c', '#456734', '#54793e', '#678c4c'].map(rgb), TERRA = ['#4a3a2c', '#5e4b38', '#735e47', '#8a7358', '#a08a6c'].map(rgb), CERA = [[196, 180, 140], [224, 212, 176], [244, 236, 208]];

/** Lastre di pietra dentro la navata, mangiate dall'erba verso i bordi; fuori prato e un viottolo. */
const suolo = () => tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
  const x = EX0 + px / T, z = EZ0 + py / T, n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22;
  const bordo = Math.max(-9.6 - x, x - 9.6, -6.6 - z, z - 5.2) + (vn(px / 15, py / 15) - .5) * 2.2, alto = altezza(x, z);
  if (bordo < 0 || alto > 0 && alto < 1) {
    const r = Math.floor(py / 32), b = Math.floor((px + (r % 2) * 20) / 40), fx = (px + (r % 2) * 20) % 40, fy = py % 32;
    if (vn(px / 13 + 40, py / 13) > .72 || (fx < 2 || fy < 2) && vn(px / 7, py / 7) > .5) return scegli(ERBA, n * .8);
    let k = .42 + hash(b, r) * .26 + hash(px >> 1, py >> 1) * .13 + (vn(px / 30, py / 30) - .5) * .3 + (alto > 0 ? .1 : 0);
    if (fx > 38 || fy > 30) k = .06; else if (hash(b + 9, r) > .75 && Math.abs(fx - 20 - Math.sin(fy / 3) * 4) < 1) k = .08;
    return scegli(PIETRA, k);
  }
  const d = x < -7 ? Math.abs(z - sentiero(x)) - .6 + (vn(px / 9, py / 9) - .5) * .8 : 9;
  if (d < 0) return scegli(TERRA, vn(px / 17, py / 11) * .55 + hash(px, py) * .25 + hash(px >> 2, py >> 1) * .25 - (d > -.09 ? .35 : 0));
  return scegli(ERBA, n - (d < .07 ? .3 : 0));
});
const immagine = n => new Promise((ok, no) => { const im = new Image(); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d', { willReadFrequently: true }).drawImage(im, 0, 0); ok(c); }; im.onerror = () => no(new Error('Manca ' + n)); im.src = `natura/${n}.png`; });

/** Piani uniti per riga, e facce verticali dove cambia l'altezza (come sulla strada); quelle della fossa sfumano nel buio. */
function terreno(sc, mat) {
  const c = .1, NX = Math.round((EX1 - EX0) / c), NZ = Math.round((EZ1 - EZ0) / c), A = { p: [], n: [], u: [] }, B = { p: [], n: [], u: [] }, C = { p: [], n: [], u: [] };
  const H = (i, j) => { const x = EX0 + (i + .5) * c, z = EZ0 + (j + .5) * c; return inFossa(x, z) ? -4 : altezza(x, z); };
  const faccia = (D, n, v, t) => { for (const i of [0, 1, 2, 0, 2, 3]) { D.p.push(...v[i]); D.n.push(...n); D.u.push(...t[i]); } };
  const u = x => (x - EX0) / (EX1 - EX0), w = z => 1 - (z - EZ0) / (EZ1 - EZ0);
  const parete = (n, a, b, alto, basso) => { const D = basso === -4 ? C : B, v = y => basso === -4 ? (y + 4) / 4 : y / 2, [ua, ub] = n[0] ? [a[1] / 4, b[1] / 4] : [a[0] / 4, b[0] / 4]; faccia(D, n, [[a[0], alto, a[1]], [a[0], basso, a[1]], [b[0], basso, b[1]], [b[0], alto, b[1]]], [[ua, v(alto)], [ua, v(basso)], [ub, v(basso)], [ub, v(alto)]]); };
  for (let j = 0; j < NZ; j++) {
    const z0 = EZ0 + j * c, z1 = z0 + c; let da = 0, h = H(0, j), sotto = j + 1 < NZ ? H(0, j + 1) : -3;
    for (let i = 1; i <= NX; i++) {
      const q = i < NX ? H(i, j) : 99, s = i < NX && j + 1 < NZ ? H(i, j + 1) : -3, x = EX0 + i * c;
      if (q !== h && i < NX) parete([h > q ? 1 : -1, 0, 0], [x, z0], [x, z1], Math.max(h, q), Math.min(h, q));
      if (q === h && s === sotto) continue;
      const xa = EX0 + da * c;
      if (h > -4) faccia(A, [0, 1, 0], [[xa, h, z0], [xa, h, z1], [x, h, z1], [x, h, z0]], [[u(xa), w(z0)], [u(xa), w(z1)], [u(x), w(z1)], [u(x), w(z0)]]);
      if (sotto < h) parete([0, 0, 1], [xa, z1], [x, z1], h, sotto);
      da = i; h = q; sotto = s;
    }
  }
  for (const [D, m] of [[A, mat.terra], [B, mat.muro], [C, mat.buca]]) {
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(D.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(D.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(D.u, 2));
    const o = new THREE.Mesh(g, m); o.receiveShadow = true; o.castShadow = D === B; sc.add(o);
  }
}

/** Una candela accesa, con la cera colata. */
const candela = (K, mat, x, y, z, h, forza) => { K.scatola(mat.cera, x, y + h / 2, z, .1, h, .1); K.fiamma(K.sc, x, y + h + .1, z + .02, .42, forza); };

/** Il ragno scolpito sull'altare. */
const ragno = () => tela(48, 28, (x, y) => {
  const a = Math.abs(x - 23.5), corpo = Math.hypot(a / 4.6, (y - 16) / 5.4) < 1 || Math.hypot(a / 2.8, (y - 8.5) / 2.8) < 1;
  let zampa = false; for (let i = 0; i < 4; i++) { const g = 9 + i * 2.4, su = a < 12 ? g - (a - 3) * (1.1 - i * .5) * .55 : g - 9 * (1.1 - i * .5) * .55 + (a - 12) * (.5 + i * .28); if (a > 3 && a < 19 - i && Math.abs(y - su - i) < .8) zampa = true; }
  return scegli(PIETRA, corpo || zampa ? .08 : .62 + hash(x >> 1, y >> 1) * .2);
});

async function costruisci(K) {
  const { sc, L } = K, mat = { terra: L(trama(suolo())), muro: L(trama(mattoni(), true)), buca: L(trama(buca(), true), { side: 2 }), legno: L(trama(legno(), true)), cera: L(trama(tela(8, 8, (x, y) => scegli(CERA, hash(x, y))), true)), ragno: L(trama(ragno())), bronzo: new THREE.MeshLambertMaterial({ color: 0x8a6a3a, side: 2 }), nero: new THREE.MeshBasicMaterial({ color: 0x050308 }) };
  const pietra = (...p) => K.scatola(mat.muro, ...p);
  terreno(sc, mat);
  // la scala crollata: tre gradini, poi il buio
  { const mx = (FOSSA.x0 + FOSSA.x1) / 2, mz = (FOSSA.z0 + FOSSA.z1) / 2, g = new THREE.Mesh(new THREE.PlaneGeometry(3, 2), mat.nero); g.rotation.x = -Math.PI / 2; g.position.set(mx, -3.6, mz); sc.add(g);
    for (const [i, l] of [[0, 1.9], [1, 1.75], [2, 1.2]]) pietra(FOSSA.x0 + .28 + i * .5, -.45 - i * .45, mz - (1.95 - l) / 2, .5, .4, l);
    for (const [dx, dz, l, a] of [[-1.7, .6, .26, .4], [1.68, -.5, .3, .9], [.7, 1.16, .24, .3], [-.3, 1.14, .18, 1.1], [1.65, .5, .18, .2]]) pietra(mx + dx, l * .3, mz + dz, l, l * .7, l * .8).rotation.y = a; }
  // le colonne: due intere, le altre spezzate, con i pezzi a terra
  for (const [x, z, r, h] of COLONNE) {
    const giu = altezza(x, z); pietra(x, giu + .12, z, r * 2.5, .24, r * 2.5);
    const o = new THREE.Mesh(new THREE.CylinderGeometry(r * .88, r * .95, h, 9), mat.muro); o.position.set(x, giu + h / 2, z); o.castShadow = o.receiveShadow = true; sc.add(o);
    if (h > 3) pietra(x, h - .1, z, r * 2.4, .34, r * 2.4); else { pietra(x + .8, .13, z + .4, .42, .26, .34).rotation.y = .6; pietra(x - .1, h + .02, z + .05, r * 1.1, .2, r * .9).rotation.y = .5; }
  }
  // il fondo: quello che resta del muro, con due finestre vuote
  for (const [x, w, h] of [[-8.3, 1.4, 1.5], [-6.7, 1.8, 3.1], [-4.5, .9, 3.9], [-1.9, .9, 4.6], [-.6, 1.7, 3.4], [2.1, 1.1, 5.1], [3.6, 1.9, 2.7], [5.4, .9, 4.4], [8, .9, 4.8], [9, 1.1, 3.2]]) pietra(x, h / 2, -6.75, w, h, .7);
  pietra(-3.2, .6, -6.75, 1.8, 1.2, .6); pietra(6.7, .75, -6.75, 1.8, 1.5, .6); pietra(-3.2, 4.1, -6.75, 3.4, .5, .75); pietra(6.7, 4.6, -6.75, 3.4, .5, .75);
  for (const [x, z, h] of [[9.7, -5.2, 2.6], [9.7, -3.6, 1.6], [9.7, -2.2, .7]]) pietra(x, h / 2, z, .6, h, 1.5);
  // mezzo arco che esce dal muro e arriva sopra la navata, con la campana
  for (let i = 0; i < 9; i++) { const a = i / 8 * Math.PI / 2 * .96, z = -6.4 + Math.sin(a) * 7.5, y = 5.1 + (1 - Math.cos(a)) * -1 + Math.sin(a) * .9; pietra(2.1, y, z, .5, .5, 1.25).rotation.x = -.16 + a * .28; }
  const lamp = new THREE.Group(); lamp.name = 'lampadario';
  { const g = new THREE.LatheGeometry([[.72, -.5], [.6, -.36], [.5, -.1], [.45, .25], [.34, .5], [.02, .6]].map(p => new THREE.Vector2(...p)), 14), o = new THREE.Mesh(g, mat.bronzo); o.castShadow = true; lamp.add(o); const b = new THREE.Mesh(new THREE.IcosahedronGeometry(.14, 0), mat.legno); b.position.y = -.5; lamp.add(b); const t = new THREE.Mesh(new THREE.CylinderGeometry(.09, .09, .5, 6), mat.legno); t.rotation.z = Math.PI / 2; t.position.y = .68; lamp.add(t); }
  lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp);
  const catena = new THREE.Mesh(new THREE.CylinderGeometry(.03, .03, 1.9), new THREE.MeshLambertMaterial({ color: 0x6b6070 })); catena.name = 'catena'; catena.position.set(LAMPADARIO.x, LAMPADARIO.y + 1.6, LAMPADARIO.z); sc.add(catena);
  // l'altare, con il ragno davanti e le candele
  { const { x, z } = ALTARE; pietra(x, .6 + .4, z, 1.7, .8, .8); pietra(x, 1.45, z, 2, .16, 1); const r = new THREE.Mesh(new THREE.PlaneGeometry(1.25, .73), mat.ragno); r.position.set(x, 1, z + .42); r.receiveShadow = true; sc.add(r);
    candela(K, mat, x - .75, 1.53, z + .1, .3, 9); candela(K, mat, x - .55, 1.53, z - .2, .18, 0); candela(K, mat, x + .7, 1.53, z, .24, 7); }
  candela(K, mat, 4.4, .6, -5.4, .22, 5); candela(K, mat, 8.6, .6, -2.3, .2, 5); candela(K, mat, -4.2, 0, -1.8, .2, 5); candela(K, mat, -1.8, 0, 4.2, .24, 5); candela(K, mat, 8.3, 0, 1.5, .2, 5);
  // il letto del disertore: una coperta e un secchio
  K.scatola(mat.legno, 8.4, .75, -5.3, .4, .3, .4); { const o = K.scatola(L(trama(tela(16, 16, (x, y) => scegli([[52, 40, 60], [70, 54, 78], [88, 70, 96]], .3 + hash(x >> 1, y >> 1) * .3 + (y % 5 === 0 ? .3 : 0))), true)), 5.2, .64, -5.2, 1.5, .08, .8); o.rotation.y = .15; }
  // ragnatele
  K.appendi(TELA.x, .04, TELA.z, TELA.r * 2, 0, -Math.PI / 2); K.appendi(-3.2, 2.7, -6.4, 2.6, 0, 0, .3); K.appendi(6.7, 3, -6.4, 2.8, 0, 0, 1); K.appendi(9.3, 1.8, -5, 1.8, -.9);
  // il viottolo: lapidi storte, un altare basso con un pezzo di pane, due colonne cadute
  for (const [x, z, h, a, b] of [[-25.6, -1.4, .8, .1, .05], [-23.8, -1.9, .65, -.2, -.1], [-21.9, -1.5, .9, .05, .08], [-25, -3.6, .7, .2, -.12], [-22.6, -3.8, .8, 0, .1], [-12.6, -1.5, .75, .15, -.08], [-11.4, -2.6, .85, -.1, .06]]) { const o = pietra(x, h / 2, z, .55, h, .16); o.rotation.set(0, a, b); }
  pietra(-15.9, .3, .1, 1.3, .6, .7); pietra(-15.9, .66, .1, 1.5, .14, .85); { const p = new THREE.Mesh(new THREE.IcosahedronGeometry(.15, 1), new THREE.MeshLambertMaterial({ color: 0xc08a4a })); p.scale.set(1.3, .7, .9); p.position.set(-16.1, .8, .25); p.castShadow = true; sc.add(p); } candela(K, mat, -15.4, .73, 0, .2, 9);
  for (const [x, z, l, a] of [[-19.6, -1.9, 2.2, .5], [-13.2, 3.9, 1.8, -.3]]) { const o = new THREE.Mesh(new THREE.CylinderGeometry(.34, .36, l, 9), mat.muro); o.position.set(x, .33, z); o.rotation.set(0, a, Math.PI / 2, 'YXZ'); o.castShadow = o.receiveShadow = true; sc.add(o); }
  candela(K, mat, -20.6, 0, -2.6, .2, 6); candela(K, mat, -10.3, 0, -3, .24, 6);

  let seme = 23; const r = () => { seme = seme + 0x6D2B79F5 | 0; let t = Math.imul(seme ^ seme >>> 15, 1 | seme); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const piante = {}, pianta = (n, x, z, s = 1) => (piante[n] ??= []).push([x, z, s]), alti = ['conifera_1', 'morto_1', 'conifera_3', 'quercia_2', 'morto_2', 'latifoglia_4', 'conifera_2'], messi = [];
  for (let i = 0; i < 1500 && messi.length < 52; i++) {
    const x = EX0 + 1 + r() * (EX1 - EX0 - 2), z = -12.4 + r() * 8.4;
    if (z > -7.8 && x > -10.5 && x < 11 || z > -5 && x < 11 || Math.abs(altezza(x, z + .7) - altezza(x, z)) > .3 || messi.some(p => Math.hypot(p[0] - x, (p[1] - z) * 1.4) < 1.8)) continue;
    messi.push([x, z]); pianta(alti[Math.floor(r() * alti.length)], x, z, 1.1 + r() * .45);
  }
  for (const [n, x, z, s] of [['felci_1', -26.4, 3.2, 1], ['cespuglio_1', -22.4, 4.1, 1], ['felci_1', -20.2, 4.8, 1], ['masso_1', -14.2, -2.6, 1.1], ['cespuglio_2', -9.9, 4.2, 1], ['felci_1', -8.3, -4.6, .9], ['felci_1', 3.1, -5.6, .9], ['cespuglio_3', 9.6, 3.9, 1], ['felci_1', 6.4, 4.6, .9], ['masso_2', 12.2, .4, 1.2], ['morto_1', 13.4, -2.4, 1.3], ['cespuglio_1', 11.6, 4.3, 1]]) pianta(n, x, z, s);
  const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), col = new THREE.Color();
  await Promise.all(Object.keys(piante).map(async n => {
    const c = await immagine(n), d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let piede = c.height;
    for (let y = c.height; y--;) { let k = 0; for (let x = 0; x < c.width; x++) if (d[(y * c.width + x) * 4 + 3] > 128) k++; if (k > 2) { piede = y + 1; break; } }
    const w = c.width / T, h = c.height / T, g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2 - (c.height - piede) / T, 0);
    const l = piante[n], a = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), l.length);
    l.forEach(([x, z, s], i) => { a.setMatrixAt(i, M.compose(new THREE.Vector3(x, altezza(x, z), z), Q.identity(), new THREE.Vector3(s, s, s))); a.setColorAt(i, col.setScalar(.75 + r() * .2)); }); sc.add(a);
  }));
  // ciuffi d'erba, anche fra le lastre
  { const c = tela(16, 12, (x, y) => { const h = [0, 0, 5, 0, 8, 3, 0, 10, 6, 0, 9, 0, 7, 4, 0, 0][x]; return y >= 12 - h ? [...scegli(ERBA, .85 - (y - 12 + h) / 13), 255] : [40, 60, 36, 0]; }), g = new THREE.PlaneGeometry(.5, .375); g.translate(0, .17, 0); const n = g.attributes.normal; for (let i = 0; i < 4; i++) n.setXYZ(i, 0, 1, 0);
    const m = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), 1700); let k = 0;
    for (let i = 0; i < 9000 && k < 1700; i++) { const x = EX0 + r() * (EX1 - EX0), z = EZ0 + r() * (EZ1 - EZ0), dentro = x > -9.6 && x < 9.6 && z > -6.6 && z < 5.2; if (x < -7 && Math.abs(z - sentiero(x)) < 1 || dentro && r() > .12 || altezza(x, z) > 0 && altezza(x, z) < 1 || x > FOSSA.x0 - .3 && x < FOSSA.x1 + .3 && z > FOSSA.z0 - .3 && z < FOSSA.z1 + .4 || vn(x * .7 + 50, z * .7) < .42) continue; const s = .6 + r() * .7; m.setMatrixAt(k++, M.makeScale(s, s, s).setPosition(x, altezza(x, z), z)); }
    m.count = k; m.receiveShadow = true; m.frustumCulled = false; sc.add(m); }
  return { lamp, catena };
}
