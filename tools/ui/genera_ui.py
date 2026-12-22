"""Genera la UI in pixel art con PixelLab partendo dalle tavole dell'Editor della UI.

Legge ui_tavole.json (salvato dall'editor) e per ogni tavola:
  1. POST /create-ui-asset con le forme disegnate a mano (pieces), stile, colori;
  2. divide la tavola nei singoli pezzi (split) usando i riquadri dei pezzi;
  3. se la tavola ha stati (hover, pressed...), li fa dal codice partendo dal pezzo normale
     (con --stati-pixellab li disegna PixelLab, ma vengono meno fedeli e costano 25 generazioni);
  4. scarica lo ZIP e copia i PNG in Assets/_Project/Resources/UI/Pixel/<tavola>/
     con un indice.json (pezzo -> file, stati, 9-slice, testo di esempio).

Uso:
  python tools/ui/genera_ui.py --stima                 quante generazioni costa
  python tools/ui/genera_ui.py --solo pulsanti         una tavola sola
  python tools/ui/genera_ui.py                         tutte (salta quelle già fatte)
  python tools/ui/genera_ui.py --rifai pulsanti        rigenera anche se già fatta
Il token PixelLab arriva dal proxy (segreto di rete) o da PIXELLAB_TOKEN.
"""
import argparse, io, json, os, sys, time, zipfile, urllib.request, urllib.error
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

API = "https://api.pixellab.ai/v2"
QUI = os.path.dirname(os.path.abspath(__file__))
RADICE = os.path.abspath(os.path.join(QUI, "..", ".."))
USCITA = os.path.join(RADICE, "Assets", "_Project", "Resources", "UI", "Pixel")
STATO = os.path.join(QUI, "stato_ui.json")

DESCR_STATI = {
    "hover": "mouse over: slightly brighter, a soft violet glow on the rim",
    "pressed": "pushed in: darker face, shifted 1 px down, rim shadow on top",
    "disabled": "disabled: desaturated grey, dim, no glow",
    "selected": "selected: lit tarnished-gold rim, faint inner glow",
}

def token():
    return os.environ.get("PIXELLAB_TOKEN") or "segreto-del-proxy"

def chiama(metodo, percorso, corpo=None, tentativi=5):
    dati = json.dumps(corpo).encode() if corpo is not None else None
    for t in range(tentativi):
        req = urllib.request.Request(API + percorso, data=dati, method=metodo, headers={
            "Authorization": "Bearer " + token(), "Content-Type": "application/json", "User-Agent": "fwp-ui-tool"})
        try:
            with urllib.request.urlopen(req, timeout=120) as r:
                return json.loads(r.read() or b"{}")
        except urllib.error.HTTPError as e:
            testo = e.read().decode(errors="replace")[:600]
            if e.code == 429 or e.code >= 500:
                time.sleep(10 * (t + 1)); continue
            raise RuntimeError(f"{metodo} {percorso}: HTTP {e.code} {testo}")
        except urllib.error.URLError:
            time.sleep(10 * (t + 1))
    raise RuntimeError(f"{metodo} {percorso}: troppi tentativi")

def scarica_api(percorso):
    req = urllib.request.Request(API + percorso, headers={"Authorization": "Bearer " + token(), "User-Agent": "fwp-ui-tool"})
    with urllib.request.urlopen(req, timeout=180) as r:
        return r.read()

def aspetta_job(job_id, limite=900):
    inizio = time.time()
    while time.time() - inizio < limite:
        j = chiama("GET", f"/background-jobs/{job_id}")
        if j.get("status") == "completed": return j
        if j.get("status") == "failed": raise RuntimeError(f"job {job_id} fallito: {json.dumps(j.get('last_response'))[:400]}")
        time.sleep(8)
    raise RuntimeError(f"job {job_id}: tempo scaduto")

def aspetta_asset(asset_id, limite=900):
    inizio = time.time()
    while time.time() - inizio < limite:
        a = chiama("GET", f"/ui-assets/{asset_id}?include_preview=false")
        s = a.get("status")
        if s == "completed": return a
        if s == "failed": raise RuntimeError(f"tavola {asset_id} fallita: {json.dumps(a)[:400]}")
        time.sleep(10)
    raise RuntimeError(f"tavola {asset_id}: tempo scaduto")

