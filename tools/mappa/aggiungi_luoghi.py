"""Aggiunge alla mappa molti villaggi e soste (accampamenti, capanne dei cacciatori, locande di strada) con le loro strade.
Lavora su world.json (griglia compresa). Si può rilanciare: aggiunge solo dove c'è ancora spazio.
uso: python3 tools/mappa/aggiungi_luoghi.py [--villaggi 45] [--tappa 20]
"""
import argparse
import json
import math
import os
import sys
import unicodedata

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from griglia import decodifica  # noqa: E402

QUI = os.path.dirname(os.path.abspath(__file__))
FILE = os.path.join(QUI, "..", "..", "Assets", "_Project", "Resources", "Map", "world.json")
ap = argparse.ArgumentParser()
ap.add_argument("--villaggi", type=int, default=45, help="quanti villaggi nuovi al massimo")
ap.add_argument("--tappa", type=float, default=20, help="ogni quante celle di strada c'è una sosta")
ap.add_argument("--spazio", type=float, default=11, help="distanza minima tra un villaggio nuovo e gli altri luoghi")
a = ap.parse_args()

w = json.load(open(FILE, encoding="utf-8"))
G = w["grid"]
W, H = G["w"], G["h"]
L = G["levels"]
hgt = decodifica(G["height"], W * H)
bio = decodifica(G["biome"], W * H)
kin = decodifica(G["kingdom"], W * H)
riv = decodifica(G["river"], W * H)
BIOMI = [b["id"] for b in w["biomes"]]
regni = [k for k in w["kingdoms"] if k["id"] != "selvagge"]
sites = w["sites"]
roads = w["roads"]


def h32(x, y, s):
    h = (x * 374761393 + y * 668265263 + s * 2246822519) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
    return h ^ (h >> 16)


def land(x, y):
    return 0 <= x < W and 0 <= y < H and hgt[y * W + x] >= L["sea"]


def buono(x, y):
    """Si può costruire: terra, niente montagne, ghiacciai o fiumi, non sulla linea di costa."""
    if not land(x, y):
        return False
    i = y * W + x
    if hgt[i] >= L["mountain"] or BIOMI[bio[i]] == "ghiacciaio" or riv[i]:
        return False
    return all(land(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))


def d(a, b):
    return math.hypot(a["x"] - b["x"], a["y"] - b["y"])


def frazione_terra(A, B):
    n = max(2, int(math.ceil(d(A, B))))
    return sum(land(round(A["x"] + (B["x"] - A["x"]) * k / n), round(A["y"] + (B["y"] - A["y"]) * k / n)) for k in range(n + 1)) / (n + 1)


def regno(x, y):
    k = kin[y * W + x]
    return (regni[k - 1]["id"], regni[k - 1]["race"]) if k > 0 else ("selvagge", "nessuna")


SYL = {
    "umani": (["Al", "Ber", "Cas", "Mon", "Val", "Ros", "Fer", "Lan", "Pie", "Sal", "Cor", "Riv"], ["tor", "gano", "vento", "sasso", "chiara", "forte", "mora", "lieve", "bruna", "fonte"]),
    "nani": (["Khaz", "Dur", "Bar", "Grom", "Thal", "Kor", "Bal", "Dun"], ["dum", "rak", "garth", "bek", "zul", "gol", "drin"]),
    "tiefling": (["Ash", "Mal", "Ner", "Zar", "Vex", "Mor", "Ses", "Ira"], ["ith", "ezar", "oth", "ira", "akos", "ene", "vys"]),
    "dragonidi": (["Kra", "Vor", "Rhes", "Tha", "Dra", "Sur", "Ixa"], ["sk", "kar", "zhan", "thar", "nix", "vor"]),
    "gnomi": (["Tic", "Bol", "Fiz", "Pim", "Zip", "Nib", "Pol"], ["chetto", "lina", "zolo", "perno", "molla", "bullo", "ruota"]),
    "halfling": (["Prato", "Colle", "Fico", "Pane", "Sotto", "Melo", "Buca"], ["dolce", "verde", "tondo", "buono", "quieto", "fondo", "lieto"]),
    "orchi": (["Gor", "Ur", "Mok", "Zug", "Grash", "Dak", "Brog"], ["nak", "gul", "rok", "thar", "mash", "dur"]),
    "elfi": (["Ael", "Syl", "Ith", "Lor", "Eri", "Fae", "Nim"], ["wen", "thil", "ariel", "ondë", "lith", "riel", "dor"]),
    "nessuna": (["Neb", "Gri", "Sel", "Ul", "Fosc", "Ombr"], ["brume", "grigia", "vasta", "tana", "ara", "ena"]),
}
usati = {s["name"] for s in sites}


