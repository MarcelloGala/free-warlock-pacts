"""Trova i pezzi disegnati in una tavola (zone non trasparenti collegate) senza dipendenze esterne."""
from PIL import Image

def componenti(percorso, min_area=150, unisci=2):
    im = Image.open(percorso).convert("RGBA")
    W, H = im.size
    al = im.getchannel("A").load()
    pieno = [[al[x, y] > 0 for x in range(W)] for y in range(H)]
    # allarga di `unisci` pixel per unire bordi spezzati
    if unisci:
        g = [[False] * W for _ in range(H)]
        for y in range(H):
            for x in range(W):
                if pieno[y][x]:
                    for yy in range(max(0, y - unisci), min(H, y + unisci + 1)):
                        r = g[yy]
                        for xx in range(max(0, x - unisci), min(W, x + unisci + 1)): r[xx] = True
    else:
        g = pieno
    visto = [[False] * W for _ in range(H)]
    out = []
    for y0 in range(H):
        for x0 in range(W):
            if g[y0][x0] and not visto[y0][x0]:
                pila = [(x0, y0)]; visto[y0][x0] = True
                x1 = x2 = x0; y1 = y2 = y0; n = 0
                while pila:
                    x, y = pila.pop(); n += 1
                    x1 = min(x1, x); x2 = max(x2, x); y1 = min(y1, y); y2 = max(y2, y)
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        xx, yy = x + dx, y + dy
                        if 0 <= xx < W and 0 <= yy < H and g[yy][xx] and not visto[yy][xx]:
                            visto[yy][xx] = True; pila.append((xx, yy))
                if n >= min_area:
                    # togli l'allargamento
                    out.append({"x": x1 + unisci, "y": y1 + unisci, "width": x2 - x1 + 1 - 2 * unisci, "height": y2 - y1 + 1 - 2 * unisci})
    return out