# ---------- tavole ----------
def vista(t):
    w, h = t["size"]["w"], t["size"]["h"]
    return (512, round(512 * h / w)) if w >= h else (round(512 * w / h), 512)

def stati_di(t):
    altri = [s.strip() for s in (t.get("altriStati") or "").split(",") if s.strip()]
    return list(dict.fromkeys(t.get("stati", []) + altri))

def costo_lato(w, h):
    """Generazioni per una tela: 10 / 15 / 25 a seconda della grandezza (rapporto 16:9, 4:3 e 3:2 più generosi)."""
    lungo, corto = max(w, h), min(w, h)
    r = lungo / corto
    soglie = [(16/9, (344, 458)), (4/3, (300, 400)), (3/2, (316, 421)), (21/9, (396, 528))]
    for rap, (a, b) in soglie:
        if abs(r - rap) < 0.02:
            return 10 if lungo <= a else 15 if lungo <= b else 25
    return 10 if lungo <= 256 else 15 if lungo <= 341 else 25

def costo_stati(t):
    """Una generazione disegna tutti i pezzi in tutti gli stati su una griglia etichettata."""
    st = stati_di(t)
    if not st: return 0
    k = t["size"]["w"] / vista(t)[0]
    area = 0
    for p in t["pezzi"]:
        w, h = (p["w"], p["h"]) if p["kind"] == "rounded_rect" else (2 * p["r"], 2 * p["r"])
        area += (w * k + 18) * (h * k + 18 + 24) * len(st)
    lato = area ** 0.5
    return 10 if lato <= 256 else 15 if lato <= 341 else 25

def richiesta(stile, t):
    pezzi = []
    for p in t["pezzi"]:
        o = {"id": p["id"], "kind": p["kind"], "label": p.get("label") or "", "x": p["x"], "y": p["y"]}
        if p["kind"] == "rounded_rect":
            o.update(w=p["w"], h=p["h"], radius=p.get("radius") or 0)
        else:
            o["r"] = p["r"]
            if p["kind"] == "polygon":
                o.update(sides=p["sides"], phase=p.get("phase") or 0)
        pezzi.append(o)
    r = {"description": ". ".join(x for x in [stile, t.get("descrizione")] if x)[:2000],
         "image_size": {"width": t["size"]["w"], "height": t["size"]["h"]},
         "pieces": pezzi, "no_background": True, "name": "fwp-" + t["id"]}
    if t.get("palette"): r["color_palette"] = t["palette"][:200]
    if t.get("colori"): r["target_palette"] = {"colors": t["colori"], "name": "Free Warlock Pacts"}
    if t.get("stileImg"): r["style_image"] = {"base64": t["stileImg"]}
    return r

def riquadri(t, margine=3):
    """Riquadri dei pezzi in pixel della tavola generata, per tagliarla con i nostri nomi."""
    W, H = vista(t)
    k = t["size"]["w"] / W
    out = []
    for p in t["pezzi"]:
        if p["kind"] == "rounded_rect": x, y, w, h = p["x"], p["y"], p["w"], p["h"]
        else: x, y, w, h = p["x"] - p["r"], p["y"] - p["r"], 2 * p["r"], 2 * p["r"]
        x0 = max(0, int(x * k) - margine); y0 = max(0, int(y * k) - margine)
        x1 = min(t["size"]["w"], int((x + w) * k + 0.999) + margine); y1 = min(t["size"]["h"], int((y + h) * k + 0.999) + margine)
        out.append({"label": p["id"], "x": x0, "y": y0, "width": max(1, x1 - x0), "height": max(1, y1 - y0)})
    return out

