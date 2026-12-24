"""Genera le icone (magie, armi, armature, oggetti) con PixelLab, 16 per chiamata a 64x64.

Legge icone/icone.json. Ogni tavola è una chiamata a /create-1-direction-object con una descrizione
per icona; i PNG vanno in Assets/_Project/Resources/UI/Pixel/icone/<id>.png e lo stato in icone/stato.json.

  python3 tools/ui/genera_icone.py                 le tavole che mancano (due alla volta)
  python3 tools/ui/genera_icone.py --solo armi-1   una sola (con --rifai anche se c'è già)
"""
import argparse, concurrent.futures, io, json, os, time, zipfile
from genera_ui import chiama, scarica_api, USCITA, QUI

LATO = 64
ELENCO = os.path.join(QUI, "icone", "icone.json")
STATO = os.path.join(QUI, "icone", "stato.json")
DEST = os.path.join(USCITA, "icone")


def aspetta(oggetto, limite=1200):
    fine = time.time() + limite
    while time.time() < fine:
        o = chiama("GET", f"/objects/{oggetto}")
        if o.get("status") in ("review", "completed"): return o
        if o.get("status") == "failed": raise RuntimeError(f"{oggetto}: {json.dumps(o)[:400]}")
        time.sleep(12)
    raise RuntimeError(f"{oggetto}: tempo scaduto")


def genera(tavola, stile):
    r = chiama("POST", "/create-1-direction-object", {
        "description": stile[tavola["stile"]], "size": LATO, "view": "sidescroller",
        "item_descriptions": list(tavola["voci"].values())})
    print(tavola["id"], r.get("object_id"), flush=True)
    return r["object_id"]


def immagine(oggetto):
    """Il PNG di un oggetto finito, preso dallo ZIP dell'API (gli indirizzi diretti stanno su un altro sito)."""
    z = zipfile.ZipFile(io.BytesIO(scarica_api(f"/objects/{oggetto}/zip")))
    return z.read(next(n for n in z.namelist() if n.lower().endswith(".png")))


def salva(tavola, voce):
    nomi = list(tavola["voci"])
    if "icone" not in voce:
        aspetta(voce["tavola"])
        r = chiama("POST", f"/objects/{voce['tavola']}/select-frames",
                   {"indices": list(range(len(nomi))), "common_tag": "icone-" + tavola["id"]})
        voce["icone"] = r["created_object_ids"]
    os.makedirs(DEST, exist_ok=True)
    for nome, o in zip(nomi, voce["icone"]):
        with open(os.path.join(DEST, nome + ".png"), "wb") as f: f.write(immagine(o))
    print(tavola["id"], "salvata", flush=True)


def main():
    a = argparse.ArgumentParser(); a.add_argument("--solo"); a.add_argument("--rifai", action="store_true"); a = a.parse_args()
    elenco = json.load(open(ELENCO, encoding="utf-8"))
    stato = json.load(open(STATO)) if os.path.exists(STATO) else {}

    def fai(t):
        if a.rifai or t["id"] not in stato:
            stato[t["id"]] = {"tavola": genera(t, elenco["stile"])}
            json.dump(stato, open(STATO, "w"), indent=1)
        salva(t, stato[t["id"]])
        json.dump(stato, open(STATO, "w"), indent=1)
    tavole = [t for t in elenco["tavole"] if (t["id"] == a.solo if a.solo else True)]
    with concurrent.futures.ThreadPoolExecutor(2) as p: list(p.map(fai, tavole))


if __name__ == "__main__": main()
