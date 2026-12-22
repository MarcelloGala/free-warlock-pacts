"""Versioni a metà grandezza dei pezzi piccoli (pulsanti, barre, righe), senza nuove generazioni.

PixelLab disegna la UI con "pixel" grandi 2x2: dimezzando blocco per blocco il disegno resta identico
ma diventa abbastanza piccolo da stare in un pulsante alto 26 px con i bordi a grandezza vera,
invece di farlo rimpicciolire a Unity (che deformava e sfocava le cornici).
Scrive <pezzo>__mezzo.png e <pezzo>__mezzo__<stato>.png accanto agli originali.
"""
import json, os, sys
from collections import Counter
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stati_codice import stato as fai_stato

PIXEL = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Resources", "UI", "Pixel"))

# tavola/pezzo da dimezzare
PEZZI = ["pulsanti/btn", "pulsanti/btn-small", "pulsanti/tab-on", "notifiche/notifica-urgente", "notifiche/evento",
         "notifiche/evento-oro", "notifiche/etichetta", "barra-negozio/orologio", "barra-negozio/potere",
         "barra-negozio/barra", "dialoghi/risposta", "lord/supplica", "titolo/menu", "battaglia/fumetto"]
STATI = ["hover", "pressed", "disabled", "selected"]

def dimezza(im):
    im = im.convert("RGBA"); w, h = im.size; px = im.load()
    out = Image.new("RGBA", (w // 2, h // 2)); po = out.load()
    for y in range(h // 2):
        for x in range(w // 2):
            b = [px[2 * x + i, 2 * y + j] for i in (0, 1) for j in (0, 1)]
            c = Counter(b).most_common()
            if c[0][1] >= 3: po[x, y] = c[0][0]
            else:
                pieni = [p for p in b if p[3] > 127]
                po[x, y] = min(pieni, key=lambda p: p[0] + p[1] + p[2]) if pieni else (0, 0, 0, 0)
    return out

def main():
    for n in PEZZI:
        tav, elem = n.split("/")
        cart = os.path.join(PIXEL, tav)
        base = dimezza(Image.open(os.path.join(cart, elem + ".png")))
        base.save(os.path.join(cart, elem + "__mezzo.png"))
        for s in STATI:
            fai_stato(base, s).save(os.path.join(cart, f"{elem}__mezzo__{s}.png"))
        print(n, base.size)

if __name__ == "__main__":
    main()