def abbina(t, comps):
    """PixelLab non rispetta sempre le posizioni: abbina ogni zona disegnata al pezzo più vicino
    (centro e grandezza, cerchi con zone quasi quadrate). Le zone senza pezzo diventano extra-N."""
    W, H = vista(t)
    k = t["size"]["w"] / W
    pezzi = []
    for p in t["pezzi"]:
        if p["kind"] == "rounded_rect": x, y, w, h = p["x"], p["y"], p["w"], p["h"]
        else: x, y, w, h = p["x"] - p["r"], p["y"] - p["r"], 2 * p["r"], 2 * p["r"]
        pezzi.append((p, x * k, y * k, w * k, h * k))
    coppie = []
    for i, c in enumerate(comps):
        cx, cy = c["x"] + c["width"] / 2, c["y"] + c["height"] / 2
        for j, (p, x, y, w, h) in enumerate(pezzi):
            tondo_p = p["kind"] != "rounded_rect"
            tondo_c = 0.8 < c["width"] / c["height"] < 1.25
            if tondo_p != tondo_c and tondo_p: continue
            d = ((cx - x - w / 2) ** 2 + (cy - y - h / 2) ** 2) ** 0.5
            d += abs(c["width"] - w) * 0.5 + abs(c["height"] - h) * 0.5
            coppie.append((d, i, j))
    coppie.sort()
    preso_c, preso_p, nomi = set(), set(), {}
    for d, i, j in coppie:
        if i in preso_c or j in preso_p: continue
        preso_c.add(i); preso_p.add(j); nomi[i] = pezzi[j][0]["id"]
    out, extra = [], 0
    for i, c in enumerate(comps):
        if i not in nomi: extra += 1
        m = 2
        out.append({"label": nomi.get(i) or f"extra-{extra}", "x": max(0, c["x"] - m), "y": max(0, c["y"] - m),
                    "width": min(t["size"]["w"] - max(0, c["x"] - m), c["width"] + 2 * m),
                    "height": min(t["size"]["h"] - max(0, c["y"] - m), c["height"] + 2 * m)})
    mancano = [pezzi[j][0]["id"] for j in range(len(pezzi)) if j not in preso_p]
    return out, mancano

def scarica_url(url):
    req = urllib.request.Request(url, headers={"User-Agent": "fwp-ui-tool"})
    with urllib.request.urlopen(req, timeout=120) as r:
        return r.read()

def tavola_png(asset):
    """L'immagine intera della tavola: dallo ZIP (gli URL backblaze sono bloccati dal proxy)."""
    z = zipfile.ZipFile(io.BytesIO(scarica_api(f"/ui-assets/{asset['id']}/zip")))
    nomi = [n for n in z.namelist() if n.lower().endswith(".png") and "/elements/" not in n]
    return z.read(nomi[0])

# ---------- stato ----------
def leggi_stato():
    try:
        with open(STATO) as f: return json.load(f)
    except Exception: return {}

def scrivi_stato(s):
    with open(STATO, "w") as f: json.dump(s, f, indent=1)

def elementi(asset):
    return asset.get("elements") or []

def genera_tavola(stile, t, stato, font, stati_pixellab=False):
    tid = t["id"]
    s = stato.setdefault(tid, {})
    if not s.get("template"):
        print(f"[{tid}] creo la tavola ({costo_lato(t['size']['w'], t['size']['h'])} generazioni)...", flush=True)
        r = chiama("POST", "/create-ui-asset", richiesta(stile, t))
        s["template"] = r.get("ui_asset_id") or r.get("id")
        scrivi_stato(stato)
    a = aspetta_asset(s["template"])
    if not elementi(a):
        import tempfile
        from componenti import componenti
        with tempfile.NamedTemporaryFile(suffix=".png", delete=False) as f:
            f.write(tavola_png(a)); png = f.name
        boxes, mancano = abbina(t, componenti(png))
        print(f"[{tid}] la divido in {len(boxes)} pezzi" + (f" (non disegnati: {', '.join(mancano)})" if mancano else "") + "...", flush=True)
        s["mancano"] = mancano
        chiama("POST", f"/ui-assets/{s['template']}/split", {"boxes": boxes})
        a = chiama("GET", f"/ui-assets/{s['template']}?include_preview=false")
    stati = stati_di(t)
    if stati and stati_pixellab and not s.get("stati_fatti"):
        if not s.get("job_stati"):
            ids = [e["id"] for e in elementi(a) if not e.get("name", "").startswith("extra-")]
            print(f"[{tid}] genero gli stati {', '.join(stati)} per {len(ids)} pezzi ({costo_stati(t)} generazioni circa)...", flush=True)
            r = chiama("POST", "/ui-assets/states", {
                "element_ids": ids,
                "states": [{"name": n, "description": DESCR_STATI.get(n, n)} for n in stati],
                })
            s["job_stati"] = r.get("background_job_id") or r.get("job_id")
            scrivi_stato(stato)
        aspetta_job(s["job_stati"])
        s["stati_fatti"] = True
        scrivi_stato(stato)
    print(f"[{tid}] scarico lo ZIP...", flush=True)
    dati = scarica_api(f"/ui-assets/{s['template']}/zip")
    salva(t, dati, font, [] if stati_pixellab else stati)
    s["fatto"] = True
    scrivi_stato(stato)