def nome(race, salt):
    a_, b_ = SYL.get(race, SYL["nessuna"])
    for t in range(80):
        n = a_[h32(salt, t, 5) % len(a_)] + b_[h32(salt, t, 6) % len(b_)]
        if n not in usati:
            usati.add(n)
            return n
    return n


LOCANDE = ["Cinghiale Zoppo", "Gallo Nero", "Lanterna Storta", "Pentola Allegra", "Corvo Sazio", "Botte Vuota", "Ultimo Ponte",
           "Mulo Testardo", "Stella Cadente", "Oca Ubriaca", "Spada Arrugginita", "Focolare", "Lupo Bianco", "Tre Corone",
           "Viandante Stanco", "Luna Storta", "Ruota Rotta", "Fiasco d'Oro", "Capra Saggia", "Drago Dormiente", "Pane Caldo",
           "Mantello Bagnato", "Ultima Candela", "Gatto Guercio", "Sella Vuota"]
CACCIATORI = ["Berto", "Ilda", "Vasco", "Nerina", "Orso", "Tilde", "Gaspare", "Mira", "Fosco", "Rina", "Amos", "Greta", "Ugo",
              "Livia", "Brando", "Sveva", "Teo", "Agnese", "Ruggero", "Elda"]
CAMPI = ["dei Carovanieri", "del Guado", "della Vecchia Quercia", "dei Pellegrini", "del Pozzo", "delle Pietre", "dei Mercanti",
         "del Falò", "della Sentinella", "del Crocevia", "dei Pastori", "della Fonte", "del Passo", "dei Taglialegna", "delle Tende Rosse"]
conti = {"locanda": 0, "capanna": 0, "accampamento": 0}


def slug(n):
    n = unicodedata.normalize("NFKD", n).encode("ascii", "ignore").decode().lower()
    s = "".join(ch if ch.isalnum() else "_" for ch in n).strip("_")
    while "__" in s:
        s = s.replace("__", "_")
    return s


def nuovo_id(base):
    sid, k = base, 2
    ids = {s["id"] for s in sites}
    while sid in ids:
        sid = f"{base}_{k}"
        k += 1
    return sid


def aggiungi(tipo, nome_, x, y, kind, pericolo):
    kid, race = regno(x, y)
    s = {"id": nuovo_id(slug(nome_)), "name": nome_, "type": tipo, "kind": kind, "kingdom": kid, "race": race, "x": x, "y": y, "danger": pericolo}
    sites.append(s)
    return s


def libero(x, y, mind):
    return all((s["x"] - x) ** 2 + (s["y"] - y) ** 2 >= mind * mind for s in sites)


# ---------- villaggi nuovi: buone terre, lontani dagli altri, vicino ai fiumi se si può ----------
cand = []
for y in range(4, H - 4, 2):
    for x in range(4, W - 4, 2):
        if not buono(x, y):
            continue
        b = BIOMI[bio[y * W + x]]
        peso = {"prateria": 3, "boscaglia": 2.5, "savana": 2, "bosco": 2, "brulla": 1, "deserto": 0.6, "foresta_umida": 1.5,
                "taiga": 1, "tundra": 0.5, "palude": 0.6, "giungla": 1, "corrotta": 0.3}.get(b, 1)
        if any(riv[(y + dy) * W + x + dx] for dx in range(-3, 4) for dy in range(-3, 4) if 0 <= y + dy < H and 0 <= x + dx < W):
            peso *= 1.8
        cand.append((-(peso * (0.5 + h32(x, y, 91) / 4294967296.0)), x, y))
