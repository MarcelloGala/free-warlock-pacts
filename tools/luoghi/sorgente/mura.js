// Le mura di Altamura, viste da fuori: due torri di pietra, il portone di quercia, il fossato rimasto a metà, il terrapieno degli arcieri a destra,
// e il cesto della spesa appeso alla sua trave. Le misure dello spiazzo sono quelle di Arena.Walls. Il portone si chiama "portone": quando cade, dietro c'è "breccia".
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, scegli, tela, trama, legno, buca } from './pixel.js';
import { terreno, immagine } from './porta.js';
const X0 = -9, X1 = 9, Z0 = -5, Z1 = 5, EX0 = -26, EX1 = 26, EZ0 = -13, EZ1 = 8;
const FOSSA = { x0: -6.8, x1: -3.6, z0: -1.4, z1: .4 }, PEDANA = { x0: 4.6, z1: -1.8 }, LAMPADARIO = { x: 2.4, z: .4, r: 1.5, y: 2.6 };
const COLONNE = [[-2.4, -.4, .55, .9], [4.4, 2.8, .5, .9], [6.6, .8, .5, .85], [-5.2, 3.2, .5, .8]], MURO = -5.9, ALTE = 4.6;
const inFossa = (x, z) => x > FOSSA.x0 && x < FOSSA.x1 && z > FOSSA.z0 && z < FOSSA.z1;
function altezza(x, z) {
  if (x > PEDANA.x0 && x < X1 && z < PEDANA.z1 && z > -5.6) return .6;
  if (x > PEDANA.x0 - .75 && x < X1 && z > -3.8 && z < -2.2) return .3;
  return 0;
}
export const MURA = {
  X0, X1, Z0, Z1, FOSSA, PEDANA: { x1: -99, z1: -99 }, TELA: { x: 98, z: 98, r: 1 }, LAMPADARIO, COLONNE, altezza, inFossa, ostacoli: [], sfondo: 0xa9b6c4, nebbia: [0xa9b6c4, .016],
  parole: { appeso: 'il cesto della spesa', cade: 'Il cesto della spesa crolla', vuoto: 'sull’erba vuota' },
  costruisci
};
const ERBA = ['#2f4a2c', '#3b5c35', '#4a6f41', '#5b834f', '#729a62'].map(rgb), GHIAIA = ['#4f4a4c', '#696264', '#827a7a', '#9c9390', '#b5aca5'].map(rgb), TERRA = ['#4b3626', '#634833', '#7a5b42', '#927053'].map(rgb), CHIARA = ['#4a4854', '#6d6b76', '#8d8b93', '#aba8aa', '#c6c2bd'].map(rgb), TEGOLE = ['#26303f', '#344155', '#44546b', '#576a83'].map(rgb);

/** Prato umido, la strada di ghiaia che arriva al portone, e la terra smossa intorno al fossato. */
const suolo = () => tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
  const x = EX0 + px / T, z = EZ0 + py / T, bordo = (vn(px / 9, py / 9) - .5) * .8;
  const strada = Math.min(z < MURO ? 9 : Math.abs(x) - 1.9, Math.hypot(x / 2.1, z + 3.6) - 2.1) + bordo, scavo = Math.max(FOSSA.x0 - x, x - FOSSA.x1, FOSSA.z0 - z, z - FOSSA.z1) - .5 + bordo;
  if (strada < 0) { const c = hash(px >> 2, py >> 2); return scegli(GHIAIA, .25 + c * .45 + vn(px / 20, py / 14) * .3 - (strada > -.1 ? .25 : 0)); }
  if (scavo < 0) return scegli(TERRA, vn(px / 13, py / 9) * .6 + hash(px >> 1, py >> 1) * .3);
  return scegli(ERBA, vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22 - (strada < .08 || scavo < .08 ? .3 : 0));
});
/** Conci grandi e chiari, con qualche macchia di muschio in basso. */
const conci = () => tela(128, 128, (x, y) => { const r = y >> 4, o = (r & 1) * 16, b = Math.floor((x + o) / 32) % 4, fx = (x + o) % 32, fy = y & 15; let k = .45 + hash(b, r) * .28 + hash(x >> 1, y >> 1) * .13; if (fy < 1 || fx < 1) k += .16; if (fy > 14 || fx > 30) k = .06; return vn(x / 11 + 7, y / 7) > .82 ? scegli(ERBA, k * .7) : scegli(CHIARA, k); });
const tegole = () => tela(32, 32, (x, y) => { const r = y >> 3, fx = (x + (r & 1) * 4) % 8; return scegli(TEGOLE, y % 8 > 6 || fx > 6 ? .05 : .45 + hash(x >> 3, r) * .35 + (y % 8 < 1 ? .2 : 0)); });

