"""Ricava la griglia (altezza, bioma, regno, fiumi) dalle immagini della mappa attuale e la scrive in world.json.

Serve una volta sola: i dati originali di Azgaar sono sul PC, ma le immagini generate da world_gen.py
contengono abbastanza informazioni per ricostruirli. Da qui in poi la mappa si modifica con l'editor.
uso: python tools/mappa/estrai_griglia.py Assets/_Project/Resources/Map
"""
import json
import sys
from collections import deque

from PIL import Image

sys.path.insert(0, __file__.rsplit("/", 1)[0])
from griglia import BIOMI, LIVELLI, biomi_json, codifica  # noqa: E402

cartella = sys.argv[1]
ter = Image.open(f"{cartella}/terreno.png").convert("RGB")
reg = Image.open(f"{cartella}/regni.png").convert("RGB")
W, H = ter.size
tp, rp = ter.load(), reg.load()


def hx(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c)


OUTLINE = hx("1a1220")
DEEP, SEA, SHALLOW, FOAM = hx("24346a"), hx("2f4a8a"), hx("3a5aa8"), hx("6a8ad8")
ACQUA = {DEEP, SEA, SHALLOW, FOAM}
HILL, ROCK, ROCK_D, SNOW = hx("8a7a5a"), hx("8a8a94"), hx("564a5e"), hx("f0ece0")
COLLINA = {HILL, shade(HILL, 0.75)}
MONTE = {ROCK, ROCK_D}
FORESTA = {5, 6, 7, 8, 9}

# colore -> (bioma, alto)
colori = {}
for b in range(1, 13):
    base = hx(BIOMI[b][2])
    for f1 in ((1, 0.9) if b in FORESTA else (1,)):
        for alto in (False, True):
            for f3 in ((1, 0.93) if b != 11 else (1,)):
                c = base
                if f1 != 1:
                    c = shade(c, f1)
                if alto:
                    c = shade(c, 0.88)
                if f3 != 1:
                    c = shade(c, f3)
                colori.setdefault(c, (b, alto))

N = W * H
acqua = [False] * N
# il mare: tutto ciò che di colore acqua tocca il bordo, più i laghi (macchie d'acqua non sottili)
vis = [False] * N
for y in range(H):
    for x in range(W):
        i = y * W + x
        if vis[i] or tp[x, y] not in ACQUA:
            continue
        comp, q = [], deque([(x, y)])
        vis[i] = True
        bordo = False
        solo_basso = True
        while q:
            a, b = q.popleft()
            comp.append((a, b))
            if a in (0, W - 1) or b in (0, H - 1):
                bordo = True
            if tp[a, b] != SHALLOW:
                solo_basso = False
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = a + dx, b + dy
                if 0 <= X < W and 0 <= Y < H and not vis[Y * W + X] and tp[X, Y] in ACQUA:
                    vis[Y * W + X] = True
                    q.append((X, Y))
        xs = [p[0] for p in comp]
        ys = [p[1] for p in comp]
        bw, bh = max(xs) - min(xs) + 1, max(ys) - min(ys) + 1
        lago = len(comp) >= 6 and bw >= 3 and bh >= 3 and len(comp) / (bw * bh) > 0.35
        if bordo or not solo_basso or lago:
            for a, b in comp:
                acqua[b * W + a] = True

height = [0] * N
biome = [-1] * N
river = [0] * N
for y in range(H):
    for x in range(W):
        i = y * W + x
        c = tp[x, y]
        if acqua[i]:
            biome[i] = 0
            height[i] = 8
            continue
        height[i] = 20
        if c == SHALLOW:
            river[i] = 1
        elif c in COLLINA:
            height[i] = -LIVELLI["hill"] - 1
        elif c in MONTE:
            height[i] = -LIVELLI["mountain"] - 2
        elif c == SNOW:
            height[i] = -LIVELLI["snow"] - 1
        elif c in colori:
            b, alto = colori[c]
            biome[i] = b
            if alto:
                height[i] = LIVELLI["high"] + 1

# rilievi: le macchie dei timbri valgono per l'area attorno (il centro del timbro è 2 pixel più in là)
rilievo = [0] * N
for y in range(H):
    for x in range(W):
        h = height[y * W + x]
        if h < 0:
            for dy in range(-2, 3):
                for dx in range(-2, 3):
                    X, Y = x + dx, y + dy
                    if 0 <= X < W and 0 <= Y < H and not acqua[Y * W + X]:
                        j = Y * W + X
                        rilievo[j] = max(rilievo[j], -h)
for i in range(N):
    if rilievo[i]:
        height[i] = max(abs(height[i]) if height[i] > 0 else 20, rilievo[i])

# biomi mancanti (contorno, fiumi, timbri): dal vicino più prossimo
q = deque(i for i in range(N) if biome[i] >= 0 and not acqua[i])
while q:
    i = q.popleft()
    x, y = i % W, i // W
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        X, Y = x + dx, y + dy
        if 0 <= X < W and 0 <= Y < H:
            j = Y * W + X
            if biome[j] < 0:
                biome[j] = biome[i]
                q.append(j)
for i in range(N):
    if biome[i] < 0:
        biome[i] = 4

# regni: la tinta di regni.png rispetto al terreno
world = json.load(open(f"{cartella}/world.json", encoding="utf-8"))
regni = [k for k in world["kingdoms"] if k["id"] != "selvagge"]
kcol = [hx(k["color"]) for k in regni]
BORDER = hx("7a1830")
kingdom = [-1] * N
for y in range(H):
    for x in range(W):
        i = y * W + x
        if acqua[i]:
            kingdom[i] = 0
            continue
        c, r = tp[x, y], rp[x, y]
        if r == BORDER or c in (OUTLINE, SHALLOW) or c in COLLINA or c in MONTE or c == SNOW:
            continue
        if r == c:
            kingdom[i] = 0
            continue
        t = tuple((r[k] - 0.6 * c[k]) / 0.4 for k in range(3))
        best = min(range(len(kcol)), key=lambda k: sum((t[j] - kcol[k][j]) ** 2 for j in range(3)))
        kingdom[i] = best + 1
q = deque(i for i in range(N) if kingdom[i] >= 0 and not acqua[i])
while q:
    i = q.popleft()
    x, y = i % W, i // W
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        X, Y = x + dx, y + dy
        if 0 <= X < W and 0 <= Y < H:
            j = Y * W + X
            if kingdom[j] < 0:
                kingdom[j] = kingdom[i]
                q.append(j)
kingdom = [max(0, k) for k in kingdom]

world["kingdoms"] = regni + [k for k in world["kingdoms"] if k["id"] == "selvagge"]
world["biomes"] = biomi_json()
world["grid"] = {
    "w": W, "h": H, "levels": LIVELLI,
    "note": "RLE: simbolo (valore 0-63 nell'alfabeto) + ripetizioni. regno 0 = terre selvagge, poi l'ordine di kingdoms.",
    "alphabet": "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz!#$%&()*+,./",
    "height": codifica(height), "biome": codifica(biome), "kingdom": codifica(kingdom), "river": codifica(river),
}
json.dump(world, open(f"{cartella}/world.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
from collections import Counter
print("biomi", Counter(biome).most_common())
print("regni", Counter(kingdom).most_common())
print("fiumi", sum(river), "alti", sum(1 for h in height if h >= LIVELLI["high"]), "monti", sum(1 for h in height if h >= LIVELLI["mountain"]))
print("dimensioni", {k: len(world["grid"][k]) for k in ("height", "biome", "kingdom", "river")})
