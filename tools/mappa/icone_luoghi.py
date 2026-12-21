"""Genera con PixelLab le icone dei luoghi della mappa (tipo x razza) e le monta in Resources/Map/siti.png.
L'atlante ha la stessa disposizione di world.json["icons"]["map"]; la cella passa da 16 a 64 pixel.
Uso (dalla radice del repo): python3 -I tools/mappa/icone_luoghi.py [--solo capitale:umani,...] [--monta]
Le icone scaricate restano in tools/mappa/icone/ (così si rimonta senza rigenerare)."""
import argparse, importlib.util, json, os, threading
from concurrent.futures import ThreadPoolExecutor

QUI = os.path.dirname(os.path.abspath(__file__))
RADICE = os.path.abspath(os.path.join(QUI, "..", ".."))
MAPPA = os.path.join(RADICE, "Assets", "_Project", "Resources", "Map")
CARTELLA = os.path.join(QUI, "icone")
CELLA = 64

spec = importlib.util.spec_from_file_location("g", os.path.join(RADICE, "tools", "srd", "sprite", "genera_pixellab.py"))
g = importlib.util.module_from_spec(spec); spec.loader.exec_module(g)

STILE = "fantasy world map icon, high top-down three-quarter view, on a small patch of ground, centered, crisp pixel art, slightly dark fantasy palette, transparent background"

TIPI = {
    "capitale": "large walled capital city with a tall central keep, many roofs and towers",
    "castello": "sturdy fortress castle with walls and two towers",
    "citta": "walled town with several houses and a market square",
    "villaggio": "small village of a few cottages",
    "porto": "harbor town with wooden docks and a small sailing ship",
    "rovine": "crumbling ancient ruins with broken columns and walls, overgrown",
    "dungeon": "stone entrance to an underground dungeon, stairs going down between carved pillars",
    "caverna": "dark cave mouth in a rocky hill with two torches at the entrance",
    "accampamento": "small travelers' camp with two canvas tents and a campfire, a cart nearby",
    "capanna": "small hunter's wooden log cabin with antlers over the door, smoke from the chimney, animal pelts drying",
    "locanda": "cozy roadside inn, two-storey timber house with a hanging sign, warm lit windows and a stable",
}
RAZZE = {
    "umani": "human style: grey stone, slate roofs, blue banners",
    "elfi": "elven style: white stone, graceful spires, silver leaves and living trees",
    "nani": "dwarven style: carved into mountain rock, heavy iron gates, glowing runes",
    "halfling": "halfling style: round doors in grassy green hills, flower gardens",
    "gnomi": "gnomish style: colorful roofs, brass gears and chimneys, clockwork",
    "orchi": "orcish style: wooden palisade with spikes, skulls, red war banners",
    "dragonidi": "dragonborn style: red stone, dragon statues, burning braziers",
    "tiefling": "tiefling style: dark purple stone, gothic spires, infernal red fire",
    "nessuna": "wild and abandoned, no banners, moss and vines",
    "*": "simple and weathered, no banners",
}

def mappa_icone():
    return json.load(open(os.path.join(MAPPA, "world.json"), encoding="utf-8"))["icons"]["map"]

def nome_file(razza):
    return "tutte" if razza == "*" else razza

def genera(tipo, razza):
    out = os.path.join(CARTELLA, f"{tipo}_{nome_file(razza)}.png")
    if os.path.exists(out): return
    desc = f"{TIPI[tipo]}, {RAZZE[razza]}, {STILE}"
    r = g.chiama("POST", "/map-objects", {"description": desc, "image_size": {"width": CELLA, "height": CELLA},
                                          "view": "high top-down", "outline": "single color outline",
                                          "shading": "medium shading", "detail": "medium detail"})
    j = g.aspetta(r["background_job_id"])
    png = g.immagine_da_job(j)
    if not png: raise RuntimeError(f"{tipo}/{razza}: nessuna immagine")
    with open(out, "wb") as f: f.write(png)
    print("ok", tipo, razza, flush=True)

def monta():
    from PIL import Image
    m = mappa_icone()
    cols = 1 + max(c[0] for t in m.values() for c in t.values())
    rows = 1 + max(c[1] for t in m.values() for c in t.values())
    atl = Image.new("RGBA", (cols * CELLA, rows * CELLA), (0, 0, 0, 0))
    mancanti = []
    for tipo, razze in m.items():
        for razza, (c, rr) in razze.items():
            f = os.path.join(CARTELLA, f"{tipo}_{nome_file(razza)}.png")
            if not os.path.exists(f): mancanti.append(f"{tipo}:{razza}"); continue
            im = Image.open(f).convert("RGBA")
            if im.size != (CELLA, CELLA): im = im.resize((CELLA, CELLA), Image.NEAREST)
            atl.alpha_composite(im, (c * CELLA, rr * CELLA))
    atl.save(os.path.join(MAPPA, "siti.png"))
    w = json.load(open(os.path.join(MAPPA, "world.json"), encoding="utf-8"))
    w["icons"]["cell"] = CELLA
    json.dump(w, open(os.path.join(MAPPA, "world.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"atlante {cols}x{rows} celle da {CELLA}px; mancanti: {mancanti or 'nessuna'}")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--solo", default="")
    ap.add_argument("--monta", action="store_true", help="solo rimonta l'atlante da tools/mappa/icone")
    a = ap.parse_args()
    os.makedirs(CARTELLA, exist_ok=True)
    if not a.monta:
        coppie = [(t, r) for t, rr in mappa_icone().items() for r in rr]
        if a.solo: coppie = [tuple(x.split(":")) for x in a.solo.split(",")]
        def uno(c):
            try: genera(*c)
            except Exception as e: print("ERRORE", c, e, flush=True)
        with ThreadPoolExecutor(max_workers=6) as ex: list(ex.map(uno, coppie))
    monta()

if __name__ == "__main__":
    main()
