// Gli interni delle case, uno per funzione: stanze aperte davanti come un palcoscenico, sul modello della sala della locanda (citta.js).
// Ogni stanza riceve gli attrezzi di citta.js (cassa, tondo, fiamma...) e si arreda da sé. Per un paese nuovo si riusano i pezzi qui sotto.
// Dove ci si ferma, dove non si passa e i cartellini stanno in Scripts/Core/PhaseOne/TownRooms.cs: se si sposta un mobile, si sposta anche lì.
import * as THREE from './three.module.min.js';
const MURO = .4, ALTA = 4.4;

/** I colori che servono solo in casa. */
export const COLORI = {
  pelle: new THREE.MeshLambertMaterial({ color: 0x8a6240 }), blu: new THREE.MeshLambertMaterial({ color: 0x4a5f86 }), carbone: new THREE.MeshLambertMaterial({ color: 0x241f26 }), acciaio: new THREE.MeshLambertMaterial({ color: 0xb9bccb }), radice: new THREE.MeshLambertMaterial({ color: 0xa5764c }),
  cipolla: new THREE.MeshLambertMaterial({ color: 0xc98a4a }), brodo: new THREE.MeshBasicMaterial(), occhi: new THREE.MeshBasicMaterial()
};
COLORI.brodo.color.setRGB(.35, 1.7, .5); COLORI.occhi.color.setRGB(2.6, 1.5, .3);

