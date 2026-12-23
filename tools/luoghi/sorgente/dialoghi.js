// Dialoghi: due grandi figure ai lati, chi parla è illuminato, battute in basso. Quando tocca a te, le tue scelte stanno lì.
const $ = i => document.getElementById(i);
export const NOMI = { fosco: 'Fosco', ottavia: 'Ottavia', nello: 'Un ragazzo', tessitrice: 'Tessitrice', oste: 'Oste', fabbro: 'Fabbro', erborista: 'Erborista', capo: 'Capo del paese', mugnaio: 'Mugnaio', mercante: 'Mercante', viandante: 'Viandante' };
const FILE = { fosco: 'popolano-umani-m_idle_68x68', ottavia: 'avv-guerriero-umani-f_idle-lato_64x64', nello: 'avv-chierico-umani-m_idle-lato_68x68', oste: 'popolano-orchi-m_idle_68x68', fabbro: 'avv-barbaro-orchi-m_idle_68x68', erborista: 'warlock-custode-orchi-m_idle_68x68', capo: 'avv-guerriero-orchi-m_idle_68x68', mugnaio: 'avv-ladro-orchi-m_idle_64x64', mercante: 'popolano-nani-m_idle_68x68', viandante: 'popolano-tiefling-f_idle_68x68' };

// la Tessitrice è solo un'ombra di ragno: occhi, zampe, un filo di luce sul bordo
function ombraDiRagno() {
  const w = 66, h = 60, c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d'), pieno = new Uint8Array(w * h), metti = (x, y) => { x = Math.round(x); y = Math.round(y); if (x >= 0 && y >= 0 && x < w && y < h) pieno[y * w + x] = 1; };
  const ovale = (cx, cy, rx, ry) => { for (let y = -ry; y <= ry; y++) for (let x = -rx; x <= rx; x++) if ((x / rx) ** 2 + (y / ry) ** 2 <= 1) metti(cx + x, cy + y); }, linea = (x0, y0, x1, y1, s0, s1) => { const n = 40; for (let i = 0; i <= n; i++) { const k = i / n, s = s0 + (s1 - s0) * k; for (let a = -s; a <= s; a += .5) { metti(x0 + (x1 - x0) * k + a, y0 + (y1 - y0) * k); metti(x0 + (x1 - x0) * k, y0 + (y1 - y0) * k + a); } } };
  ovale(33, 20, 15, 14); ovale(33, 36, 10, 9); for (const s of [-1, 1]) for (const [kx, ky, px, py] of [[13, 9, 20, 30], [20, 14, 29, 42], [21, 26, 31, 59], [13, 34, 17, 59]]) { linea(33 + s * 7, 35, 33 + s * kx, ky, 1.6, 1.1); linea(33 + s * kx, ky, 33 + s * px, py, 1.1, .3); } linea(29, 43, 28, 49, 1.4, .3); linea(37, 43, 38, 49, 1.4, .3);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (pieno[y * w + x]) { const bordo = !pieno[(y - 1) * w + x] || !pieno[y * w + x - 1]; g.fillStyle = bordo ? '#7d58b8' : (x * 7 + y * 13) % 11 < 2 ? '#2c1c48' : '#1c1130'; g.fillRect(x, y, 1, 1); }
  for (const [x, y, s] of [[29, 34, 2], [35, 34, 2], [25, 32, 2], [39, 32, 2], [28, 30, 1], [37, 30, 1], [24, 36, 1], [41, 36, 1]]) { g.fillStyle = '#c79bff'; g.fillRect(x, y, s, s); g.fillStyle = '#fff'; g.fillRect(x, y, 1, 1); }
  return c;
}
const pronte = {};
const figura = chi => pronte[chi] ??= chi === 'tessitrice' ? Promise.resolve(ombraDiRagno()) : new Promise(ok => { const im = new Image(); im.onload = () => {
  const l = +FILE[chi].match(/_(\d+)x/)[1], q = document.createElement('canvas'); q.width = l; q.height = im.height; const g = q.getContext('2d', { willReadFrequently: true }); g.drawImage(im, 0, 0); const d = g.getImageData(0, 0, l, im.height).data; let x0 = l, x1 = 0, y0 = im.height, y1 = 0;
  for (let y = 0; y < im.height; y++) for (let x = 0; x < l; x++) if (d[(y * l + x) * 4 + 3] > 128) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  const w = x1 - x0 + 3, h = Math.round((y1 - y0) * .8), c = document.createElement('canvas'); c.width = w; c.height = h + 1; c.getContext('2d').drawImage(q, x0 - 1, y0 - 1, w, h + 1, 0, 0, w, h + 1); ok(c); }; im.src = `sprites/${FILE[chi]}.png`; });
