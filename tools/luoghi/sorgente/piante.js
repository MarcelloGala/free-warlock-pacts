// Le piante delle città maggiori: una riga per città, con la sua gente, i suoi colori, cosa c'è in mezzo e il seme con cui si sistemano gli edifici.
// Da qui escono sia la scena (metropoli.js) sia le porte che usa il gioco: esporta.js le scrive in Scripts/Core/PhaseOne/CityMap.Plans.cs.
// Un edificio è disegnato sempre rivolto a chi guarda: si sposta, non si gira.

/** Quanto spazio prende ogni edificio attorno al punto in cui ci si ferma: [sinistra, destra, dietro, davanti]; e in quali file può stare (0 = in fondo). */
export const EDIFICI = {
  biblioteca: { a: [-13, -6.5], q: [-3.3, 3.3, -4.8, -.15], file: [0, 1] }, tempio: { a: [-4, -6], q: [-4, 5.1, -6.2, -.2], file: [0] }, terme: { a: [4, -6.7], q: [-1.2, 5.2, -5, 1.4], file: [0, 1] },
  teatro: { a: [14, -6.5], q: [-3.3, 3.3, -4.2, 1.4], file: [0, 1] }, speziale: { a: [-14.6, -.8], q: [-2.4, 2.2, -3.8, -.2], file: [0, 1, 2] }, gilda: { a: [-5.6, -.5], q: [-4.7, 1, -4.6, -.6], file: [0, 1] },
  armaiolo: { a: [12.5, -.6], q: [-1.5, 5.1, -4.2, -.1], file: [0, 1, 2] }, mercato: { a: [6, -3.3], q: [-4.3, 4.6, -1.9, 2.8], file: [1, 2] }, osteria: { a: [-13, 7.3], q: [-3.8, 4.7, -4.5, .9], file: [0, 1, 2] },
  bisca: { a: [-4.9, 7.4], q: [-1.8, 2.9, -4, -.2], file: [0, 1, 2] }, cortile: { a: [4.6, 5], q: [-3, 3.1, -2.4, .9], file: [1, 2] }, giardino: { a: [11.4, 6.7], q: [-3.3, 6.4, -4.2, 1.7], file: [1, 2] }
};
/** Dove si cammina. */
export const LARGO = 20.4, FONDO = -7.4, DAVANTI = 8.9;