/** Pavimento, tre pareti, travi e finestre. w = larghezza, d = profondità; davanti è aperta. */
function stanza(k, { w, d, muro = 'intonaco', pavimento = 'piancito', pali = [], finestre = [] }) {
  const { cassa } = k, F = -d / 2, X = w / 2;
  cassa(pavimento, 0, -.15, 0, w, .3, d); cassa('legno', 0, -.35, d / 2 + .05, w + .2, .7, .2);
  cassa(muro, 0, 2.6, F, w, 3.6, MURO); cassa('pietra', 0, .4, F + .05, w, .8, .5);
  for (const s of [-1, 1]) { cassa(muro, s * (X + .1), 2.6, 0, MURO, 3.6, d); cassa('pietra', s * (X + .05), .4, 0, .5, .8, d); cassa('legno', s * (X - .1), 2.2, d / 2 - .1, .4, ALTA, .4); cassa('legno', s * (X - .15), 2.2, F + .25, .35, ALTA, .35); }
  for (const x of pali) { cassa('legno', x, 2.4, F + .25, .24, 4, .24); cassa('legno', x, 4.3, F + 2.4, .28, .3, 4.6); }
  cassa('legno', 0, 3.3, F + .28, w, .2, .22); cassa('legno', 0, 4.35, F + .2, w, .3, .5);
  for (const x of finestre) { const z = F + .23; cassa('finestrone', x, 2.3, z, .8, 1, .06); cassa('legno', x, 2.3, z + .05, .07, 1, .07); cassa('legno', x, 2.3, z + .05, .8, .07, .07); for (const q of [-1, 1]) cassa('legno', x + q * .46, 2.3, z + .04, .12, 1.25, .14); cassa('legno', x, 1.74, z + .11, 1.15, .12, .3); cassa('legno', x, 2.87, z + .05, 1.1, .12, .16); }
}
const tavolo = ({ tondo }, x, z, r = .72) => { tondo('legno', x, .36, z, .16, .13, .72, 7); tondo('piancito', x, .76, z, r, r, .1, 12); };
const sgabello = ({ tondo, cassa }, x, z) => { tondo('legno', x, .42, z, .27, .27, .1, 8); for (const q of [-1, 1]) cassa('legno', x + q * .14, .2, z, .07, .4, .24); };
const candela = ({ tondo, fiamma }, x, y, z, forza = 3.5) => { tondo('zanna', x, y + .1, z, .05, .05, .2, 6); fiamma(x, y + .28, z, .32, forza, 4.5, .8); };
const banco = ({ cassa }, x, z, w, d = .8, h = .85) => { cassa('piancito', x, h, z, w, .12, d); for (const s of [-1, 1]) for (const f of [-1, 1]) cassa('legno', x + s * (w / 2 - .12), h / 2, z + f * (d / 2 - .12), .14, h, .14); };
const sacco = ({ metti }, m, x, y, z, s = .5) => { metti(m, new THREE.SphereGeometry(s, 8, 6).scale(1, 1.15, .9), x, y + s * .95, z); metti(m, new THREE.ConeGeometry(s * .35, s * .5, 6), x, y + s * 2.2, z, Math.PI, 0, 0); };
const palla = ({ metti }, m, x, y, z, r) => metti(m, new THREE.SphereGeometry(r, 7, 6), x, y, z);
const letto = ({ cassa }, x, z, coperta) => { cassa('legno', x, .28, z, 1.5, .3, 2.3); cassa('foglio', x, .5, z, 1.36, .18, 2.16); cassa(coperta, x, .56, z + .35, 1.46, .18, 1.5); cassa('foglio', x, .68, z - .8, .9, .16, .42); cassa('legno', x, .75, z - 1.18, 1.6, 1.2, .12); cassa('legno', x, .45, z + 1.18, 1.6, .65, .12); };
const pianta = (k, x, y, z, r) => { for (const [a, b, c, q] of [[0, .5, 0, 1], [-.6, .1, .2, .75], [.6, .15, .1, .8], [.1, .1, .6, .7]]) palla(k, 'verde', x + a * r, y + b * r, z + c * r, r * q); };
/** Mensole piene di boccette: i materiali dicono di che colore. */
const boccette = ({ cassa, tondo, hash }, x, z, w, alte, mat) => { for (const y of alte) { cassa('legno', x, y, z, w, .1, .5); const n = Math.floor(w / .27); for (let i = 0; i < n; i++) if (hash(i + 3, y * 10 | 0) > .16) { const m = mat[Math.floor(hash(i, y * 7 + x | 0) * mat.length)], h = .22 + hash(i, 5 + y | 0) * .18, X = x - w / 2 + .16 + i * .27; tondo(m, X, y + .05 + h / 2, z + .05, .09, .07, h, 6); tondo(m, X, y + .1 + h, z + .05, .03, .03, .12, 5); } } for (const s of [-1, 1]) cassa('legno', x + s * w / 2, (alte[0] + alte.at(-1)) / 2 + .2, z, .1, alte.at(-1) - alte[0] + 1, .52); };
const spada = ({ cassa }, x, z, storta = 0) => { cassa('acciaio', x, 1.25, z, .12, .8, .05, [-.12, 0, storta]); cassa('acciaio', x - storta * .55, 1.85, z - .07, .1, .55, .05, [-.12, 0, -storta]); cassa('legno', x, .84, z + .05, .34, .08, .1); cassa('legno', x, .66, z + .07, .08, .3, .08); };

