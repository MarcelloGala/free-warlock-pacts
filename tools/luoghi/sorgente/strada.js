// La strada fra i Resti di Gorrok e Gormash: sentiero nel bosco, radura dello scontro, accampamento dei Carovanieri.
// La radura (x da -9 a 9) ha gli stessi elementi della cripta: roccia da cui tirare, crepaccio, ragnatela, qualcosa da far cadere.
import * as THREE from './three.module.min.js';
import { T, hash, vn, rgb, scegli, tela, trama, legno, buca } from './pixel.js';
const X0 = -9, X1 = 9, Z0 = -5, Z1 = 5, EX0 = -29, EX1 = 29, EZ0 = -12, EZ1 = 8;
const FOSSA = { x0: 3.5, x1: 6.5, z0: 1.8, z1: 3.8 }, PEDANA = { x1: -4.6, z1: -1.6 }, TELA = { x: .6, z: -2.9, r: 1.25 }, LAMPADARIO = { x: 3.4, z: -.9, r: 1.5, y: 2.4 };
const COLONNE = [[-1.8, .2, .42, .8], [1.9, 2.9, .42, .9], [6.9, -1.9, .4, 4.4], [-3.4, 3.7, .42, .75]];
export const CAMPO = { x: 20, z: .6 };
function altezza(x, z) {
  if (x > X0 && x < PEDANA.x1 && z < PEDANA.z1 && z > -6.3) return .8;
  if (x > X0 && x < PEDANA.x1 + .75 && z > -3.7 && z < -2.1) return .4;
  if (z < -7 + Math.sin(x * .45) * .7) return 1.6;
  return 0;
}
const inFossa = (x, z) => x > FOSSA.x0 && x < FOSSA.x1 && z > FOSSA.z0 && z < FOSSA.z1;
const sentiero = x => 1.1 + Math.sin(x * .28) * .5;
export const STRADA = {
  X0, X1, Z0, Z1, FOSSA, PEDANA, TELA, LAMPADARIO, COLONNE, altezza, inFossa, ostacoli: [], sfondo: 0x9fb39a, nebbia: [0x9fb39a, .016],
  parole: { appeso: 'il vespaio', cade: 'Il vespaio crolla', vuoto: 'dove non c’è nessuno' },
  costruisci
};
const ERBA = ['#34521f', '#40642a', '#4d7631', '#5b8839', '#6f9c45'].map(rgb), TERRA = ['#5e4229', '#75553a', '#8a694a', '#a17f5b', '#b8976e'].map(rgb), ROCCIA = ['#2c2830', '#3d3840', '#544c50', '#6d625f', '#8a7b70'].map(rgb);
const suolo = () => tela((EX1 - EX0) * T, (EZ1 - EZ0) * T, (px, py) => {
  const x = EX0 + px / T, z = EZ0 + py / T; let n = vn(px / 46, py / 46) * .55 + vn(px / 13 + 9, py / 13) * .3 + hash(px >> 1, py >> 1) * .22;
  if (altezza(x, z) > 0 && altezza(x, z) < 1) { let k = .5 + (vn(px / 12, py / 12) - .5) * .7 + hash(px >> 1, py >> 1) * .16; return vn(px / 15 + 7, py / 15) > .66 ? scegli(ERBA, n) : scegli(ROCCIA, k); }
  const rad = Math.hypot((x - .5) / 1.7, z - .6) - 3.1, campo = Math.hypot((x - CAMPO.x) / 1.3, z - CAMPO.z) - 2.4;
  const d = Math.min(Math.abs(z - sentiero(x)) - .75, rad + .5, campo) + (vn(px / 9, py / 9) - .5) * .7;
  if (d < 0) { let k = vn(px / 17, py / 11) * .55 + hash(px, py) * .25 + hash(px >> 2, py >> 1) * .25; if (d > -.09) k -= .35; if (hash(px >> 2, (py >> 2) + 77) > .955) k = .98; return scegli(TERRA, k); }
  const ciglio = Math.max(FOSSA.x0 - x, x - FOSSA.x1, FOSSA.z0 - z, z - FOSSA.z1);
  if (ciglio < .2 + vn(px / 7, py / 7) * .22) return scegli(TERRA, .12 + ciglio + hash(px >> 1, py >> 1) * .3);
  if (d < .07) n -= .3;
  const r = hash(px >> 3, (py >> 3) + 500); if (r > .72) { const lx = px & 7, ly = py & 7; if ((lx === 2 && ly > 2 && ly < 6) || (lx === 4 && ly > 1 && ly < 6) || (lx === 5 && ly === 4)) n += .28; if (ly === 6 && lx > 1 && lx < 6) n -= .2; }
  if (hash(px, py + 999) > .9985) return [[232, 217, 160], [217, 143, 154], [207, 212, 238]][px % 3];
  return scegli(ERBA, n);
});
const roccia = () => tela(128, 96, (x, y) => { const w = y + vn(x / 14, y / 20) * 9, r = Math.floor(w / 13), q = x + (r % 2) * 11 + vn(r * 3, x / 9) * 4, b = Math.floor(q / 22), fy = (w % 13) / 13, fx = (q % 22) / 22; let k = .35 + hash(b, r) * .3 + (.5 - fy) * .35 + hash(x >> 1, y >> 1) * .14; if (fy > .88 || fx < .05) k = .05; if (vn(x / 9, y / 9 + 40) > .74 && hash(x, y) > .3) return scegli(ERBA, k * .6); return scegli(ROCCIA, k); });
const immagine = n => new Promise((ok, no) => { const im = new Image(); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d', { willReadFrequently: true }).drawImage(im, 0, 0); ok(c); }; im.onerror = () => no(new Error('Manca ' + n)); im.src = `natura/${n}.png`; });

async function costruisci(K) {
  const { sc, L } = K, mat = { terra: L(trama(suolo())), roccia: L(trama(roccia(), true), { side: 2 }), buca: L(trama(buca(), true), { side: 2 }), legno: L(trama(legno(), true)), nero: new THREE.MeshBasicMaterial({ color: 0x07040d }) };
  // terreno: piani uniti per riga, e facce verticali dove cambia l'altezza
  { const c = .1, NX = Math.round((EX1 - EX0) / c), NZ = Math.round((EZ1 - EZ0) / c), A = { p: [], n: [], u: [] }, B = { p: [], n: [], u: [] }, C = { p: [], n: [], u: [] }, fondo = y => (y + 4) / 4, H = (i, j) => { const x = EX0 + (i + .5) * c, z = EZ0 + (j + .5) * c; return inFossa(x, z) ? -4 : altezza(x, z); };
    const faccia = (D, n, v, t) => { for (const i of [0, 1, 2, 0, 2, 3]) { D.p.push(...v[i]); D.n.push(...n); D.u.push(...t[i]); } };
    const u = x => (x - EX0) / (EX1 - EX0), w = z => 1 - (z - EZ0) / (EZ1 - EZ0);
    for (let j = 0; j < NZ; j++) { const z0 = EZ0 + j * c, z1 = z0 + c; let da = 0, h = H(0, j), sotto = j + 1 < NZ ? H(0, j + 1) : -3, sopra = j ? H(0, j - 1) : h;
      for (let i = 1; i <= NX; i++) { const q = i < NX ? H(i, j) : 99, s = i < NX && j + 1 < NZ ? H(i, j + 1) : -3, o = i < NX && j ? H(i, j - 1) : q; const x = EX0 + i * c;
        if (q !== h && i < NX) { const alto = Math.max(h, q), basso = Math.min(h, q); if (basso === -4) faccia(C, [h > q ? 1 : -1, 0, 0], [[x, alto, z0], [x, basso, z0], [x, basso, z1], [x, alto, z1]], [[z0 / 4, fondo(alto)], [z0 / 4, 0], [z1 / 4, 0], [z1 / 4, fondo(alto)]]); else faccia(B, [h > q ? 1 : -1, 0, 0], [[x, alto, z0], [x, basso, z0], [x, basso, z1], [x, alto, z1]], [[z0 / 4, alto / 3], [z0 / 4, basso / 3], [z1 / 4, basso / 3], [z1 / 4, alto / 3]]); }
        if (q !== h || s !== sotto || o !== sopra) { const xa = EX0 + da * c; if (h > -4) faccia(A, [0, 1, 0], [[xa, h, z0], [xa, h, z1], [x, h, z1], [x, h, z0]], [[u(xa), w(z0)], [u(xa), w(z1)], [u(x), w(z1)], [u(x), w(z0)]]); if (sotto < h && sotto === -4) faccia(C, [0, 0, 1], [[xa, h, z1], [xa, sotto, z1], [x, sotto, z1], [x, h, z1]], [[xa / 4, fondo(h)], [xa / 4, 0], [x / 4, 0], [x / 4, fondo(h)]]); else if (sotto < h) faccia(B, [0, 0, 1], [[xa, h, z1], [xa, sotto, z1], [x, sotto, z1], [x, h, z1]], [[xa / 4, h / 3], [xa / 4, sotto / 3], [x / 4, sotto / 3], [x / 4, h / 3]]); da = i; h = q; sotto = s; sopra = o; } } }
    for (const [D, m] of [[A, mat.terra], [B, mat.roccia], [C, mat.buca]]) { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(D.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(D.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(D.u, 2)); const o = new THREE.Mesh(g, m); o.receiveShadow = true; o.castShadow = D === B; sc.add(o); } }
  // il crepaccio: buio in fondo, e qualche sasso smosso sul ciglio
  { const mx = (FOSSA.x0 + FOSSA.x1) / 2, mz = (FOSSA.z0 + FOSSA.z1) / 2, g = new THREE.Mesh(new THREE.PlaneGeometry(3, 2), new THREE.MeshBasicMaterial({ color: 0x050304 })); g.rotation.x = -Math.PI / 2; g.position.set(mx, -3.6, mz); sc.add(g);
    for (const [dx, dz, l, a] of [[-1.62, -.7, .26, .4], [-1.2, -1.12, .2, 1], [.1, -1.14, .3, .2], [.75, -1.1, .18, .7], [1.63, -.35, .28, .9], [1.6, .6, .2, .3], [-1.66, .5, .2, 1.2]]) K.scatola(mat.roccia, mx + dx, l * .3, mz + dz, l, l * .7, l * .8).rotation.y = a; }
  // ripari: tre massi e un tronco vivo
  for (const [x, z, r, h] of COLONNE) if (h < 3) { K.scatola(mat.roccia, x, h / 2, z, r * 1.8, h, r * 1.6).rotation.y = .3; K.scatola(mat.roccia, x + .3, h * .3, z + .3, r * 1.3, h * .6, r).rotation.y = -.5; } else { const t = new THREE.Mesh(new THREE.CylinderGeometry(r * .7, r, h, 8), mat.legno); t.position.set(x, h / 2, z); t.castShadow = t.receiveShadow = true; sc.add(t); }
  // il vespaio appeso al ramo
  const lamp = new THREE.Group(), carta = L(trama(tela(48, 48, (x, y) => { const f = (y + Math.sin(x / 4) * 2) % 7; return scegli([[92, 70, 44], [128, 100, 62], [164, 134, 88], [196, 168, 118]], (f < 1.4 ? .1 : .55) + hash(x >> 1, y >> 1) * .3); }))); for (const [y, r, h] of [[.35, .28, .3], [.08, .48, .34], [-.24, .52, .34], [-.54, .34, .3]]) { const o = new THREE.Mesh(new THREE.CylinderGeometry(r * .9, r, h, 9), carta); o.position.y = y + .5; o.castShadow = true; lamp.add(o); }
  { const b = new THREE.Mesh(new THREE.BoxGeometry(.22, .2, .1), mat.nero); b.position.set(0, .22, .5); lamp.add(b); } lamp.position.set(LAMPADARIO.x, LAMPADARIO.y, LAMPADARIO.z); sc.add(lamp);
  const catena = new THREE.Mesh(new THREE.CylinderGeometry(.03, .03, 1.5), mat.legno); catena.position.set(LAMPADARIO.x, LAMPADARIO.y + 1.7, LAMPADARIO.z); sc.add(catena); { const r = new THREE.Mesh(new THREE.CylinderGeometry(.09, .2, 4.2, 6), mat.legno); r.position.set(5.2, 4.45, -1.35); r.rotation.set(-.12, 0, Math.PI / 2 + .12); r.castShadow = true; sc.add(r); }
  // tele fra gli alberi
  K.appendi(TELA.x, .04, TELA.z, TELA.r * 2, 0, -Math.PI / 2); K.appendi(-.2, 1.9, -4.9, 2.2, 0, 0, .3); K.appendi(-14.4, 2, -2.9, 1.8, .2);
  // alberi e cespugli in piedi: una lista per disegno
  let seme = 11; const r = () => { seme = seme + 0x6D2B79F5 | 0; let t = Math.imul(seme ^ seme >>> 15, 1 | seme); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  const piante = {}, pianta = (n, x, z, s = 1) => (piante[n] ??= []).push([x, z, s]), alti = ['quercia_1', 'latifoglia_1', 'latifoglia_2', 'latifoglia_4', 'conifera_1', 'conifera_2', 'conifera_3', 'quercia_2', 'betulla_1'], messi = [];
  for (let i = 0; i < 1400 && messi.length < 74; i++) { const x = EX0 + 1 + r() * (EX1 - EX0 - 2), z = -11.4 + r() * 7.6; if (z > -5.4 && ((x > -10 && x < 10) || Math.abs(x - CAMPO.x) < 5)) continue; if (Math.abs(altezza(x, z + .7) - altezza(x, z)) > .3 || messi.some(p => Math.hypot(p[0] - x, (p[1] - z) * 1.4) < 1.75)) continue; messi.push([x, z]); pianta(alti[Math.floor(r() * alti.length)], x, z, 1.1 + r() * .45); }
  for (const [n, x, z, s] of [['morto_1', -26.5, -2.6, 1.3], ['morto_2', -23, -3.4, 1.2], ['masso_2', -25, 3.4, 1.2], ['cippo_1', -21.6, .1, 1.1], ['tronco_1', -18, 3.6, 1.1], ['felci_1', -13.4, 3.6, 1], ['cespuglio_1', -12.4, 3.8, 1], ['masso_1', -11, -.9, 1.1], ['felci_1', -8.2, 4.4, 1], ['cespuglio_2', -1.4, -4.6, 1], ['felci_1', 2.2, -4.6, 1], ['ceppo_1', 8.4, 4.3, 1], ['cartello_1', 12, .1, 1.1], ['cespuglio_fiori_1', 10.8, 3.6, 1], ['cespuglio_fiori_2', 14, -1.6, 1], ['felci_1', 13.4, 4.4, 1], ['sassi_1', 16, 3.6, 1], ['masso_3', 25, -1.8, 1.1], ['cespuglio_3', 24.6, 3.6, 1], ['felci_1', -20, -1.6, 1], ['cespuglio_1', 27, -.6, 1.1], ['cespuglio_fiori_2', -16.6, -1.4, .9]]) pianta(n, x, z, s);
  const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), E = new THREE.Euler(), col = new THREE.Color(), ombre = [];
  await Promise.all(Object.keys(piante).map(async n => { const c = await immagine(n), d = c.getContext('2d').getImageData(0, 0, c.width, c.height).data; let piede = c.height; for (let y = c.height; y--;) { let k = 0; for (let x = 0; x < c.width; x++) if (d[(y * c.width + x) * 4 + 3] > 128) k++; if (k > 2) { piede = y + 1; break; } }
    const w = c.width / T, h = c.height / T, g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2 - (c.height - piede) / T, 0); const nn = g.attributes.normal; for (let i = 0; i < 4; i++) nn.setXYZ(i, 0, .72, .69);
    const t = trama(c), l = piante[n], a = new THREE.InstancedMesh(g, L(t, { alphaTest: .5, side: 2 }), l.length), b = new THREE.InstancedMesh(g, L(t, { alphaTest: .5, side: 2, colorWrite: false, depthWrite: false }), l.length); b.castShadow = true; a.frustumCulled = b.frustumCulled = false;
    l.forEach(([x, z, s], i) => { const y = altezza(x, z); a.setMatrixAt(i, M.compose(new THREE.Vector3(x, y, z), Q.identity(), new THREE.Vector3(s, s, s))); a.setColorAt(i, col.setScalar(.85 + r() * .15)); b.setMatrixAt(i, M.compose(new THREE.Vector3(x, y, z), Q.setFromEuler(E.set(0, -.85, 0)), new THREE.Vector3(s, s, s))); }); sc.add(a, b); ombre.push(b); }));
  // ciuffi d'erba
  { const c = tela(16, 12, (x, y) => { const h = [0, 0, 5, 0, 8, 3, 0, 10, 6, 0, 9, 0, 7, 4, 0, 0][x]; return y >= 12 - h ? [...scegli(ERBA, .85 - (y - 12 + h) / 13), 255] : [60, 90, 40, 0]; }), g = new THREE.PlaneGeometry(.5, .375); g.translate(0, .17, 0); const n = g.attributes.normal; for (let i = 0; i < 4; i++) n.setXYZ(i, 0, 1, 0);
    const m = new THREE.InstancedMesh(g, L(trama(c), { alphaTest: .5, side: 2 }), 1500); let k = 0; for (let i = 0; i < 9000 && k < 1500; i++) { const x = EX0 + r() * (EX1 - EX0), z = EZ0 + r() * (EZ1 - EZ0); if (altezza(x, z) === .8 || altezza(x, z) === .4 || Math.abs(z - sentiero(x)) < 1.3 || Math.hypot((x - .5) / 1.7, z - .6) < 3.4 || Math.hypot((x - CAMPO.x) / 1.3, z - CAMPO.z) < 2.8 || (x > 3 && x < 7 && z > 1.4 && z < 4.2) || vn(x * .9 + 50, z * .9) < .45) continue; const s = .6 + r() * .6; m.setMatrixAt(k++, M.makeScale(s, s, s).setPosition(x, altezza(x, z), z)); } m.count = k; m.receiveShadow = true; m.frustumCulled = false; sc.add(m); }
  // l'accampamento: tenda, tronchi, casse, fuoco (spento finché è giorno)
  const cx = CAMPO.x, cz = CAMPO.z, telo = L(trama(tela(64, 64, (x, y) => scegli([[92, 40, 38], [122, 54, 46], [150, 72, 56], [172, 92, 68]], .35 + vn(x / 9, y / 14) * .4 + hash(x >> 1, y >> 1) * .15 - (x % 16 === 0 ? .3 : 0)))), { side: 2 });
  for (const s of [-1, 1]) { const o = new THREE.Mesh(new THREE.PlaneGeometry(2.6, 2.5), telo); o.position.set(cx + .4 + s * .72, .98, cz - 3.4); o.rotation.set(0, Math.PI / 2, 0); o.rotateX(s * .63); o.castShadow = o.receiveShadow = true; sc.add(o); } K.scatola(mat.nero, cx + .4, .55, cz - 4.2, 1, 1.1, .1); K.scatola(mat.legno, cx + .4, 1.05, cz - 2.15, .09, 2.1, .09);
  for (const [x, z, a] of [[-1.75, .15, 1.45], [1.75, .15, 1.7]]) { const t = new THREE.Mesh(new THREE.CylinderGeometry(.2, .2, 1.5, 7), mat.legno); t.position.set(cx + x, .2, cz + z); t.rotation.set(0, a, Math.PI / 2, 'YXZ'); t.castShadow = true; sc.add(t); } K.scatola(mat.legno, cx - 2.6, .35, cz - 1.9, .7, .7, .7).rotation.y = .3; K.scatola(mat.legno, cx - 2.5, .9, cz - 1.95, .5, .42, .5).rotation.y = .7;
  for (let i = 0; i < 8; i++) { const a = i / 8 * 6.283; K.scatola(mat.roccia, cx + Math.cos(a) * .5, .08, cz + Math.sin(a) * .4, .24, .2, .2).rotation.y = a; } for (const q of [-.5, .6]) { const o = K.scatola(mat.legno, cx, .16, cz, .85, .13, .13); o.rotation.y = q; }
  // il carro della carovaniera, vuoto e con il freno tirato: si vede solo quando lo cercano
  { const carro = new THREE.Group(); carro.name = 'carro'; const pezzo = (...p) => { const o = K.scatola(mat.legno, ...p); K.gruppo.remove(o); carro.add(o); return o; };
    pezzo(0, .82, 0, 2.5, .12, 1.15); for (const z of [-.55, .55]) { pezzo(0, 1.3, z, 2.5, .08, .06); pezzo(0, 1.06, z, 2.5, .14, .05); for (const x of [-1.15, -.4, .4, 1.15]) pezzo(x, 1.08, z, .09, .55, .09); } for (const y of [1.06, 1.3]) pezzo(-1.2, y, 0, .06, .1, 1.1);
    for (const z of [-.68, .68]) for (const x of [-.75, .8]) { const o = new THREE.Mesh(new THREE.TorusGeometry(.46, .06, 6, 14), mat.legno); o.position.set(x, .5, z); o.castShadow = true; carro.add(o); for (let i = 0; i < 3; i++) pezzo(x, .5, z, .88, .06, .05).rotation.z = i * Math.PI / 3 + .2; }
    for (const z of [-.35, .35]) pezzo(2, .58, z, 1.7, .08, .08).rotation.z = -.28; pezzo(1.35, 1.28, 0, .3, .1, 1); pezzo(.05, 1, .74, .1, .75, .06).rotation.z = .5;
    carro.position.set(-15.2, 0, -.35); carro.rotation.y = .16; sc.add(carro); }
  const fuoco = new THREE.Group(); fuoco.visible = false; sc.add(fuoco); K.fiamma(fuoco, cx, .62, cz, 1.9, 34); K.fiamma(fuoco, cx + .2, .5, cz + .06, 1.1, 0);
  // luci
  const cielo = new THREE.HemisphereLight(0xb9d0f0, 0x7d7048, 1.5), sole = new THREE.DirectionalLight(0xffe6c0, 3.4); sole.castShadow = true; sole.shadow.mapSize.set(2048, 2048); Object.assign(sole.shadow.camera, { left: -13, right: 13, top: 11, bottom: -11, near: 1, far: 44 }); sole.shadow.bias = -.0008; sole.shadow.normalBias = .04; sc.add(cielo, sole, sole.target);
  const illumina = x => { sole.target.position.set(x, 0, 0); sole.position.set(x - 9, 15, 8); }; illumina(-20);
  return { lamp, catena, illumina,
    sera() { fuoco.visible = true; cielo.color.set(0x5a6cb4); cielo.groundColor.set(0x2c2a40); cielo.intensity = .85; sole.color.set(0x8ea4ff); sole.intensity = 1; sc.fog.color.set(0x1a2148); sc.background.set(0x1a2148); illumina(cx); } };
}
