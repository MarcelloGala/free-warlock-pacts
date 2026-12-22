"""Genera con PixelLab gli oggetti della mappa dettagliata (da vicino, 24 pixel per cella) in
Assets/_Project/Resources/Map/vicino/. Da lontano restano i disegni di tools/mappa/decori.py.
Più varianti per tipo: alberi, cespugli, rocce, montagne grandi, staccionate, muretti, siepi.
Uso (dalla radice del repo): python3 -I tools/mappa/oggetti_vicino.py [--solo nome,nome]"""
import argparse, importlib.util, os
from concurrent.futures import ThreadPoolExecutor

QUI = os.path.dirname(os.path.abspath(__file__))
RADICE = os.path.abspath(os.path.join(QUI, "..", ".."))
CARTELLA = os.path.join(RADICE, "Assets", "_Project", "Resources", "Map", "vicino")
spec = importlib.util.spec_from_file_location("g", os.path.join(RADICE, "tools", "srd", "sprite", "genera_pixellab.py"))
g = importlib.util.module_from_spec(spec); spec.loader.exec_module(g)

STILE = ("fantasy overworld map object, single object, centered, nothing under it, "
         "crisp detailed pixel art, slightly dark fantasy palette, transparent background")
# nome: (lato in pixel, descrizione). A 24 pixel per cella: 96 = 4 celle.
OGGETTI = {
    # alberi
    "latifoglia_1": (96, "a round leafy deciduous tree with a dense dark green crown and a brown trunk"),
    "latifoglia_2": (96, "a leafy deciduous tree with an uneven light green crown"),
    "latifoglia_3": (80, "a young slim deciduous tree with a small green crown"),
    "latifoglia_4": (96, "a broad chestnut tree with a wide crown and some yellowing leaves"),
    "quercia_1": (128, "a huge old oak tree with a massive wide dark green crown and thick gnarled trunk"),
    "quercia_2": (128, "a big ancient oak with twisted branches and moss on the trunk"),
    "betulla_1": (96, "a white birch tree with a black-spotted white trunk and light green leaves"),
    "betulla_2": (80, "a pair of slim white birch trees"),
    "conifera_1": (96, "a tall dark green pine tree with layered branches"),
    "conifera_2": (112, "a tall narrow fir tree, deep blue-green needles"),
    "conifera_3": (80, "a small young spruce tree"),
    "conifera_4": (112, "a tall old pine with a bare lower trunk and a high crown"),
    "abete_neve_1": (112, "a tall fir tree with snow on its branches"),
    "abete_neve_2": (96, "a small spruce covered in snow"),
    "giungla_1": (112, "a tall tropical jungle tree with huge leaves and hanging vines"),
    "giungla_2": (96, "a dense tropical tree with broad bright green leaves"),
    "giungla_3": (96, "a jungle tree with buttress roots and red flowers"),
    "palma_1": (96, "a tall palm tree with a curved trunk"),
    "palma_2": (80, "two short palm trees"),
    "morto_1": (96, "a dead leafless twisted grey tree"),
    "morto_2": (80, "a dead blackened tree stump with broken branches"),
    "morto_3": (96, "a withered crooked tree with a few purple leaves, corrupted"),
    "salice_1": (112, "a weeping willow tree with long drooping branches"),
    "mangrovia_1": (96, "a swamp mangrove tree on tangled roots in murky water"),
    # cespugli e piante
    "cespuglio_1": (48, "a round green bush"),
    "cespuglio_2": (48, "a dense dark green shrub"),
    "cespuglio_3": (48, "a small group of three low green bushes"),
    "cespuglio_fiori_1": (48, "a green bush with small red flowers"),
    "cespuglio_fiori_2": (48, "a bush with white and yellow wildflowers"),
    "cespuglio_secco_1": (48, "a dry thorny brown bush"),
    "cespuglio_secco_2": (40, "a tumbleweed-like dry shrub with yellow grass"),
    "felci_1": (48, "a clump of green ferns"),
    "cactus_1": (64, "a tall desert saguaro cactus"),
    "cactus_2": (48, "a round desert cactus with pink flowers and a small rock"),
    "canne_1": (48, "a clump of marsh reeds and cattails"),
    "canne_2": (48, "tall reeds with a small puddle"),
    "tronco_1": (64, "a fallen mossy tree log lying horizontally"),
    "ceppo_1": (40, "a cut tree stump with a small mushroom"),
    # rocce
    "masso_1": (48, "a big grey boulder"),
    "masso_2": (64, "a cluster of three grey boulders"),
    "masso_3": (48, "a mossy grey rock with grass at its base"),
    "sassi_1": (32, "a few small grey stones"),
    "sassi_2": (32, "small flat pebbles and a stone"),
    "roccia_sabbia_1": (64, "a weathered sandstone rock formation, ochre color"),
    # montagne e colline
    "montagna_1": (192, "a huge rocky grey mountain with sharp ridges and cliffs"),
    "montagna_2": (192, "a wide brown-grey mountain with two peaks and dark crevices"),
    "montagna_3": (160, "a jagged rocky mountain peak with steep cliffs and scree"),
    "montagna_neve_1": (192, "a huge mountain with a snowy summit and grey rock below"),
    "montagna_neve_2": (160, "a mountain with two snow-capped peaks and icy slopes"),
    "collina_roccia_1": (128, "a low rounded rocky hill mound with grass patches and boulders, wider than tall"),
    "collina_roccia_2": (128, "a low rounded dry brown rocky hill mound with sparse dry grass, wider than tall"),
    # bordi di sentieri e confini
    "staccionata_1": (64, "a short straight wooden fence section running left to right, seen from the front, three posts"),
    "staccionata_2": (64, "a broken old wooden fence section running left to right, seen from the front"),
    "muretto_1": (64, "a low dry stone wall section running left to right, seen from the front, grey stones"),
    "muretto_2": (64, "a low mossy stone wall section running left to right, seen from the front"),
    "siepe_1": (64, "a trimmed green hedge section running left to right, seen from the front"),
    "siepe_2": (64, "a wild hedgerow running left to right, bushes and small flowers, seen from the front"),
    "cippo_1": (40, "a carved stone boundary marker, a small old menhir"),
    "cartello_1": (48, "a wooden signpost with two arrow boards"),
    "lanterna_1": (48, "a stone lantern post by a road"),
}


# Vista "side": con "high top-down" quasi ogni oggetto arrivava con una piastrella di terreno sotto.
def genera(nome):
    out = os.path.join(CARTELLA, nome + ".png")
    if os.path.exists(out):
        return
    lato, desc = OGGETTI[nome]
    r = g.chiama("POST", "/map-objects", {"description": f"{desc}, {STILE}", "image_size": {"width": lato, "height": lato},
                                          "view": "side", "outline": "single color outline",
                                          "shading": "medium shading", "detail": "high detail"})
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
    nomi = a.solo.split(",") if a.solo else list(OGGETTI)

    def uno(n):
        try:
            genera(n)
        except Exception as e:
            print("ERRORE", n, e, flush=True)
    with ThreadPoolExecutor(max_workers=8) as ex:
        list(ex.map(uno, nomi))


if __name__ == "__main__":
    main()
