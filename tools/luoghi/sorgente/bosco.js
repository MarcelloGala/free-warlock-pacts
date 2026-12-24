// Il bosco di Dagna: il sentiero con le tracce, poi la radura con la capanna dei cacciatori (la porta è a destra, sulla veranda).
// Le misure della radura sono quelle di Arena.Woods: veranda, fossa per i lupi, ragnatela, trappola di tronchi, tronchi e massi.
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, scegli, tela, trama, legno, buca } from './pixel.js';
const X0 = -9, X1 = 9, Z0 = -5, Z1 = 5, EX0 = -28, EX1 = 21, EZ0 = -13, EZ1 = 8;
const FOSSA = { x0: -5, x1: -2, z0: 1.9, z1: 3.9 }, PEDANA = { x1: 9, z1: -1.8 }, TELA = { x: -1.2, z: -3, r: 1.25 }, LAMPADARIO = { x: 1.6, z: -.2, r: 1.5, y: 2.3 };
const COLONNE = [[-3.9, -1.7, .42, 4.4], [2.9, 3, .42, .8], [6.4, 1.4, .42, .9], [-6.9, -3.6, .4, 4.4]], TRACCE = { x: -16.6, z: .1 };
const inFossa = (x, z) => x > FOSSA.x0 && x < FOSSA.x1 && z > FOSSA.z0 && z < FOSSA.z1;
const altezza = (x, z) => z < -9.4 + Math.sin(x * .5) * .8 ? 1.6 : 0;
const sentiero = x => 1.2 + Math.sin(x * .33 + 1) * .6;
export const BOSCO = {
  X0, X1, Z0, Z1, FOSSA, PEDANA, TELA, LAMPADARIO, COLONNE, altezza, inFossa, ostacoli: [], sfondo: 0x5f7a72, nebbia: [0x5f7a72, .024],
  parole: { appeso: 'la trappola di tronchi', cade: 'La trappola di tronchi crolla', vuoto: 'sull’erba vuota' },
  costruisci
};
const ERBA = ['#22402a', '#2c5230', '#386338', '#477440', '#5b874a'].map(rgb), TERRA = ['#43342b', '#574436', '#6b5542', '#80674f', '#967b5e'].map(rgb), ROCCIA = ['#25262e', '#343640', '#474a52', '#5e6266', '#7a7f7c'].map(rgb);
const PAGLIA = ['#3a3524', '#514a2f', '#6b613a', '#877a49', '#a3945c'].map(rgb);