/** Da chiamare all'avvio, così le figure sono già pronte. */
export const preparaFigure = () => Promise.all(['tessitrice', ...Object.keys(FILE)].map(figura));
async function ritratto(el, chi) { if (el.dataset.chi === (chi || '')) return; el.dataset.chi = chi || ''; el.hidden = !chi; if (!chi) return; const q = await figura(chi); if (el.dataset.chi !== chi) return; el.width = q.width; el.height = q.height; el.style.aspectRatio = `${q.width}/${q.height}`; el.getContext('2d').drawImage(q, 0, 0); }

let D = null; export const inDialogo = () => !!D;
function mostra() {
  const [chi, t] = D.righe[D.i]; if (chi) { const lato = chi === D.sx ? 'sx' : 'dx'; ritratto($(lato), chi); for (const l of ['sx', 'dx']) $(l).classList.toggle('ombra', l !== lato); } else for (const l of ['sx', 'dx']) $(l).classList.add('ombra');
  $('nome').hidden = !chi; $('nome').textContent = NOMI[chi] ?? ''; $('nome').className = chi && chi !== D.sx ? 'destra' : ''; $('riga').textContent = t; $('riga').className = chi ? '' : 'narra';
}
const apriD = (righe, sx, ok) => { D = { righe, i: 0, sx, ok }; $('scelte').replaceChildren(); $('avanti').hidden = $('salta-scena').hidden = false; $('dialogo').hidden = false; document.body.classList.add('parla'); };
/** righe = [[chi, testo], …]; chi vuoto = racconto. `tieni` lascia il riquadro aperto perché segue una scelta. */
export function dialogo(righe, sx = 'fosco', tieni = false) {
  return new Promise(ok => { const altri = righe.map(r => r[0]).filter(c => c && c !== sx), aperto = !$('dialogo').hidden; apriD(righe, sx, () => { if (!tieni) chiudiDialogo(); ok(); }); if (!aperto || altri[0]) ritratto($('dx'), altri[0] ?? ''); if (!aperto || righe.some(r => r[0] === sx)) ritratto($('sx'), righe.some(r => r[0] === sx) ? sx : ''); mostra(); $('avanti').focus({ preventScroll: true }); });
}
export function chiudiDialogo() { D = null; $('dialogo').hidden = true; document.body.classList.remove('parla'); }
export function avanti() { if (!D || D.opzioni) return; if (++D.i < D.righe.length) return mostra(); const { ok } = D; D = null; ok(); }
/** opzioni = [{ testo, tipo, costo, no }]; torna l'indice scelto. Sullo schermo resta l'ultima battuta. */
export function scelta(opzioni) {
  return new Promise(ok => { D = { opzioni }; $('dialogo').hidden = false; document.body.classList.add('parla'); $('avanti').hidden = $('salta-scena').hidden = true;
    $('scelte').replaceChildren(...opzioni.map((o, i) => { const b = document.createElement('button'), s = document.createElement('span'); s.textContent = o.testo; b.append(s); if (o.tipo) { const e = document.createElement('small'); e.textContent = o.tipo + (o.costo ? ` · ${o.costo} Potere` : ''); if (o.costo) e.className = 'costa'; b.append(e); } b.disabled = !!o.no; b.onclick = e => { e.stopPropagation(); D = null; $('scelte').replaceChildren(); ok(i); }; return b; })); $('scelte').firstChild.focus({ preventScroll: true }); });
}
$('dialogo').onclick = avanti;
$('salta-scena').onclick = e => { e.stopPropagation(); if (D && !D.opzioni) { D.i = D.righe.length - 1; avanti(); } };
addEventListener('keydown', e => { if (!D) return; if (D.opzioni) { const b = $('scelte').children[+e.key - 1]; if (b && !b.disabled) b.click(); return; } if (['Space', 'Enter', 'KeyE', 'ArrowRight'].includes(e.code)) { e.preventDefault(); if (!e.repeat) avanti(); } });
