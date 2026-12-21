"""Prova del terreno "in qualità sprite": 8x8 pixel per cella, texture per bioma, luce dal rilievo,
acqua a fasce con schiuma, fiumi sottili, decorazioni PixelLab (tools/mappa/decori/) e icone dei luoghi.
Solo anteprima: se piace, l'algoritmo passa in TerrainPainter (C#) e nell'editor (JS).
uso: python3 tools/mappa/prova_hd.py x0 y0 w h uscita.png
"""
import json
import os
import sys

import numpy as np
np.seterr(over="ignore")
import warnings
warnings.filterwarnings("ignore")
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from griglia import decodifica  # noqa: E402

QUI = os.path.dirname(os.path.abspath(__file__))
MAPPA = os.path.join(QUI, "..", "..", "Assets", "_Project", "Resources", "Map")
S = 8
x0, y0, cw, ch, uscita = int(sys.argv[1]), int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]), sys.argv[5]

world = json.load(open(os.path.join(MAPPA, "world.json"), encoding="utf-8"))
G = world["grid"]
W, H = G["w"], G["h"]
L = G["levels"]
hgt = np.array(decodifica(G["height"], W * H), np.float32).reshape(H, W)
bio = np.array(decodifica(G["biome"], W * H), np.int32).reshape(H, W)
riv = np.array(decodifica(G["river"], W * H), np.uint8).reshape(H, W)
BIOMES = world["biomes"]

# Ritaglio con un margine (per sfumature e ombre), poi si taglia.
M = 6
cx0, cy0 = max(0, x0 - M), max(0, y0 - M)
cx1, cy1 = min(W, x0 + cw + M), min(H, y0 + ch + M)
hgt, bio, riv = hgt[cy0:cy1, cx0:cx1], bio[cy0:cy1, cx0:cx1], riv[cy0:cy1, cx0:cx1]
CH, CW = hgt.shape
PH, PW = CH * S, CW * S


def hash2(x, y, s):
    h = (x.astype(np.uint32) * np.uint32(374761393) + y.astype(np.uint32) * np.uint32(668265263) + np.uint32(s) * np.uint32(2246822519))
    h = (h ^ (h >> np.uint32(13))) * np.uint32(1274126177)
    return h ^ (h >> np.uint32(16))


def vnoise(px, py, f, s):
    """Rumore a valori (0-1) con interpolazione morbida; coordinate assolute in pixel, così è continuo tra ritagli."""
    fx, fy = px * f, py * f
    ix, iy = np.floor(fx).astype(np.int64), np.floor(fy).astype(np.int64)
    tx, ty = fx - ix, fy - iy
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)

    def v(a, b):
        return hash2(a & 0xffffffff, b & 0xffffffff, s).astype(np.float64) / 4294967296.0
    a = v(ix, iy) + (v(ix + 1, iy) - v(ix, iy)) * tx
    b = v(ix, iy + 1) + (v(ix + 1, iy + 1) - v(ix, iy + 1)) * tx
    return a + (b - a) * ty


yy, xx = np.mgrid[0:PH, 0:PW]
ax, ay = xx + cx0 * S, yy + cy0 * S  # pixel assoluti
# Coordinate in celle, deformate dal rumore: i bordi tra biomi e la costa diventano organici.
wx = (vnoise(ax, ay, 1 / 22, 11) - 0.5) * 1.5 + (vnoise(ax, ay, 1 / 7, 12) - 0.5) * 0.5
wy = (vnoise(ax, ay, 1 / 22, 13) - 0.5) * 1.5 + (vnoise(ax, ay, 1 / 7, 14) - 0.5) * 0.5
u = (xx + 0.5) / S - 0.5 + wx
v = (yy + 0.5) / S - 0.5 + wy
ui = np.clip(np.rint(u), 0, CW - 1).astype(int)
vi = np.clip(np.rint(v), 0, CH - 1).astype(int)
B = bio[vi, ui]

