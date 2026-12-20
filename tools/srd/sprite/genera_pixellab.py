"""Genera gli sprite dei mostri SRD con l'API di PixelLab e li mette in Resources/Sprites.

Per ogni mostro (ordine di prompt_mostri.csv, prima i più frequenti):
  1. crea il personaggio di lato (create-character-v3, view "side");
  2. anima solo la direzione est (mode pixminimax): idle, attack, hit, death;
  3. scarica i frame, li mette in fila in una striscia PNG e aggiorna sprites_index.json.
Riprende da dove si era fermato (stato in .stato_pixellab.json).

Token: variabile PIXELLAB_TOKEN, oppure il segreto di rete dell'ambiente cloud (header già aggiunto dal proxy).
Uso (dalla radice del repo):
  python3 -I tools/srd/sprite/genera_pixellab.py --stima            # quante generazioni servono, non spende nulla
  python3 -I tools/srd/sprite/genera_pixellab.py --primi 10         # i 10 mostri più frequenti
  python3 -I tools/srd/sprite/genera_pixellab.py --ids goblin,troll
"""
import argparse, csv, io, json, math, os, sys, time, urllib.request, urllib.error

QUI = os.path.dirname(os.path.abspath(__file__))
RADICE = os.path.abspath(os.path.join(QUI, "..", "..", ".."))
SPRITES = os.path.join(RADICE, "Assets", "_Project", "Resources", "Sprites")
INDICE = os.path.join(SPRITES, "sprites_index.json")
STATO = os.path.join(QUI, ".stato_pixellab.json")
API = "https://api.pixellab.ai/v2"

ANIMAZIONI = [
    # nome, frame, fps, loop, azione ({a} = arma principale)
    ("idle", 4, 5, True, "idle breathing, standing in place, slight movement"),
    ("attack", 8, 10, False, "attacks forward to the right with its {a}, strong strike then returns to stance"),
    ("hit", 4, 10, False, "gets hit, flinches and recoils backwards, then recovers"),
    ("death", 8, 8, False, "is mortally wounded, staggers and collapses to the ground, lying still"),
]

def token():
    return os.environ.get("PIXELLAB_TOKEN") or "segreto-del-proxy"

def chiama(metodo, percorso, corpo=None, tentativi=5):
    dati = json.dumps(corpo).encode() if corpo is not None else None
    for t in range(tentativi):
        req = urllib.request.Request(API + percorso, data=dati, method=metodo, headers={
            "Authorization": "Bearer " + token(), "Content-Type": "application/json", "User-Agent": "fwp-sprite-tool"})
        try:
            with urllib.request.urlopen(req, timeout=120) as r:
                return json.loads(r.read() or b"{}")
        except urllib.error.HTTPError as e:
            testo = e.read().decode(errors="replace")[:400]
            if e.code == 429 or e.code >= 500:
                time.sleep(10 * (t + 1)); continue
            raise RuntimeError(f"{metodo} {percorso}: HTTP {e.code} {testo}")
        except urllib.error.URLError:
            time.sleep(10 * (t + 1))
    raise RuntimeError(f"{metodo} {percorso}: troppi tentativi")

def scarica(url):
    req = urllib.request.Request(url, headers={"User-Agent": "fwp-sprite-tool"})
    with urllib.request.urlopen(req, timeout=120) as r:
        return r.read()

def aspetta(job_id, limite=900):
    inizio = time.time()
    while time.time() - inizio < limite:
        j = chiama("GET", f"/background-jobs/{job_id}")
        if j.get("status") == "completed": return j
        if j.get("status") == "failed": raise RuntimeError(f"job {job_id} fallito: {json.dumps(j.get('last_response'))[:300]}")
        time.sleep(8)
    raise RuntimeError(f"job {job_id}: tempo scaduto")

def stima(righe):
    tot = 0
    for r in righe:
        s = int(r["riquadro"])
        crea = 1 + math.ceil(s * s * 8 / 65536)
        # pixminimax: 64x64 a 8 frame = 1 generazione; scala con area e frame (stima prudente)
        anim = sum(max(1, math.ceil((s * s) / (64 * 64) * f / 8)) for _, f, *_ in ANIMAZIONI)
        tot += crea + anim
    return tot

