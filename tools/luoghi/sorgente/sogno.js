// Il sogno: buio, una tela immensa sotto i piedi, e la Tessitrice che aspetta in fondo. Tutto fatto col codice.
import * as THREE from './three.module.min.js';
import { ragnatela, trama, tela, hash } from './pixel.js';
const via = { x0: 98, x1: 99, z0: 98, z1: 99 };
export const SOGNO = {
  X0: -9, X1: 9, Z0: -5, Z1: 5, FOSSA: via, PEDANA: { x1: -98, z1: -98 }, TELA: { x: 98, z: 98, r: 1 }, LAMPADARIO: { x: 98, z: 98, r: 1, y: 3 }, COLONNE: [], altezza: () => 0, inFossa: () => false, ostacoli: [], sfondo: 0x0a0616, nebbia: [0x130a28, .035], parole: {},
  costruisci(K) {
    const { sc } = K, filo = new THREE.MeshBasicMaterial({ map: trama(ragnatela(512, .03)), transparent: true, depthWrite: false, side: 2 }); filo.color.setRGB(1.1, .75, 1.9);
    const terra = new THREE.Mesh(new THREE.PlaneGeometry(26, 26), filo); terra.rotation.x = -Math.PI / 2; sc.add(terra); const fondo = new THREE.Mesh(new THREE.PlaneGeometry(22, 22), filo); fondo.position.set(0, 5, -9); fondo.rotation.z = .4; sc.add(fondo);
    // la Tessitrice: ventre, testa, otto occhi, otto zampe che si muovono piano
    const pelo = new THREE.MeshLambertMaterial({ map: trama(tela(32, 32, (x, y) => { const k = 14 + hash(x, y >> 2) * 22; return [k + 6, k, k + 20]; }), true) }), ragno = new THREE.Group(); ragno.position.set(0, 3.3, -6.6); sc.add(ragno);
    const palla = (r, x, y, z, sx = 1, sy = 1, sz = 1) => { const o = new THREE.Mesh(new THREE.SphereGeometry(r, 10, 8), pelo); o.position.set(x, y, z); o.scale.set(sx, sy, sz); ragno.add(o); return o; }; palla(1.7, 0, 1, -1.6, 1.1, 1, 1.2); palla(.95, 0, 0, .3, 1.1, .85, 1);
    const occhi = new THREE.MeshBasicMaterial(); occhi.color.setRGB(3.2, 1.6, 4.4); for (const [x, y, r] of [[-.2, .18, .11], [.2, .18, .11], [-.48, .28, .075], [.48, .28, .075], [-.3, .46, .06], [.3, .46, .06], [-.64, .08, .05], [.64, .08, .05]]) { const o = new THREE.Mesh(new THREE.SphereGeometry(r, 6, 5), occhi); o.position.set(x, y, 1.2 - Math.abs(x) * .45); ragno.add(o); }
    const zampe = []; for (const s of [-1, 1]) for (let i = 0; i < 4; i++) { const g = new THREE.Group(), a = new THREE.Mesh(new THREE.CylinderGeometry(.12, .17, 3.6, 6), pelo), b = new THREE.Mesh(new THREE.CylinderGeometry(.03, .12, 5.4, 6), pelo), giu = new THREE.Group(); a.position.y = 1.8; b.position.y = -2.7; giu.position.y = 3.6; giu.add(b); g.add(a, giu); g.position.set(s * .6, .1, -.2 + i * .05); g.rotation.set(-.35 + i * .26, 0, -s * (.65 + i * .16)); giu.rotation.z = s * (1.05 + i * .13); ragno.add(g); zampe.push({ g, z: g.rotation.z, i, s }); }
    // quello che resta del giorno, sospeso nel buio: una porta, una finestra accesa, un albero secco
    const cose = [], cosa = (o, x, y, z) => { o.position.set(x, y, z); sc.add(o); cose.push([o, y]); }, legno = new THREE.MeshLambertMaterial({ color: 0x5a4030 }), luce = new THREE.MeshBasicMaterial(); luce.color.setRGB(1.9, 1.1, .5);
    { const g = new THREE.Group(); const p = new THREE.Mesh(new THREE.BoxGeometry(1, 1.9, .12), legno), f = new THREE.Mesh(new THREE.BoxGeometry(.5, .5, .14), luce); f.position.y = .4; g.add(p, f); g.rotation.set(.1, .5, .16); cosa(g, -4.6, 2.3, -3.4); }
    { const g = new THREE.Group(); for (const [x, h, a] of [[0, 2.4, 0], [.35, 1.2, -.8], [-.35, 1.1, .7]]) { const o = new THREE.Mesh(new THREE.CylinderGeometry(.04, .11, h, 5), legno); o.position.set(x, x ? .5 : 0, 0); o.rotation.z = a; g.add(o); } g.rotation.z = -.2; cosa(g, 4.7, 2.2, -3.2); }
    sc.add(new THREE.HemisphereLight(0x8a70d8, 0x1c1030, 1.1)); const l = new THREE.DirectionalLight(0xc9b0ff, 1.6); l.position.set(-4, 9, 7); l.castShadow = false; sc.add(l); const v = new THREE.PointLight(0x9a50ff, 40, 16, 1.4); v.position.set(0, 3.4, -4); sc.add(v);
    return { anima(t) { ragno.position.y = 3.3 + Math.sin(t * .7) * .14; for (const z of zampe) z.g.rotation.z = z.z + Math.sin(t * .8 + z.i * 1.7 + z.s) * .06; for (const [i, [o, y]] of cose.entries()) o.position.y = y + Math.sin(t * .5 + i * 2) * .18; terra.rotation.z = t * .012; v.intensity = 40 + Math.sin(t * 1.9) * 9; } };
  }
};