land_c = (hgt >= L["sea"]).astype(np.float32)
land = ndimage.map_coordinates(land_c, [np.clip(v, 0, CH - 1), np.clip(u, 0, CW - 1)], order=1, mode="nearest") >= 0.5
# Altezza liscia a pixel, con un po' di rumore per le pendici.
hs = ndimage.zoom(ndimage.gaussian_filter(hgt, 1.0), S, order=1)[:PH, :PW]
hilly = np.clip((hs - L["hill"] + 4) / 8, 0, 1)
hs = hs + (vnoise(ax, ay, 1 / 5, 21) - 0.5) * 3 + (vnoise(ax, ay, 1 / 11, 22) - 0.5) * 22 * hilly

BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0
bay = BAYER[yy % 4, xx % 4]

# ---------- texture dei biomi: 4 toni (scuro, medio, chiaro, accento) ----------
PAL = {
    "deserto": ["b89a58", "d4b36c", "e6c886", "a8844a"],
    "brulla": ["9a8a66", "b2a27c", "c4b690", "7e6e50"],
    "savana": ["a09a46", "b8b052", "ccc46a", "8a7a3a"],
    "prateria": ["4e7a32", "65913c", "7ca84a", "9ab85a"],
    "boscaglia": ["44702c", "587f34", "6c923e", "86a04a"],
    "bosco": ["2e5426", "3c6a2e", "4c7a36", "5e8a3e"],
    "giungla": ["22501e", "2e6426", "3c7a2c", "4c8a34"],
    "foresta_umida": ["2a4e32", "36603a", "446e42", "547e4a"],
    "taiga": ["324a3e", "3e5a48", "4c6a54", "5c7a62"],
    "tundra": ["7e8a7e", "929e90", "a6b0a2", "6a7468"],
    "ghiacciaio": ["c6d2e0", "dce6f0", "f0f4fa", "a8b8cc"],
    "palude": ["3a4e3a", "4a5e44", "5a6e4e", "2e4a4a"],
    "corrotta": ["3a2e48", "4a3a5a", "5a4a6a", "7a3a6a"],
    "mare": ["2f4a8a", "2f4a8a", "2f4a8a", "2f4a8a"],
}


def hx(s):
    return np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)], np.float32)


pal = np.zeros((len(BIOMES), 4, 3), np.float32)
for i, b in enumerate(BIOMES):
    pal[i] = [hx(c) for c in PAL.get(b["id"], PAL["prateria"])]

tex = vnoise(ax, ay, 1 / 6, 31) * 0.6 + vnoise(ax, ay, 1 / 2.5, 32) * 0.4
tone = np.clip((tex + (bay - 0.5) * 0.35) * 3.2 - 0.6, 0, 2).astype(int)  # 0 scuro, 1 medio, 2 chiaro
col = pal[B, tone]
# dettagli: ciuffi (accento) sparsi, onde nel deserto, pozze in palude
spark = hash2(ax, ay, 41).astype(np.float64) / 4294967296.0
ids = np.array([b["id"] for b in BIOMES])
idb = ids[B]
acc = (spark < 0.035) & np.isin(idb, ["prateria", "boscaglia", "savana", "bosco", "foresta_umida", "taiga", "giungla"])
col[acc] = pal[B, 3][acc]
dune = np.isin(idb, ["deserto"]) & (np.sin((ax * 0.35 + ay * 0.9) + vnoise(ax, ay, 1 / 10, 42) * 6) > 0.85)
col[dune] = pal[B, 0][dune]
pozza = (idb == "palude") & (vnoise(ax, ay, 1 / 4, 43) > 0.72)
col[pozza] = hx("2c4458")
corr = (idb == "corrotta") & (spark < 0.02)
col[corr] = pal[B, 3][corr]

# ---------- luce dal rilievo (da nord-ovest), a gradini con dithering ----------
gy, gx = np.gradient(ndimage.gaussian_filter(hs, 2.0))
shade = -(gx + gy) * 0.55
lv = np.clip(np.floor(shade * 2.2 + bay * 1.0 + 0.0), -2, 2)
col = col * (1 + lv[..., None] * 0.11)
# più alto = un filo più chiaro e freddo
col = col * (1 + np.clip((hs - L["hill"]) / 40, 0, 0.25)[..., None])

