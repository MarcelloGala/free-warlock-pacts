// La sala del trono di Altamura: lastre lucide, il trono sulla pedana in fondo, quattro colonne (le due davanti spezzate, per vedere chi combatte),
// il tavolo per dodici apparecchiato per uno, gli stendardi e un lampadario di ferro. Le misure sono quelle di Arena.Throne.
import * as THREE from './three.module.min.js';
import { hash, vn, rgb, scegli, tela, trama, legno, T } from './pixel.js';
const X0 = -8, X1 = 8, Z0 = -4.8, Z1 = 4.6, LAMPADARIO = { x: 0, z: .9, r: 1.5, y: 3 }, PEDANA = { x: 2.6, z1: -3 };
const COLONNE = [[-4.4, -2.8, .4, 4.4], [4.4, -2.8, .4, 4.4], [-4.4, 2.8, .4, 1.2], [4.4, 2.8, .4, 1.2]], TAVOLO = { x: 6, z0: -1.7, z1: 1.3 };
const altezza = (x, z) => Math.abs(x) < PEDANA.x && z < PEDANA.z1 ? .3 : 0;
export const TRONO = {
  X0, X1, Z0, Z1, FOSSA: { x0: 98, x1: 98, z0: 98, z1: 98 }, PEDANA: { x1: -99, z1: -99 }, TELA: { x: 98, z: 98, r: 1 }, LAMPADARIO, COLONNE, altezza, inFossa: () => false, ostacoli: [], sfondo: 0x15131f, nebbia: [0x15131f, .02],
  parole: { appeso: 'il lampadario di ferro', cade: 'Il lampadario di ferro crolla', vuoto: 'sul pavimento' },
  costruisci
};
const LASTRE = ['#3a3a48', '#4d4e5e', '#626475', '#7a7c8b', '#9496a0'].map(rgb), CHIARA = ['#454250', '#5f5c6b', '#7c7983', '#99959a', '#b5b0ae'].map(rgb), TAPPETO = ['#1c3558', '#254672', '#2f588d', '#3c6ca6'].map(rgb), ORO = ['#8a6426', '#b78a38', '#dcb257'].map(rgb);

/** Lastre a scacchi e, dal portone al trono, la guida blu con i bordi d'oro. */
const pavimento = () => tela((X1 - X0) * T, (Z1 - Z0) * T, (px, py) => {
  const x = X0 + px / T, a = Math.abs(x);
  if (a < 1.25) { if (a > 1.1 || a > .92 && a < .98) return scegli(ORO, .3 + hash(px >> 1, py >> 1) * .5); const f = (px + (py >> 4 & 1) * 12) % 24, g = py % 16; return Math.abs(f - 12) + Math.abs(g - 8) < 3 ? scegli(ORO, .4) : scegli(TAPPETO, .3 + vn(px / 9, py / 9) * .4 + hash(px, py) * .15); }
  const c = px / 40 | 0, r = py / 40 | 0, fx = px % 40, fy = py % 40; let k = ((c + r) % 2 ? .3 : .52) + hash(c, r) * .16 + (vn(px / 26, py / 26) - .5) * .2 + hash(px >> 1, py >> 1) * .07; if (fx < 1 || fy < 1) k += .14; if (fx > 38 || fy > 38) k = .05; return scegli(LASTRE, k);
});
const conci = () => tela(128, 128, (x, y) => { const r = y >> 4, o = (r & 1) * 16, b = Math.floor((x + o) / 32) % 4, fx = (x + o) % 32, fy = y & 15; let k = .4 + hash(b, r) * .26 + hash(x >> 1, y >> 1) * .12; if (fy < 1 || fx < 1) k += .14; if (fy > 14 || fx > 30) k = .06; return scegli(CHIARA, k); });