const suolo = () => tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
  const x = EX0 + px / T, z = EZ0 + py / T;
  let n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22;
  const radura = Math.hypot((x - .8) / 1.9, z - .8) - 2.9, strada = x < 4 ? Math.abs(z - sentiero(x)) - .62 : 9;
  const d = Math.min(strada, radura + .4) + (vn(px / 9, py / 9) - .5) * .9;
  if (d < 0) { let k = vn(px / 17, py / 11) * .55 + hash(px, py) * .25 + hash(px >> 2, py >> 1) * .25; if (d > -.09) k -= .35; return scegli(TERRA, k); }
  if (d < .07) n -= .3;
  // il ciglio della buca: terra smossa, senza erba
  const ciglio = Math.max(FOSSA.x0 - x, x - FOSSA.x1, FOSSA.z0 - z, z - FOSSA.z1);
  if (ciglio < .24 + vn(px / 7, py / 7) * .2) return scegli(TERRA, .15 + ciglio + hash(px >> 1, py >> 1) * .3);
  // foglie cadute
  if (hash(px >> 1, (py >> 1) + 321) > .982) return [[122, 84, 44], [146, 104, 52], [98, 70, 40]][(px >> 1) % 3];
  const r = hash(px >> 3, (py >> 3) + 500);
  if (r > .72) { const lx = px & 7, ly = py & 7; if ((lx === 2 && ly > 2 && ly < 6) || (lx === 4 && ly > 1 && ly < 6)) n += .28; if (ly === 6 && lx > 1 && lx < 6) n -= .2; }
  return scegli(ERBA, n);
});
const roccia = () => tela(128, 96, (x, y) => {
  const w = y + vn(x / 14, y / 20) * 9, r = Math.floor(w / 13), q = x + (r % 2) * 11 + vn(r * 3, x / 9) * 4, b = Math.floor(q / 22), fy = (w % 13) / 13, fx = (q % 22) / 22;
  let k = .35 + hash(b, r) * .3 + (.5 - fy) * .35 + hash(x >> 1, y >> 1) * .14; if (fy > .88 || fx < .05) k = .05;
  return vn(x / 9, y / 9 + 40) > .7 && hash(x, y) > .3 ? scegli(ERBA, k * .6) : scegli(ROCCIA, k);
});
const paglia = () => tela(64, 64, (x, y) => { const f = y % 16; return scegli(PAGLIA, .3 + hash(x, y >> 4) * .4 + hash(x >> 1, y) * .15 + (f < 3 ? -.3 : f / 60)); });
const immagine = n => new Promise((ok, no) => { const im = new Image(); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d', { willReadFrequently: true }).drawImage(im, 0, 0); ok(c); }; im.onerror = () => no(new Error('Manca ' + n)); im.src = `natura/${n}.png`; });

/** Piani uniti per riga, e facce verticali dove cambia l'altezza (come sulla strada). */
function terreno(sc, mat) {
  const c = .1, NX = Math.round((EX1 - EX0) / c), NZ = Math.round((EZ1 - EZ0) / c), A = { p: [], n: [], u: [] }, B = { p: [], n: [], u: [] }, C = { p: [], n: [], u: [] };
  const H = (i, j) => { const x = EX0 + (i + .5) * c, z = EZ0 + (j + .5) * c; return inFossa(x, z) ? -4 : altezza(x, z); };
  const faccia = (D, n, v, t) => { for (const i of [0, 1, 2, 0, 2, 3]) { D.p.push(...v[i]); D.n.push(...n); D.u.push(...t[i]); } };
  const fondo = y => (y + 4) / 4;
  const u = x => (x - EX0) / (EX1 - EX0), w = z => 1 - (z - EZ0) / (EZ1 - EZ0);
  for (let j = 0; j < NZ; j++) {
    const z0 = EZ0 + j * c, z1 = z0 + c; let da = 0, h = H(0, j), sotto = j + 1 < NZ ? H(0, j + 1) : -3;
    for (let i = 1; i <= NX; i++) {
      const q = i < NX ? H(i, j) : 99, s = i < NX && j + 1 < NZ ? H(i, j + 1) : -3, x = EX0 + i * c;
      if (q !== h && i < NX) { const alto = Math.max(h, q), basso = Math.min(h, q); if (basso === -4) faccia(C, [h > q ? 1 : -1, 0, 0], [[x, alto, z0], [x, basso, z0], [x, basso, z1], [x, alto, z1]], [[z0 / 4, fondo(alto)], [z0 / 4, 0], [z1 / 4, 0], [z1 / 4, fondo(alto)]]); else faccia(B, [h > q ? 1 : -1, 0, 0], [[x, alto, z0], [x, basso, z0], [x, basso, z1], [x, alto, z1]], [[z0 / 4, alto / 3], [z0 / 4, basso / 3], [z1 / 4, basso / 3], [z1 / 4, alto / 3]]); }
      if (q === h && s === sotto) continue;
      const xa = EX0 + da * c;
      if (h > -4) faccia(A, [0, 1, 0], [[xa, h, z0], [xa, h, z1], [x, h, z1], [x, h, z0]], [[u(xa), w(z0)], [u(xa), w(z1)], [u(x), w(z1)], [u(x), w(z0)]]);
      if (sotto < h && sotto === -4) faccia(C, [0, 0, 1], [[xa, h, z1], [xa, sotto, z1], [x, sotto, z1], [x, h, z1]], [[xa / 4, fondo(h)], [xa / 4, 0], [x / 4, 0], [x / 4, fondo(h)]]);
      else if (sotto < h) faccia(B, [0, 0, 1], [[xa, h, z1], [xa, sotto, z1], [x, sotto, z1], [x, h, z1]], [[xa / 4, h / 3], [xa / 4, sotto / 3], [x / 4, sotto / 3], [x / 4, h / 3]]);
      da = i; h = q; sotto = s;
    }
  }
  for (const [D, m] of [[A, mat.terra], [B, mat.roccia], [C, mat.buca]]) {
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(D.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(D.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(D.u, 2));
    const o = new THREE.Mesh(g, m); o.receiveShadow = true; o.castShadow = D === B; sc.add(o);
  }
}

function capanna(K, mat) {
  const { sc } = K, asse = (x, y, z, w, h, d) => K.scatola(mat.legno, x, y, z, w, h, d);
  // veranda e scalino: qui l'altezza la danno le assi, non il terreno
  asse(6.8, .25, -4.05, 4.4, .5, 4.5); asse(4.22, .125, -3, .75, .25, 1.6);
  // muri di tronchi
  for (let i = 0; i < 6; i++) { const y = .72 + i * .42; for (const [x, w] of [[5.45, 1.5], [8.15, 2.1]]) asse(x, y, -5.2, w, .4, .34); asse(4.8, y, -6.8, .34, .4, 3.4); asse(9.2, y, -6.8, .34, .4, 3.4); }
  asse(6.65, 2.8, -5.2, 1.1, .42, .34);
  // porta, socchiusa, con la luce dentro
  K.scatola(new THREE.MeshBasicMaterial({ color: 0xffb060 }), 6.65, 1.5, -5.36, .9, 2, .05); const porta = asse(6.5, 1.5, -5.08, .8, 2, .1); porta.rotation.y = -.35;
  K.scatola(new THREE.MeshBasicMaterial({ color: 0xffc478 }), 8.2, 1.75, -5.01, .7, .6, .03); asse(8.2, 1.75, -4.98, .07, .6, .04); asse(8.2, 1.75, -4.98, .7, .07, .04);
  // tetto a due falde, il colmo corre da sinistra a destra
  for (const [z, a] of [[-5.75, .62], [-8.05, -.62]]) { const o = K.scatola(mat.paglia, 7, 4.05, z, 5.4, .22, 2.95); o.rotation.x = a; }
  asse(7, 4.95, -6.9, 5.5, .2, .24);
  asse(9.3, .85, -2.4, .5, .7, .5); asse(8.75, .72, -2.1, .4, .42, .4);
  const lanterna = new THREE.Group(); sc.add(lanterna); asse(5.75, 2.3, -4.95, .08, .08, .4); K.fiamma(lanterna, 5.75, 2.05, -4.75, .6, 16);
  // legna tagliata accanto al muro
  for (const [x, y] of [[3.3, .2], [3.75, .2], [3.52, .55]]) { const t = new THREE.Mesh(new THREE.CylinderGeometry(.21, .21, 1.3, 7), mat.legno); t.position.set(x, y, -5.4); t.rotation.x = Math.PI / 2; t.castShadow = true; sc.add(t); }
}

async function costruisci(K) {
  const { sc, L } = K, mat = { terra: L(trama(suolo())), roccia: L(trama(roccia(), true), { side: 2 }), buca: L(trama(buca(), true), { side: 2 }), legno: L(trama(legno(), true)), paglia: L(trama(paglia(), true)), punta: L(trama(legno(), true), { color: 0xffe0b0 }) };
  const tronco = (x, y, z, r, h, giro) => { const t = new THREE.Mesh(new THREE.CylinderGeometry(r * .75, r, h, 8), mat.legno); t.position.set(x, y, z); if (giro) t.rotation.set(...giro); t.castShadow = t.receiveShadow = true; sc.add(t); return t; };
  terreno(sc, mat); capanna(K, mat);
  // la fossa per i lupi: buio in fondo, pali appuntiti, e quello che resta dei rami che la coprivano
  { const x = (FOSSA.x0 + FOSSA.x1) / 2, z = (FOSSA.z0 + FOSSA.z1) / 2, g = new THREE.Mesh(new THREE.PlaneGeometry(3, 2), new THREE.MeshBasicMaterial({ color: 0x050304 })); g.rotation.x = -Math.PI / 2; g.position.set(x, -3.6, z); sc.add(g);
    for (const [dx, dz, su, a] of [[-1.05, -.5, -.3, .12], [-.35, .1, -.5, -.1], [.3, -.55, -.22, .06], [.95, -.1, -.4, -.14]]) { tronco(x + dx, su - 1.75, z + dz, .11, 3, [0, 0, a]); const p = new THREE.Mesh(new THREE.ConeGeometry(.085, .4, 8), mat.punta); p.position.set(x + dx - Math.sin(a) * 1.7, su - .06, z + dz); p.rotation.z = a; p.castShadow = true; sc.add(p); }
    for (const [dx, dz, l, a] of [[-1.35, -.75, 1.5, .5], [1.3, -.8, 1.4, -.65], [-.2, -1.08, 2.2, .08], [1.5, .55, 1.3, .9], [-1.55, .7, 1.2, -.8]]) tronco(x + dx, .07, z + dz, .06, l, [0, a, Math.PI / 2]); }
  for (const [x, z, r, h] of COLONNE) if (h < 3) { K.scatola(mat.roccia, x, h / 2, z, r * 1.8, h, r * 1.6).rotation.y = .3; K.scatola(mat.roccia, x + .3, h * .3, z + .3, r * 1.3, h * .6, r).rotation.y = -.5; } else tronco(x, 3.5, z, r, 7);
  // la trappola: tre tronchi legati, appesi al ramo di un albero in fondo alla radura
  const lamp = new THREE.Group(); lamp.name = 'lampadario'; for (const [y, z] of [[.15, -.3], [.15, .3], [.62, 0]]) { const o = new THREE.Mesh(new THREE.CylinderGeometry(.28, .28, 2.3, 8), mat.legno); o.position.set(0, y, z); o.rotation.z = Math.PI / 2; o.castShadow = true; lamp.add(o); }
  for (const x of [-.7, .7]) { const o = new THREE.Mesh(new THREE.BoxGeometry(.1, 1.05, 1.15), mat.paglia); o.position.set(x, .36, 0); lamp.add(o); }
  lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp);
  const catena = new THREE.Mesh(new THREE.CylinderGeometry(.035, .035, 2.7), mat.paglia); catena.name = 'catena'; catena.position.set(LAMPADARIO.x, LAMPADARIO.y + 2.2, LAMPADARIO.z); sc.add(catena);
  tronco(1.7, 3.5, -6.1, .5, 7); tronco(1.65, 5.75, -2.9, .2, 6.6, [Math.PI / 2, 0, 0]);
  K.appendi(TELA.x, .04, TELA.z, TELA.r * 2, 0, -Math.PI / 2); K.appendi(-.4, 2.2, -5.7, 2.4, 0, 0, .3); K.appendi(-21, 2.1, -3, 2, .2);
  // le tracce: il fagotto vuoto sul ceppo e le impronte
  { const stoffa = L(trama(tela(16, 16, (x, y) => (x >> 2) + (y >> 2) & 1 ? [168, 62, 52] : [206, 178, 142]))); K.scatola(stoffa, TRACCE.x, .62, TRACCE.z + .1, .55, .1, .4).rotation.y = .4; K.scatola(stoffa, TRACCE.x + .24, .48, TRACCE.z + .32, .2, .34, .05).rotation.z = .2; K.scatola(mat.legno, TRACCE.x, .28, TRACCE.z, .62, .56, .5).rotation.y = .2;
    const orma = new THREE.MeshLambertMaterial({ color: 0x1c140f }); for (let i = 0; i < 9; i++) { const x = -21 + i * .72, o = new THREE.Mesh(new THREE.PlaneGeometry(.26, .12), orma); o.rotation.x = -Math.PI / 2; o.position.set(x, .012, sentiero(x) + (i % 2 ? .13 : -.13)); o.receiveShadow = true; sc.add(o); } }

  let seme = 23; const r = () => { seme = seme + 0x6D2B79F5 | 0; let t = Math.imul(seme ^ seme >>> 15, 1 | seme); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const piante = {}, pianta = (n, x, z, s = 1) => (piante[n] ??= []).push([x, z, s]), alti = ['conifera_1', 'conifera_2', 'conifera_3', 'conifera_1', 'quercia_2', 'latifoglia_4', 'morto_1', 'betulla_1'], messi = [];
  for (let i = 0; i < 2200 && messi.length < 86; i++) {
    const x = EX0 + 1 + r() * (EX1 - EX0 - 2), z = -12.4 + r() * 8.9;
    if (x > 2.6 && x < 11 && z > -9.6 || z > -5.6 && x > -10 && x < 11 || Math.abs(altezza(x, z + .7) - altezza(x, z)) > .3 || messi.some(p => Math.hypot(p[0] - x, (p[1] - z) * 1.4) < 1.55)) continue;
    messi.push([x, z]); pianta(alti[Math.floor(r() * alti.length)], x, z, 1.2 + r() * .55);
  }
  for (const [n, x, z, s] of [['felci_1', -25, 3.2, 1.1], ['masso_2', -22.4, 3.9, 1.1], ['felci_1', -19.4, -.9, 1], ['cespuglio_1', -10.2, -2.4, 1], ['felci_1', -13.6, -1.2, 1.1], ['tronco_1', -11.4, 3.9, 1.1], ['sassi_1', -10.6, -.6, 1], ['felci_1', -8.2, 4.5, 1], ['cespuglio_2', 1, -4.7, 1], ['felci_1', -3, -4.7, 1.1], ['ceppo_1', 8.3, 4.2, 1], ['cespuglio_3', 11, 1.8, 1.1], ['felci_1', 10.6, -1.4, 1], ['masso_1', 12.6, -3, 1.2], ['felci_1', 4.7, 4.5, .9], ['conifera_2', 13.6, .4, 1.4], ['conifera_1', 12.2, 4, 1.3]]) pianta(n, x, z, s);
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
    const m = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), 1500); let k = 0;
    for (let i = 0; i < 9000 && k < 1500; i++) { const x = EX0 + r() * (EX1 - EX0), z = EZ0 + r() * (EZ1 - EZ0); if (Math.abs(z - sentiero(x)) < 1.1 || Math.hypot((x - .8) / 1.9, z - .8) < 3.2 || (x > 3.2 && x < 9.8 && z < -1.4) || (x > -5.4 && x < -1.6 && z > 1.4 && z < 4.3) || vn(x * .9 + 50, z * .9) < .42) continue; const s = .6 + r() * .7; m.setMatrixAt(k++, M.makeScale(s, s, s).setPosition(x, altezza(x, z), z)); }
    m.count = k; m.receiveShadow = true; m.frustumCulled = false; sc.add(m); }
  return { lamp, catena };
}