# ---------- fiumi: linee sottili tra i centri delle celle di fiume ----------
riv_px = np.zeros((PH, PW), bool)
ry, rx = np.nonzero(riv)
cells = set(zip(rx.tolist(), ry.tolist()))
from PIL import ImageDraw  # noqa: E402
rimg = Image.new("L", (PW, PH), 0)
dr = ImageDraw.Draw(rimg)
for (x, y) in cells:
    for dx, dy in ((1, 0), (0, 1), (1, 1), (1, -1)):
        if (x + dx, y + dy) in cells:
            if dx and dy and ((x + dx, y) in cells or (x, y + dy) in cells):
                continue
            px0 = x * S + S / 2 + (vnoise(np.array(x * S), np.array(y * S), 1 / 9, 51) - 0.5) * 3
            py0 = y * S + S / 2 + (vnoise(np.array(x * S), np.array(y * S), 1 / 9, 52) - 0.5) * 3
            px1 = (x + dx) * S + S / 2 + (vnoise(np.array((x + dx) * S), np.array((y + dy) * S), 1 / 9, 51) - 0.5) * 3
            py1 = (y + dy) * S + S / 2 + (vnoise(np.array((x + dx) * S), np.array((y + dy) * S), 1 / 9, 52) - 0.5) * 3
            dr.line([(float(px0), float(py0)), (float(px1), float(py1))], fill=255, width=2)
riv_px = (np.array(rimg) > 0) & land
bank = ndimage.binary_dilation(riv_px) & ~riv_px & land
col[bank] *= 0.78
col[riv_px] = hx("3e6cb0")

# ---------- acqua ----------
dist = ndimage.distance_transform_edt(~land)
deep = np.clip(dist / 26, 0, 1)
wtone = np.clip(np.floor(deep * 4 + (bay - 0.5) * 0.9), 0, 3).astype(int)
WPAL = np.array([hx("3e66b4"), hx("33569c"), hx("2a4684"), hx("22386c")])
water = WPAL[wtone]
# ombra della costa a sud-est della terra (luce da nord-ovest)
shadow_src = np.roll(np.roll(land, 3, 0), 3, 1)
water[shadow_src & ~land] *= 0.78
foam = (~land) & (dist <= 2.2) & (vnoise(ax, ay, 1 / 3, 61) > 0.38)
water[foam] = hx("8eb2e6")
foam2 = (~land) & (dist > 4) & (dist < 6) & (vnoise(ax, ay, 1 / 5, 62) > 0.8)
water[foam2] = hx("4a78c4")
glint = (~land) & (dist > 9) & (spark < 0.0025)
water[glint] = hx("7a9ad8")
col = np.where(land[..., None], col, water)
# contorno scuro sulla costa
edge = land & ~ndimage.binary_erosion(land)
col[edge] = hx("1a1220")
img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB").convert("RGBA")

# ---------- decorazioni ----------
DEC = os.path.join(QUI, "decori")


def dec(n):
    p = os.path.join(DEC, n + ".png")
    return Image.open(p).convert("RGBA") if os.path.exists(p) else None


SPR = {k: dec(k) for k in ["montagna_a", "montagna_b", "montagna_c", "montagna_neve_a", "montagna_neve_b", "collina_a", "collina_b",
                           "collina_secca", "roccia", "latifoglia_a", "latifoglia_b", "conifera_a", "conifera_b", "giungla", "morto",
                           "canne", "cactus"]}
TREES = {"boscaglia": ["latifoglia_a", "latifoglia_b"], "bosco": ["latifoglia_a", "latifoglia_b"], "giungla": ["giungla"],
         "foresta_umida": ["conifera_a", "conifera_b", "latifoglia_b"], "taiga": ["conifera_a", "conifera_b"],
         "palude": ["morto", "canne"], "corrotta": ["morto"]}