async function costruisci(K) {
  const { sc, L } = K, tinta = (c, o = {}) => new THREE.MeshLambertMaterial({ color: c, ...o });
  const mat = { suolo: L(trama(pavimento())), muro: L(trama(conci(), true)), legno: L(trama(legno(), true)), ferro: tinta(0x3e3a46), panno: tinta(0x2f588d, { side: 2 }), rosso: tinta(0x8c2f3a), oro: tinta(0xd6a54a), cera: tinta(0xe8dcc0), piatto: tinta(0xc9ccd6), vetro: new THREE.MeshBasicMaterial({ color: 0x9fc4e8 }) };
  const cassa = (m, x, y, z, w, h, d, dove = sc, rot) => {
    const g = new THREE.BoxGeometry(w, h, d), u = g.attributes.uv, p = g.attributes.position, n = g.attributes.normal;
    for (let i = 0; i < u.count; i++) { const X = p.getX(i) + x, Y = p.getY(i) + y, Z = p.getZ(i) + z; n.getY(i) ? u.setXY(i, X / 3, Z / 3) : n.getX(i) ? u.setXY(i, Z / 3, Y / 3) : u.setXY(i, X / 3, Y / 3); }
    const o = new THREE.Mesh(g, m); o.position.set(x, y, z); if (rot) o.rotation.set(...rot); o.castShadow = o.receiveShadow = true; dove.add(o); return o;
  };
  const tondo = (m, x, y, z, a, b, h, n = 12, dove = sc, rot) => { const o = new THREE.Mesh(new THREE.CylinderGeometry(a, b, h, n), m); o.position.set(x, y, z); if (rot) o.rotation.set(...rot); o.castShadow = o.receiveShadow = true; dove.add(o); return o; };
  const piano = (m, x, y, z, w, d, u0 = 0, u1 = 1, v0 = 0, v1 = 1) => { const g = new THREE.PlaneGeometry(w, d); g.rotateX(-Math.PI / 2); const u = g.attributes.uv; for (let i = 0; i < 4; i++) u.setXY(i, u.getX(i) ? u1 : u0, u.getY(i) ? v1 : v0); const o = new THREE.Mesh(g, m); o.position.set(x, y, z); o.receiveShadow = true; sc.add(o); };
  piano(mat.suolo, 0, 0, (Z0 + Z1) / 2, X1 - X0, Z1 - Z0); cassa(mat.muro, 0, -.4, Z1 + .05, X1 - X0 + .4, .78, .2);
  // la pedana, con la guida che ci sale sopra
  const v = z => (Z1 - z) / (Z1 - Z0), W = PEDANA.x * 2, D = PEDANA.z1 - Z0; cassa(mat.muro, 0, .145, Z0 + D / 2, W, .29, D); piano(mat.suolo, 0, .3, Z0 + D / 2, W, D, (-PEDANA.x - X0) / (X1 - X0), (PEDANA.x - X0) / (X1 - X0), v(PEDANA.z1), 1); cassa(mat.panno, 0, .15, PEDANA.z1 + .01, 2.3, .29, .03);
  // le pareti: in fondo alte, con due finestre strette; di lato basse abbastanza da non coprire
  cassa(mat.muro, 0, 2.8, Z0 - .25, X1 - X0 + .9, 5.6, .5); for (const s of [-1, 1]) { cassa(mat.muro, s * (X1 + .2), 2.4, 0, .4, 4.8, Z1 - Z0 + .4); cassa(mat.muro, s * (X1 - .02), .3, 0, .2, .6, Z1 - Z0); cassa(mat.muro, s * 5, .3, Z0 + .06, 5, .6, .14); }
  cassa(mat.legno, 0, 5.35, Z0 + .15, X1 - X0, .35, .4);
  for (const s of [-1, 1]) {
    const x = s * 6.4; cassa(mat.vetro, x, 3, Z0 + .02, .8, 2.3, .06); for (const q of [-.45, .45]) cassa(mat.muro, x + q, 3, Z0 + .05, .14, 2.6, .16); cassa(mat.muro, x, 4.25, Z0 + .05, 1.1, .2, .2); cassa(mat.muro, x, 1.75, Z0 + .08, 1.2, .16, .3); cassa(mat.ferro, x, 3, Z0 + .07, .06, 2.3, .05); for (const y of [2.4, 3, 3.6]) cassa(mat.ferro, x, y, Z0 + .07, .8, .05, .05);
    const l = new THREE.PointLight(0x9fc4e8, 7, 7, 2); l.position.set(x, 2.8, Z0 + 1.1); sc.add(l);
    // gli stendardi della città, il blu e la torre d'oro
    for (const a of [2.1, 3.35]) { const p = new THREE.Mesh(new THREE.PlaneGeometry(.95, 3), mat.panno); p.position.set(s * a, 3.35, Z0 + .1); p.receiveShadow = true; sc.add(p); cassa(mat.legno, s * a, 4.88, Z0 + .12, 1.15, .09, .1); cassa(mat.oro, s * a, 3.6, Z0 + .12, .3, .55, .03); for (const q of [-.12, 0, .12]) cassa(mat.oro, s * a + q, 3.94, Z0 + .12, .07, .14, .03); cassa(mat.oro, s * a, 1.95, Z0 + .12, .95, .1, .03); }
  }
  // le colonne: due intere, con la torcia; due spezzate, perché il restauro aspetta i soldi da vent'anni
  for (const [x, z, r, h] of COLONNE) {
    tondo(mat.muro, x, .12, z, r * 1.02, r * 1.05, .24, 12); tondo(mat.muro, x, h / 2, z, r * .78, r * .84, h, 12);
    if (h > 2) { tondo(mat.muro, x, h + .1, z, r * 1.1, r * .8, .3, 12); cassa(mat.muro, x, h + .45, z, .95, .4, .95); cassa(mat.muro, x, h + .8, (Z0 + z) / 2 - .1, .6, .4, 2.6); cassa(mat.ferro, x, 2.1, z + .42, .1, .3, .26); K.fiamma(sc, x, 2.5, z + .5, .95, 13); }
    else { tondo(mat.muro, x + .04, h + .04, z, r * .55, r * .78, .14, 7, sc, [.12, 0, .1]); }
  }
  // il trono: schienale altissimo, i braccioli, il cuscino consumato al centro
  { const z = -4.05, y = .3; cassa(mat.legno, 0, y + .3, z, 1.25, .6, .95); cassa(mat.rosso, 0, y + .66, z + .06, 1, .14, .8); cassa(mat.legno, 0, y + 1.5, z - .42, 1.3, 2.4, .16); cassa(mat.rosso, 0, y + 1.45, z - .33, .9, 1.5, .06); for (const s of [-1, 1]) { cassa(mat.legno, s * .6, y + .85, z, .16, .14, .95); cassa(mat.legno, s * .6, y + .45, z + .42, .16, .9, .14); cassa(mat.oro, s * .6, y + 2.8, z - .42, .2, .34, .2); tondo(mat.oro, s * .6, y + .95, z + .44, .1, .1, .1, 8); } cassa(mat.oro, 0, y + 2.75, z - .42, .95, .12, .18); cassa(mat.oro, 0, y + 2.95, z - .42, .34, .4, .14); }
  for (const s of [-1, 1]) { tondo(mat.ferro, s * 2.15, .9, -4.45, .05, .16, 1.2, 8); tondo(mat.ferro, s * 2.15, 1.55, -4.45, .3, .16, .16, 10); K.fiamma(sc, s * 2.15, 1.85, -4.45, .8, 8); }
  // il tavolo per dodici: un piatto solo, vicino al trono
  { const { x, z0, z1 } = TAVOLO, m = (z0 + z1) / 2, l = z1 - z0; cassa(mat.legno, x, .82, m, 1.05, .12, l); for (const a of [-.4, .4]) for (const b of [z0 + .2, z1 - .2]) cassa(mat.legno, x + a, .38, b, .14, .76, .14); cassa(mat.panno, x, .885, m, .4, .02, l); tondo(mat.piatto, x, .91, z0 + .45, .2, .16, .04, 12); tondo(mat.piatto, x - .33, .97, z0 + .3, .07, .05, .18, 8); for (const b of [m - .1, z1 - .4]) { tondo(mat.oro, x, .97, b, .03, .09, .18, 7); tondo(mat.cera, x, 1.13, b, .045, .045, .16, 6); } K.fiamma(sc, x, 1.3, m - .1, .32, 3); }
  // il lampadario di ferro: un cerchio grande con le candele
  const lamp = new THREE.Group(); lamp.name = 'lampadario'; { const c = new THREE.Mesh(new THREE.TorusGeometry(.95, .07, 6, 18), mat.ferro); c.rotation.x = Math.PI / 2; c.castShadow = true; lamp.add(c); for (let i = 0; i < 4; i++) cassa(mat.ferro, 0, 0, 0, 1.9, .06, .06, lamp, [0, i * Math.PI / 4, 0]); tondo(mat.ferro, 0, .35, 0, .05, .12, .75, 8, lamp); for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4, x = Math.cos(a) * .95, z = Math.sin(a) * .95; tondo(mat.ferro, x, .1, z, .12, .07, .08, 8, lamp); tondo(mat.cera, x, .22, z, .05, .05, .2, 6, lamp); if (i % 2) K.fiamma(lamp, x, .42, z, .34, i === 3 ? 12 : 0); } }
  lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp);
  const catena = tondo(mat.ferro, LAMPADARIO.x, LAMPADARIO.y + 1.7, LAMPADARIO.z, .035, .035, 2, 5); catena.name = 'catena';
  return { lamp, catena };
}
