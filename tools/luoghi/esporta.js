// Trasforma i luoghi della demo HTML (sorgente/) nei file che carica Unity: Assets/_Project/Resources/Luoghi/*.bytes.
// La forma resta scritta una volta sola, in JavaScript: si cambia lì e si rilancia
//   node tools/luoghi/esporta.js <cartella della demo HTML> [solo questi luoghi]     (serve Playwright; la cartella porta three.module.min.js e natura/)
// Il formato è descritto in Scripts/Core/PhaseOne/PlaceModel.cs, che lo legge.
const { chromium } = require('playwright'), http = require('http'), fs = require('fs'), path = require('path'), zlib = require('zlib');
const demo = path.resolve(process.argv[2] ?? '.'), qui = path.join(__dirname, 'sorgente'), fuori = path.join(__dirname, '../../Assets/_Project/Resources/Luoghi');

// Piccole aggiunte ai sorgenti, per dare un nome ai pezzi che si muovono e far uscire quello che di solito resta dentro.
const RITOCCHI = {
  'motore.js': [['return { sc, misura,', 'return { sc, fuochi: fiamme, misura,']],
  'citta.js': [['return { misura, disegna,', 'return { sc, sale, fuochi, camini, mat, misura, disegna,'], ["pale.position.set(7.2, 4.1, -1.35);", "pale.position.set(7.2, 4.1, -1.35); pale.name = 'pale';"], ['stendardi.push(o);', "o.name = 'stendardo' + stendardi.length; stendardi.push(o);"]],
  'cripta.js': [['return { lamp, catena,', "lamp.name = 'lampadario'; catena.name = 'catena'; bozzolo.name = 'bozzolo'; return { chiuso, aperto, lamp, catena,"]],
  'strada.js': [['return { lamp, catena,', "lamp.name = 'lampadario'; catena.name = 'catena'; fuoco.name = 'fuoco'; return { lamp, catena,"]],
  'sogno.js': [['return { anima(t)', "ragno.name = 'ragno'; terra.name = 'tela'; zampe.forEach((z, i) => { z.g.name = 'zampa' + i; }); cose.forEach(([o], i) => { o.name = 'cosa' + i; }); return { anima(t)"]],
  'dialoghi.js': [['function ombraDiRagno()', 'export function ombraDiRagno()']]
};
const TIPI = { '.js': 'text/javascript', '.html': 'text/html', '.png': 'image/png' };
const server = http.createServer((q, r) => {
  const nome = decodeURIComponent(q.url.split('?')[0]).replace(/^\/$/, '/index.html'), mio = path.join(qui, nome), file = fs.existsSync(mio) ? mio : path.join(demo, nome);
  if (!file.startsWith(qui) && !file.startsWith(demo) || !fs.existsSync(file)) { r.writeHead(404); return r.end(); }
  let corpo = fs.readFileSync(file);
  for (const [prima, dopo] of RITOCCHI[nome.slice(1)] ?? []) { const t = corpo.toString(); if (!t.includes(prima)) throw new Error(`${nome}: non trovo "${prima}"`); corpo = Buffer.from(t.replace(prima, () => dopo)); }
  r.setHeader('content-type', TIPI[path.extname(file)] ?? 'application/octet-stream'); r.end(corpo);
});