cand.sort()
nuovi = []
for _, x, y in cand:
    if len(nuovi) >= a.villaggi:
        break
    if not libero(x, y, a.spazio):
        continue
    kid, race = regno(x, y)
    nuovi.append(aggiungi("villaggio", nome(race, x * 1000 + y), x, y, "Valle", 15 + h32(x, y, 92) % 10))

# ---------- strade per i villaggi nuovi: ai due luoghi più vicini raggiungibili via terra ----------
chiavi = {tuple(sorted(r[:2])) for r in roads}


def collega(A, B, mare=False):
    k = tuple(sorted((A["id"], B["id"])))
    if k in chiavi:
        return False
    chiavi.add(k)
    roads.append([k[0], k[1], True] if mare else [k[0], k[1]])
    return True


for s in nuovi:
    vicini = sorted((t for t in sites if t is not s), key=lambda t: d(s, t))
    fatti = 0
    for t in vicini:
        if fatti >= 2 or d(s, t) > 45:
            break
        if frazione_terra(s, t) >= 0.92 and collega(s, t):
            fatti += 1
    if fatti == 0:
        collega(s, vicini[0], mare=frazione_terra(s, vicini[0]) < 0.92)


# ---------- soste lungo le strade lunghe ----------
def tipo_sosta(x, y):
    b = BIOMI[bio[y * W + x]]
    if b in ("bosco", "boscaglia", "giungla", "foresta_umida", "taiga", "palude"):
        return "capanna"
    if b in ("deserto", "brulla", "savana", "tundra", "corrotta") or kin[y * W + x] == 0:
        return "accampamento"
    return "locanda"


def nome_sosta(tipo, salt):
    i = conti[tipo]
    conti[tipo] += 1
    if tipo == "locanda":
        return "Locanda «" + LOCANDE[(salt + i) % len(LOCANDE)] + "»"
    if tipo == "capanna":
        return "Capanna di " + CACCIATORI[(salt + i) % len(CACCIATORI)]
    return "Accampamento " + CAMPI[(salt + i) % len(CAMPI)]


def punto_sosta(x, y):
    for r in range(0, 5):
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                X, Y = x + dx, y + dy
                if buono(X, Y) and libero(X, Y, 5):
                    return X, Y
    return None


byid = {s["id"]: s for s in sites}
nuove_strade = []
soste = 0
for r in list(roads):
    if len(r) > 2 and r[2]:
        nuove_strade.append(r)
        continue
    A, B = byid[r[0]], byid[r[1]]
    n = int(d(A, B) // a.tappa)
    if n < 1:
        nuove_strade.append(r)
        continue
    catena = [A]
    for k in range(1, n + 1):
        t = k / (n + 1)
        p = punto_sosta(round(A["x"] + (B["x"] - A["x"]) * t), round(A["y"] + (B["y"] - A["y"]) * t))
        if not p:
            continue
        tipo = tipo_sosta(*p)
        s = aggiungi(tipo, nome_sosta(tipo, p[0] + p[1]), p[0], p[1], {"capanna": "Bosco"}.get(tipo, "Valle"), 5)
        byid[s["id"]] = s
        catena.append(s)
        soste += 1
    catena.append(B)
    for P, Q in zip(catena, catena[1:]):
        nuove_strade.append([P["id"], Q["id"]])
w["roads"] = nuove_strade

json.dump(w, open(FILE, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
tipi = {}
for s in sites:
    tipi[s["type"]] = tipi.get(s["type"], 0) + 1
print(f"{len(nuovi)} villaggi nuovi, {soste} soste; ora {len(sites)} luoghi e {len(nuove_strade)} strade:", tipi)