const C = (nome, razza, seme, muri, tetti, pietra, suolo, centro, fondo, altro = {}) => ({ nome, razza, seme, muri, tetti, pietra, suolo, centro, fondo, ...altro });
// muri: intonaco, secondo intonaco, terzo intonaco, pietra scura, pietra nobile. tetti: quattro. suolo: [come, colore].
export const CITTA = {
  lanvento: C('Lanvento', 'umani', 1, ['crema', 'rosa', 'cielo', 'scuro', 'marmo'], ['cotto', 'ardesia', 'rame', 'viola'], 'pietra', ['lastre', 'ciottoli'], 'fontana', 'mura'),
  altamura: C('Altamura', 'umani', 2, ['neve', 'crema', 'nebbia', 'pietra', 'marmo'], ['ardesia', 'ardesia', 'cotto', 'rame'], 'nebbia', ['lastre', 'nebbia'], 'statua', 'mura', { ovest: true }),
  porto: C('Porto Malvento', 'umani', 3, ['cielo', 'neve', 'crema', 'scuro', 'marmo'], ['cotto', 'cotto', 'ardesia', 'rame'], 'pietra', ['lastre', 'sabbia'], 'pozzo', 'mura', { mare: 1 }),
  porto_valvento: C('Porto Valvento', 'umani', 4, ['rosa', 'crema', 'menta', 'pietra', 'neve'], ['rame', 'cotto', 'ardesia', 'cotto'], 'nebbia', ['lastre', 'ciottoli'], 'statua', 'mura', { mare: -1 }),
  barrak: C('Barrak', 'nani', 5, ['pietra', 'ocra', 'nebbia', 'basalto', 'pietra'], ['ardesia', 'basalto', 'rame', 'ardesia'], 'basalto', ['lastre', 'basalto'], 'incudine', 'rocce'),
  gromrak: C('Gromrak', 'nani', 6, ['nebbia', 'pietra', 'scuro', 'pietra', 'nebbia'], ['rame', 'ardesia', 'oro', 'basalto'], 'pietra', ['lastre', 'nebbia'], 'statua', 'rocce', { canale: true }),
  valcorna: C('Valcorna', 'nani', 7, ['ocra', 'pietra', 'sabbia', 'scuro', 'nebbia'], ['cotto', 'basalto', 'ardesia', 'cotto'], 'scuro', ['terra', 'ocra'], 'pozzo', 'rocce', { est: true }),
  morezar: C('Morezar', 'tiefling', 8, ['scuro', 'lavanda', 'sangue', 'fuliggine', 'lavanda'], ['viola', 'fuliggine', 'sangue', 'viola'], 'fuliggine', ['lastre', 'scuro'], 'obelisco', 'mura'),
  neroth: C('Neroth', 'tiefling', 9, ['fuliggine', 'scuro', 'lavanda', 'fuliggine', 'nebbia'], ['sangue', 'viola', 'fuliggine', 'sangue'], 'scuro', ['lastre', 'fuliggine'], 'braciere', 'mura', { canale: true, ovest: true }),
  maloth: C('Maloth', 'tiefling', 10, ['sangue', 'scuro', 'ocra', 'fuliggine', 'rosa'], ['fuliggine', 'sangue', 'viola', 'fuliggine'], 'fuliggine', ['terra', 'fuliggine'], 'fontana', 'mura', { est: true }),
  malakos: C('Malakos', 'tiefling', 11, ['lavanda', 'nebbia', 'scuro', 'scuro', 'neve'], ['viola', 'ardesia', 'viola', 'sangue'], 'scuro', ['lastre', 'lavanda'], 'albero-morto', 'mura'),
  portosalso: C('Porto Salso', 'tiefling', 12, ['lavanda', 'sangue', 'cielo', 'fuliggine', 'nebbia'], ['fuliggine', 'viola', 'sangue', 'ardesia'], 'fuliggine', ['lastre', 'scuro'], 'obelisco', 'mura', { mare: 1 }),
  rhessk: C('Rhessk', 'dragonidi', 13, ['sabbia', 'ocra', 'rosa', 'cotto', 'sabbia'], ['oro', 'cotto', 'giada', 'sangue'], 'ocra', ['terra', 'sabbia'], 'drago', 'mura'),
  fizlina: C('Fizlina', 'gnomi', 14, ['menta', 'lavanda', 'crema', 'legnoso', 'neve'], ['giada', 'viola', 'oro', 'cotto'], 'pietra', ['lastre', 'crema'], 'ingranaggi', 'mura', { canale: true }),
  ficodolce: C('Ficodolce', 'halfling', 15, ['crema', 'neve', 'ocra', 'legnoso', 'neve'], ['paglia', 'muschio', 'cotto', 'paglia'], 'pietra', ['prato', 'sabbia'], 'albero', 'bosco'),
  zuggul: C('Zuggul', 'orchi', 16, ['pelle', 'legnoso', 'ocra', 'legnoso', 'pelle'], ['pelle', 'paglia', 'sangue', 'pelle'], 'basalto', ['terra', 'pelle'], 'falo', 'palizzata'),
  gorthar: C('Gorthar', 'orchi', 17, ['legnoso', 'sangue', 'pelle', 'basalto', 'pietra'], ['paglia', 'basalto', 'pelle', 'sangue'], 'pietra', ['terra', 'ocra'], 'drago', 'palizzata', { ovest: true }),
  porto_grashrok: C('Porto Grashrok', 'orchi', 18, ['legnoso', 'pelle', 'nebbia', 'legnoso', 'ocra'], ['pelle', 'pelle', 'paglia', 'basalto'], 'basalto', ['terra', 'sabbia'], 'falo', 'palizzata', { mare: -1 }),
  erionde: C('Eriondë', 'elfi', 19, ['neve', 'menta', 'marmo', 'nebbia', 'neve'], ['giada', 'rame', 'muschio', 'giada'], 'marmo', ['prato', 'marmo'], 'albero', 'bosco', { canale: true })
};