/** Gira nella pagina: da una scena di three.js a un oggetto semplice. */
async function leggi(quale) {
  const THREE = await import('/three.module.min.js'), { creaScena } = await import('/motore.js'), c = document.createElement('canvas');
  let sc, fuochi, extra = {}, camini = [], nomi = new Map();
  if (quale === 'cripta' || quale === 'strada' || quale === 'bosco' || quale === 'pascoli' || quale === 'santuario' || quale === 'porta' || quale === 'paesino' || quale === 'citta' || quale === 'sogno') {
    const L = { cripta: async () => (await import('/cripta.js')).CRIPTA, strada: async () => (await import('/strada.js')).STRADA, bosco: async () => (await import('/bosco.js')).BOSCO, pascoli: async () => (await import('/pascoli.js')).PASCOLI, santuario: async () => (await import('/santuario.js')).SANTUARIO, porta: async () => (await import('/porta.js')).PORTA, paesino: async () => (await import('/paesino.js')).PAESINO, citta: async () => (await import('/metropoli.js')).METROPOLI, sogno: async () => (await import('/sogno.js')).SOGNO }, S = await creaScena(c, await L[quale]());
    sc = S.sc; fuochi = S.fuochi; camini = S.posto.camini ?? []; for (const k in S.posto.mat ?? {}) nomi.set(S.posto.mat[k], k); if (S.posto.chiuso) extra = { 'bozzolo-chiuso': S.posto.chiuso, 'bozzolo-aperto': S.posto.aperto };
  } else {
    const S = await (window.paeseE ??= (await import('/citta.js')).creaCitta(c)); S.ora(10); sc = S.sale[quale] ?? S.sc; fuochi = S.fuochi; camini = S.sale[quale] ? [] : S.camini; for (const k in S.mat) nomi.set(S.mat[k], k);
  }
  sc.updateMatrixWorld(true);
  const trame = [], materiali = [], nodi = [], pezzi = new Map(), piante = [], luci = [], fiamme = [], indice = new Map();
  const png = t => { const i = t.image; let q = i; if (!q.toDataURL) { q = document.createElement('canvas'); q.width = i.width; q.height = i.height; q.getContext('2d').drawImage(i, 0, 0); } return q.toDataURL('image/png').split(',')[1]; };
  const trama = (t, nome = '') => { if (!t) return -1; const k = t.image; if (!indice.has(k)) { indice.set(k, trame.length); trame.push({ nome, ripeti: t.wrapS === THREE.RepeatWrapping, png: png(t) }); } return indice.get(k); };
  const TIPO = m => m.isShaderMaterial ? 4 : m.transparent ? 3 : m.isMeshBasicMaterial ? 1 : m.alphaTest > 0 ? 2 : 0;
  const materiale = m => { let i = materiali.findIndex(x => x.m === m); if (i < 0) { i = materiali.length; const k = m.color ?? new THREE.Color(1, 1, 1), e = m.emissive ?? new THREE.Color(0, 0, 0); materiali.push({ m, nome: nomi.get(m) ?? '', tipo: TIPO(m), trama: trama(m.map), colore: [k.r, k.g, k.b, m.opacity ?? 1], luce: [e.r, e.g, e.b] }); } return i; };
  // i pezzi con un nome si muovono: diventano nodi a parte, con le misure relative al padre
  const vivo = o => { for (let p = o; p && p !== sc; p = p.parent) if (p.name) return p; return null; };
  const nodo = o => { if (!o) return -1; let i = nodi.findIndex(x => x.o === o); if (i < 0) { const su = nodo(vivo(o.parent)), P = su < 0 ? sc : nodi[su].o, M = new THREE.Matrix4().copy(P.matrixWorld).invert().multiply(o.matrixWorld), p = new THREE.Vector3(), q = new THREE.Quaternion(), s = new THREE.Vector3(); M.decompose(p, q, s); i = nodi.length; nodi.push({ o, nome: o.name, su, p: p.toArray(), q: q.toArray(), s: s.toArray() }); } return i; };
  const v = new THREE.Vector3(), n = new THREE.Vector3(), N3 = new THREE.Matrix3();
  const versa = (g, M, D) => { const pos = g.attributes.position, nor = g.attributes.normal, uv = g.attributes.uv, ix = g.index, tot = ix ? ix.count : pos.count; N3.getNormalMatrix(M); for (let k = 0; k < tot; k++) { const i = ix ? ix.getX(k) : k; v.fromBufferAttribute(pos, i).applyMatrix4(M); n.fromBufferAttribute(nor, i).applyMatrix3(N3).normalize(); D.p.push(v.x, v.y, v.z); D.n.push(n.x, n.y, n.z); D.u.push(uv ? uv.getX(i) : 0, uv ? uv.getY(i) : 0); } };
  const salta = new Set(fuochi.map(f => f.m));
  sc.traverse(o => {
    if (!o.isMesh || o.renderOrder === 2 || salta.has(o.material) || o.material.colorWrite === false || (o.material.fog === false && !o.material.isShaderMaterial) || o.geometry.type === 'RingGeometry') return;
    const padre = vivo(o), su = nodo(padre), dentro = new THREE.Matrix4().copy(padre ? padre.matrixWorld : sc.matrixWorld).invert().multiply(o.matrixWorld);
    if (o.isInstancedMesh) {
      const M = new THREE.Matrix4(), p = new THREE.Vector3(), q = new THREE.Quaternion(), s = new THREE.Vector3(), g = o.geometry;
      if (o.instanceColor) { g.computeBoundingBox(); const b = g.boundingBox, t = trama(o.material.map); for (let i = 0; i < o.count; i++) { o.getMatrixAt(i, M); M.decompose(p, q, s); piante.push([t, p.x, p.y, p.z, s.x, o.instanceColor.getX(i), g.attributes.uv.getX(0) > .5 ? 1 : 0, b.max.x - b.min.x, b.max.y, -b.min.y]); } return; }
      const k = `${su}|${materiale(o.material)}`, D = pezzi.get(k) ?? { nodo: su, materiale: materiale(o.material), getta: false, riceve: true, p: [], n: [], u: [] }; pezzi.set(k, D);
      for (let i = 0; i < o.count; i++) { o.getMatrixAt(i, M); versa(g, M, D); } return;
    }
    const m = materiale(o.material), k = `${su}|${m}|${o.castShadow}`, D = pezzi.get(k) ?? { nodo: su, materiale: m, getta: o.castShadow, riceve: o.receiveShadow, p: [], n: [], u: [] }; pezzi.set(k, D); versa(o.geometry, dentro, D);
  });
  const qua = o => { const P = vivo(o); return [nodo(P), ...new THREE.Vector3().setFromMatrixPosition(new THREE.Matrix4().copy(P ? P.matrixWorld : sc.matrixWorld).invert().multiply(o.matrixWorld)).toArray()]; };
  const sotto = o => { for (let p = o; p; p = p.parent) if (p === sc) return true; return false; }, mie = new Set();
  for (const f of fuochi) { if (!sotto(f.g)) continue; const [su, x, y, z] = qua(f.g); fiamme.push([su, x, y, z - .1, f.g.scale.x / (window.paeseE ? 2.4 : 2.2), f.sempre ?? 1]); if (f.l) { mie.add(f.l); luci.push([...qua(f.l), f.l.color.r, f.l.color.g, f.l.color.b, f.forza, f.l.distance, 1, f.sempre ?? 1]); } }
  sc.traverse(o => { if (o.isPointLight && !mie.has(o) && o.intensity > 0) luci.push([...qua(o), o.color.r, o.color.g, o.color.b, o.intensity, o.distance, 0, 1]); });
  for (const k in extra) trama(extra[k], k), trame[indice.get(extra[k].image)].nome = k;
  return { trame, materiali: materiali.map(({ m, ...x }) => x), nodi: nodi.map(({ o, ...x }) => x), pezzi: [...pezzi.values()], piante, luci, fiamme, camini };
}