items = []
land_cells = hgt >= L["sea"]
coast_c = land_cells & ~ndimage.binary_erosion(land_cells)
for y in range(CH):
    for x in range(CW):
        if not land_cells[y, x] or coast_c[y, x]:
            continue
        hv = hgt[y, x]
        b = BIOMES[bio[y, x]]["id"]
        r = hash2(np.array(x + cx0), np.array(y + cy0), 71) / 4294967296.0
        r2 = int(hash2(np.array(x + cx0), np.array(y + cy0), 72))
        jx = int(hash2(np.array(x + cx0), np.array(y + cy0), 73) % 5) - 2
        jy = int(hash2(np.array(x + cx0), np.array(y + cy0), 74) % 5) - 2
        bx, by = x * S + S // 2 + int(jx), y * S + S // 2 + int(jy)
        name = None
        if hv >= L["mountain"]:
            if (x + cx0) % 4 == ((y + cy0) // 3) % 4 * 0 and (y + cy0) % 3 == 0:
                snow = hv >= L["snow"] or b in ("ghiacciaio", "tundra")
                name = ["montagna_neve_a", "montagna_neve_b"][r2 % 2] if snow else ["montagna_a", "montagna_b", "montagna_c"][r2 % 3]
        elif hv >= L["hill"]:
            # Le colline verdi si fanno con luce e ombra; solo quelle secche hanno uno sprite, rado.
            if (x + cx0) % 5 == 0 and (y + cy0) % 4 == 0 and r < 0.35 and b in ("deserto", "brulla", "savana", "tundra"):
                name = "collina_secca"
        if name is None and riv[y, x] == 0 and b in TREES and r < (0.55 if b not in ("palude", "corrotta") else 0.18):
            if (x + y) % 2 == 0 or b == "giungla":
                opts = TREES[b]
                name = opts[r2 % len(opts)]
        if name is None and b in ("brulla", "tundra", "deserto") and r < 0.03:
            name = "roccia" if b != "deserto" or r2 % 2 else "cactus"
        if name and SPR.get(name) is not None:
            items.append((by, bx, name))
items.sort()
for by, bx, name in items:
    sp = SPR[name]
    img.alpha_composite(sp, (bx - sp.width // 2, by - sp.height + 4 + (4 if sp.width >= 48 else 0)))

# ---------- strade e luoghi ----------
sites = {s["id"]: s for s in world["sites"]}
rd = ImageDraw.Draw(img)
for r in world["roads"]:
    a, b = sites.get(r[0]), sites.get(r[1])
    if not a or not b:
        continue
    pa = ((a["x"] - cx0) * S + S / 2, (a["y"] - cy0) * S + S / 2)
    pb = ((b["x"] - cx0) * S + S / 2, (b["y"] - cy0) * S + S / 2)
    n = int(max(abs(pb[0] - pa[0]), abs(pb[1] - pa[1])) / 3) + 1
    for k in range(n):
        if len(r) > 2 and r[2] and k % 2:
            continue
        t = k / n
        p = (pa[0] + (pb[0] - pa[0]) * t, pa[1] + (pb[1] - pa[1]) * t)
        rd.rectangle([p[0] - 1, p[1] - 1, p[0], p[1]], fill=(220, 225, 240, 200) if len(r) > 2 and r[2] else (92, 64, 38, 230))
atl = Image.open(os.path.join(MAPPA, "siti.png")).convert("RGBA")
cell = world["icons"]["cell"]
for s in sorted(world["sites"], key=lambda s: s["y"]):
    m = world["icons"]["map"].get(s["type"], {})
    c = m.get(s["race"]) or m.get("*") or next(iter(m.values()))
    ic = atl.crop((c[0] * cell, c[1] * cell, c[0] * cell + cell, c[1] * cell + cell))
    img.alpha_composite(ic, (int((s["x"] - cx0) * S + S / 2 - cell / 2), int((s["y"] - cy0) * S + S / 2 - cell * 0.7)))

ox, oy = (x0 - cx0) * S, (y0 - cy0) * S
img.crop((ox, oy, ox + cw * S, oy + ch * S)).convert("RGB").save(uscita)
print(uscita, cw * S, ch * S, len(items), "decorazioni")
