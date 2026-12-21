"""Genera con PixelLab le decorazioni della mappa (montagne, colline, alberi, rocce) in tools/mappa/decori/.
Uso (dalla radice del repo): python3 -I tools/mappa/decori.py [--solo nome,nome]"""
import argparse, importlib.util, os
from concurrent.futures import ThreadPoolExecutor

QUI = os.path.dirname(os.path.abspath(__file__))
RADICE = os.path.abspath(os.path.join(QUI, "..", ".."))
CARTELLA = os.path.join(QUI, "decori")
spec = importlib.util.spec_from_file_location("g", os.path.join(RADICE, "tools", "srd", "sprite", "genera_pixellab.py"))
g = importlib.util.module_from_spec(spec); spec.loader.exec_module(g)

STILE = ("fantasy world map decoration, high top-down three-quarter view, single object, centered, standing on the ground, "
         "crisp pixel art, slightly dark fantasy palette, soft shadow at the base, transparent background")
DECORI = {
    # nome: (lato, descrizione)
    "montagna_a": (64, "a tall rocky grey mountain peak with sharp ridges"),
    "montagna_b": (64, "a wide rocky mountain with two peaks and dark crevices"),
    "montagna_c": (64, "a jagged brown-grey mountain with steep cliffs"),
    "montagna_neve_a": (64, "a tall mountain peak with a snow-capped top, grey rock below"),
    "montagna_neve_b": (64, "a wide mountain with two snowy peaks"),
    "collina_a": (48, "a low wide gentle grassy hill seen from above, smooth green slopes with a light top and darker shaded side, no trees, no bushes"),
    "collina_b": (48, "two low gentle grassy hills seen from above, smooth green slopes, shaded sides, no trees, no bushes"),
    "collina_secca": (48, "a low rounded dry brown rocky hill, sparse grass"),
    "roccia": (32, "a small cluster of grey boulders"),
    "latifoglia_a": (32, "a single round leafy deciduous tree, dark green crown, brown trunk"),
    "latifoglia_b": (32, "a single broad oak tree with a wide dark green crown"),
    "conifera_a": (32, "a single tall dark green pine tree"),
    "conifera_b": (32, "a single narrow dark fir tree"),
    "giungla": (32, "a single tropical jungle tree with big leaves and vines"),
    "morto": (32, "a single dead leafless twisted grey tree"),
    "canne": (32, "a clump of marsh reeds and cattails in a small puddle"),
    "cactus": (32, "a single desert cactus with a small rock"),
}


def genera(nome):
    out = os.path.join(CARTELLA, nome + ".png")
    if os.path.exists(out):
        return
    lato, desc = DECORI[nome]
    r = g.chiama("POST", "/map-objects", {"description": f"{desc}, {STILE}", "image_size": {"width": lato, "height": lato},
                                          "view": "high top-down", "outline": "single color outline",
                                          "shading": "medium shading", "detail": "medium detail"})
    png = g.immagine_da_job(g.aspetta(r["background_job_id"]))
    if not png:
        raise RuntimeError(nome + ": nessuna immagine")
    open(out, "wb").write(png)
    print("ok", nome, flush=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--solo", default="")
    a = ap.parse_args()
    os.makedirs(CARTELLA, exist_ok=True)
    nomi = a.solo.split(",") if a.solo else list(DECORI)

    def uno(n):
        try:
            genera(n)
        except Exception as e:
            print("ERRORE", n, e, flush=True)
    with ThreadPoolExecutor(max_workers=6) as ex:
        list(ex.map(uno, nomi))


if __name__ == "__main__":
    main()
