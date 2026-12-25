"""Genera gli sprite dei mostri SRD con l'API di PixelLab e li mette in Resources/Sprites.

Per ogni mostro (ordine di prompt_mostri.csv, prima i più frequenti):
  1. crea il personaggio di lato (create-character-v3, view "side");
  2. anima solo la direzione est (mode pixminimax): idle, attack, hit, death;
  3. scarica i frame, li mette in fila in una striscia PNG e aggiorna sprites_index.json.
Riprende da dove si era fermato (stato in .stato_pixellab.json).

Token: variabile PIXELLAB_TOKEN, oppure il segreto di rete dell'ambiente cloud (header già aggiunto dal proxy).
Uso (dalla radice del repo; --tabella mostri|personaggi|manufatti|fase1, default mostri):
  python3 -I tools/srd/sprite/genera_pixellab.py --stima            # quante generazioni servono, non spende nulla
  python3 -I tools/srd/sprite/genera_pixellab.py --primi 10         # i 10 mostri più frequenti
  python3 -I tools/srd/sprite/genera_pixellab.py --ids goblin,troll
"""
import argparse, csv, io, json, math, os, sys, threading, time, urllib.request, urllib.error
from concurrent.futures import ThreadPoolExecutor

BLOCCO = threading.RLock()

QUI = os.path.dirname(os.path.abspath(__file__))
RADICE = os.path.abspath(os.path.join(QUI, "..", "..", ".."))
SPRITES = os.path.join(RADICE, "Assets", "_Project", "Resources", "Sprites")
INDICE = os.path.join(SPRITES, "sprites_index.json")
STATO = os.path.join(QUI, ".stato_pixellab.json")
API = "https://api.pixellab.ai/v2"

# nome, frame, fps, loop, azione ({a} = arma principale)
IDLE = ("idle", 4, 5, True, "idle breathing, standing in place, slight movement")
# La camminata dei personaggi è di lato (est): sulla mappa e nelle scene si specchia quando vanno a sinistra.
WALK = ("walk", 8, 8, True, "walking to the right, steady pace, arms swinging", "east")
ATTACK = ("attack", 8, 10, False, "attacks forward to the right with its {a}, strong strike then returns to stance")
CAST = ("cast", 8, 10, False, "casts a spell forward to the right, raising a hand with glowing magic, then lowers it")
HIT = ("hit", 4, 10, False, "gets hit, flinches and recoils backwards, then recovers")
DEATH = ("death", 8, 8, False, "is mortally wounded, staggers and collapses to the ground, lying still")
SIT = ("sit", 4, 4, True, "sitting on a bench at an inn, relaxed, small idle movement")

# Pose di battaglia girate di tre quarti verso destra (sud-est): in battaglia guardano i nemici, specchiate per chi sta a destra.
# Si salvano come "<anim>-lato" (SpriteLibrary le usa in battaglia; le frontali restano per il resto).
LATO = "south-east"
def girata(a):
    return (a[0], a[1], a[2], a[3], a[4].replace("forward to the right", "forward"), LATO)
ANIMAZIONI = [girata(IDLE), girata(ATTACK), girata(HIT), girata(DEATH)]  # mostri: solo girate (scelta dell'utente, 2026-12-22)
ANIM_GRUPPO = {
    # Nemici della Fase 1: le pose girate più la camminata, che negli scontri si vede.
    "nemico": ANIMAZIONI + [("walk", 8, 9, True, "walking to the right at a steady pace, ready to fight", "east")],
    # Le creature che la patrona manda in giro: si vedono solo sulla mappa.
    "evocazione": [girata(IDLE), ("walk", 8, 9, True, "scurrying to the right on its eight legs, steady quick pace", "east")],
    "avventuriero": [IDLE, WALK, ATTACK, CAST, HIT, DEATH, SIT],
    "warlock": [IDLE, WALK, ATTACK, CAST, HIT, DEATH, SIT],
    "popolano": [IDLE, WALK, HIT, DEATH, SIT],
    "notabile": [IDLE, WALK, SIT],
    "sovrano": [IDLE, WALK],
    # Lord: idle lungo e lento, sempre attivo nel pannello in basso a destra.
    "lord": [("idle", 16, 6, True, "slow ominous idle loop: breathing, eyes glowing and dimming, small movements of the body and aura, returns to the first pose")],
}

def direzione(r, a=None):
    # Tutti frontali, come gli sprite disegnati a mano già nella scena (scelta dell'utente); la camminata di lato.
    return a[5] if a is not None and len(a) > 5 else "south"

TABELLE = {"mostri": "prompt_mostri.csv", "personaggi": "prompt_personaggi.csv", "manufatti": "prompt_manufatti.csv", "fase1": "prompt_fase1.csv"}

