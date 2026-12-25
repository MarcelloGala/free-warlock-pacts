// La piazzetta di un paesino vicino a Gormash: case basse in cerchio, la cisterna scoperta, il palco di assi e la campana appesa al palo.
// È una sola per i tre paesini: quello che cambia sta nei pezzi con un nome (paesino0 le campane, paesino1 le sedie, paesino2 la sbarra).
// Le misure dello spiazzo sono quelle di Arena.Village.
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, scegli, tela, trama, legno, mattoni, buca } from './pixel.js';
const X0 = -9, X1 = 9, Z0 = -5, Z1 = 5, EX0 = -26, EX1 = 26, EZ0 = -13, EZ1 = 8;
const FOSSA = { x0: -1.4, x1: .8, z0: -4.1, z1: -2.3 }, PEDANA = { x0: 5, z0: -5.4, z1: -2 }, TELA = { x: -6.8, z: -2.8, r: 1.25 }, LAMPADARIO = { x: 2, z: 1.2, r: 1.5, y: 2.4 };
const COLONNE = [[-1.2, 2.9, .8, .8], [.4, .1, .45, .85], [6.6, 1.4, .45, .9], [-6.2, .6, .5, .9]];
const inFossa = (x, z) => x > FOSSA.x0 && x < FOSSA.x1 && z > FOSSA.z0 && z < FOSSA.z1;
function altezza(x, z) {
  if (x > PEDANA.x0 && x < X1 && z < PEDANA.z1 && z > PEDANA.z0) return .6;
  if (x > PEDANA.x0 - .75 && x < X1 && z > -4 && z < -2.6) return .3;
  return 0;
}
export const PAESINO = {
  X0, X1, Z0, Z1, FOSSA, PEDANA: { x1: -99, z1: -99 }, TELA, LAMPADARIO, COLONNE, altezza, inFossa, ostacoli: [], sfondo: 0x9fb39a, nebbia: [0x9fb39a, .016],
  parole: { appeso: 'la campana', cade: 'La campana crolla', vuoto: 'sulla terra battuta' },
  costruisci
};
const ERBA = ['#3a521f', '#48652a', '#567732', '#66893b', '#7b9c48'].map(rgb), TERRA = ['#64472c', '#7b5a3c', '#906f4d', '#a7855f', '#bd9c73'].map(rgb), PAGLIA = ['#54391f', '#7a5730', '#a07a42', '#c09a57', '#d9b873'].map(rgb), CALCE = ['#8d7a5e', '#a8946f', '#bfab84', '#cfbd97', '#dccba8'].map(rgb);

/** Prato, con la terra battuta della piazzetta e la strada che la attraversa da sinistra a destra. */
const suolo = () => tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
  const x = EX0 + px / T, z = EZ0 + py / T, n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22, alto = altezza(x, z);
  const strada = Math.abs(z - 1.6 - Math.sin(x * .3) * .5) - 1.4, piazza = Math.hypot(x / 1.7, z + .6) - 4.3, orlo = Math.max(FOSSA.x0 - x, x - FOSSA.x1, FOSSA.z0 - z, z - FOSSA.z1) - .35;
  const d = Math.min(strada, piazza, orlo, alto > 0 ? -.3 : 9) + (vn(px / 9, py / 9) - .5) * .8;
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

