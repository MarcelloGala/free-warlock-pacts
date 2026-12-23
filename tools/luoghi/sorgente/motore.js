// Il motore dei luoghi: camera, sprite in piedi, fili della Tessitrice, scintille, passaggi finali (sfocatura, bagliore, colore).
// È quello della prova di combattimento. Ogni luogo (cripta, strada, sogno) porta solo la sua forma e i suoi oggetti.
import * as THREE from './three.module.min.js';
import { T, tela, trama, ragnatela, alone } from './pixel.js';
export let X0, X1, Z0, Z1, FOSSA, PEDANA, TELA, LAMPADARIO, COLONNE, inFossa, altezza, LUOGO;
export function usaLuogo(l) { LUOGO = l; ({ X0, X1, Z0, Z1, FOSSA, PEDANA, TELA, LAMPADARIO, COLONNE, inFossa, altezza } = l); }

export async function creaScena(canvas, luogo) {
  usaLuogo(luogo);
  const R = new THREE.WebGLRenderer({ canvas, antialias: false, powerPreference: 'high-performance' });
  R.shadowMap.enabled = true; R.shadowMap.type = THREE.PCFSoftShadowMap; R.outputColorSpace = THREE.LinearSRGBColorSpace;
  const sc = new THREE.Scene(), cam = new THREE.PerspectiveCamera(30, 16 / 9, 1, 70);
  sc.background = new THREE.Color(luogo.sfondo); sc.fog = new THREE.FogExp2(...luogo.nebbia);
  const L = (map, o = {}) => new THREE.MeshLambertMaterial({ map, ...o });
  const gruppo = new THREE.Group(); sc.add(gruppo);
  const scatola = (m, x, y, z, w, h, d) => {
    const g = new THREE.BoxGeometry(w, h, d), p = g.attributes.position, n = g.attributes.normal, u = g.attributes.uv;
    for (let i = 0; i < p.count; i++) { const a = Math.abs(n.getX(i)) > .5 ? p.getZ(i) + z : p.getX(i) + x, b = Math.abs(n.getY(i)) > .5 ? p.getZ(i) + z : p.getY(i) + y; u.setXY(i, a / 2, b / 2); }
    const o = new THREE.Mesh(g, m); o.position.set(x, y, z); o.castShadow = o.receiveShadow = true; gruppo.add(o); return o;
  };
  const luceA = alone(), fiamme = [];
  const fiammaT = [0, 1, 2].map(f => trama(tela(12, 18, (x, y) => { const cx = 5.5 + Math.sin(y * .6 + f * 2) * (1 - y / 18) * 1.6, w = y < 3 ? 1 : y < 13 ? 1 + (y - 3) * .38 : 4.6 - (y - 13) * .6, d = Math.abs(x - cx); return d > w ? [0, 0, 0, 0] : d < w * .35 && y > 7 ? [255, 244, 210, 255] : d < w * .7 && y > 4 ? [255, 178, 86, 255] : [232, 88, 40, 255]; })));
  function fiamma(padre, x, y, z, s, forza, colore = 0xffa050) {
    const m = new THREE.MeshBasicMaterial({ map: fiammaT[0], alphaTest: .5, side: 2 }); m.color.setScalar(2.6); const o = new THREE.Mesh(new THREE.PlaneGeometry(.375 * s, .56 * s), m); o.position.set(x, y, z); padre.add(o);
    const g = new THREE.Sprite(new THREE.SpriteMaterial({ map: luceA, color: colore, blending: THREE.AdditiveBlending, depthWrite: false, transparent: true, opacity: .25 })); g.scale.setScalar(2.2 * s); g.position.set(x, y, z + .1); padre.add(g);
    let l = null; if (forza) { l = new THREE.PointLight(colore, forza, 9, 1.6); l.position.set(x, y + .1, z + .4); padre.add(l); } fiamme.push({ m, g, l, forza });
  }
  const matTela = new THREE.MeshLambertMaterial({ map: trama(ragnatela()), transparent: true, depthWrite: false, side: 2, emissive: 0x2a1c4a });
  const appendi = (x, y, z, s, ry = 0, rx = 0, rz = 0) => { const o = new THREE.Mesh(new THREE.PlaneGeometry(s, s), matTela); o.position.set(x, y, z); o.rotation.set(rx, ry, rz); sc.add(o); return o; };
  const posto = await luogo.costruisci({ sc, gruppo, L, scatola, fiamma, appendi, R }), lamp = posto.lamp ?? new THREE.Group(), catena = posto.catena ?? new THREE.Group();

  // disegni a terra: area di movimento, percorso, bersagli
  const PX = 24, dis = document.createElement('canvas'); dis.width = (X1 - X0) * PX; dis.height = (Z1 - Z0) * PX; const disG = dis.getContext('2d'), disT = new THREE.CanvasTexture(dis); disT.colorSpace = THREE.SRGBColorSpace;
  for (const [x0, x1, z0, z1, h] of [[X0, PEDANA.x1, Z0, PEDANA.z1, .8], [PEDANA.x1, PEDANA.x1 + .75, -3.7, -2.1, .4], [X0, X1, Z0, Z1, 0]]) { // il piano basso passa sotto pedana e gradini
    const g = new THREE.PlaneGeometry(x1 - x0, z1 - z0); g.rotateX(-Math.PI / 2); const u = g.attributes.uv, p = g.attributes.position; for (let i = 0; i < 4; i++) u.setXY(i, (p.getX(i) + (x0 + x1) / 2 - X0) / (X1 - X0), 1 - (p.getZ(i) + (z0 + z1) / 2 - Z0) / (Z1 - Z0));
    const o = new THREE.Mesh(g, new THREE.MeshBasicMaterial({ map: disT, transparent: true, depthWrite: false })); o.position.set((x0 + x1) / 2, h + .035, (z0 + z1) / 2); o.renderOrder = 2; sc.add(o); }
  const terra = { g: disG, px: PX, X: x => (x - X0) * PX, Z: z => (z - Z0) * PX, pulisci() { disG.clearRect(0, 0, dis.width, dis.height); disT.needsUpdate = true; }, fatto() { disT.needsUpdate = true; } };

  // sprite in piedi
  const cache = {}; let velocita = 1;
  function carica(file) { return cache[file] ??= new Promise((ok, no) => { const im = new Image(); im.onerror = () => no(new Error('Manca ' + file)); im.onload = () => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; const g = c.getContext('2d', { willReadFrequently: true }); g.drawImage(im, 0, 0); const w = +file.match(/_(\d+)x\d+/)[1], d = g.getImageData(0, 0, w, im.height).data; let piede = im.height, testa = 0; const pieni = y => { let n = 0; for (let x = 0; x < w; x++) if (d[(y * w + x) * 4 + 3] > 128) n++; return n > 2; }; while (piede > 1 && !pieni(piede - 1)) piede--; while (testa < im.height && !pieni(testa)) testa++; const t = trama(c); t.minFilter = THREE.LinearFilter; t.generateMipmaps = false; ok({ c, w, h: im.height, n: Math.round(im.width / w), piede: im.height - piede, testa, t }); }; im.src = 'sprites/' + file; }); }
  const vivi = new Set();
  async function attore(anim) { // anim = { nome: [file, guardaDestra] }
    const s = {}; for (const k in anim) s[k] = { ...(await carica(anim[k][0])), destra: anim[k][1] };
    const m = new THREE.MeshLambertMaterial({ alphaTest: .5, side: 2, emissive: 0xffffff, emissiveIntensity: .22 }), geo = new THREE.PlaneGeometry(1, 1); geo.translate(0, .5, 0); const n = geo.attributes.normal; for (let i = 0; i < 4; i++) n.setXYZ(i, 0, .72, .69);
    const o = new THREE.Mesh(geo, m), gira = new THREE.Group(); gira.add(o); sc.add(gira);
    const mo = new THREE.MeshLambertMaterial({ alphaTest: .5, side: 2, colorWrite: false, depthWrite: false }), om = new THREE.Mesh(geo, mo); om.castShadow = true; om.rotation.y = Math.atan2(-7, 6); gira.add(om);
    const a = { gira, m, s, dir: 1, nome: '', scatto: 0, t0: 0, fps: 6, ciclo: true, ferma: null, lampo: 0,
      metti(k, { fps = 6, ciclo = true } = {}) { if (a.nome === k && ciclo) return; a.nome = k; a.fps = fps; a.ciclo = ciclo; a.t0 = performance.now(); const q = s[k], t = q.t.clone(); t.needsUpdate = true; a.tex?.dispose(); a.tex = t; m.map = m.emissiveMap = mo.map = t; m.needsUpdate = mo.needsUpdate = true; for (const z of [o, om]) { z.scale.set(q.w / T, q.h / T, 1); z.position.y = -q.piede / T; } a.alto = (q.h - q.piede - q.testa) / T; },
      /* senza animazione propria il personaggio scatta in avanti */ una(k, fps = 14) { if (!s[k]) { a.scatto = 1; return new Promise(r => setTimeout(r, 560 / velocita)); } a.metti(k, { fps: fps * velocita, ciclo: false }); return new Promise(r => setTimeout(r, s[k].n / fps * 1000 / velocita)); },
      disegna(now) { const q = s[a.nome]; let f = Math.floor((now - a.t0) / 1000 * a.fps); f = a.ciclo ? f % q.n : Math.min(f, q.n - 1); const sp = (a.dir > 0) !== q.destra; a.tex.repeat.x = (sp ? -1 : 1) / q.n; a.tex.offset.x = (sp ? f + 1 : f) / q.n; a.lampo = Math.max(0, a.lampo - .06); a.scatto = Math.max(0, a.scatto - .035); const sl = Math.sin(a.scatto * Math.PI); o.position.x = om.position.x = a.dir * sl * .42; o.rotation.z = -a.dir * sl * .22; m.emissiveIntensity = .22 + a.lampo * 1.6; o.rotation.x = -vista.piega; },
      via() { sc.remove(gira); vivi.delete(a); } };
    vivi.add(a); return a;
  }
  // fili: tre segmentate per personaggio legato, dall'alto fino a testa e mani
  const SEG = 14, cil = new THREE.CylinderGeometry(1, 1, 1, 5), filoM = new THREE.MeshBasicMaterial({ transparent: true, opacity: .85, fog: false }); filoM.color.setRGB(1.5, .9, 2.6);
  const fili = new THREE.InstancedMesh(cil, filoM, SEG * 3 * 2); fili.frustumCulled = false; sc.add(fili); const legati = [];
  const M4 = new THREE.Matrix4(), qa = new THREE.Quaternion(), su = new THREE.Vector3(0, 1, 0), va = new THREE.Vector3(), vb = new THREE.Vector3(), vd = new THREE.Vector3(), vs = new THREE.Vector3();
  function aggiornaFili(t) { let k = 0; for (const e of legati) { e.tiro += ((e.teso ? 1 : 0) - e.tiro) * .12; const p = e.a.gira.position; for (let j = 0; j < 3; j++) { const fx = p.x + [-.33, 0, .33][j], fy = p.y + [.75, e.a.alto ?? 1.4, .75][j], tx = p.x * .7 + (j - 1) * .5, ty = 7.5, molle = (1 - e.tiro) * .8; const pt = (u, v) => v.set(fx + (tx - fx) * u + Math.sin(u * 3.14 * 1.5 + t * .9 + j * 2) * molle * u + Math.sin(t * 38 + j) * .012 * e.tiro, fy + (ty - fy) * u, p.z + .04 - u * .6); for (let i = 0; i < SEG; i++) { pt(i / SEG, va); pt((i + 1) / SEG, vb); vd.subVectors(vb, va); const l = vd.length(); qa.setFromUnitVectors(su, vd.divideScalar(l)); const r = e.visibile ? .007 + e.tiro * .009 : 0; vs.set(r, l, r); va.add(vb).multiplyScalar(.5); fili.setMatrixAt(k++, M4.compose(va, qa, vs)); } } } fili.count = k; fili.instanceMatrix.needsUpdate = true; }
  // scintille e proiettili
  const scie = []; function scintille(x, y, z, c, n = 14) { for (let i = 0; i < n; i++) { const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: luceA, color: c, blending: THREE.AdditiveBlending, transparent: true, depthWrite: false })); s.scale.setScalar(.16 + Math.random() * .2); s.position.set(x, y, z); s.v = [(Math.random() - .5) * 4, Math.random() * 3.5, (Math.random() - .5) * 3]; s.vita = 1; sc.add(s); scie.push(s); } }
  const colpoL = new THREE.PointLight(0xb070ff, 0, 7, 1.6), colpo = new THREE.Sprite(new THREE.SpriteMaterial({ map: luceA, blending: THREE.AdditiveBlending, transparent: true, depthWrite: false })); colpo.material.color.setRGB(2.2, 1, 3.2); colpo.scale.setScalar(.9); colpo.visible = false; sc.add(colpo, colpoL);

  // passaggi finali
  const O = { type: THREE.HalfFloatType, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter }; let rt, d1, b1, b2;
  const quad = new THREE.Mesh(new THREE.PlaneGeometry(2, 2)), qs = new THREE.Scene(), qc = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1); quad.frustumCulled = false; qs.add(quad);
  const mk = (u, f) => new THREE.ShaderMaterial({ uniforms: Object.fromEntries(Object.entries(u).map(([k, v]) => [k, { value: v }])), vertexShader: 'varying vec2 v;void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}', fragmentShader: 'varying vec2 v;' + f, depthTest: false, depthWrite: false });
  const mD = mk({ a: null, d: null, px: new THREE.Vector2(), foc: 16, amt: 1 }, `uniform sampler2D a,d;uniform vec2 px;uniform float foc,amt;float lin(vec2 p){float z=texture2D(d,p).x*2.-1.;return 140./(71.-z*69.);}
    float coc(float z){float q=z-foc;return clamp((abs(q)-4.2)*(q>0.?.14:.2),0.,1.)*amt;}void main(){float z0=lin(v),c0=coc(z0);vec4 s=vec4(texture2D(a,v).rgb,1.);for(int i=1;i<36;i++){float f=float(i),r=sqrt(f/36.);vec2 p=v+vec2(cos(f*2.39996),sin(f*2.39996))*r*8.*px;float z=lin(p),c=coc(z);if(z>z0+.6)c=min(c,c0);float w=smoothstep(r-.12,r+.02,c);s+=vec4(min(texture2D(a,p).rgb,vec3(6.)),1.)*w;}gl_FragColor=vec4(s.rgb/s.a,1.);}`);
  const mB = mk({ a: null }, `uniform sampler2D a;void main(){vec3 c=texture2D(a,v).rgb;float l=max(c.r,max(c.g,c.b));gl_FragColor=vec4(min(c*smoothstep(.75,1.4,l),vec3(4.)),1.);}`);
  const mG = mk({ a: null, dir: new THREE.Vector2() }, `uniform sampler2D a;uniform vec2 dir;void main(){vec3 s=vec3(0.);float w=0.;for(int i=-10;i<=10;i++){float f=float(i),k=exp(-f*f/40.);s+=texture2D(a,v+dir*f).rgb*k;w+=k;}gl_FragColor=vec4(s/w,1.);}`);
  const mF = mk({ a: null, b: null }, `uniform sampler2D a,b;vec3 aces(vec3 x){return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.);}void main(){vec3 k=texture2D(a,v).rgb+texture2D(b,v).rgb*.9;k=aces(k*1.25);float l=dot(k,vec3(.3,.59,.11));k*=mix(vec3(.92,.9,1.15),vec3(1.04,1.,.96),smoothstep(0.,.6,l));vec2 q=v-.5;k*=1.-smoothstep(.3,.9,length(q))*.7;gl_FragColor=vec4(pow(clamp(k,0.,1.),vec3(1./2.2)),1.);}`);
  const passa = (m, t) => { quad.material = m; R.setRenderTarget(t); R.render(qs, qc); };
  let W = 1, H = 1, scala = 1;
  function misura(w = innerWidth, h = innerHeight) { const k = Math.min(devicePixelRatio || 1, 1600 / w, 1.5) * scala; W = Math.round(w * k); H = Math.round(h * k); R.setSize(W, H, false); [rt, d1, b1, b2].forEach(x => x?.dispose()); rt = new THREE.WebGLRenderTarget(W, H, O); rt.depthTexture = new THREE.DepthTexture(W, H, THREE.UnsignedIntType); d1 = new THREE.WebGLRenderTarget(W, H, O); b1 = new THREE.WebGLRenderTarget(W >> 2, H >> 2, O); b2 = new THREE.WebGLRenderTarget(W >> 2, H >> 2, O); cam.aspect = w / h; }
  const VISTE = { bassa: { p: [0, 7.4, 16.4], g: [0, .3, .1], fov: 32, piega: 0, sf: 1 }, alta: { p: [0, 15, 10.8], g: [0, 0, .2], fov: 31, piega: .5, sf: .25 },
    // vicine: seguono vista.centro
    scena: { p: [0, 3.3, 9.2], g: [0, 1.25, -.5], fov: 30, piega: 0, sf: 1 }, cammino: { p: [0, 5.2, 13.4], g: [0, 1, -.4], fov: 31, piega: 0, sf: 1 }, occhi: { p: [.7, 2.3, 6.4], g: [0, 1.15, -.4], fov: 28, piega: 0, sf: 1 }, sopra: { p: [1.5, 8.5, 11], g: [0, 1.4, 0], fov: 30, piega: 0, sf: 1 } };
  const vista = { nome: 'bassa', p: new THREE.Vector3(0, 9, 21), g: new THREE.Vector3(0, 1, 0), piega: 0, fuoco: null, scossa: 0, centro: { x: 0, y: 0, z: 0 }, pan: 0, passo: .06 };
  const tmp = new THREE.Vector3(); let prima = 0;
  function disegna(now) {
    const t = now / 1000, V = VISTE[vista.nome], q = Math.max(1, 1.75 / cam.aspect), f = vista.fuoco;
    // sul telefono in verticale si vede meno stanza, quindi la camera segue di più chi agisce
    const arena = vista.nome === 'bassa' || vista.nome === 'alta', stretto = cam.aspect < 1, segue = stretto ? .8 : .12, c = vista.centro, dx = arena ? (f ? f.x * segue : 0) + vista.pan : c.x, k = 1 - Math.pow(1 - vista.passo, Math.min(6, (now - prima) / 16.7)); prima = now;
    tmp.set(...V.p); if (q > 1) tmp.multiplyScalar(Math.min(q, arena ? stretto ? 1.9 : 1.7 : 1.5)); tmp.x += dx; if (!arena) { tmp.y += c.y; tmp.z += c.z; } vista.p.lerp(tmp, k); tmp.set(...V.g); tmp.x += dx; if (!arena) { tmp.y += c.y; tmp.z += c.z; } vista.g.lerp(tmp, k); vista.piega += (V.piega - vista.piega) * .08; posto.anima?.(t);
    cam.position.copy(vista.p); if (vista.scossa > .01) { cam.position.x += (Math.random() - .5) * vista.scossa; cam.position.y += (Math.random() - .5) * vista.scossa; vista.scossa *= .86; } cam.fov = V.fov; cam.lookAt(vista.g); cam.updateProjectionMatrix(); cam.updateMatrixWorld();
    fiamme.forEach((x, i) => { const w = 1 + Math.sin(t * 13 + i * 2) * .08 + Math.sin(t * 7.3 + i) * .07; x.m.map = fiammaT[Math.floor(t * 9 + i) % 3]; x.g.material.opacity = .25 * w; if (x.l) x.l.intensity = x.forza * w; });
    for (const a of vivi) a.disegna(now); aggiornaFili(t);
    for (let i = scie.length; i--;) { const s = scie[i]; s.vita -= .035; s.v[1] -= .12; s.position.x += s.v[0] * .016; s.position.y += s.v[1] * .016; s.position.z += s.v[2] * .016; s.material.opacity = s.vita; if (s.vita <= 0) { sc.remove(s); s.material.dispose(); scie.splice(i, 1); } }
    R.setRenderTarget(rt); R.render(sc, cam);
    let u = mD.uniforms; u.a.value = rt.texture; u.d.value = rt.depthTexture; u.px.value.set(H / 1080 / W, 1 / 1080); u.foc.value = vista.p.distanceTo(vista.g); u.amt.value = V.sf; passa(mD, d1);
    mB.uniforms.a.value = d1.texture; passa(mB, b1); u = mG.uniforms; for (let i = 0; i < 2; i++) { u.a.value = b1.texture; u.dir.value.set((1 + i) / b1.width, 0); passa(mG, b2); u.a.value = b2.texture; u.dir.value.set(0, (1 + i) / b1.height); passa(mG, b1); }
    mF.uniforms.a.value = d1.texture; mF.uniforms.b.value = b1.texture; passa(mF, null);
  }
  const raggio = new THREE.Raycaster(), punto = new THREE.Vector2();
  // dal puntatore al punto sul pavimento (prova prima i piani più alti)
  function aTerra(nx, ny) { raggio.setFromCamera(punto.set(nx, ny), cam); const o = raggio.ray.origin, d = raggio.ray.direction; for (const h of [.8, .4, 0]) { const k = (h - o.y) / d.y, x = o.x + d.x * k, z = o.z + d.z * k; if (k > 0 && x > X0 && x < X1 && z > Z0 && z < Z1 && altezza(x, z) === h) return { x, z }; } return null; }
  const pro = new THREE.Vector3(); const aSchermo = (x, y, z) => { pro.set(x, y, z).project(cam); return [(pro.x + 1) / 2, (1 - pro.y) / 2]; };
  return { sc, misura, disegna, attore, carica, legati, terra, vista, aTerra, aSchermo, scintille, colpo, colpoL, lamp, catena, posto, stato: () => R.info.render,
    velocita(v) { velocita = v; }, salta() { const p = vista.passo; vista.passo = 1; prima = -1e6; disegna(performance.now()); vista.passo = p; },
    qualita(k) { scala = Math.max(.5, scala * k); misura(); }, spegni() { [rt, d1, b1, b2].forEach(x => x?.dispose()); R.dispose(); R.forceContextLoss(); } };
}

