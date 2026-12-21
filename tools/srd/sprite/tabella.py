"""Costruisce prompt_mostri.csv: un prompt PixelLab per ognuno dei 325 mostri SRD.
Prompt = stile comune + aspetto (aspetto_*.py, scritto da noi) + armi dagli attacchi SRD.
Uso: python3 -I tools/srd/sprite/tabella.py  (dalla radice del repo)"""
import ast, csv, json, os, re, sys

QUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, QUI)
sys.path.insert(0, os.path.dirname(QUI))
from aspetto_a import ASPETTO as A
from aspetto_b import ASPETTO as B
from aspetto_c import ASPETTO as C
from aspetto_d import ASPETTO as D, drago
from nomi_it import nome_it

STILE = "dark fantasy pixel art game sprite, single creature, full body, side view facing right, dark outline, limited palette, simple shading, transparent background"

# Riquadro per taglia: la densità dei pixel resta uguale per tutti (eroi umani a 48).
CANVAS = {"Tiny": 32, "Small": 32, "Medium": 48, "Large": 64, "Huge": 96, "Gargantuan": 128}

QUADRUPEDI = {
    "dog": ["wolf", "dire-wolf", "jackal", "hyena", "giant-hyena", "mastiff", "worg", "winter-wolf", "death-dog", "hell-hound", "blink-dog", "giant-weasel", "weasel", "badger", "giant-badger"],
    "cat": ["cat", "panther", "tiger", "saber-toothed-tiger", "weretiger-x"],
    "lion": ["lion", "manticore", "chimera", "androsphinx", "gynosphinx", "lamia", "griffon"],
    "bear": ["black-bear", "brown-bear", "cave-bear", "polar-bear", "owlbear", "boar", "giant-boar", "rhinoceros", "elephant", "mammoth", "triceratops", "giant-goat", "goat"],
    "horse": ["riding-horse", "draft-horse", "warhorse", "warhorse-skeleton", "pony", "mule", "camel", "deer", "elk", "giant-elk", "pegasus", "unicorn", "nightmare", "hippogriff", "centaur", "gorgon"],
}

def slug(n): return re.sub(r"[^a-z0-9]+", "-", n.lower()).strip("-")

def lista(v):
    if isinstance(v, list): return v
    try: return ast.literal_eval(v)
    except Exception: return []

def armi(m):
    att = [a["name"] for a in lista(m.get("actions", "[]"))
           if "Attack:" in a.get("desc", "") and a["name"] != "Multiattack"]
    return [a.split("(")[0].strip().lower() for a in att][:2]

def corpo(m, id_):
    for t, ids in QUADRUPEDI.items():
        if id_ in ids: return t
    if m["type"] in ("humanoid", "giant", "undead", "fiend", "celestial") and "swarm" not in id_:
        return "mannequin"
    return "custom"

def main():
    mostri = json.load(open(os.path.join(QUI, "..", "monsters-srd51.json")))
    asp = {**A, **B, **C, **D}
    freq = {}
    for i, riga in enumerate(open(os.path.join(QUI, "frequenza.csv"))):
        freq[riga.split(",")[0]] = i + 1
    righe = []
    for m in mostri:
        id_ = slug(m["name"])
        a = asp.get(id_) or drago(id_)
        w = armi(m)
        att = ("attacks with its " + " and ".join(w)) if w else ""
        stile = STILE.replace("single creature", "a whole swarm of many tiny creatures, no single big creature") if id_.startswith("swarm-") else STILE
        prompt = ", ".join(x for x in [a, att, stile] if x)
        righe.append({
            "ordine": freq.get(id_, 999), "id": id_, "nome": nome_it(m["name"]), "inglese": m["name"],
            "taglia": m["size"], "riquadro": CANVAS[m["size"]], "corpo": corpo(m, id_),
            "attacco": w[0] if w else "lunges", "prompt": prompt,
        })
    righe.sort(key=lambda r: (r["ordine"], r["id"]))
    for i, r in enumerate(righe): r["ordine"] = i + 1
    out = os.path.join(QUI, "prompt_mostri.csv")
    with open(out, "w", newline="", encoding="utf-8") as f:
        wr = csv.DictWriter(f, fieldnames=list(righe[0].keys()))
        wr.writeheader(); wr.writerows(righe)
    lung = max(len(r["prompt"]) for r in righe)
    print(f"{len(righe)} mostri -> {out} (prompt più lungo: {lung} caratteri)")

if __name__ == "__main__":
    main()
