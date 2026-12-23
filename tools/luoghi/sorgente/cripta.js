// I Resti di Gorrok: la cripta della prova di combattimento, con il bozzolo che si apre.
import * as THREE from './three.module.min.js';
import { ragnatela, tela, trama, hash, scegli, pavimento, mattoni, legno } from './pixel.js';
const X0 = -9, X1 = 9, Z0 = -5, Z1 = 5, FOSSA = { x0: 2, x1: 5, z0: -3.4, z1: -1 }, PEDANA = { x1: -4.6, z1: -1.6 }, TELA = { x: 3.4, z: 2.6, r: 1.25 }, LAMPADARIO = { x: .4, z: 1.7, r: 1.5, y: 3.7 };
const COLONNE = [[-2.4, -3, .42, 4.4], [.2, -.9, .42, 1.35], [6.6, -.6, .42, 4.4], [-1.2, 3.9, .42, .9]];
function altezza(x, z) {
  if (x < PEDANA.x1 && z < PEDANA.z1) return .8;
  if (x < PEDANA.x1 + .75 && z > -3.7 && z < -2.1) return .4;
  return 0;
}
const inFossa = (x, z) => x > FOSSA.x0 && x < FOSSA.x1 && z > FOSSA.z0 && z < FOSSA.z1;
export const CRIPTA = {
  X0, X1, Z0, Z1, FOSSA, PEDANA, TELA, LAMPADARIO, COLONNE, altezza, inFossa, ostacoli: [[-6.9, -4.2, .75]], sfondo: 0x07050d, nebbia: [0x140d26, .022],
  parole: { appeso: 'il lampadario', cade: 'Il lampadario crolla', vuoto: 'sul pavimento vuoto' },
  costruisci
};
function costruisci(K) {
  const { sc, gruppo, L } = K, mat = { terra: L(trama(pavimento(X1 - X0, Z1 - Z0))), muro: L(trama(mattoni(), true)), legno: L(trama(legno(), true)) };
  // pavimento a riquadri di mezza unità, con la fossa
  { const P = [], N = [], U = [], c = .1; // passo fine: i bordi di fossa e gradini cadono sui multipli di 0,1
    const riga = (x0, x1, z0, z1, h) => { for (const [x, z] of [[x0, z0], [x0, z1], [x1, z1], [x0, z0], [x1, z1], [x1, z0]]) { P.push(x, h, z); N.push(0, 1, 0); U.push((x - X0) / (X1 - X0), 1 - (z - Z0) / (Z1 - Z0)); } };
    for (let j = 0; j < 100; j++) { let da = 0, prima = null; for (let i = 0; i <= 180; i++) { const x = X0 + (i + .5) * c, z = Z0 + (j + .5) * c, h = i === 180 ? 'fine' : inFossa(x, z) ? null : altezza(x, z); if (i && h !== prima) { if (prima !== null) riga(X0 + da * c, X0 + i * c, Z0 + j * c, Z0 + (j + 1) * c, prima); da = i; } prima = h; } }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(N, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(U, 2)); const o = new THREE.Mesh(g, mat.terra); o.receiveShadow = true; gruppo.add(o); }
  const F = FOSSA, mx = (F.x0 + F.x1) / 2, mz = (F.z0 + F.z1) / 2;
  K.scatola(mat.muro, mx, -2.01, F.z0 - .1, 3.4, 4, .2); K.scatola(mat.muro, F.x0 - .1, -2.01, mz, .2, 4, 2.4); K.scatola(mat.muro, F.x1 + .1, -2.01, mz, .2, 4, 2.4);
  { const g = new THREE.Mesh(new THREE.PlaneGeometry(3, 2.4), new THREE.MeshBasicMaterial({ color: 0x4a1f8a })); g.rotation.x = -Math.PI / 2; g.position.set(mx, -3.6, mz); sc.add(g); const l = new THREE.PointLight(0x8b46ff, 16, 6, 1.6); l.position.set(mx, -2.2, mz); sc.add(l); }
  // pedana e gradini (facce davanti e a destra)
  K.scatola(mat.muro, (X0 + PEDANA.x1) / 2, .39, PEDANA.z1 - .06, PEDANA.x1 - X0, .8, .12); K.scatola(mat.muro, PEDANA.x1 - .06, .39, -3.3, .12, .8, 3.4);
  K.scatola(mat.muro, PEDANA.x1 + .375, .19, -2.9, .75, .4, 1.6);
  K.scatola(mat.muro, 0, -2.51, Z1 - .02, 19, 5, .02);
  // muri, archi, colonne
  K.scatola(mat.muro, 0, 2.6, Z0 - .3, 19, 5.4, .6); K.scatola(mat.muro, X0 - .3, 2.6, 0, .6, 5.4, 10); K.scatola(mat.muro, X1 + .3, 2.6, 0, .6, 5.4, 10);
  for (const x of [-8.4, -5.2, -.4, 3.4, 7.8]) { K.scatola(mat.muro, x, 2.4, Z0 + .12, .6, 4.8, .3); K.scatola(mat.muro, x, 4.3, Z0 + .18, .9, .3, .45); }
  for (const [x, z, r, h] of COLONNE) { K.scatola(mat.muro, x, h / 2, z, r * 1.7, h, r * 1.7); K.scatola(mat.muro, x, .12, z, r * 2.4, .24, r * 2.4); if (h > 3) K.scatola(mat.muro, x, h - .2, z, r * 2.4, .3, r * 2.4); else { K.scatola(mat.muro, x + .75, .12, z + .35, .4, .24, .3).rotation.y = .6; } }
  // la porta verso l'uscita
  const nero = new THREE.MeshBasicMaterial({ color: 0x030208 }); K.scatola(nero, X1 - .02, 1.2, 2.2, .06, 2.4, 1.5); K.scatola(mat.legno, X1 - .1, 2.5, 2.2, .25, .25, 2);
  // ragnatele
  K.appendi(TELA.x, .03, TELA.z, TELA.r * 2, 0, -Math.PI / 2); K.appendi(-6.9, 2.6, -4.6, 3.6, 0, 0, .3); K.appendi(-8.6, 3, -2.6, 3.4, 1.2); K.appendi(5.6, 3.6, -4.55, 2.6, 0, 0, 1); K.appendi(-3.9, 3.8, -4.55, 2, 0, 0, .7); K.appendi(.4, 3.5, -4.55, 1.9, 0, 0, 2);
  // il bozzolo, chiuso finché Fosco non si sveglia
  const guscio = aperto => trama(tela(40, 64, (x, y) => { const dx = (x - 20) / 17, dy = (y - 32) / 31, d = dx * dx + dy * dy; if (d > 1) return [0, 0, 0, 0]; const apre = aperto && Math.abs(x - 20 - Math.sin(y / 5) * 1.6) < 6 * (1 - Math.abs(dy) * 1.05); if (apre) return hash(x, y) > .93 ? [150, 130, 190, 255] : [18, 10, 30, 255]; const k = .35 + (1 - d) * .4 + Math.sin(x * .7 + y * .45) * .12 + Math.sin(x * .5 - y * .6) * .12 + hash(x, y) * .12; return scegli([[74, 62, 100], [112, 98, 142], [156, 142, 184], [200, 190, 220], [232, 226, 244]], k); }));
  const chiuso = guscio(false), aperto = guscio(true), matB = new THREE.MeshLambertMaterial({ map: aperto, alphaTest: .5, side: 2, emissive: 0x2a1546 }), bozzolo = new THREE.Mesh(new THREE.PlaneGeometry(1.5, 2.4), matB); bozzolo.position.set(-6.9, 2.1, -4.2); bozzolo.castShadow = true; sc.add(bozzolo);
  { const z = K.scatola(mat.legno, -5.7, 1.02, -4.1, .5, .44, .34); z.rotation.y = .4; K.scatola(mat.legno, -5.7, 1.3, -4.1, .42, .14, .3).rotation.y = .4; } // lo zaino di un uomo che non c'è più
  // lampadario
  const lamp = new THREE.Group(); { const prendi = o => { gruppo.remove(o); lamp.add(o); return o; }; for (let i = 0; i < 4; i++) { const o = prendi(K.scatola(mat.legno, 0, 0, 0, 1.7, .1, .13)); o.rotation.y = i * Math.PI / 4; } lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp); }
  const catena = new THREE.Mesh(new THREE.CylinderGeometry(.025, .025, 3), new THREE.MeshLambertMaterial({ color: 0x6b6070 })); catena.position.set(LAMPADARIO.x, LAMPADARIO.y + 1.5, LAMPADARIO.z); sc.add(catena);
  // luci
  sc.add(new THREE.HemisphereLight(0x8c86c8, 0x2a2036, 1.15));
  const luna = new THREE.DirectionalLight(0xa99aff, 1.7); luna.position.set(-7, 12, 6); luna.castShadow = true; luna.shadow.mapSize.set(2048, 2048); Object.assign(luna.shadow.camera, { left: -11, right: 11, top: 9, bottom: -9, near: 1, far: 30 }); luna.shadow.bias = -.0008; luna.shadow.normalBias = .03; sc.add(luna);
  for (const x of [-2.9, 1.6, 6]) { K.scatola(mat.legno, x, 2.1, Z0 + .15, .1, .5, .1); K.fiamma(sc, x, 2.55, Z0 + .25, 1, 9); }
  for (let i = 0; i < 6; i++) { const a = i / 6 * 6.28; K.fiamma(lamp, Math.cos(a) * .75, .25, Math.sin(a) * .75, .5, i ? 0 : 13); }
  return { lamp, catena, apri(si) { matB.map = si ? aperto : chiuso; matB.needsUpdate = true; }, anima(t) { matB.emissiveIntensity = matB.map === chiuso ? 2.2 + Math.sin(t * 2.6) * 1.1 : 1; } };
}
