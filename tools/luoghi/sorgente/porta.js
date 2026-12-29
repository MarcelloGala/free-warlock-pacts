// La porta di Gormash: la palizzata in fondo con il cancello chiuso, il terrapieno delle guardie a destra, il fosso, e una gabbia appesa a un palo.
// Le misure dello spiazzo sono quelle di Arena.Gate.
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, scegli, tela, trama, legno, mattoni, buca } from './pixel.js';
const X0 = -9, X1 = 9, Z0 = -5, Z1 = 5, EX0 = -26, EX1 = 26, EZ0 = -13, EZ1 = 8;
const FOSSA = { x0: -5.6, x1: -2.6, z0: -4, z1: -2.1 }, PEDANA = { x0: 4.6, z1: -1.8 }, TELA = { x: -6.6, z: 2.7, r: 1.25 }, LAMPADARIO = { x: 2.2, z: .6, r: 1.5, y: 2.4 };
const COLONNE = [[-2.1, .5, .5, .9], [3.6, 3.1, .45, .85], [6.3, 1.2, .42, .9], [-4.6, 3.9, .42, .8]], MURO = -5.75;
const inFossa = (x, z) => x > FOSSA.x0 && x < FOSSA.x1 && z > FOSSA.z0 && z < FOSSA.z1;
function altezza(x, z) {
  if (x > PEDANA.x0 && x < X1 && z < PEDANA.z1 && z > -5.6) return .6;
  if (x > PEDANA.x0 - .75 && x < X1 && z > -3.8 && z < -2.2) return .3;
  return 0;
}
export const PORTA = {
  X0, X1, Z0, Z1, FOSSA, PEDANA: { x1: -99, z1: -99 }, TELA, LAMPADARIO, COLONNE, altezza, inFossa, ostacoli: [], sfondo: 0x9fb39a, nebbia: [0x9fb39a, .016],
  parole: { appeso: 'la gabbia', cade: 'La gabbia crolla', vuoto: 'sulla terra battuta' },
  costruisci
};
const ERBA = ['#34521f', '#40642a', '#4d7631', '#5b8839', '#6f9c45'].map(rgb), TERRA = ['#5e4229', '#75553a', '#8a694a', '#a17f5b', '#b8976e'].map(rgb), PAGLIA = ['#54391f', '#7a5730', '#a07a42', '#c09a57', '#d9b873'].map(rgb);

