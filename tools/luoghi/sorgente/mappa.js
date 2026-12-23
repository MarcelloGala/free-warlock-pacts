// La mappa fra un capitolo e l'altro: quella vera del gioco, coperta di nebbia dove Fosco non è ancora stato.
const $ = i => document.getElementById(i), W = 80, H = 72;
const TAPPE = [[36, 12], [36, 20], [34, 28], [31, 36], [31, 43], [28, 51], [29, 58], [35, 61], [42, 62]];
const carica = src => new Promise(ok => { const im = new Image(); im.onload = () => ok(im); im.src = src; }); let immagini;
/** Disegna il viaggio dalla tappa `da` alla tappa `a` (indici di TAPPE) e aspetta un tocco. */
export async function viaggio(da, a, titolo, testo) {
  const [terra, luoghi] = await (immagini ??= Promise.all([carica('mappa.png'), carica('mappa-luoghi.png')])), c = $('foglio-mappa'), S = 6; c.width = W * S; c.height = H * S; const g = c.getContext('2d'), neb = document.createElement('canvas'); neb.width = W; neb.height = H; const n = neb.getContext('2d');
  $('mappa-titolo').textContent = titolo; $('mappa-testo').textContent = testo; $('mappa').hidden = false; let vivo = true;
  const dove = k => { const i = Math.min(TAPPE.length - 2, Math.floor(k)), f = k - i, p = TAPPE[i], q = TAPPE[i + 1]; return [p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f]; };
  const inizio = performance.now(), giro = now => {
    if (!vivo) return; const k = da + (a - da) * Math.min(1, Math.max(0, (now - inizio - 500) / 3200)); g.imageSmoothingEnabled = false; g.globalCompositeOperation = 'source-over'; g.drawImage(terra, 0, 0, W * S, H * S);
    g.fillStyle = '#2a1420'; for (let q = 0; q < k; q += .28) { const [x, y] = dove(q); g.fillRect(Math.round(x) * S + 1, Math.round(y) * S + 1, S - 2, S - 2); }
    g.drawImage(luoghi, 0, 0, 16, 16, (36 - 8) * S, (12 - 13) * S, 16 * S, 16 * S); if (a === 8) g.drawImage(luoghi, 16, 0, 16, 16, (42 - 8) * S, (62 - 12) * S, 16 * S, 16 * S);
    n.globalCompositeOperation = 'source-over'; n.fillStyle = '#0d0a14'; n.fillRect(0, 0, W, H); n.globalCompositeOperation = 'destination-out'; for (let q = 0; q <= k + .01; q += .25) { const [x, y] = dove(q), r = q < .1 ? 9 : 8, v = n.createRadialGradient(x, y, 2, x, y, r); v.addColorStop(0, '#000'); v.addColorStop(.6, '#000c'); v.addColorStop(1, '#0000'); n.fillStyle = v; n.fillRect(0, 0, W, H); } g.drawImage(neb, 0, 0, W * S, H * S);
    const [x, y] = dove(k), l = 2 + Math.sin(now / 160) * .5; g.fillStyle = '#e3ccff'; g.beginPath(); g.arc((x + .5) * S, (y + .5) * S, l * S / 1.6, 0, 7); g.fill(); g.strokeStyle = '#c79bff'; g.lineWidth = 2; g.beginPath(); g.moveTo((x + .5) * S, (y + .5) * S); g.lineTo((x + .5) * S + Math.sin(now / 700) * 5, 0); g.stroke(); requestAnimationFrame(giro); }; requestAnimationFrame(giro);
  $('mappa-avanti').focus({ preventScroll: true }); await new Promise(ok => { $('mappa').onclick = ok; if (window.DEMO?.veloce) setTimeout(ok, 0); }); vivo = false; $('mappa').hidden = true;
}