async function costruisci(K) {
  const { sc, L } = K, mat = { terra: L(trama(suolo())), muro: L(trama(mattoni(), true)), buca: L(trama(buca(), true), { side: 2 }), legno: L(trama(legno(), true)), ferro: new THREE.MeshLambertMaterial({ color: 0x4a4650 }), bronzo: new THREE.MeshLambertMaterial({ color: 0xb98a3c }), panno: new THREE.MeshLambertMaterial({ color: 0x9c3a2a, side: 2 }), nero: new THREE.MeshBasicMaterial({ color: 0x050308 }), seta: new THREE.MeshLambertMaterial({ color: 0xd8cdf0, emissive: 0x3a2a60 }), acqua: new THREE.MeshLambertMaterial({ color: 0x24384a }),
    calce: L(trama(tela(64, 64, (x, y) => scegli(CALCE, .35 + vn(x / 9, y / 9) * .45 + hash(x >> 1, y >> 1) * .2 - (y > 54 ? .25 : 0))), true)),
    paglia: L(trama(tela(32, 32, (x, y) => scegli(PAGLIA, .3 + hash(x, y >> 2) * .5 - (y % 8 < 1 ? .3 : 0))), true)) };
  const metti = (g, m, x, y, z, dove = sc) => { const o = new THREE.Mesh(g, m); o.position.set(x, y, z); o.castShadow = o.receiveShadow = true; dove.add(o); return o; };
  // come K.scatola, ma dentro il pezzo che si vuole: la trama segue le misure
  const asse = (m, x, y, z, w, h, d, dove = sc) => { const g = new THREE.BoxGeometry(w, h, d), p = g.attributes.position, n = g.attributes.normal, u = g.attributes.uv; for (let i = 0; i < p.count; i++) u.setXY(i, (Math.abs(n.getX(i)) > .5 ? p.getZ(i) + z : p.getX(i) + x) / 2, (Math.abs(n.getY(i)) > .5 ? p.getZ(i) + z : p.getY(i) + y) / 2); return metti(g, m, x, y, z, dove); };
  const palo = (x, y, z, r, h, dove = sc) => metti(new THREE.CylinderGeometry(r * .92, r, h, 7), mat.legno, x, y + h / 2, z, dove);
  const pezzo = nome => { const g = new THREE.Group(); g.name = nome; sc.add(g); return g; };
  terreno(sc, mat);

  // la cisterna: l'orlo di pietra, l'acqua in fondo, e il secchio
  { const { x0, x1, z0, z1 } = FOSSA, xm = (x0 + x1) / 2, zm = (z0 + z1) / 2; for (const z of [z0 - .13, z1 + .13]) asse(mat.muro, xm, .09, z, x1 - x0 + .52, .18, .26); for (const x of [x0 - .13, x1 + .13]) asse(mat.muro, x, .09, zm, .26, .18, z1 - z0);
    const a = metti(new THREE.PlaneGeometry(x1 - x0, z1 - z0), mat.acqua, xm, -2.2, zm); a.rotation.x = -Math.PI / 2; metti(new THREE.CylinderGeometry(.2, .16, .32, 9), mat.legno, x1 + .5, .16, z1 + .1); }

  // le case: muri di calce, tetto di paglia a due falde, porta, finestra con la luce, travi
  const casa = (x, z, w, h, d, giro = 0) => {
    const g = new THREE.Group(); g.position.set(x, 0, z); g.rotation.y = giro; sc.add(g); const in_ = (m, ...p) => asse(m, ...p, g);
    in_(mat.muro, 0, .22, 0, w + .12, .44, d + .12); in_(mat.calce, 0, h / 2 + .2, 0, w, h - .4, d);
    for (const s of [-1, 1]) in_(mat.legno, s * (w / 2 - .04), h / 2, d / 2 + .03, .2, h, .14); in_(mat.legno, 0, h - .1, d / 2 + .04, w + .1, .2, .16);
    const falda = Math.hypot(d / 2 + .55, 1.7), a = Math.atan2(1.7, d / 2 + .55); for (const s of [-1, 1]) { const o = asse(mat.paglia, 0, h + .78, s * (d / 4 + .24), w + .9, .3, falda + .2, g); o.rotation.x = s * a; }
    const T3 = new THREE.BufferGeometry(); T3.setAttribute('position', new THREE.Float32BufferAttribute([-w / 2, h, d / 2, -w / 2, h, -d / 2, -w / 2, h + 1.55, 0, w / 2, h, -d / 2, w / 2, h, d / 2, w / 2, h + 1.55, 0], 3)); T3.setAttribute('uv', new THREE.Float32BufferAttribute([0, 0, 1, 0, .5, 1, 0, 0, 1, 0, .5, 1], 2)); T3.computeVertexNormals(); const f = new THREE.Mesh(T3, mat.calce); mat.calce.side = 2; f.castShadow = true; g.add(f);
    in_(mat.legno, -w * .2, .98, d / 2 + .05, .95, 1.95, .1); in_(mat.ferro, -w * .2 + .3, 1, d / 2 + .12, .09, .09, .05); in_(mat.legno, w * .24, 1.55, d / 2 + .04, .95, .85, .1); in_(mat.nero, w * .24, 1.55, d / 2 + .1, .7, .6, .02); in_(mat.legno, w * .24, 1.55, d / 2 + .12, .07, .6, .03);
    asse(mat.muro, w * .28, h + 1.35, -.5, .55, 1.5, .55, g);
    return g;
  };
  casa(-7.2, -7.7, 4.4, 2.6, 3.2); casa(-1.6, -8.3, 4.8, 2.9, 3.4); casa(4.3, -7.9, 4.2, 2.5, 3.2); casa(10, -7.9, 4.6, 2.8, 3.4); casa(-13.2, -6.8, 4.4, 2.6, 3.4, .35); casa(15.6, -6.4, 4.4, 2.7, 3.4, -.35); casa(-19.6, -8, 4.6, 2.6, 3.4, .2); casa(21.4, -8.2, 4.6, 2.6, 3.4, -.2);
  for (const [x, z] of [[-4.5, -5.7], [1.5, -5.9], [7.2, -5.9]]) { palo(x, 0, z, .09, 2.1); K.fiamma(sc, x, 2.35, z + .1, .8, 9); }
  // il palco di assi, con lo stendardo
  for (let i = 0; i < 9; i++) asse(mat.legno, 5.2 + i * .44, .61, -3.7, .41, .05, 3.3); for (const x of [5.1, 8.9]) { palo(x, .6, -5.2, .1, 2.6); } asse(mat.legno, 7, 3.1, -5.2, 4.1, .14, .14); { const o = metti(new THREE.PlaneGeometry(2.6, 1.3), mat.panno, 7, 2.4, -5.1); o.castShadow = true; }
  // il carro di fieno, le botti, le casse
  { const [x, z] = COLONNE[0]; asse(mat.legno, x, .5, z, 1.5, .14, .9); for (const s of [-1, 1]) { asse(mat.legno, x, .72, z + s * .43, 1.5, .3, .07); const r = metti(new THREE.CylinderGeometry(.4, .4, .09, 11), mat.legno, x + .2, .4, z + s * .54); r.rotation.x = Math.PI / 2; } for (const [dx, y, r] of [[-.4, .85, .4], [.35, .82, .42], [0, 1.02, .44]]) metti(new THREE.IcosahedronGeometry(r, 1), mat.paglia, x + dx, y, z).scale.y = .7; const s = asse(mat.legno, x - 1.15, .38, z, 1, .08, .08); s.rotation.z = .35; }
  for (const [x, z, r, h] of COLONNE.slice(1, 3)) { metti(new THREE.CylinderGeometry(r * .85, r * .85, h, 11), mat.legno, x, h / 2, z); for (const y of [.22, .72]) metti(new THREE.CylinderGeometry(r * .89, r * .89, .07, 11), mat.ferro, x, y * h, z); }
  { const [x, z] = COLONNE[3]; asse(mat.legno, x - .1, .28, z, .72, .56, .66).rotation.y = .2; asse(mat.legno, x + .05, .74, z, .5, .4, .5).rotation.y = -.3; }

  // la campana appesa al palo storto
  { palo(3.75, 0, -.35, .15, 4.5); const b = metti(new THREE.CylinderGeometry(.09, .12, 2.7, 7), mat.legno, 2.85, 4.3, .45); b.rotation.set(0, .72, Math.PI / 2); }
  const campana = (dove, x, y, z, s) => { const p = [[.1, .5], [.26, .46], [.34, .2], [.4, -.12], [.56, -.38], [.6, -.48]].map(([a, b]) => new THREE.Vector2(a * s, b * s)), o = metti(new THREE.LatheGeometry(p, 14), mat.bronzo, x, y, z, dove); metti(new THREE.IcosahedronGeometry(.13 * s, 1), mat.ferro, x, y - .5 * s, z, dove); return o; };
  mat.bronzo.side = 2; const lamp = new THREE.Group(); lamp.name = 'lampadario'; campana(lamp, 0, 0, 0, 1.05); lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp);
  const catena = metti(new THREE.CylinderGeometry(.03, .03, 1.4), mat.ferro, LAMPADARIO.x, LAMPADARIO.y + 1.2, LAMPADARIO.z); catena.name = 'catena';
  K.appendi(TELA.x, .04, TELA.z, TELA.r * 2, 0, -Math.PI / 2);

  // quello che cambia: il paesino delle campane, quello delle undici sedie, quello della sbarra
  { const g = pezzo('paesino0'); for (const [x, z, h] of [[-9.6, -4.9, 5.4], [-7.6, -4.9, 5.4]]) palo(x, 0, z, .17, h, g); for (const y of [3.1, 5.2]) asse(mat.legno, -8.6, y, -4.9, 2.5, .18, .18, g); campana(g, -8.6, 4.35, -4.9, 1.35); campana(g, -9.1, 2.55, -4.9, .6); campana(g, -8.1, 2.55, -4.9, .6); for (const [x, y, z] of [[-1.6, 3.2, -6.3], [4.3, 2.8, -6.1], [10, 3.1, -6]]) campana(g, x, y, z, .5); }
  { const g = pezzo('paesino1'); for (let i = 0; i < 11; i++) { const alta = i === 7, x = -8.6 + i * .78 + (i > 6 ? 2.2 : 0) + (i > 7 ? 1 : 0), z = -5.05, s = alta ? 1.35 : 1; if (alta) { asse(mat.legno, 7, .5 * s + .62, -4.4, .7, .1, .6, g); asse(mat.legno, 7, 1.15 * s + .5, -4.68, .7, 1.4, .1, g); for (const a of [-1, 1]) for (const b of [-1, 1]) asse(mat.legno, 7 + a * .28, .95, -4.4 + b * .23, .09, .7, .09, g); continue; } if (i > 6) continue; asse(mat.legno, x, .45, z, .5, .08, .46, g); asse(mat.legno, x, .85, z - .2, .5, .72, .07, g); for (const a of [-1, 1]) for (const b of [-1, 1]) asse(mat.legno, x + a * .2, .21, z + b * .18, .07, .42, .07, g); }
    for (let i = 0; i < 3; i++) { const x = 9.6 + i * .8; asse(mat.legno, x, .45, -3.6, .5, .08, .46, g); asse(mat.legno, x, .85, -3.8, .5, .72, .07, g); for (const a of [-1, 1]) asse(mat.legno, x + a * .2, .21, -3.45, .07, .42, .07, g); } }
  { const g = pezzo('paesino2'); palo(-9.4, 0, -.6, .16, 1.5, g); palo(-9.4, 0, 3.6, .16, 1.5, g); asse(mat.legno, -9.4, 1.15, 1.5, .16, .18, 4.7, g); for (let i = 0; i < 4; i++) asse(mat.panno, -9.4, 1.15, -.1 + i * 1.05, .18, .2, .42, g); asse(mat.legno, 7, 1.15, -3.9, 1.5, .1, .8, g); for (const a of [-1, 1]) asse(mat.legno, 7 + a * .62, .85, -3.9, .1, .6, .7, g); for (const [x, z, n] of [[6.6, -3.8, 5], [6.9, -4, 3], [7.4, -3.8, 6]]) for (let i = 0; i < n; i++) metti(new THREE.CylinderGeometry(.09, .09, .04, 9), mat.bronzo, x, 1.22 + i * .045, z, g); }
  // la culla: il bozzolo nella cisterna, e i fili che salgono ai tetti
  { const g = pezzo('culla'), xm = (FOSSA.x0 + FOSSA.x1) / 2, zm = (FOSSA.z0 + FOSSA.z1) / 2; metti(new THREE.IcosahedronGeometry(.7, 2), mat.seta, xm, .15, zm, g).scale.set(.85, 1.25, .75); const o = K.appendi(xm, .22, zm, 2.6, 0, -Math.PI / 2); g.add(o);
    for (const [x, y, z] of [[-7.2, 3.2, -6.3], [-3.6, 3.2, -6.4], [.6, 3.3, -6.4], [4.3, 3, -6.2], [3.75, 4.4, -.35], [-4.5, 2.1, -5.7]]) { const a = new THREE.Vector3(xm, .7, zm), b = new THREE.Vector3(x, y, z), l = a.distanceTo(b), f = metti(new THREE.CylinderGeometry(.018, .018, l, 4), mat.seta, 0, 0, 0, g); f.position.copy(a).lerp(b, .5); f.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), b.clone().sub(a).normalize()); f.castShadow = false; } }

  let seme = 41; const r = () => { seme = seme + 0x6D2B79F5 | 0; let t = Math.imul(seme ^ seme >>> 15, 1 | seme); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const piante = {}, pianta = (n, x, z, s = 1) => (piante[n] ??= []).push([x, z, s]), alti = ['quercia_1', 'latifoglia_1', 'latifoglia_2', 'conifera_1', 'conifera_3', 'betulla_1'], messi = [];
  for (let i = 0; i < 900 && messi.length < 26; i++) {
    const x = EX0 + 1 + r() * (EX1 - EX0 - 2), dietro = r() < .55, z = dietro ? -12.4 + r() * .9 : -4 + r() * 7;
    if (!dietro && (Math.abs(x) < 13.5 || z > -1 && z < 4) || messi.some(p => Math.hypot(p[0] - x, (p[1] - z) * 1.4) < 2)) continue;
    messi.push([x, z]); pianta(alti[Math.floor(r() * alti.length)], x, z, 1.1 + r() * .4);
  }
  for (const [n, x, z, s] of [['cespuglio_1', -10.8, -4.6, .9], ['felci_1', 2.9, -5.7, .7], ['cespuglio_2', -11.4, 4.3, 1], ['cespuglio_fiori_1', 11.6, -2.6, 1], ['sassi_1', -8.4, 3.9, 1], ['cartello_1', -11, -.6, 1.1], ['masso_1', 13, 4.2, 1.1], ['ceppo_1', 9.8, 4.5, 1]]) pianta(n, x, z, s);
  const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), col = new THREE.Color();
  await Promise.all(Object.keys(piante).map(async n => {
    const c = await immagine(n), d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let piede = c.height;
    for (let y = c.height; y--;) { let k = 0; for (let x = 0; x < c.width; x++) if (d[(y * c.width + x) * 4 + 3] > 128) k++; if (k > 2) { piede = y + 1; break; } }
    const w = c.width / T, h = c.height / T, g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2 - (c.height - piede) / T, 0);
    const l = piante[n], a = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), l.length);
    l.forEach(([x, z, s], i) => { a.setMatrixAt(i, M.compose(new THREE.Vector3(x, altezza(x, z), z), Q.identity(), new THREE.Vector3(s, s, s))); a.setColorAt(i, col.setScalar(.75 + r() * .2)); }); sc.add(a);
  }));
  // ciuffi d'erba, solo dove non si cammina tutti i giorni
  { const c = tela(16, 12, (x, y) => { const h = [0, 0, 5, 0, 8, 3, 0, 10, 6, 0, 9, 0, 7, 4, 0, 0][x]; return y >= 12 - h ? [...scegli(ERBA, .85 - (y - 12 + h) / 13), 255] : [60, 90, 40, 0]; }), g = new THREE.PlaneGeometry(.5, .375); g.translate(0, .17, 0); const n = g.attributes.normal; for (let i = 0; i < 4; i++) n.setXYZ(i, 0, 1, 0);
    const m = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), 1100); let k = 0;
    for (let i = 0; i < 9000 && k < 1100; i++) { const x = EX0 + r() * (EX1 - EX0), z = -5.4 + r() * (EZ1 + 5.4); if (altezza(x, z) > 0 || Math.abs(z - 1.6) < 1.9 || Math.hypot(x / 1.7, z + .6) < 4.6 || x > FOSSA.x0 - .6 && x < FOSSA.x1 + .6 && z > FOSSA.z0 - .6 && z < FOSSA.z1 + .6 || vn(x * .9 + 50, z * .9) < .45) continue; const s = .6 + r() * .6; m.setMatrixAt(k++, M.makeScale(s, s, s).setPosition(x, 0, z)); }
    m.count = k; m.receiveShadow = true; m.frustumCulled = false; sc.add(m); }
  return { lamp, catena };
}