function dadi(seme) { let a = seme * 0x9E3779B1 >>> 0; return () => { a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
const mischia = (l, r) => { l = [...l]; for (let i = l.length; i-- > 1;) { const k = Math.floor(r() * (i + 1)); [l[i], l[k]] = [l[k], l[i]]; } return l; };

const fatte = {};
/** La pianta di una città: dove ci si ferma davanti a ogni edificio, l'ingresso, cosa c'è in mezzo, l'acqua. Sempre la stessa per lo stesso seme. */
export function pianta(id) {
  if (fatte[id]) return fatte[id];
  const c = CITTA[id], r = dadi(c.seme);
  for (let giro = 0; giro < 8000000; giro++) { const p = prova(c, r); if (p) return fatte[id] = p; }
  throw new Error('Non trovo posto a ' + id);
}

function prova(c, r) {
  // l'acqua: il mare su un lato, o un canale che taglia le tre file
  const x0 = c.mare < 0 ? -16.6 : -LARGO, x1 = c.mare > 0 ? 16.6 : LARGO, canale = c.canale ? -7 + r() * 14 : null, file = [[], [], []];
  for (const [n, e] of Object.entries(EDIFICI)) file[e.file[Math.floor(r() * e.file.length)]].push(n);
  file[1].push('centro');
  const porte = {}, pieni = [];
  for (let f = 0; f < 3; f++) {
    const tratti = canale === null ? [[x0, x1]] : [[x0, canale - 1.5], [canale + 1.5, x1]], dentro = tratti.map(() => []);
    for (const n of mischia(file[f], r)) dentro[Math.floor(r() * tratti.length)].push(n);
    for (let t = 0; t < tratti.length; t++) {
      const larghi = dentro[t].map(n => n === 'centro' ? 4.6 : EDIFICI[n].q[1] - EDIFICI[n].q[0]), stretto = 1.4, gioco = tratti[t][1] - tratti[t][0] - larghi.reduce((a, b) => a + b, 0) - stretto * Math.max(0, larghi.length - 1);
      if (gioco < 0) return null;
      const pesi = [...larghi, 0].map(() => r() ** 1.5), tot = pesi.reduce((a, b) => a + b, 0); let x = tratti[t][0];
      dentro[t].forEach((n, i) => {
        x += gioco * pesi[i] / tot; const e = n === 'centro' ? { q: [-2.3, 2.3, -2.3, 2.3] } : EDIFICI[n];
        const z = n === 'centro' ? .2 + r() * 1.4 : f === 0 ? -6.6 + r() * .3 : f === 1 ? (n === 'mercato' ? -2.6 + r() * 2 : n === 'cortile' ? -.4 + r() : -.7 + r() * 1.6) : n === 'mercato' ? 5 + r() : n === 'cortile' ? 5.4 + r() * 1.6 : n === 'giardino' ? 6.2 + r() * .8 : 6.9 + r() * .7;
        const q = [x, x + larghi[i], z + e.q[2], z + e.q[3]]; porte[n] = [Math.round((x - e.q[0]) * 20) / 20, Math.round(z * 20) / 20]; pieni.push(q); x += larghi[i] + stretto;
      });
    }
  }
  // tra due file ci si deve passare
  for (let i = 0; i < pieni.length; i++) for (let k = 0; k < i; k++) { const a = pieni[i], b = pieni[k]; if (a[0] < b[1] + 1.2 && b[0] < a[1] + 1.2 && a[2] < b[3] + 1.25 && b[2] < a[3] + 1.25) return null; }
  const libero = (x, z, m = .5) => x > x0 && x < x1 && pieni.every(q => !(x > q[0] - m && x < q[1] + m && z > q[2] - m && z < q[3] + m)) && (canale === null || Math.abs(x - canale) > 1.6);
  // da dove si entra: da sud, o da una porta nelle mura di lato
  let ingresso = null;
  for (let k = 0; k < 40 && !ingresso; k++) { const x = c.ovest ? x0 + .5 : c.est ? x1 - .5 : x0 + 2 + r() * (x1 - x0 - 4), z = c.ovest || c.est ? .8 + r() * 2 : 8.6; if (libero(x, z, .8)) ingresso = [Math.round(x * 10) / 10, Math.round(z * 10) / 10]; }
  if (!ingresso) return null;
  const { centro, ...edifici } = porte;
  return { porte: edifici, centro, ingresso, canale: canale === null ? null : Math.round(canale * 10) / 10, ponti: [-5.6, 1.6, 8], mare: c.mare ? c.mare * 16.9 : null, x0, x1, pieni, libero };
}