export const INTERNI = {
  /** Mattoni scuri, forgia accesa, incudine, spade storte ed elmi che erano pentole. */
  fabbro(k) {
    const { cassa, tondo, botte, fiamma, zanna, hash } = k; stanza(k, { w: 11, d: 8, muro: 'scura', pavimento: 'pietra', pali: [-2.4, 3.1], finestre: [4.2] });
    cassa('scura', .4, .5, -3.1, 3, 1, 1.5); cassa('pietra', .4, 1.02, -3.1, 3.2, .12, 1.7); cassa('brace', .4, 1.09, -3, 1.7, .1, .9); for (let i = 0; i < 14; i++) cassa('carbone', -.4 + hash(i, 1) * 1.6, 1.14, -3.4 + hash(i, 2) * .8, .2, .14, .2, [0, hash(i, 3) * 3, 0]);
    for (const s of [-1, 1]) cassa('scura', .4 + s * 1.35, 1.85, -3.45, .3, 1.7, .8); cassa('pietra', .4, 2.75, -3.35, 3.2, .3, 1.2); cassa('scura', .4, 3.6, -3.55, 2, 1.7, .8); zanna(-.95, 2.85, -2.95, .9, -1); zanna(1.75, 2.85, -2.95, .9, 1);
    cassa('legno', -1.75, .8, -3, .9, .14, .8, [0, 0, .25]); cassa('pelle', -1.75, .62, -3, .8, .36, .7); cassa('legno', -1.75, .3, -3, .8, .14, .8); cassa('legno', -2.05, 1.15, -2.9, .08, .7, .08, [0, 0, .4]);
    tondo('legno', .1, .27, -.9, .36, .32, .54, 9); cassa('ferro', .1, .62, -.9, .34, .18, .3); cassa('ferro', .1, .78, -.9, .9, .2, .36); tondo('ferro', -.5, .79, -.9, .13, .03, .36, 7, [0, 0, Math.PI / 2]); cassa('brace', .15, .91, -.9, .62, .05, .08, [0, .3, 0]);
    cassa('legno', -3.9, .5, -3.55, 2.6, .12, .5); cassa('legno', -3.9, 1.6, -3.72, 2.6, .12, .12); for (let i = 0; i < 6; i++) spada(k, -4.95 + i * .42, -3.5, [.35, -.3, .4, .28, -.38, .04][i]); cassa('foglio', -2.75, 1.05, -3.36, .26, .2, .03, [0, 0, .1]);
    for (const [x, y] of [[-4.5, 3], [-3.3, 3]]) { tondo('legno', x, y, -3.7, .42, .42, .1, 12, [Math.PI / 2, 0, 0]); tondo('ferro', x, y, -3.63, .14, .1, .12, 8, [Math.PI / 2, 0, 0]); }
    banco(k, 4.1, -2.6, 2.4); [[3.3, 0], [4, 1], [4.75, 0]].forEach(([x, pentola]) => { tondo('ferro', x, 1.06, -2.6, .27, pentola ? .27 : .2, .3, 9); if (pentola) { cassa('ferro', x + .45, 1.12, -2.6, .5, .06, .08); } else { palla(k, 'ferro', x, 1.22, -2.6, .21); for (const s of [-1, 1]) zanna(x + s * .24, 1.15, -2.6, .3, s); } }); for (let i = 0; i < 3; i++) tondo('ferro', 3.4 + i * .5, .15, -2.6, .22, .24, .3, 9);
    tondo('pietra', -3.7, .75, 1.3, .55, .55, .2, 14, [Math.PI / 2, 0, 0]); for (const s of [-1, 1]) cassa('legno', -3.7, .4, 1.3 + s * .25, .9, .12, .1), cassa('legno', -3.7 + s * .35, .3, 1.3, .1, .7, .6); botte(-4.8, -1, 0, 1.15);
    for (let i = 0; i < 40; i++) { const r = hash(i, 8), a = hash(i, 9) * 6.3; cassa('carbone', 4.6 + Math.cos(a) * r * .75, .1 + (1 - r) * .5, 1.5 + Math.sin(a) * r * .65, .3, .26, .3, [a, r * 3, 0]); } cassa('legno', 3.85, .5, 1.1, .07, 1.3, .07, [.3, 0, .35]);
    fiamma(.1, 1.4, -2.9, 1.5, 30, 11, 1); fiamma(.8, 1.35, -3, 1.1, 0, 0, 1); candela(k, 5, .92, -2.35); fiamma(-5.1, 2.4, -2.2, .7, 7, 8, .8); cassa('ferro', -5.25, 2.1, -2.2, .3, .08, .08);
  },

  /** Pozioni a destra, le altre cose a sinistra dietro la tenda, calderone ed erbe appese. */
  erborista(k) {
    const { cassa, tondo, cesta, fiamma, metti, hash } = k; stanza(k, { w: 10, d: 7.6, pali: [-1.7, 1.7], finestre: [0] });
    banco(k, 0, -1.6, 3, .8, .95); cassa('legno', 0, .5, -1.3, 2.8, .8, .08); tondo('pietra', -.9, 1.12, -1.6, .2, .26, .22, 8); cassa('legno', 0, .25, -2.45, 3, .5, .7); cassa('zanna', -.85, 1.3, -1.6, .06, .4, .06, [0, 0, .5]); tondo('vetroverde', .5, 1.13, -1.7, .1, .08, .24, 6); cassa('foglio', .1, 1.03, -1.5, .4, .03, .3, [0, .2, 0]);
    boccette(k, 3.3, -3.35, 2.6, [.9, 1.6, 2.3, 3], ['vetroverde', 'ambra', 'vino', 'vetroverde']);
    for (const y of [.9, 1.75, 2.6]) cassa('legno', -3.3, y, -3.35, 2.6, .1, .5); for (const s of [-1, 1]) cassa('legno', -3.3 + s * 1.3, 1.9, -3.35, .1, 2.6, .52); [[-4.2, .95, 'vino'], [-3.6, .95, 'carbone'], [-3, .95, 'zanna'], [-4.1, 1.8, 'zanna'], [-3.4, 1.8, 'carbone'], [-4.3, 2.65, 'carbone'], [-3.7, 2.65, 'vino']].forEach(([x, y, m]) => { tondo(m, x, y + .2, -3.3, .19, .19, .38, 9); tondo('legno', x, y + .43, -3.3, .2, .2, .08, 9); });
    palla(k, 'zanna', -2.75, 1.98, -3.3, .19); for (const s of [-1, 1]) cassa('nero', -2.75 + s * .07, 2, -3.12, .06, .07, .03); tondo('legno', -3.3, 3.3, -3, .05, .05, 2.8, 6, [0, 0, Math.PI / 2]); for (let i = 0; i < 5; i++) cassa('blu', -2.75 + i * .17, 2.05, -2.98 + (i % 2) * .08, .18, 2.45, .06);
    tondo('ferro', -3, .62, 1, .42, .62, .7, 11); tondo('ferro', -3, .99, 1, .68, .68, .08, 11); tondo('brodo', -3, 1.02, 1, .56, .56, .05, 11); for (let i = 0; i < 5; i++) palla(k, 'brodo', -3 + Math.cos(i * 1.4) * .3, 1.06, 1 + Math.sin(i * 1.4) * .3, .06 + (i % 2) * .05); for (let i = 0; i < 3; i++) cassa('legno', -3, .1, 1, 1.1, .14, .14, [0, i * Math.PI / 3, 0]); cassa('legno', -2.65, 1.35, .9, .07, .9, .07, [0, 0, -.5]);
    for (const z of [-1.9, -.6]) tondo('legno', 0, 4.2, z, .05, .05, 9.4, 6, [0, 0, Math.PI / 2]); for (let i = 0; i < 22; i++) { const x = -4.1 + i * .39, z = i % 2 ? -1.9 : -.6, h = .3 + hash(i, 4) * .3; metti(hash(i, 6) > .7 ? 'cipolla' : 'verde', new THREE.ConeGeometry(.15, h, 6), x, 4.15 - h / 2, z); }
    tavolo(k, 3.2, 1, .8); tondo('scura', 3, .95, .8, .16, .22, .3, 8); pianta(k, 3, 1.14, .8, .17); cassa('vino', 3.55, .86, 1.15, .4, .1, .3, [0, .4, 0]); sgabello(k, 2, 1.3); cesta(4.4, -1.6, 0, .6, .3); for (const [x, z] of [[-4.5, -.6], [4.5, 2.2], [-4.5, 2.6]]) { tondo('scura', x, .22, z, .26, .34, .44, 8); pianta(k, x, .5, z, .27); }
    fiamma(-3, .22, 1.45, .9, 12, 7, 1); candela(k, 1.1, 1.01, -1.6, 7); candela(k, 3.6, .81, .7, 5); fiamma(4.7, 2.4, -1.4, .55, 4, 7, .8);
  },

  /** Il municipio: trono di zanne, stendardi, registro degli arrivi e troppi sacchi di radici. Al centro resta vuoto apposta. */
  capo(k) {
    const { cassa, tondo, cesta, fiamma, zanna, metti, stendardo, hash } = k; stanza(k, { w: 13, d: 8.4, muro: 'scura', pali: [-4.4, 4.4], finestre: [-5.4, 5.4] });
    cassa('pietra', 0, .12, -3.1, 4.6, .24, 2); cassa('pietra', 0, .3, -3.35, 3.4, .2, 1.4); metti('tappeto', new THREE.PlaneGeometry(5.6, 2.2).rotateZ(Math.PI / 2), 0, .015, .95, -Math.PI / 2, 0, 0);
    cassa('legno', 0, .75, -3.4, 1.5, .7, .9); cassa('vino', 0, 1.15, -3.35, 1.2, .14, .8); cassa('legno', 0, 2, -3.8, 1.6, 2.4, .2); for (const s of [-1, 1]) { cassa('legno', s * .8, 1.3, -3.4, .22, .6, .95); cassa('zanna', s * .8, 1.64, -3.35, .26, .1, .95); zanna(s * .95, .5, -3.6, 3, s); zanna(s * .55, 3.1, -3.7, .9, s); }
    palla(k, 'zanna', 0, 3, -3.65, .3); for (const s of [-1, 1]) cassa('nero', s * .11, 3.02, -3.38, .1, .12, .05); stendardo(-3.5, 3.3, -3.9, 1.15); stendardo(3.5, 3.3, -3.9, 1.15);
    for (const s of [-1, 1]) { tondo('pietra', s * 3.2, .45, -2.6, .3, .22, .9, 8); tondo('ferro', s * 3.2, .98, -2.6, .28, .46, .24, 9); tondo('brace', s * 3.2, 1.08, -2.6, .36, .36, .05, 9); fiamma(s * 3.2, 1.42, -2.55, 1.3, 19, 9, .9); }
    banco(k, -4.5, .5, 2.5, 1.2); cassa('foglio', -4.75, .94, .5, .55, .06, .7, [0, .12, 0]); cassa('foglio', -4.2, .94, .5, .55, .06, .7, [0, .12, 0]); cassa('pelle', -4.48, .91, .5, 1.25, .04, .8, [0, .12, 0]); for (let i = 0; i < 3; i++) cassa('carbone', -4.18, .98, .32 + i * .14, i === 2 ? 0.01 : .38, .01, .03, [0, .12, 0]); tondo('carbone', -3.55, .97, .3, .08, .08, .14, 7); cassa('zanna', -3.5, 1.15, .3, .03, .35, .03, [0, 0, -.4]); candela(k, -5.4, .91, .2, 6); sgabello(k, -4.5, -.65);
    for (const [x, y, z, s] of [[4.3, 0, -1, .52], [5.3, 0, -1.1, .55], [4.8, 0, 0, .55], [5.7, 0, .1, .5], [4.85, .95, -.7, .5], [5.6, .9, -.55, .46]]) sacco(k, 'pelle', x, y, z, s); cesta(4.9, 1.2, 0, .8, .2); for (let i = 0; i < 9; i++) tondo('radice', 4.65 + hash(i, 1) * .5, .9 + hash(i, 5) * .12, 1 + hash(i, 2) * .4, .07, .03, .55, 5, [hash(i, 3) * 2, hash(i, 4) * 3, 1.2]);
    for (const s of [-1, 1]) { fiamma(s * 6, 2.5, .8, .7, 4, 7, .8); cassa('ferro', s * 6.2, 2.2, .8, .3, .08, .08); }
    // il lampadario di ossa, che si può far cadere (misure in Arena.Hall); la pietra e la culla compaiono solo quando la storia ci arriva
    k.gira('lampadario', -1.6, 2.7, .6, () => { for (let i = 0; i < 3; i++) cassa('zanna', 0, 0, 0, 1.7, .1, .12, [0, i * Math.PI / 3, 0]); for (let i = 0; i < 6; i++) { const a = i / 6 * 6.283; palla(k, 'zanna', Math.cos(a) * .85, .12, Math.sin(a) * .85, .13); fiamma(Math.cos(a) * .85, .36, Math.sin(a) * .85, .34, i ? 0 : 9, 8, .75); } palla(k, 'zanna', 0, .1, 0, .24); });
    k.gira('catena', -1.6, 3.7, .6, () => cassa('ferro', 0, 0, 0, .05, 1.8, .05));
    k.gira('reliquia', 0, 0, .3, () => { tondo('pietra', 0, .05, 0, .42, .5, .1, 9); palla(k, 'ambra', 0, .32, 0, .26); });
    k.gira('culla', 0, 0, .3, () => {
      for (const [y, r] of [[.35, .5], [.75, .62], [1.15, .58], [1.5, .42], [1.78, .24]]) palla(k, 'foglio', Math.sin(y * 5) * .05, y, 0, r);
      for (let i = 0; i < 17; i++) { const a = i / 17 * 6.283, l = 1.3 + hash(i, 3) * 1.5; cassa('foglio', Math.cos(a) * l * .7, .022, Math.sin(a) * l * .7, l, .012, .035, [0, -a, 0]); }
      for (let i = 0; i < 9; i++) { const x = (hash(i, 6) - .5) * 1.8; tondo('foglio', x / 2, 3.1, -.15, .014, .014, 2.9, 4, [0, 0, -x * .33]); } palla(k, 'brodo', 0, .8, .5, .13);
    });
  },

  /** La macina che gira, i sacchi, il letto di Dagna e due occhi nel buio. */
  mulino(k) {
    const { cassa, tondo, botte, metti, fiamma, gira, hash } = k; stanza(k, { w: 10, d: 8, pali: [-1.9, 3.9], finestre: [-3.7] });
    tondo('pietra', 1.6, .4, -2.1, 1.35, 1.3, .8, 14); tondo('foglio', 1.6, .81, -2.1, 1.22, 1.22, .03, 14); cassa('legno', 1.6, .25, -.75, .7, .5, .4); metti('foglio', new THREE.ConeGeometry(.3, .25, 7), 1.6, .6, -.75);
    gira('macina', 1.6, 0, -2.1, () => { tondo('pietra', 0, 1.02, 0, 1.05, 1.05, .38, 14); for (let i = 0; i < 4; i++) cassa('scura', Math.cos(i * 1.571) * .6, 1.22, Math.sin(i * 1.571) * .6, .75, .04, .09, [0, -i * 1.571, 0]); tondo('legno', 0, 2.6, 0, .15, .15, 3, 8); tondo('legno', 0, 3.35, 0, .95, .95, .16, 14); for (let i = 0; i < 12; i++) { const a = i / 12 * 6.283; cassa('piancito', Math.cos(a) * .95, 3.35, Math.sin(a) * .95, .26, .22, .13, [0, -a, 0]); } });
    letto(k, -3.9, -2.4, 'blu'); cassa('legno', -2.55, .3, -3.3, .7, .6, .6); tondo('scura', -2.6, .72, -3.3, .1, .13, .24, 7); pianta(k, -2.6, .87, -3.3, .13); cassa('foglio', -4.75, 2.1, -2.2, .04, .5, .4); cassa('foglio', -4.75, 2.5, -1.7, .04, .35, .3);
    for (const [x, y, z, s] of [[4.2, 0, .5, .55], [3.3, 0, .2, .48], [4.4, 0, -.7, .52], [4.3, 1, .1, .48], [2.7, 0, .75, .4]]) sacco(k, 'foglio', x, y, z, s); for (const s of [-1, 1]) cassa('occhi', 3.62 + s * .09, .95, -.08, .07, .07, .04); palla(k, 'carbone', 3.62, .9, -.3, .26); for (const s of [-1, 1]) cassa('carbone', 3.62 + s * .17, 1.18, -.3, .1, .22, .08);
    for (const s of [-1, 1]) cassa('legno', 4.35 + s * .3, 2.1, -3.1, .1, 4.3, .1, [-.18, 0, 0]); for (let i = 0; i < 8; i++) cassa('legno', 4.35, .5 + i * .48, -2.82 - i * .085, .6, .08, .08); banco(k, -3.9, 1.2, 1.7, .9); cassa('zanna', -4.1, 1, 1.2, .5, .2, .3); tondo('ambra', -3.5, 1.02, 1.3, .11, .09, .22, 7); sgabello(k, -2.6, 1.4); botte(-4.5, -.4, 0, .9);
    for (let i = 0; i < 26; i++) tondo('foglio', .4 + hash(i, 1) * 2.4, .008, -.6 + hash(i, 2) * 1.5 * hash(i, 4), .08 + hash(i, 3) * .22, .06 + hash(i, 3) * .2, .015, 9);
    candela(k, -3.3, .91, .95, 7); fiamma(-1.8, 2.5, -3.4, .7, 7, 9, .8); cassa('ferro', -1.8, 2.2, -3.6, .08, .08, .3); fiamma(4.7, 2.5, 1.6, .55, 4, 7, .8);
  },

  /** Una casa piccola: letto, focolare con la zuppa, cavoli dappertutto. */
  ortolana(k) {
    const { cassa, tondo, cesta, fiamma, metti, hash } = k; stanza(k, { w: 9, d: 7, pali: [.6], finestre: [1.6] });
    cassa('pietra', -2.6, .1, -2.7, 2.6, .2, 1.2); for (const s of [-1, 1]) cassa('pietra', -2.6 + s * 1.05, .9, -2.95, .45, 1.6, .9); cassa('pietra', -2.6, 1.95, -2.95, 2.6, .5, 1); cassa('nero', -2.6, .95, -3.25, 1.7, 1.6, .06); cassa('pietra', -2.6, 3.3, -3.1, 1.5, 2.2, .6); cassa('brace', -2.6, .24, -2.85, .9, .08, .4); for (const q of [-.25, .1]) tondo('legno', -2.6 + q, .32, -2.85, .1, .1, .9, 7, [0, q * 3, Math.PI / 2]); cassa('legno', -2.6, 1.6, -2.8, 1.7, .06, .06); tondo('ferro', -2.6, 1.02, -2.75, .22, .34, .42, 9); tondo('cipolla', -2.6, 1.22, -2.75, .3, .3, .05, 9); cassa('ferro', -2.6, 1.45, -2.75, .05, .35, .05);
    for (let i = 0; i < 5; i++) tondo(i % 2 ? 'zanna' : 'ambra', -3.4 + i * .4, 2.32, -2.65, .1, .1, .22, 7); letto(k, 3.5, -2, 'vino'); cassa('legno', 2.2, .3, -2.9, .6, .6, .6); candela(k, 2.2, .6, -2.9, 5);
    tavolo(k, .5, .1, .85); for (const [x, z, r] of [[.2, -.1, .22], [.75, .3, .19], [.85, -.2, .16]]) palla(k, 'verde', x, .98, z, r); cassa('ferro', .3, .84, .5, .5, .03, .1, [0, .4, 0]); candela(k, .45, .81, -.45, 2); sgabello(k, -.6, .5); sgabello(k, 1.5, .5);
    for (const [x, z, s] of [[-3.7, .6, .8], [-3.5, 1.7, .75], [-2.7, 1.3, .6]]) { cesta(x, z, 0, s, x); for (let i = 0; i < 4; i++) palla(k, 'verde', x + (hash(i, 1) - .5) * s * .7, s + .1, z + (hash(i, 2) - .5) * s * .7, .2); } palla(k, 'verde', -2.7, .92, 1.3, .32); for (const s of [-1, 1]) cassa('nero', -2.7 + s * .1, .98, 1.62, .06, .08, .03); cassa('nero', -2.7, .84, 1.62, .18, .03, .03);
    for (let i = 0; i < 12; i++) { const x = -.9 + (i % 2) * .1 + (i > 5 ? 1.2 : 0); palla(k, 'cipolla', x, 3 - (i % 6) * .16, -3.05, .11); } tondo('legno', 3.9, .6, 1.4, .05, .05, 1.6, 6, [.2, 0, -.15]); cassa('ferro', 3.98, .12, 1.4, .4, .2, .06); metti('tappeto', new THREE.PlaneGeometry(2.4, 1.3), .3, .015, 2, -Math.PI / 2, 0, 0);
    fiamma(-2.6, .55, -2.65, 1.3, 24, 10, 1); fiamma(4.15, 2.4, .2, .55, 4, 7, .8); cassa('ferro', 4.35, 2.1, .2, .3, .08, .08);
  }
};