def striscia(frames_png):
    from PIL import Image
    imgs = [Image.open(io.BytesIO(b)).convert("RGBA") for b in frames_png]
    w = max(i.width for i in imgs); h = max(i.height for i in imgs)
    out = Image.new("RGBA", (w * len(imgs), h), (0, 0, 0, 0))
    for k, im in enumerate(imgs):  # centrati in orizzontale, appoggiati in basso
        out.paste(im, (k * w + (w - im.width) // 2, h - im.height))
    return out, w, h

def salva(id_, anim, frames_png, fps, loop, indice):
    img, w, h = striscia(frames_png)
    rel = f"Nemici/Srd/{id_}/srd-{id_}_{anim}_{w}x{h}.png"
    os.makedirs(os.path.dirname(os.path.join(SPRITES, rel)), exist_ok=True)
    img.save(os.path.join(SPRITES, rel))
    indice[:] = [e for e in indice if not e["file"].startswith(f"Nemici/Srd/{id_}/srd-{id_}_{anim}_")]
    indice.append({"file": rel, "anim": anim, "frames": len(frames_png), "w": w, "h": h, "fps": fps, "loop": loop})

def genera(r, stato, indice):
    id_ = r["id"]; s = int(r["riquadro"])
    st = stato.setdefault(id_, {})
    if "character_id" not in st:
        risp = chiama("POST", "/create-character-v3", {
            "description": r["prompt"], "name": "fwp-" + id_, "image_size": {"width": s, "height": s},
            "view": "side", "template_id": r["corpo"], "no_background": True,
            "outline": "single color black outline", "detail": "medium detail"})
        st["character_id"] = risp["character_id"]; scrivi_stato(stato)
        aspetta(risp["background_job_id"])
    cid = st["character_id"]
    for nome, nf, fps, loop, azione in ANIMAZIONI:
        if st.get(nome) == "fatto": continue
        risp = chiama("POST", "/characters/animations", {
            "character_id": cid, "mode": "pixminimax", "animation_name": nome,
            "action_description": azione.format(a=r["attacco"]), "frame_count": nf,
            "directions": ["east"], "keep_first_frame": False})
        for j in risp.get("background_job_ids", []): aspetta(j)
        st[nome] = "generato"; scrivi_stato(stato)
    info = chiama("GET", f"/characters/{cid}")
    for nome, nf, fps, loop, _ in ANIMAZIONI:
        gruppo = next((g for g in info.get("animations", []) if (g.get("display_name") or g.get("animation_type")) == nome), None)
        if not gruppo: raise RuntimeError(f"{id_}: animazione {nome} non trovata")
        est = next(d for d in gruppo["directions"] if d["direction"] == "east")
        salva(id_, nome, [scarica(u) for u in est["frames"]], fps, loop, indice)
        st[nome] = "fatto"
    st["fatto"] = True; scrivi_stato(stato)
    scrivi_indice(indice)

def scrivi_stato(stato):
    json.dump(stato, open(STATO, "w"), indent=1)

def scrivi_indice(indice):
    json.dump(indice, open(INDICE, "w"), indent=1, ensure_ascii=False)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--stima", action="store_true")
    ap.add_argument("--primi", type=int, default=0)
    ap.add_argument("--ids", default="")
    a = ap.parse_args()
    righe = list(csv.DictReader(open(os.path.join(QUI, "prompt_mostri.csv"), encoding="utf-8")))
    if a.ids: righe = [r for r in righe if r["id"] in a.ids.split(",")]
    elif a.primi: righe = righe[:a.primi]
    print(f"{len(righe)} mostri, circa {stima(righe)} generazioni (stima)")
    if a.stima: return
    print("credito:", chiama("GET", "/balance"))
    stato = json.load(open(STATO)) if os.path.exists(STATO) else {}
    indice = json.load(open(INDICE))
    for r in righe:
        if stato.get(r["id"], {}).get("fatto"): continue
        print("->", r["ordine"], r["id"], flush=True)
        try:
            genera(r, stato, indice)
        except Exception as e:
            print("   ERRORE", e, flush=True)
    print("credito:", chiama("GET", "/balance"))

if __name__ == "__main__":
    main()
