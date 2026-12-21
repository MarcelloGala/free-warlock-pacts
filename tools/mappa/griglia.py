"""Formato della griglia della mappa (world.json -> "grid"), condiviso da editor, gioco e script.

Ogni livello (altezza, bioma, regno, fiume) è una stringa compressa RLE: un simbolo dell'alfabeto
(valore 0-63) seguito, se si ripete, dal numero di ripetizioni in cifre decimali. Righe dall'alto.
"""

ALFABETO = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz!#$%&()*+,./"
VALORE = {c: i for i, c in enumerate(ALFABETO)}

# Altezze 0-63: sotto "sea" è acqua.
LIVELLI = {"sea": 13, "hill": 30, "high": 32, "mountain": 39, "snow": 47}

BIOMI = [
    # id, nome, colore, alberi, habitat (tipo di luogo per i mostri)
    ("mare", "Mare", "#2f4a8a", "", "Porto"),
    ("deserto", "Deserto", "#e8c878", "", "Valle"),
    ("brulla", "Terra brulla", "#c8b890", "", "Valle"),
    ("savana", "Savana", "#c8c060", "", "Valle"),
    ("prateria", "Prateria", "#8ab84a", "", "Valle"),
    ("boscaglia", "Boscaglia", "#7aa03a", "latifoglia", "Bosco"),
    ("bosco", "Bosco", "#5e8a34", "latifoglia", "Bosco"),
    ("giungla", "Giungla", "#3e7a2a", "giungla", "Bosco"),
    ("foresta_umida", "Foresta umida", "#4a7a3a", "conifera", "Bosco"),
    ("taiga", "Taiga", "#4a6a4a", "conifera", "Bosco"),
    ("tundra", "Tundra", "#a8b0a0", "", "Monti"),
    ("ghiacciaio", "Ghiacciaio", "#eef2f8", "", "Monti"),
    ("palude", "Palude", "#5a7a5a", "morto", "Palude"),
    ("corrotta", "Terre corrotte", "#5a4a6a", "morto", "Cripta"),
]


def codifica(valori):
    out = []
    i, n = 0, len(valori)
    while i < n:
        v = valori[i]
        j = i + 1
        while j < n and valori[j] == v:
            j += 1
        out.append(ALFABETO[v])
        if j - i > 1:
            out.append(str(j - i))
        i = j
    return "".join(out)


def decodifica(testo, n):
    out = []
    i = 0
    while i < len(testo):
        v = VALORE[testo[i]]
        i += 1
        j = i
        while j < len(testo) and testo[j].isdigit():
            j += 1
        k = int(testo[i:j]) if j > i else 1
        out.extend([v] * k)
        i = j
    if len(out) != n:
        raise ValueError(f"griglia: {len(out)} celle invece di {n}")
    return out


def biomi_json():
    return [{"id": b[0], "name": b[1], "color": b[2], "trees": b[3], "habitat": b[4]} for b in BIOMI]