/** Scrive come BinaryReader di C# si aspetta di leggere. */
class Penna {
  b = []; byte(x) { this.b.push(Buffer.from([x & 255])); } int(x) { const q = Buffer.alloc(4); q.writeInt32LE(x); this.b.push(q); } reali(l) { const f = Float32Array.from(l); this.b.push(Buffer.from(f.buffer)); }
  dati(x) { this.int(x.length); this.b.push(x); } testo(t) { this.dati(Buffer.from(t, 'utf8')); } lista(l, f) { this.int(l.length); l.forEach(f); }
}
function scrivi(d) {
  const w = new Penna(); w.int(1);
  w.lista(d.trame, t => { w.testo(t.nome); w.byte(t.ripeti ? 1 : 0); w.dati(Buffer.from(t.png, 'base64')); });
  w.lista(d.materiali, m => { w.testo(m.nome); w.byte(m.tipo); w.int(m.trama); w.reali(m.colore); w.reali(m.luce); });
  w.lista(d.nodi, n => { w.testo(n.nome); w.int(n.su); w.reali(n.p); w.reali(n.q); w.reali(n.s); });
  w.lista(d.pezzi, p => { w.int(p.nodo); w.int(p.materiale); w.byte((p.getta ? 1 : 0) | (p.riceve ? 2 : 0)); w.int(p.p.length / 3); w.reali(p.p); w.b.push(Buffer.from(Int8Array.from(p.n, x => Math.round(x * 127)).buffer)); w.reali(p.u); });
  w.lista(d.piante, p => { w.int(p[0]); w.reali(p.slice(1)); });
  w.lista(d.luci, l => { w.int(l[0]); w.reali(l.slice(1)); }); w.lista(d.fiamme, f => { w.int(f[0]); w.reali(f.slice(1)); }); w.lista(d.camini, c => w.reali(c));
  return zlib.gzipSync(Buffer.concat(w.b), { level: 9 });
}

server.listen(0, async () => {
  const b = await chromium.launch({ args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader'] }), p = await b.newPage();
  try {
    p.on('pageerror', e => console.log('pagina:', e.message)); await p.goto(`http://localhost:${server.address().port}/`); fs.mkdirSync(fuori, { recursive: true });
    for (const l of process.argv.length > 3 ? process.argv.slice(3) : ['cripta', 'strada', 'bosco', 'pascoli', 'santuario', 'porta', 'paesino', 'citta', 'sogno', 'gormash', 'locanda', 'fabbro', 'erborista', 'capo', 'mulino', 'ortolana']) {
      const d = await p.evaluate(leggi, l), x = scrivi(d); fs.writeFileSync(path.join(fuori, l + '.bytes'), x);
      console.log(l, Math.round(x.length / 1024) + ' KB', 'pezzi', d.pezzi.length, 'triangoli', d.pezzi.reduce((s, q) => s + q.p.length / 9, 0), 'piante', d.piante.length, 'luci', d.luci.length, 'fiamme', d.fiamme.length, 'nodi', d.nodi.map(n => n.nome).join(' '), 'materiali', d.materiali.map(m => m.nome + ':' + m.tipo).join(' '));
    }
    const ragno = await p.evaluate(async () => (await import('/dialoghi.js')).ombraDiRagno().toDataURL().split(',')[1]); fs.writeFileSync(path.join(fuori, 'tessitrice.bytes'), Buffer.from(ragno, 'base64'));
  } finally { await b.close(); server.close(); }
});