async function costruisci(K) {
  const { sc, L } = K, tinta = (c, o = {}) => new THREE.MeshLambertMaterial({ color: c, ...o });
  const mat = { terra: L(trama(suolo())), muro: L(trama(conci(), true)), buca: L(trama(buca(), true), { side: 2 }), legno: L(trama(legno(), true)), tetto: L(trama(tegole(), true)), ferro: tinta(0x4a4650), panno: tinta(0x2f5a8c, { side: 2 }), oro: tinta(0xd6a54a), vimini: tinta(0xb58a4e), verde: tinta(0x5f8a3c), mela: tinta(0xb2382c), nero: new THREE.MeshBasicMaterial({ color: 0x050308 }) };
  /** Una cassa con la trama che non si stira: un concio è sempre grande uguale. */
  const cassa = (m, x, y, z, w, h, d, dove = sc, rot) => {
    const g = new THREE.BoxGeometry(w, h, d), u = g.attributes.uv, p = g.attributes.position, n = g.attributes.normal;
    for (let i = 0; i < u.count; i++) { const X = p.getX(i) + x, Y = p.getY(i) + y, Z = p.getZ(i) + z; n.getY(i) ? u.setXY(i, X / 3, Z / 3) : n.getX(i) ? u.setXY(i, Z / 3, Y / 3) : u.setXY(i, X / 3, Y / 3); }
    const o = new THREE.Mesh(g, m); o.position.set(x, y, z); if (rot) o.rotation.set(...rot); o.castShadow = o.receiveShadow = true; dove.add(o); return o;
  };
  const tondo = (m, x, y, z, a, b, h, n = 10, dove = sc, rot) => { const o = new THREE.Mesh(new THREE.CylinderGeometry(a, b, h, n), m); o.position.set(x, y, z); if (rot) o.rotation.set(...rot); o.castShadow = o.receiveShadow = true; dove.add(o); return o; };
  const merli = (x0, x1, y, z, d = .5) => { for (let x = x0 + .45; x < x1; x += 1.1) cassa(mat.muro, x, y + .35, z, .62, .7, d); };
  terreno(sc, mat, { EX0, EX1, EZ0, EZ1, altezza, inFossa });
  // il fossato cominciato e mai finito: buio in fondo, due picconi piantati e la carriola
  { const g = new THREE.Mesh(new THREE.PlaneGeometry(FOSSA.x1 - FOSSA.x0, FOSSA.z1 - FOSSA.z0), mat.nero); g.rotation.x = -Math.PI / 2; g.position.set((FOSSA.x0 + FOSSA.x1) / 2, -3.6, (FOSSA.z0 + FOSSA.z1) / 2); sc.add(g); }
  for (const s of [-1, 1]) {
    // le cortine, le torri e il cammino di ronda
    cassa(mat.muro, s * 15.4, ALTE / 2, MURO, 22, ALTE, .9); cassa(mat.muro, s * 15.4, ALTE + .1, MURO + .15, 22, .25, 1.3); merli(s < 0 ? -26 : 4.4, s < 0 ? -4.4 : 26, ALTE + .2, MURO + .55, .3);
    cassa(mat.muro, s * 3.35, 3.1, MURO - .1, 2.3, 6.2, 1.5); cassa(mat.muro, s * 3.35, 6.3, MURO - .1, 2.7, .3, 1.9); merli(s * 3.35 - 1.45, s * 3.35 + 1.45, 6.4, MURO + .7, .3);
    cassa(mat.nero, s * 3.35, 4.5, MURO + .66, .22, .95, .06); cassa(mat.nero, s * 3.35, 4.5, MURO + .66, .6, .2, .06);
    const p = new THREE.Mesh(new THREE.PlaneGeometry(1.05, 2.3), mat.panno); p.position.set(s * 3.35, 2.75, MURO + .72); sc.add(p); cassa(mat.legno, s * 3.35, 3.95, MURO + .75, 1.35, .1, .12);
    tondo(mat.oro, s * 3.35, 2.95, MURO + .75, .27, .27, .04, 10, sc, [Math.PI / 2, 0, 0]); cassa(mat.oro, s * 3.35, 2.3, MURO + .74, .7, .09, .04);
    cassa(mat.ferro, s * 2.05, 2.15, MURO + .8, .12, .3, .3); K.fiamma(sc, s * 2.05, 2.55, MURO + .85, 1, 14);
    // una torre tonda, lontana, con il tetto di ardesia
    tondo(mat.muro, s * 11.6, 3.4, MURO - .2, 1.55, 1.7, 6.8, 12); const t = new THREE.Mesh(new THREE.ConeGeometry(2.1, 2.4, 12), mat.tetto); t.position.set(s * 11.6, 8, MURO - .2); t.castShadow = true; sc.add(t);
  }
  // sopra il portone: l'arco, il passaggio e la statua di chi ha fondato la città
  cassa(mat.muro, 0, 4.7, MURO - .1, 4.5, 1.7, 1.1); cassa(mat.muro, 0, 5.6, MURO, 4.5, .2, 1.4); merli(-2.1, 2.1, 5.7, MURO + .55, .3); cassa(mat.muro, 0, 3.98, MURO + .5, .7, .75, .3); tondo(mat.oro, 0, 4.7, MURO + .5, .42, .42, .06, 12, sc, [Math.PI / 2, 0, 0]);
  // il portone, chiuso; e dietro la strada della città, che si vede solo quando è a terra
  const portone = new THREE.Group(); portone.name = 'portone'; portone.position.set(0, 0, MURO + .1); sc.add(portone);
  for (let i = 0; i < 9; i++) cassa(mat.legno, -1.96 + i * .49, 1.9, 0, .46, 3.8, .26, portone); for (const y of [.7, 1.95, 3.2]) cassa(mat.ferro, 0, y, .17, 4.3, .24, .1, portone); cassa(mat.ferro, 0, 1.9, .16, .1, 3.8, .12, portone); for (const s of [-1, 1]) tondo(mat.ferro, s * .45, 1.55, .26, .2, .2, .07, 10, portone, [Math.PI / 2, 0, 0]);
  const breccia = new THREE.Group(); breccia.name = 'breccia'; breccia.position.set(0, 0, MURO + .1); sc.add(breccia);
  for (const [x, y, z, l, a, b] of [[-1.5, .14, .5, 2.6, .5, .05], [-.2, .12, .2, 2.2, -.35, .04], [1.3, .16, .65, 2.4, .9, -.06], [.5, .3, .1, 1.9, .15, .16]]) { cassa(mat.legno, x, y, z, l, .16, .44, breccia, [0, a, b]); cassa(mat.ferro, x, y + .1, z, .22, .05, .46, breccia, [0, a, b]); }
  for (const s of [-1, 1]) for (let i = 0; i < 4; i++) cassa(mat.legno, s * (2 - i * .16), 1.9 + i * .1 - (i % 2) * .9, 0, .3, 3.6 - i * .7 - (i % 2), .2, breccia, [0, 0, s * i * .05]);
  cassa(mat.nero, 0, 1.9, -.75, 4.4, 3.9, .05, breccia);
  // il terrapieno: la pedana di assi degli arcieri e il riparo con lo scudo della città
  for (const x of [5.2, 8.6]) cassa(mat.legno, x, 2, -5.1, .2, 2.8, .2); cassa(mat.tetto, 6.9, 3.5, -4.95, 4.4, .16, 1.5, sc, [.28, 0, 0]); K.fiamma(sc, 5.2, 2.5, -4.92, .8, 9);
  // ripari: due botti, la carriola piena di pietre, le casse del mercato
  { const [x, z] = COLONNE[0]; for (const [a, b, h] of [[-.2, -.08, .9], [.26, .14, .8]]) { tondo(mat.legno, x + a, h / 2, z + b, .3, .27, h, 11); for (const y of [.2, .75]) tondo(mat.ferro, x + a, h * y, z + b, .31, .31, .06, 11); } }
  { const [x, z] = COLONNE[1]; cassa(mat.legno, x, .27, z, .85, .54, .75, sc, [0, .25, 0]); cassa(mat.legno, x + .05, .72, z - .03, .55, .36, .5, sc, [0, -.3, 0]); }
  { const [x, z] = COLONNE[2]; tondo(mat.muro, x, .42, z, .42, .46, .84, 9); tondo(mat.muro, x, .88, z, .48, .44, .1, 9); }
  { const [x, z] = COLONNE[3]; cassa(mat.legno, x, .45, z, .95, .1, .7); for (const s of [-1, 1]) { cassa(mat.legno, x, .6, z + s * .34, .95, .3, .06); tondo(mat.legno, x + .1, .3, z + s * .42, .3, .3, .08, 10, sc, [Math.PI / 2, 0, 0]); } for (const [a, b, c] of [[-.25, .62, .05], [.2, .64, -.1], [0, .78, .02]]) { const o = new THREE.Mesh(new THREE.IcosahedronGeometry(.2, 0), mat.muro); o.position.set(x + a, b, z + c); o.castShadow = true; sc.add(o); } }
  // la trave della carrucola e il cesto della spesa
  { cassa(mat.legno, 4.05, 2.4, -1.35, .24, 4.8, .24); const a = [4.05, -1.35], b = [LAMPADARIO.x, LAMPADARIO.z], l = Math.hypot(a[0] - b[0], a[1] - b[1]); cassa(mat.legno, (a[0] + b[0]) / 2, 4.65, (a[1] + b[1]) / 2, l + .3, .18, .18, sc, [0, Math.atan2(-(b[1] - a[1]), b[0] - a[0]), 0]); }
  const lamp = new THREE.Group(); lamp.name = 'lampadario'; tondo(mat.vimini, 0, -.1, 0, .62, .46, .7, 12, lamp); tondo(mat.legno, 0, .26, 0, .66, .66, .08, 12, lamp); tondo(mat.ferro, 0, .75, 0, .03, .03, .9, 5, lamp, [0, 0, .5]); tondo(mat.ferro, 0, .75, 0, .03, .03, .9, 5, lamp, [0, 0, -.5]);
  for (const [m, x, z, r] of [[mat.verde, -.25, .1, .24], [mat.mela, .15, .28, .15], [mat.mela, .33, .05, .15], [mat.vimini, .05, -.2, .24]]) { const o = new THREE.Mesh(new THREE.IcosahedronGeometry(r, 1), m); o.position.set(x, .36, z); o.castShadow = true; lamp.add(o); }
  lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp);
  const catena = tondo(mat.ferro, LAMPADARIO.x, LAMPADARIO.y + 1.5, LAMPADARIO.z, .03, .03, 1.2, 5); catena.name = 'catena';
  // i tetti di ardesia della città, che spuntano da dietro
  for (const [x, w, h] of [[-17, 6, 7], [-7.4, 4.6, 7.4], [6.8, 5, 8], [16.6, 6.4, 7]]) { const t = new THREE.Mesh(new THREE.ConeGeometry(w * .72, 3, 4), mat.tetto); t.rotation.y = Math.PI / 4; t.scale.z = .7; t.position.set(x, h - 1, -10.4); t.castShadow = true; sc.add(t); cassa(mat.muro, x, (h - 2) / 2, -10.4, w * .85, h - 2, 2.4); }

  let seme = 67; const r = () => { seme = seme + 0x6D2B79F5 | 0; let t = Math.imul(seme ^ seme >>> 15, 1 | seme); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const piante = {}, pianta = (n, x, z, s = 1) => (piante[n] ??= []).push([x, z, s]), messi = [];
  for (let i = 0; i < 600 && messi.length < 14; i++) { const x = EX0 + 1 + r() * (EX1 - EX0 - 2), z = -4 + r() * 6.6; if (Math.abs(x) < 11 || messi.some(p => Math.hypot(p[0] - x, (p[1] - z) * 1.4) < 2.2)) continue; messi.push([x, z]); pianta(['conifera_1', 'conifera_3', 'betulla_1'][Math.floor(r() * 3)], x, z, 1.1 + r() * .4); }
  for (const [n, x, z, s] of [['cespuglio_1', -8.8, -4.7, 1], ['felci_1', -8.4, 4.5, .9], ['cespuglio_2', -10, 3.6, 1], ['cespuglio_fiori_1', 10.4, 2.4, 1], ['sassi_1', -8.6, 1.6, 1], ['cippo_1', 9.9, .4, 1.1], ['masso_1', -11.4, -1.2, 1.1], ['lanterna_1', 9.6, 4.2, 1]]) pianta(n, x, z, s);
  const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), col = new THREE.Color();
  await Promise.all(Object.keys(piante).map(async n => {
    const c = await immagine(n), d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let piede = c.height;
    for (let y = c.height; y--;) { let k = 0; for (let x = 0; x < c.width; x++) if (d[(y * c.width + x) * 4 + 3] > 128) k++; if (k > 2) { piede = y + 1; break; } }
    const w = c.width / T, h = c.height / T, g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2 - (c.height - piede) / T, 0);
    const l = piante[n], a = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), l.length);
    l.forEach(([x, z, s], i) => { a.setMatrixAt(i, M.compose(new THREE.Vector3(x, altezza(x, z), z), Q.identity(), new THREE.Vector3(s, s, s))); a.setColorAt(i, col.setScalar(.75 + r() * .2)); }); sc.add(a);
  }));
  return { lamp, catena };
}