def salva(t, dati, font, stati_codice=()):
    cartella = os.path.join(USCITA, t["id"])
    os.makedirs(cartella, exist_ok=True)
    z = zipfile.ZipFile(io.BytesIO(dati))
    meta = {}
    if "metadata.json" in z.namelist():
        meta = json.loads(z.read("metadata.json"))
    file_meta = {}
    for m in meta.get("ui_assets", []):
        if m.get("file"): file_meta[m["file"]] = m
    pezzi = {p["id"]: p for p in t["pezzi"]}
    indice = {"tavola": t["id"], "nome": t.get("nome"), "font": font, "pezzi": {}}
    for nome in z.namelist():
        if not nome.lower().endswith(".png"): continue
        parti = nome.split("/")
        m = file_meta.get(nome, {})
        if "elements" not in parti:
            dest = "tavola.png"
            open(os.path.join(cartella, dest), "wb").write(z.read(nome)); continue
        dopo = parti[parti.index("elements") + 1:]
        elem = os.path.splitext(dopo[0])[0]
        stato = "normale" if len(dopo) == 1 or os.path.splitext(dopo[-1])[0] == elem else os.path.splitext(dopo[-1])[0]
        dest = f"{elem}.png" if stato == "normale" else f"{elem}__{stato}.png"
        open(os.path.join(cartella, dest), "wb").write(z.read(nome))
        voce = indice["pezzi"].setdefault(elem, {"stati": {}})
        voce["stati"][stato] = dest
        if m.get("nine_slice") and stato == "normale": voce["nine_slice"] = m["nine_slice"]
        p = pezzi.get(elem)
        if p:
            voce["ruolo"] = p.get("ruolo", "")
            if p.get("testo"): voce["testo"] = p["testo"]
    if stati_codice:
        from PIL import Image
        from stati_codice import stato as fai_stato
        for elem, voce in indice["pezzi"].items():
            if elem.startswith("extra-") or "normale" not in voce["stati"]: continue
            base = Image.open(os.path.join(cartella, voce["stati"]["normale"]))
            for n in stati_codice:
                dest = f"{elem}__{n}.png"
                fai_stato(base, n).save(os.path.join(cartella, dest))
                voce["stati"][n] = dest
    with open(os.path.join(cartella, "indice.json"), "w") as f:
        json.dump(indice, f, indent=1, ensure_ascii=False)
    print(f"[{t['id']}] salvati {sum(len(v['stati']) for v in indice['pezzi'].values())} PNG in {os.path.relpath(cartella, RADICE)}", flush=True)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--tavole", default=os.path.join(QUI, "ui_tavole.json"))
    ap.add_argument("--solo", default="", help="id delle tavole separati da virgola")
    ap.add_argument("--rifai", default="", help="id da rigenerare anche se già fatti")
    ap.add_argument("--stima", action="store_true")
    ap.add_argument("--stati-pixellab", action="store_true", help="stati disegnati da PixelLab invece che dal codice (25 generazioni in più a tavola)")
    a = ap.parse_args()
    with open(a.tavole) as f: dati = json.load(f)
    tavole = dati["tavole"]
    if a.solo: tavole = [t for t in tavole if t["id"] in a.solo.split(",")]
    if a.stima:
        tot = 0
        for t in tavole:
            c1, c2 = costo_lato(t["size"]["w"], t["size"]["h"]), costo_stati(t) if a.stati_pixellab else 0
            tot += c1 + c2
            print(f"{t['id']:15} tavola {c1:3}  stati {c2:3}  ({', '.join(stati_di(t)) or 'nessuno'})")
        print(f"{'totale':15} {tot} generazioni circa")
        return
    stato = leggi_stato()
    for tid in [x for x in a.rifai.split(",") if x]: stato.pop(tid, None)
    for t in tavole:
        if stato.get(t["id"], {}).get("fatto"):
            print(f"[{t['id']}] già fatta, salto"); continue
        try:
            genera_tavola(dati.get("stile", ""), t, stato, dati.get("font"), a.stati_pixellab)
        except Exception as e:
            print(f"[{t['id']}] ERRORE: {e}", file=sys.stderr)

if __name__ == "__main__":
    main()
