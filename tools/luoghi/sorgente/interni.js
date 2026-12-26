// Gli interni delle case, uno per funzione: stanze aperte davanti come un palcoscenico, sul modello della sala della locanda (citta.js).
// Ogni stanza riceve gli attrezzi di citta.js (cassa, tondo, fiamma...) e si arreda da sé. Per un paese nuovo si riusano i pezzi qui sotto.
// Dove ci si ferma, dove non si passa e i cartellini stanno in Scripts/Core/PhaseOne/TownRooms.cs: se si sposta un mobile, si sposta anche lì.
import * as THREE from './three.module.min.js';
const MURO = .4, ALTA = 4.4;

/** I colori che servono solo in casa. */
export const COLORI = {
  pelle: new THREE.MeshLambertMaterial({ color: 0x8a6240 }), blu: new THREE.MeshLambertMaterial({ color: 0x4a5f86 }), carbone: new THREE.MeshLambertMaterial({ color: 0x241f26 }), acciaio: new THREE.MeshLambertMaterial({ color: 0xb9bccb }), radice: new THREE.MeshLambertMaterial({ color: 0xa5764c }),
  cipolla: new THREE.MeshLambertMaterial({ color: 0xc98a4a }), brodo: new THREE.MeshBasicMaterial(), occhi: new THREE.MeshBasicMaterial(),
  marmo: new THREE.MeshLambertMaterial({ color: 0xb9b2a4 }), oro: new THREE.MeshLambertMaterial({ color: 0xd6a54a }), acqua: new THREE.MeshLambertMaterial({ color: 0x5fb0c4, emissive: 0x0c2a36 }), feltro: new THREE.MeshLambertMaterial({ color: 0x2f6e4c }), tenda: new THREE.MeshLambertMaterial({ color: 0x8c3a48 })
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

// ---- quello che serve nelle case delle città (metropoli.js): le stesse stanze per tutte, con i colori della gente del posto (li mette Unity) e il suo segno al muro
/** Una libreria piena: dorsi di tutti i colori, qualcuno storto. */
const libreria = ({ cassa, hash }, x, z, w, h = 3.2) => {
  cassa('legno', x, h / 2, z - .18, w, h, .08); for (const s of [-1, 1]) cassa('legno', x + s * (w / 2 - .05), h / 2, z, .1, h, .46);
  for (let y = .12, r = 0; y < h; y += .62, r++) { cassa('legno', x, y, z, w, .08, .46); if (y + .5 > h) break; for (let q = x - w / 2 + .14, i = 0; q < x + w / 2 - .16; i++) { const l = .07 + hash(i + r * 7, x * 9 | 0) * .07, a = .3 + hash(i, r + (x * 3 | 0)) * .18; if (hash(i * 3, r + (x | 0)) > .1) cassa(['vino', 'blu', 'pelle', 'verde', 'foglio', 'scura'][Math.floor(hash(i + 5, r * 3 + (x * 5 | 0)) * 6)], q + l / 2, y + .04 + a / 2, z + .05, l, a, .28, [0, 0, hash(i, r) > .9 ? .16 : 0]); q += l + .015; } }
};
const colonna = ({ tondo, cassa }, x, z, h = 3.8) => { cassa('marmo', x, .12, z, .8, .24, .8); tondo('marmo', x, h / 2, z, .28, .23, h - .3, 12); cassa('marmo', x, h - .1, z, .75, .2, .75); };
const panca = ({ cassa }, x, z, w, giro = 0) => { cassa('piancito', x, .48, z, giro ? .5 : w, .1, giro ? w : .5); for (const s of [-1, 1]) cassa('legno', x + (giro ? 0 : s * (w / 2 - .2)), .22, z + (giro ? s * (w / 2 - .2) : 0), giro ? .4 : .12, .44, giro ? .12 : .4); };
const libro = ({ cassa }, x, y, z, m = 'vino', r = 0) => { cassa(m, x, y + .03, z, .46, .05, .34, [0, r, 0]); cassa('foglio', x, y + .07, z, .42, .05, .3, [0, r, 0]); };
const cono = ({ metti }, m, x, y, z, r, h, giro = 0) => metti(m, new THREE.ConeGeometry(r, h, 7), x, y, z, 0, 0, giro);
/** I segni delle razze, uno sopra l'altro: se ne vede sempre uno solo. */
const segno = (k, X, Y, Z) => {
  const { cassa, tondo, gira } = k, D = [Math.PI / 2, 0, 0], fai = {
    umani() { cassa('blu', 0, 0, 0, 1, 1, .08); cassa('blu', 0, -.5, 0, .72, .72, .08, [0, 0, .785]); cassa('oro', 0, 0, .06, .16, 1.1, .05); cassa('oro', 0, .12, .06, .8, .16, .05); for (const s of [-1, 1]) cassa('acciaio', s * .15, 0, -.03, .09, 2, .05, [0, 0, s * .75]); },
    nani() { cassa('pietra', 0, 0, 0, 1.5, 1.2, .14); cassa('acciaio', 0, .25, .14, .95, .36, .2); cassa('legno', 0, -.15, .14, .12, .85, .12); for (const s of [-1, 1]) cassa('oro', s * .55, -.35, .1, .18, .18, .06, [0, 0, .785]); },
    tiefling() { tondo('carbone', 0, 0, 0, .55, .55, .1, 5, D); cassa('brace', 0, -.05, .08, .16, .5, .04); for (const s of [-1, 1]) { cono(k, 'vino', s * .62, .5, .05, .14, .8, s * -.5); cono(k, 'vino', s * .82, .92, .05, .08, .5, s * .25); } },
    dragonidi() { palla(k, 'zanna', 0, .1, .1, .42); cassa('zanna', 0, -.25, .28, .4, .3, .5); for (const s of [-1, 1]) { cassa('nero', s * .17, .12, .48, .15, .14, .06); cono(k, 'zanna', s * .5, .55, 0, .1, .85, -s * .6); } tondo('oro', 0, .05, -.02, .85, .85, .06, 16, D); },
    gnomi() { for (const [x, y, r, m] of [[-.35, .1, .5, 'oro'], [.45, -.2, .36, 'acciaio'], [.35, .5, .26, 'pelle']]) { tondo(m, x, y, 0, r, r, .1, 14, D); for (let i = 0; i < 4; i++) cassa(m, x, y, 0, r * 2.35, .13, .09, [0, 0, i * .785]); tondo('carbone', x, y, .07, .08, .08, .04, 8, D); } },
    halfling() { for (let i = 0; i < 12; i++) { const a = i / 12 * 6.283; palla(k, i % 3 ? 'verde' : 'cipolla', Math.cos(a) * .6, Math.sin(a) * .6, .05, .17); } cassa('vino', 0, -.72, .15, .5, .22, .06); tondo('pelle', 0, 0, .02, .3, .3, .08, 12, D); },
    orchi() { palla(k, 'zanna', 0, .12, .08, .4); cassa('zanna', 0, -.25, .12, .42, .26, .34); for (const s of [-1, 1]) { cassa('nero', s * .16, .12, .42, .17, .13, .06); cono(k, 'zanna', s * .2, -.05, .32, .07, .42); cassa('legno', 0, 0, -.06, .1, 2.1, .08, [0, 0, s * .8]); cassa('acciaio', s * .72, .68, -.04, .5, .34, .06, [0, 0, s * -.8]); } },
    elfi() { for (const s of [-1, 1]) for (let i = 0; i < 6; i++) { const a = .5 + i * .42; palla(k, 'verde', s * Math.sin(a) * .75, -Math.cos(a) * .75, 0, .13); } for (let i = 0; i < 4; i++) cassa('marmo', 0, 0, .06, .1, i % 2 ? .7 : 1.1, .05, [0, 0, i * .785]); tondo('oro', 0, 0, .1, .14, .14, .05, 10, D); }
  };
  for (const n in fai) gira('segno-' + n, X, Y, Z, fai[n]);
};

export const INTERNI = {
  /** La biblioteca: scaffali fino al soffitto, la scala, due tavoli da lettura, un mappamondo che ha sbagliato un paio di cose. */
  biblioteca(k) {
    const { cassa, tondo, metti, fiamma, hash } = k; stanza(k, { w: 13, d: 8.4, muro: 'intonaco', finestre: [] });
    for (const x of [-5.15, -3.05, 3.05, 5.15]) libreria(k, x, -3.65, 2); segno(k, 0, 3.1, -3.85); cassa('finestrone', 0, 1.6, -3.97, 1.1, 1, .06); for (const s of [-1, 0, 1]) cassa('legno', s * .55, 1.6, -3.9, .09, 1.2, .1);
    for (const s of [-1, 1]) cassa('legno', 4.1 + s * .26, 1.6, -3.1, .08, 3.3, .08, [-.16, 0, 0]); for (let i = 0; i < 7; i++) cassa('legno', 4.1, .35 + i * .42, -2.9 - i * .068, .5, .06, .07);
    for (const [x, z] of [[-1.4, .1], [2.7, 1]]) { banco(k, x, z, 2.4, 1); candela(k, x + .1, .91, z - .2, 5); libro(k, x - .6, .91, z + .05, 'vino', .2); libro(k, x + .65, .91, z + .1, 'blu', -.3); cassa('foglio', x + .15, .92, z + .25, .3, .01, .22, [0, .4, 0]); }
    for (let i = 0; i < 3; i++) libro(k, 3.4, .91 + i * .1, .75, ['pelle', 'vino', 'verde'][i], i * .3); for (const [x, z] of [[-2, 1.05], [-.8, -.85], [2.1, 1.95]]) sgabello(k, x, z);
    banco(k, -4.9, .9, 1.9, .9); libro(k, -5.2, .91, .9, 'scura', .1); candela(k, -4.3, .91, .8, 5); for (let i = 0; i < 4; i++) libro(k, -5.6, .91 + i * .1, 1.05, ['blu', 'foglio', 'vino', 'pelle'][i], hash(i, 2));
    tondo('legno', 5.3, .35, 0, .3, .1, .7, 8); palla(k, 'blu', 5.3, 1.15, 0, .48); for (const [a, b] of [[.2, 1.3], [-.15, 1.05], [.3, .95]]) palla(k, 'verde', 5.3 + a, b, .32, .16); tondo('oro', 5.3, 1.15, 0, .56, .56, .04, 16, [Math.PI / 2, 0, .4]);
    metti('tappeto', new THREE.PlaneGeometry(4.6, 2.2), .3, .015, 2.6, -Math.PI / 2, 0, 0); for (let i = 0; i < 5; i++) libro(k, 5.6 - (i & 1) * .1, i * .1, 2.3, ['vino', 'blu', 'pelle', 'foglio', 'verde'][i], i * .4);
    for (const s of [-1, 1]) { fiamma(s * 6, 2.5, 1.2, .6, 5, 7, .8); cassa('ferro', s * 6.2, 2.2, 1.2, .3, .08, .08); }
  },

  /** Il tempio: l'altare in fondo sulla pedana, le colonne, le panche, le candele di chi ha chiesto qualcosa. */
  tempio(k) {
    const { cassa, tondo, metti, fiamma, hash } = k; stanza(k, { w: 13, d: 8.4, muro: 'marmo', pavimento: 'pietra', finestre: [-4.6, 4.6] });
    cassa('marmo', 0, .12, -3, 5.4, .24, 2.2); cassa('marmo', 0, .3, -3.3, 4, .2, 1.4); cassa('marmo', 0, .85, -3.3, 2, .95, .8); cassa('tenda', 0, 1.34, -3.28, 2.2, .06, .95); cassa('tenda', 0, .95, -2.86, .8, .8, .04); cassa('oro', 0, 1, -2.83, .3, .3, .04, [0, 0, .785]);
    for (const s of [-1, 1]) { candela(k, s * .75, 1.37, -3.25, 6); tondo('oro', s * .4, 1.45, -3.35, .1, .13, .2, 8); colonna(k, s * 2.7, -3.3); colonna(k, s * 5.4, -1.2); tondo('ferro', s * 3.7, .5, -2.4, .1, .1, 1, 6); tondo('ferro', s * 3.7, 1.05, -2.4, .2, .38, .22, 9); fiamma(s * 3.7, 1.4, -2.35, 1, 14, 9, 1); }
    segno(k, 0, 3, -3.8); for (const z of [.3, 1.6]) for (const s of [-1, 1]) { panca(k, s * 2.7, z, 2.7); cassa('legno', s * 2.7, .85, z + .24, 2.7, .55, .08); }
    metti('tappeto', new THREE.PlaneGeometry(5, 1.5).rotateZ(Math.PI / 2), 0, .015, .9, -Math.PI / 2, 0, 0);
    for (let r = 0; r < 3; r++) { cassa('ferro', -5.6, .5 + r * .3, .9 - r * .3, .9, .06, .3); } for (let i = 0; i < 9; i++) { const r = i % 3, x = -5.9 + (i / 3 | 0) * .3, h = .1 + hash(i, 3) * .16; tondo('zanna', x, .53 + r * .3 + h / 2, .9 - r * .3, .04, .04, h, 6); fiamma(x, .6 + r * .3 + h, .9 - r * .3, .2, i % 4 ? 0 : 4, 5, .9); }
    tondo('marmo', 5.6, .45, 1.6, .22, .22, .9, 9); tondo('marmo', 5.6, .95, 1.6, .3, .55, .24, 12); tondo('acqua', 5.6, 1.05, 1.6, .46, .46, .05, 12);
  },

  /** Le terme: una vasca grande in cui si entra davvero (il bordo è basso), colonne, panche, asciugamani, e il catino freddo per i coraggiosi. */
  terme(k) {
    const { cassa, tondo, cesta, fiamma, hash } = k; stanza(k, { w: 13, d: 8.4, muro: 'intonaco', pavimento: 'marmo', finestre: [-4.6] });
    for (const z of [-3, .9]) cassa('marmo', 1.4, .24, z, 7, .48, .36); for (const x of [-1.95, 4.75]) cassa('marmo', x, .24, -1.05, .36, .48, 4); cassa('acqua', 1.4, .18, -1.05, 6.4, .3, 3.7); cassa('marmo', 1.4, .12, 1.3, 2, .24, .5);
    for (const [x, z] of [[-1.95, -3], [4.75, -3]]) colonna(k, x, z); segno(k, 1.4, 3, -3.85); for (const s of [-1, 1]) { palla(k, 'zanna', 1.4 + s * 1.5, 1.6, -3.7, .26); cassa('acqua', 1.4 + s * 1.5, .95, -3.5, .16, 1.3, .1); }
    panca(k, -5.7, .4, 2.2, 1); for (const [z, m] of [[-.3, 'foglio'], [.4, 'tenda'], [1, 'foglio']]) for (let i = 0; i < 2; i++) cassa(m, -5.7, .59 + i * .12, z, .42, .1, .34, [0, hash(i, 7) * .3, 0]);
    banco(k, -4.2, -2.4, 2.4, .8); for (let i = 0; i < 5; i++) tondo(['vetroverde', 'ambra', 'zanna'][i % 3], -5 + i * .36, 1.05, -2.45, .09, .08, .3, 7); candela(k, -3.25, .91, -2.4, 5);
    tondo('legno', 5.7, .42, 1.8, .62, .7, .84, 12); tondo('ferro', 5.7, .3, 1.8, .66, .67, .07, 12); tondo('acqua', 5.7, .8, 1.8, .6, .6, .05, 12); tondo('legno', -3.1, .2, 2.4, .2, .26, .4, 9); cesta(-5.8, 2.9, 0, .55, .2);
    for (const [x, z] of [[-.9, 3.1], [6.05, -.6]]) { tondo('tenda', x === 6.05 ? x : -6, .3, x === 6.05 ? z : -.0 + 2.2, .22, .3, .5, 8); }
    for (const x of [-6, 6]) { fiamma(x, 2.5, -1.8, .6, 5, 8, .8); cassa('ferro', x * 1.03, 2.2, -1.8, .3, .08, .08); } fiamma(1.4, 3.3, -3.6, .5, 6, 8, .8);
  },

  /** Lo speziale: boccette fino al soffitto, l'alambicco che borbotta, erbe appese, e un bancone per tenere lontana la gente. */
  speziale(k) {
    const { cassa, tondo, metti, fiamma, hash } = k; stanza(k, { w: 11, d: 8, muro: 'intonaco', pavimento: 'piancito', pali: [0], finestre: [] });
    for (const x of [-3.7, 3.7]) boccette(k, x, -3.5, 2.6, [1, 1.65, 2.3, 2.95], ['vetroverde', 'ambra', 'vino', 'blu', 'zanna']); segno(k, -1.2, 3, -3.6);
    banco(k, 0, -1.3, 4.2, .9); cassa('legno', 0, .45, -1.05, 4, .8, .1); for (let i = 0; i < 6; i++) tondo(['vino', 'vetroverde', 'ambra'][i % 3], -1.8 + i * .24, 1.05, -1.45, .08, .07, .28, 7); cassa('oro', .9, 1.2, -1.3, .06, .6, .06); cassa('oro', .9, 1.5, -1.3, .8, .05, .05); for (const s of [-1, 1]) { cassa('oro', .9 + s * .38, 1.32, -1.3, .02, .34, .02); tondo('oro', .9 + s * .38, 1.14, -1.3, .16, .1, .05, 9); } tondo('oro', .9, .95, -1.3, .16, .16, .08, 9); candela(k, 1.75, .91, -1.35, 5);
    banco(k, 4.2, .9, 1.6, 1.1); palla(k, 'vetroverde', 3.9, 1.22, .8, .26); tondo('vetroverde', 3.9, 1.52, .8, .07, .05, .3, 7); cassa('acciaio', 4.25, 1.62, .8, .65, .06, .06, [0, 0, -.35]); tondo('ambra', 4.6, 1.08, .9, .15, .12, .32, 8); cassa('brace', 3.9, .94, .8, .3, .06, .3); fiamma(3.9, 1.02, .85, .35, 5, 5, .9);
    tavolo(k, -3.4, .9, .7); tondo('pietra', -3.4, .93, .9, .2, .28, .26, 9); cassa('pietra', -3.25, 1.15, .9, .08, .5, .08, [0, 0, -.5]); for (const [x, z, r] of [[-3.8, .7, .13], [-3, 1.2, .12]]) pianta(k, x, .85, z, r);
    tondo('legno', 0, 4, -1.8, .05, .05, 8.6, 6, [0, 0, Math.PI / 2]); for (let i = 0; i < 20; i++) { const h = .35 + hash(i, 4) * .35; metti(hash(i, 6) > .75 ? 'cipolla' : 'verde', new THREE.ConeGeometry(.13, h, 6), -4 + i * .42, 3.95 - h / 2, -1.8); }
    for (const [x, z, s] of [[-4.7, -1.4, .24], [4.8, -1.6, .26], [-4.8, 2.6, .22]]) { tondo('scura', x, .22, z, .24, .32, .44, 8); pianta(k, x, .5, z, s); } metti('tappeto', new THREE.PlaneGeometry(3.4, 1.7), 0, .015, 1.9, -Math.PI / 2, 0, 0); sacco(k, 'pelle', 4.7, 0, 2.7, .4);
    fiamma(-5, 2.5, .2, .55, 5, 7, .8); cassa('ferro', -5.2, 2.2, .2, .3, .08, .08);
  },

  /** La gilda: la bacheca grande con tutti i fogli, il tavolo lungo, i trofei, e chi tiene il registro. */
  gilda(k) {
    const { cassa, tondo, botte, metti, fiamma, hash } = k; stanza(k, { w: 13, d: 8.4, muro: 'scura', pavimento: 'piancito', pali: [-2.6, 2.6], finestre: [] });
    cassa('legno', 0, 1.9, -3.85, 4.4, 2, .14); cassa('piancito', 0, 1.9, -3.77, 4.1, 1.75, .06); for (let i = 0; i < 17; i++) cassa(hash(i, 9) > .82 ? 'cipolla' : 'foglio', -1.8 + (i % 6) * .72 + hash(i, 1) * .15, 2.5 - (i / 6 | 0) * .58 + hash(i, 2) * .1, -3.72, .42, .46, .02, [0, 0, (hash(i, 3) - .5) * .3]);
    segno(k, 4.6, 2.7, -3.85); for (const s of [-1, 1]) { cassa('legno', -4.6, 2.75, -3.88, .8, .9, .1); palla(k, 'pelle', -4.6, 2.75, -3.6, .3); cono(k, 'zanna', -4.6 + s * .42, 3.2, -3.6, .08, .75, -s * .6); }
    banco(k, 0, .4, 4.6, 1.2); for (const s of [-1, 1]) panca(k, 0, .4 + s * 1.05, 4); for (const [x, z, m] of [[-1.6, .3, 'ambra'], [-.4, .6, 'ambra'], [1.3, .2, 'ambra']]) tondo(m, x, 1.03, z, .1, .1, .24, 7); candela(k, .4, .91, .4, 6); cassa('foglio', -.9, .92, .3, 1, .02, .7, [0, .15, 0]); cassa('vino', -.9, .935, .35, .1, .01, .1, [0, .8, 0]); cassa('acciaio', 1.8, .94, .55, .7, .03, .09, [0, .5, 0]);
    banco(k, 4.6, -1.7, 2.6, .9); libro(k, 4.3, .91, -1.7, 'vino', .1); candela(k, 5.5, .91, -1.75, 5); tondo('carbone', 5, 1, -1.6, .08, .08, .16, 7); cassa('oro', 3.6, .95, -1.6, .2, .08, .14);
    cassa('legno', -5.3, .5, -2.2, 1.8, .1, .5); for (let i = 0; i < 4; i++) spada(k, -6 + i * .46, -2.3, [.05, -.05, .08, 0][i]); botte(-5.8, .9, 0, 1.1); botte(-5.7, 1.8, 0, .9); cassa('pelle', 5.6, .35, 2.2, .9, .7, .6); cassa('oro', 5.6, .45, 2.51, .16, .2, .03); metti('tappeto', new THREE.PlaneGeometry(4.4, 1.7), 0, .015, 2.95, -Math.PI / 2, 0, 0);
    for (const s of [-1, 1]) { fiamma(s * 6, 2.5, .2, .7, 6, 8, .8); cassa('ferro', s * 6.2, 2.2, .2, .3, .08, .08); } fiamma(0, 3.2, -3.5, .45, 7, 6, .9);
  },

  /** Dal fabbro di città: roba dritta, prezzi in vista, e la forgia che scalda tutta la stanza. */
  armaiolo(k) {
    const { cassa, tondo, botte, fiamma, hash } = k; stanza(k, { w: 12, d: 8, muro: 'scura', pavimento: 'pietra', pali: [-1.6], finestre: [] });
    cassa('pietra', 3.9, .5, -3.1, 2.8, 1, 1.5); cassa('brace', 3.9, 1.03, -3, 1.8, .1, .9); for (const s of [-1, 1]) cassa('pietra', 3.9 + s * 1.25, 1.8, -3.4, .3, 1.7, .8); cassa('pietra', 3.9, 2.75, -3.35, 3, .3, 1.1); cassa('scura', 3.9, 3.6, -3.5, 1.8, 1.6, .8); fiamma(3.9, 1.5, -2.9, 1.5, 26, 10, 1);
    tondo('legno', 2.9, .27, -.9, .36, .32, .54, 9); cassa('ferro', 2.9, .62, -.9, .34, .18, .3); cassa('ferro', 2.9, .8, -.9, .9, .22, .38); cassa('brace', 2.95, .94, -.9, .6, .05, .08, [0, .3, 0]); tondo('legno', 4.4, .35, -1.1, .34, .4, .7, 10); tondo('acqua', 4.4, .68, -1.1, .34, .34, .04, 10);
    segno(k, -3.2, 3.1, -3.65); cassa('legno', -4, .5, -3.45, 3, .1, .5); cassa('legno', -4, 1.6, -3.6, 3, .1, .1); for (let i = 0; i < 6; i++) spada(k, -5.2 + i * .48, -3.42, 0);
    for (const x of [-.6, .7]) { tondo('legno', x, .7, -3.3, .06, .06, 1.4, 6); cassa('legno', x, .06, -3.3, .6, .1, .5); cassa('acciaio', x, 1.25, -3.3, .72, .85, .42); cassa('acciaio', x, .72, -3.3, .6, .3, .4); for (const s of [-1, 1]) palla(k, 'acciaio', x + s * .46, 1.55, -3.3, .2); palla(k, 'acciaio', x, 1.95, -3.3, .24); cassa('nero', x, 1.95, -3.06, .28, .07, .03); }
    banco(k, -3, .1, 3.2, .9); for (let i = 0; i < 3; i++) { palla(k, 'acciaio', -4.1 + i * .55, 1.06, .05, .2); tondo('acciaio', -4.1 + i * .55, .97, .05, .24, .22, .1, 9); } cassa('acciaio', -2.2, .95, .1, 1, .04, .1, [0, .3, 0]); cassa('legno', -1.75, .96, .24, .24, .07, .1, [0, .3, 0]); cassa('foglio', -2.7, .92, .35, .3, .01, .22);
    for (const [x, z, m] of [[-5.55, 1.6, 'vino'], [-5.55, 2.7, 'blu']]) { tondo('legno', x, .8, z, .5, .5, .1, 12, [0, 0, Math.PI / 2]); tondo(m, x + .07, .8, z, .4, .4, .08, 12, [0, 0, Math.PI / 2]); tondo('acciaio', x + .14, .8, z, .12, .12, .1, 8, [0, 0, Math.PI / 2]); }
    botte(5.3, .7, 0, 1); for (let i = 0; i < 4; i++) cassa('legno', 5.2 + hash(i, 1) * .3, 1.1, .6 + hash(i, 2) * .25, .05, 1.7, .05, [(hash(i, 3) - .5) * .3, 0, (hash(i, 4) - .5) * .3]); cassa('legno', 5.2, .3, 2.2, 1, .6, .7); cassa('carbone', 5.2, .62, 2.2, .85, .1, .55);
    fiamma(-5.5, 2.5, -.8, .6, 6, 8, .8); cassa('ferro', -5.7, 2.2, -.8, .3, .08, .08);
  },

  /** La bisca: tre tavoli verdi, la ruota che si ferma sempre un posto prima, le tende tirate. */
  bisca(k) {
    const { cassa, tondo, botte, metti, fiamma, hash } = k; stanza(k, { w: 12, d: 8, muro: 'intonaco', pavimento: 'piancito', pali: [-3, 3], finestre: [] });
    for (const x of [-4.5, 4.5]) { cassa('legno', x, 3.05, -3.65, 1.7, .08, .1); for (let i = 0; i < 6; i++) cassa('tenda', x - .7 + i * .28, 1.95, -3.68 + (i & 1) * .06, .27, 2.2, .06); }
    segno(k, 1.5, 3.05, -3.7); tondo('legno', -1.2, 2.3, -3.7, 1, 1, .12, 20, [Math.PI / 2, 0, 0]); for (let i = 0; i < 8; i++) cassa(['vino', 'feltro', 'foglio', 'carbone'][i % 4], -1.2 + Math.cos(i * .785) * .55, 2.3 + Math.sin(i * .785) * .55, -3.61, .62, .3, .03, [0, 0, i * .785]); tondo('oro', -1.2, 2.3, -3.58, .16, .16, .08, 10, [Math.PI / 2, 0, 0]); cono(k, 'oro', -1.2, 3.3, -3.55, .1, .3, Math.PI);
    banco(k, 1.7, -2.5, 3, .8); cassa('legno', 1.7, .45, -2.2, 2.9, .8, .08); for (let i = 0; i < 7; i++) tondo(['ambra', 'vetroverde', 'vino'][i % 3], .5 + i * .28, 1.06, -2.6, .08, .06, .3, 7); candela(k, 2.95, .91, -2.45, 5);
    [[-3.4, .2], [0, 1.1], [3.5, .5]].forEach(([x, z], n) => { tondo('legno', x, .36, z, .2, .15, .72, 7); tondo('legno', x, .76, z, .95, .95, .12, 14); tondo('feltro', x, .83, z, .84, .84, .04, 14); candela(k, x, .85, z - .1, 5); for (const [a, b] of [[-1.25, .1], [1.25, -.05]]) sgabello(k, x + a, z + b); for (let i = 0; i < 4; i++) cassa('foglio', x - .4 + i * .12, .86, z + .35, .16, .01, .24, [0, i * .2 - .3, 0]); for (let i = 0; i < 3; i++) tondo('oro', x + .42, .87 + i * .04, z + .12, .08, .08, .035, 9); if (n !== 1) for (const q of [0, .2]) cassa('zanna', x + .1 + q, .91, z + .42, .12, .12, .12, [0, q * 4, 0]); });
    botte(-5.4, 2.4, 0, 1); botte(-5.3, -1.6, 0, .9); cassa('carbone', 5.4, .35, -1.4, .7, .7, .6); cassa('oro', 5.4, .5, -1.08, .14, .2, .03); metti('tappeto', new THREE.PlaneGeometry(3.6, 1.4), 0, .015, 3, -Math.PI / 2, 0, 0);
    for (const s of [-1, 1]) { fiamma(s * 5.5, 2.5, .8, .55, 5, 7, .8); cassa('ferro', s * 5.7, 2.2, .8, .3, .08, .08); }
  },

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