def nome_file(a, d):
    return a[0] + ("-lato" if d == LATO else "")

def anims(r):
    """Le animazioni di una voce; le colonne "colpo" e "caduta" cambiano l'azione di attack e death."""
    sue = {"attack": r.get("colpo"), "death": r.get("caduta")}
    lista = [a[:4] + (sue.get(a[0]) or a[4],) + a[5:] for a in ANIM_GRUPPO.get(r.get("gruppo", ""), ANIMAZIONI)]
    # "passo": la direzione della camminata, per chi di lato viene disegnato di spalle.
    return [a[:5] + (r["passo"],) if a[0] == "walk" and r.get("passo") else a for a in lista]

def cartella(r):
    g = r.get("gruppo", "")
    if g == "manufatto": return "Manufatti"
    if g == "nemico": return "Nemici/Fase1"
    if g == "evocazione": return "Evocazioni"
    return "Personaggi" if g else "Nemici/Srd"

def chiave(r):
    if r.get("gruppo") in ("nemico", "evocazione"): return "f1-" + r["id"]
    return r["id"] if r.get("gruppo") else "srd-" + r["id"]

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

def scarica_api(percorso):
    req = urllib.request.Request(API + percorso, headers={"Authorization": "Bearer " + token(), "User-Agent": "fwp-sprite-tool"})
    with urllib.request.urlopen(req, timeout=180) as r:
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
        if r.get("gruppo") == "manufatto":
            tot += 1; continue
        anim = sum(max(1, math.ceil((s * s) / (64 * 64) * f / 8)) for _, f, *_ in anims(r))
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

def senza_schizzo(frames_png):
    """Il primo frame di "hit" a volte ha una macchia rossa enorme: il gioco ha già il suo lampo, si usa il frame dopo."""
    from PIL import Image
    im = Image.open(io.BytesIO(frames_png[0])).convert("RGBA")
    rossi = sum(1 for p in (im.get_flattened_data() if hasattr(im, "get_flattened_data") else im.getdata()) if p[0] > 220 and p[1] < 50 and p[2] < 60 and p[3] > 128)
    return [frames_png[1]] + frames_png[1:] if rossi > 25 else frames_png

def salva(r, anim, frames_png, fps, loop, indice):
    if anim.startswith("hit") and r.get("gruppo") == "nemico": frames_png = senza_schizzo(frames_png)
    with BLOCCO:
        img, w, h = striscia(frames_png)
        base = f"{cartella(r)}/{r['id']}/{chiave(r)}_{anim}_"
        rel = f"{base}{w}x{h}.png"
        os.makedirs(os.path.dirname(os.path.join(SPRITES, rel)), exist_ok=True)
        img.save(os.path.join(SPRITES, rel))
        indice[:] = [e for e in indice if not e["file"].startswith(base)]
        from piedi import piede
        indice.append({"file": rel, "anim": anim, "frames": len(frames_png), "w": w, "h": h, "fps": fps, "loop": loop,
                       "foot": piede(img, len(frames_png))})

def immagine_da_job(j):
    """Le risposte dei job portano l'immagine come base64 o come URL: prende la prima che trova."""
    import base64
    def cerca(x):
        if isinstance(x, dict):
            if x.get("type") == "base64" and x.get("base64"): return base64.b64decode(x["base64"])
            for k in ("base64", "image_base64", "image"):
                if isinstance(x.get(k), str) and len(x[k]) > 100: return base64.b64decode(x[k].split(",")[-1])
            for k in ("url", "image_url"):
                if isinstance(x.get(k), str) and x[k].startswith("http"): return scarica(x[k])
            for v in x.values():
                b = cerca(v)
                if b: return b
        if isinstance(x, list):
            for v in x:
                b = cerca(v)
                if b: return b
        return None
    return cerca(j.get("last_response") or j)

def genera_oggetto(r, stato, indice):
    s = int(r["riquadro"])
    risp = chiama("POST", "/map-objects", {"description": r["prompt"], "image_size": {"width": s, "height": s},
                                          "view": "side", "outline": "single color outline", "detail": "medium detail"})
    job = risp.get("background_job_id") or risp.get("job_id") or risp.get("id")
    png = immagine_da_job(aspetta(job)) if job else immagine_da_job(risp)
    if not png: raise RuntimeError(f"{r['id']}: immagine non trovata nella risposta")
    salva(r, "icon", [png], 1, False, indice)
    stato.setdefault(r["id"], {})["fatto"] = True; scrivi_stato(stato); scrivi_indice(indice)