/** Prato, con la terra battuta davanti al cancello e la strada che scende verso chi guarda. */
const suolo = () => tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
  const x = EX0 + px / T, z = EZ0 + py / T, n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22, alto = altezza(x, z);
  const strada = z < MURO ? 9 : Math.abs(x - .2 - Math.sin(z * .5) * .4) - 1.5, spiazzo = Math.hypot((x - .6) / 2, z + .6) - 3.4, fosso = Math.max(FOSSA.x0 - x, x - FOSSA.x1, FOSSA.z0 - z, z - FOSSA.z1) - .35;
  const d = Math.min(strada, spiazzo, fosso, alto > 0 ? -.3 : 9) + (vn(px / 9, py / 9) - .5) * .8;
  if (d < 0) return scegli(TERRA, vn(px / 17, py / 11) * .55 + hash(px, py) * .25 + hash(px >> 2, py >> 1) * .25 - (d > -.09 ? .35 : 0));
  return scegli(ERBA, n - (d < .07 ? .3 : 0));
});
export const immagine = n => new Promise((ok, no) => { const im = new Image(); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d', { willReadFrequently: true }).drawImage(im, 0, 0); ok(c); }; im.onerror = () => no(new Error('Manca ' + n)); im.src = `natura/${n}.png`; });

/** Piani uniti per riga, e facce verticali dove cambia l'altezza (come sulla strada); quelle della fossa sfumano nel buio. */
export function terreno(sc, mat, { EX0, EX1, EZ0, EZ1, altezza, inFossa }) {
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
  const { sc, L } = K, mat = { terra: L(trama(suolo())), muro: L(trama(mattoni(), true)), buca: L(trama(buca(), true), { side: 2 }), legno: L(trama(legno(), true)), ferro: new THREE.MeshLambertMaterial({ color: 0x4a4650 }), zanna: new THREE.MeshLambertMaterial({ color: 0xe0d2ac }), panno: new THREE.MeshLambertMaterial({ color: 0xa8281e, side: 2 }), nero: new THREE.MeshBasicMaterial({ color: 0x050308 }),
    paglia: L(trama(tela(32, 32, (x, y) => scegli(PAGLIA, .3 + hash(x, y >> 2) * .5 - (y % 8 < 1 ? .3 : 0))), true)) };
  const asse = (...p) => K.scatola(mat.legno, ...p), palo = (x, y, z, r, h, dove = sc) => { const o = new THREE.Mesh(new THREE.CylinderGeometry(r * .92, r, h, 7), mat.legno); o.position.set(x, y + h / 2, z); o.castShadow = o.receiveShadow = true; dove.add(o); return o; };
  const punta = (x, y, z, r, h, m = mat.legno, dove = sc) => { const o = new THREE.Mesh(new THREE.ConeGeometry(r, h, 7), m); o.position.set(x, y + h / 2, z); o.castShadow = true; dove.add(o); return o; };
  terreno(sc, mat, { EX0, EX1, EZ0, EZ1, altezza, inFossa });
  // il fosso: buio in fondo, e i pali appuntiti
  { const g = new THREE.Mesh(new THREE.PlaneGeometry(FOSSA.x1 - FOSSA.x0, FOSSA.z1 - FOSSA.z0), mat.nero); g.rotation.x = -Math.PI / 2; g.position.set((FOSSA.x0 + FOSSA.x1) / 2, -3.6, (FOSSA.z0 + FOSSA.z1) / 2); sc.add(g);
    for (let i = 0; i < 7; i++) punta(FOSSA.x0 + .35 + i * .38, -1.7, FOSSA.z0 + .45 + (i % 2) * .8, .13, 1.2 + hash(i, 3) * .3).rotation.z = (hash(i, 7) - .5) * .4; }
  // la palizzata: tronchi appuntiti, uno diverso dall'altro
  for (let x = EX0; x < EX1; x += .52) { if (x > -2.2 && x < 2.2) continue; const h = 2.9 + hash(Math.round(x * 9), 5) * .6, z = MURO + (hash(Math.round(x * 9), 8) - .5) * .12; palo(x, 0, z, .27, h); punta(x, h, z, .26, .45); }
  for (const s of [-1, 1]) { asse(s * 14.2, 1.1, MURO + .3, 24, .16, .1); asse(s * 14.2, 2.3, MURO + .3, 24, .16, .1); }
  // il cancello, con due pali grossi, l'architrave e le zanne; dietro un pezzo di strada buia
  for (const s of [-1, 1]) { palo(s * 2.1, 0, MURO + .1, .36, 4.5); punta(s * 2.1, 4.5, MURO + .1, .36, .6); const z = punta(s * 1.5, 4.2, MURO + .35, .16, 1.5, mat.zanna); z.rotation.z = -s * .7; K.fiamma(sc, s * 2.1, 2.55, MURO + .72, 1, 14); K.scatola(mat.ferro, s * 2.1, 2.2, MURO + .55, .12, .3, .3); }
  asse(0, 3.85, MURO + .1, 4.6, .5, .45); { const t = new THREE.Mesh(new THREE.IcosahedronGeometry(.36, 1), mat.zanna); t.position.set(0, 4.2, MURO + .3); t.castShadow = true; sc.add(t); for (const s of [-1, 1]) { const o = new THREE.Mesh(new THREE.BoxGeometry(.12, .14, .06), mat.nero); o.position.set(s * .13, 4.22, MURO + .65); sc.add(o); } }
  { const buio = new THREE.Mesh(new THREE.PlaneGeometry(3.6, 3.7), mat.nero); buio.position.set(0, 1.85, MURO - .35); sc.add(buio); }
  const cancello = new THREE.Group(); cancello.name = 'cancello'; cancello.position.set(0, 0, MURO + .1); sc.add(cancello);
  for (let i = 0; i < 7; i++) { const o = palo(-1.5 + i * .5, 0, 0, .2, 3.3 + hash(i, 2) * .2, cancello); o.position.z = 0; } for (const y of [.8, 2.4]) { const o = new THREE.Mesh(new THREE.BoxGeometry(3.5, .24, .12), mat.ferro); o.position.set(0, y, .24); o.castShadow = true; cancello.add(o); }
  for (const s of [-1, 1]) { const o = new THREE.Mesh(new THREE.PlaneGeometry(.95, 2), mat.panno); o.position.set(s * 3.35, 2.1, MURO + .42); sc.add(o); const z = new THREE.Mesh(new THREE.ConeGeometry(.16, .7, 5), mat.zanna); z.position.set(s * 3.35, 2.2, MURO + .5); z.rotation.z = s * .5; sc.add(z); }
  // il terrapieno: la torretta con il tetto di paglia, dietro, e un parapetto basso
  for (const x of [5.2, 8.6]) { palo(x, .6, -5.2, .17, 3.6); } asse(6.9, 2.9, -5.5, 4, .16, 1.1); { const t = new THREE.Mesh(new THREE.ConeGeometry(2.7, 1.5, 4), mat.paglia); t.rotation.y = Math.PI / 4; t.scale.z = .55; t.position.set(6.9, 4.9, -5.4); t.castShadow = true; sc.add(t); } K.fiamma(sc, 5.2, 2.6, -4.95, .8, 9);
  // ripari: la carretta di sacchi, due botti, le casse
  { const [x, z] = COLONNE[0]; asse(x, .55, z, 1, .14, .75); asse(x, .78, z - .34, 1, .36, .08); for (const s of [-1, 1]) { const r = new THREE.Mesh(new THREE.CylinderGeometry(.36, .36, .09, 11), mat.legno); r.rotation.x = Math.PI / 2; r.position.set(x + .1, .36, z + s * .44); r.castShadow = true; sc.add(r); } for (const [dx, dy] of [[-.25, .8], [.25, .78], [0, 1.05]]) { const o = new THREE.Mesh(new THREE.IcosahedronGeometry(.27, 1), mat.paglia); o.scale.set(1.1, .8, .9); o.position.set(x + dx, dy, z); o.castShadow = true; sc.add(o); } }
  for (const [x, z, r, h] of COLONNE.slice(1)) { const o = new THREE.Mesh(new THREE.CylinderGeometry(r * .85, r * .85, h, 11), mat.legno); o.position.set(x, h / 2, z); o.castShadow = o.receiveShadow = true; sc.add(o); for (const y of [.22, .72]) { const c = new THREE.Mesh(new THREE.CylinderGeometry(r * .89, r * .89, .07, 11), mat.ferro); c.position.set(x, y * h, z); sc.add(c); } }
  // la gabbia appesa al palo
  { palo(4.05, 0, -1.15, .16, 4.7); const b = new THREE.Mesh(new THREE.CylinderGeometry(.1, .13, 2.9, 7), mat.legno); b.rotation.set(0, .76, Math.PI / 2); b.position.set(3.1, 4.55, -.25); b.castShadow = true; sc.add(b); }
  const lamp = new THREE.Group(); lamp.name = 'lampadario'; { const pezzo = (g, m, x, y, z) => { const o = new THREE.Mesh(g, m); o.position.set(x, y, z); o.castShadow = true; lamp.add(o); return o; }; pezzo(new THREE.CylinderGeometry(.55, .55, .1, 10), mat.ferro, 0, -.55, 0); pezzo(new THREE.ConeGeometry(.6, .35, 10), mat.ferro, 0, .72, 0); for (let i = 0; i < 9; i++) pezzo(new THREE.BoxGeometry(.05, 1.15, .05), mat.ferro, Math.cos(i * .698) * .5, .02, Math.sin(i * .698) * .5); pezzo(new THREE.IcosahedronGeometry(.19, 1), mat.zanna, .08, -.32, .1); pezzo(new THREE.CylinderGeometry(.04, .04, .6, 5), mat.zanna, -.15, -.45, .05).rotation.z = 1.4; }
  lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp);
  const catena = new THREE.Mesh(new THREE.CylinderGeometry(.03, .03, 1.4), mat.ferro); catena.name = 'catena'; catena.position.set(LAMPADARIO.x, LAMPADARIO.y + 1.5, LAMPADARIO.z); sc.add(catena);
  K.appendi(TELA.x, .04, TELA.z, TELA.r * 2, 0, -Math.PI / 2); K.appendi(-3.9, 2.3, MURO + .5, 1.6, 0, 0, .4);
  // i tetti del paese, che spuntano da dietro
  for (const [x, w, h] of [[-13, 6, 5], [-6.4, 4.6, 5.6], [7, 5, 6.2], [14.5, 6.4, 5.2]]) { const t = new THREE.Mesh(new THREE.ConeGeometry(w * .72, 2.6, 4), mat.paglia); t.rotation.y = Math.PI / 4; t.scale.z = .7; t.position.set(x, h - 1, -10); t.castShadow = true; sc.add(t); asse(x, (h - 2) / 2, -10, w * .85, h - 2, 2.4); }

  let seme = 41; const r = () => { seme = seme + 0x6D2B79F5 | 0; let t = Math.imul(seme ^ seme >>> 15, 1 | seme); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const piante = {}, pianta = (n, x, z, s = 1) => (piante[n] ??= []).push([x, z, s]), alti = ['quercia_1', 'latifoglia_1', 'latifoglia_2', 'conifera_1', 'conifera_3', 'betulla_1'], messi = [];
  for (let i = 0; i < 900 && messi.length < 26; i++) {
    const x = EX0 + 1 + r() * (EX1 - EX0 - 2), dietro = r() < .55, z = dietro ? -12.4 + r() * 1.4 : -4.4 + r() * 7;
    if (!dietro && Math.abs(x) < 10.5 || messi.some(p => Math.hypot(p[0] - x, (p[1] - z) * 1.4) < 2)) continue;
    messi.push([x, z]); pianta(alti[Math.floor(r() * alti.length)], x, z, 1.1 + r() * .4);
  }
  for (const [n, x, z, s] of [['cespuglio_1', -8.8, -4.6, 1], ['felci_1', -7.6, -4.5, .9], ['cespuglio_2', -9.8, 3.6, 1], ['felci_1', 8.8, 4.4, .9], ['cespuglio_fiori_1', 10.6, 2.4, 1], ['sassi_1', -8.2, .6, 1], ['cartello_1', 9.9, -.4, 1.1], ['masso_1', -11.4, -1.2, 1.1], ['ceppo_1', 11.8, 4, 1]]) pianta(n, x, z, s);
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
    for (let i = 0; i < 9000 && k < 1100; i++) { const x = EX0 + r() * (EX1 - EX0), z = MURO + .5 + r() * (EZ1 - MURO - .5); if (altezza(x, z) > 0 || Math.abs(x - .2) < 2 || Math.hypot((x - .6) / 2, z + .6) < 3.7 || x > FOSSA.x0 - .6 && x < FOSSA.x1 + .6 && z > FOSSA.z0 - .6 && z < FOSSA.z1 + .6 || vn(x * .9 + 50, z * .9) < .45) continue; const s = .6 + r() * .6; m.setMatrixAt(k++, M.makeScale(s, s, s).setPosition(x, 0, z)); }
    m.count = k; m.receiveShadow = true; m.frustumCulled = false; sc.add(m); }
  return { lamp, catena };
}