def genera(r, stato, indice):
    if r.get("gruppo") == "manufatto": return genera_oggetto(r, stato, indice)
    id_ = r["id"]; s = int(r["riquadro"])
    st = stato.setdefault(id_, {})
    if "character_id" not in st:
        risp = chiama("POST", "/create-character-v3", {
            "description": r["prompt"], "name": "fwp-" + id_, "image_size": {"width": s, "height": s},
            "view": "low top-down", "template_id": r["corpo"], "no_background": True,
            "outline": "single color black outline", "detail": "medium detail"})
        st["character_id"] = risp["character_id"]; scrivi_stato(stato)
        aspetta(risp["background_job_id"])
    cid = st["character_id"]
    gruppi = None
    for a in anims(r):
        nome, nf, fps, loop, azione = a[:5]
        d = direzione(r, a)
        if st.get(f"{nome}:{d}") in ("fatto", "generato"): continue
        if gruppi is None:  # animazioni già fatte in un'altra direzione: si aggiunge la direzione allo stesso gruppo
            gruppi = {(g.get("display_name") or g.get("animation_type")): g.get("animation_group_id")
                      for g in chiama("GET", f"/characters/{cid}").get("animations", [])}
        corpo = {"character_id": cid, "mode": "pixminimax", "animation_name": nome,
                 "action_description": azione.format(a=r.get("attacco", "weapon")), "frame_count": nf,
                 "directions": [d], "keep_first_frame": False}
        if gruppi.get(nome): corpo["animation_group_id"] = gruppi[nome]
        try:
            risp = chiama("POST", "/characters/animations", corpo)
        except RuntimeError as e:
            # Già chiesta in un giro interrotto: è sul server, basta scaricarla.
            if "HTTP 409" in str(e) and "already has" in str(e):
                st[f"{nome}:{d}"] = "generato"; scrivi_stato(stato); continue
            # Il personaggio di un giro interrotto non è mai finito: lo si rifà al prossimo giro.
            if "rotation image not found" in str(e) and st.get("rifatto", 0) < 1:
                st.pop("character_id", None); st["rifatto"] = st.get("rifatto", 0) + 1; scrivi_stato(stato)
            raise
        for j in risp.get("background_job_ids", []): aspetta(j)
        st[f"{nome}:{d}"] = "generato"; scrivi_stato(stato)
    # I frame stanno su un altro host: lo ZIP del personaggio arriva invece dall'API.
    import zipfile
    zf = zipfile.ZipFile(io.BytesIO(scarica_api(f"/characters/{cid}/zip")))
    for a in anims(r):
        nome, nf, fps, loop = a[:4]
        d = direzione(r, a)
        cart = f"/animations/{nome}/{d}/"
        file = sorted(n for n in zf.namelist() if cart in n and n.endswith(".png"))
        if not file: raise RuntimeError(f"{id_}: animazione {nome} ({d}) non trovata nello ZIP")
        salva(r, nome_file(a, d), [zf.read(n) for n in file], fps, loop, indice)
        st[f"{nome}:{d}"] = "fatto"
    st["fatto"] = True; scrivi_stato(stato)
    scrivi_indice(indice)

def scrivi_stato(stato):
    with BLOCCO:
        json.dump(stato, open(STATO, "w"), indent=1)

def scrivi_indice(indice):
    with BLOCCO:
        json.dump(sorted(indice, key=lambda e: e["file"]), open(INDICE, "w"), indent=1, ensure_ascii=False)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--stima", action="store_true")
    ap.add_argument("--primi", type=int, default=0)
    ap.add_argument("--ids", default="")
    ap.add_argument("--tabella", choices=list(TABELLE), default="mostri")
    ap.add_argument("--paralleli", type=int, default=5)
    a = ap.parse_args()
    righe = list(csv.DictReader(open(os.path.join(QUI, TABELLE[a.tabella]), encoding="utf-8")))
    if a.ids: righe = [r for r in righe if r["id"] in a.ids.split(",")]
    elif a.primi: righe = righe[:a.primi]
    print(f"{len(righe)} voci, circa {stima(righe)} generazioni (stima)")
    if a.stima: return
    print("credito:", chiama("GET", "/balance"))
    stato = json.load(open(STATO)) if os.path.exists(STATO) else {}
    indice = json.load(open(INDICE))
    def uno(r):
        st = stato.get(r["id"], {})
        if st.get("fatto") and all(st.get(f"{x[0]}:{direzione(r, x)}") == "fatto" for x in anims(r)): return
        print("->", r.get("ordine", ""), r["id"], flush=True)
        try:
            genera(r, stato, indice)
            print("   ok", r["id"], flush=True)
        except Exception as e:
            print("   ERRORE", r["id"], e, flush=True)
    with ThreadPoolExecutor(max_workers=max(1, a.paralleli)) as ex:
        list(ex.map(uno, righe))
    print("credito:", chiama("GET", "/balance"))

if __name__ == "__main__":
    main()
