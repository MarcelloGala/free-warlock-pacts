"""Rifinisce quello che arriva da PixelLab per l'inventario, senza nuove generazioni. Si può rilanciare quante volte si vuole.

  - icone: toglie le cornici che PixelLab ha disegnato attorno ad alcune (la cornice la mette la casella) e le righe perse sui bordi;
  - caselle: da "inventario-caselle" fa cornici da 72x72, larghe quanto basta per un'icona da 64, allungando solo i lati;
  - nicchia del personaggio: dimezzata, perché PixelLab disegna la UI con pixel grandi 2x2;
  - finestra, scheda, linguette e barra: dimezzate e ridotte ai quattro angoli più un pixel in mezzo, che PixelFrame allunga
    (i lati restano lisci, senza crepe stirate);
  - bottoni dei menu (MenuKit.cs): "bottone" e "bottone-rosso" dalle tavole pulsanti e notifiche, più quelli accesi e quelli sotto il mouse.

Nel gioco tutto si disegna ingrandito di un numero intero di volte (PixelIcon.cs): niente pixel deformati a schermo intero.
Uso: python3 tools/ui/pulisci_icone.py
"""
import json, os, shutil
from collections import Counter
from PIL import Image
from mezzi import dimezza, PIXEL

ICONE = os.path.join(PIXEL, "icone")
GREZZE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "icone", "grezze")
USCITA = os.path.join(PIXEL, "inventario")
LATO, ANGOLO = 72, 13

# quanto è spessa la cornice da togliere
CORNICI = {n: 7 for n in ("deflagrazione ragnatela filo-che-tira morso-affamato ronzio seta-addosso voce-alle-spalle marchio-della-preda bozzolo-di-spine otto-zampe "
                          "tre-nodi filo-vivo passo-nel-sogno zampe-di-ragno tela-d-ombra taglia-il-filo doppi-nel-buio cosa-che-striscia nessuno-si-ricorda stesso-incubo spinta "
                          "rialza strappo preghiera movimento sali-livello magia-chiusa").split()}
RIGHE = ["stocco", "alabarda", "arco-lungo", "tridente"]


def senza_cornice(im, bordo):
    im = im.copy(); px = im.load(); w, h = im.size
    x0, y0, x1, y1 = im.getbbox()
    for y in range(h):
        for x in range(w):
            if x < x0 + bordo or y < y0 + bordo or x >= x1 - bordo or y >= y1 - bordo: px[x, y] = (0, 0, 0, 0)
    return im


def senza_righe(im):
    """Cancella le righe nere sottili e lunghe: un pixel scuro con il vuoto da entrambi i lati, per almeno 12 pixel di fila."""
    im = im.copy(); px = im.load(); w, h = im.size
    def scuro(x, y): return px[x, y][3] > 0 and sum(px[x, y][:3]) < 90
    def vuoto(x, y): return not (0 <= x < w and 0 <= y < h) or px[x, y][3] == 0
    via = set()
    for dx, dy in ((1, 0), (0, 1)):
        for a in range(h if dx else w):
            fila = []
            for b in range((w if dx else h) + 1):
                x, y = (b, a) if dx else (a, b)
                if x < w and y < h and scuro(x, y) and vuoto(x - dy, y - dx) and vuoto(x + dy, y + dx): fila.append((x, y)); continue
                if len(fila) >= 12: via.update(fila)
                fila = []
    for p in via: px[p] = (0, 0, 0, 0)
    # gli angoli delle righe restano soli: via anche quelli
    for y in range(h):
        for x in range(w):
            if px[x, y][3] and sum(not vuoto(x + i, y + j) for i in (-1, 0, 1) for j in (-1, 0, 1)) <= 2: px[x, y] = (0, 0, 0, 0)
    return im


def allarga(im, ripeti):
    """Una casella di LATO x LATO: gli angoli restano com'erano, i lati si allungano (o si ripetono, se hanno un disegno)."""
    w, h = im.size
    def indice(i, lungo):
        if i < ANGOLO: return i
        if i >= LATO - ANGOLO: return lungo - (LATO - i)
        dentro = lungo - 2 * ANGOLO
        if ripeti: return ANGOLO + (i - ANGOLO) % dentro
        return ANGOLO + (i - ANGOLO) * dentro // (LATO - 2 * ANGOLO)
    out = Image.new("RGBA", (LATO, LATO)); po = out.load(); px = im.load()
    for y in range(LATO):
        for x in range(LATO): po[x, y] = px[indice(x, w), indice(y, h)]
    return out


def un_pixel_su_due(im, dx, dy):
    """Come dimezza, ma prende sempre lo stesso pixel di ogni blocco: i filetti d'oro, sfalsati rispetto ai blocchi, restano interi."""
    im = im.convert("RGBA"); im = im.crop(im.getbbox()); px = im.load()
    out = Image.new("RGBA", ((im.width - dx) // 2, (im.height - dy) // 2))
    for y in range(out.height):
        for x in range(out.width): out.putpixel((x, y), px[2 * x + dx, 2 * y + dy])
    return out


def quattro_angoli(im, a):
    """Gli angoli larghi a, e in mezzo un pixel solo: il colore più frequente di ogni riga o colonna del lato."""
    im = im.crop(im.getbbox()); w, h = im.size; px = im.load()
    out = Image.new("RGBA", (2 * a + 1, 2 * a + 1))
    for x in (0, 1):
        for y in (0, 1): out.paste(im.crop((x * (w - a), y * (h - a), x * (w - a) + a, y * (h - a) + a)), (x * (a + 1), y * (a + 1)))
    solito = lambda punti: Counter(px[p] for p in punti).most_common(1)[0][0]
    for i in range(a):
        out.putpixel((a, i), solito((x, i) for x in range(a, w - a))); out.putpixel((a, 2 * a - i), solito((x, h - 1 - i) for x in range(a, w - a)))
        out.putpixel((i, a), solito((i, y) for y in range(a, h - a))); out.putpixel((2 * a - i, a), solito((w - 1 - i, y) for y in range(a, h - a)))
    out.putpixel((a, a), solito((x, y) for x in range(a, w - a) for y in range(a, h - a)))
    return out


def sotto_il_mouse(im):
    """Lo stesso disegno, un po' più chiaro e verso il viola."""
    im = im.copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a: px[x, y] = (min(255, int(r * 1.15) + 14), min(255, int(g * 1.1) + 8), min(255, int(b * 1.2) + 26), a)
    return im


def main():
    os.makedirs(GREZZE, exist_ok=True); os.makedirs(USCITA, exist_ok=True)
    for f in sorted(os.listdir(ICONE)):
        if not f.endswith(".png"): continue
        n = f[:-4]
        if n not in CORNICI and n not in RIGHE: continue
        grezza = os.path.join(GREZZE, f)
        if not os.path.exists(grezza): shutil.copy(os.path.join(ICONE, f), grezza)
        im = Image.open(grezza).convert("RGBA")
        (senza_cornice(im, CORNICI[n]) if n in CORNICI else senza_righe(im)).save(os.path.join(ICONE, f))
    for n in ("casella", "casella-rara", "casella-leggendaria", "casella-magia", "casella-chiusa", "casella-presa", "posto"):
        im = dimezza(Image.open(os.path.join(PIXEL, "inventario-caselle", n + ".png")))
        im = im.crop(im.getbbox())
        allarga(im, n == "casella-magia").save(os.path.join(USCITA, n + ".png")); print(n, im.size)
    cornice = lambda n: Image.open(os.path.join(PIXEL, "inventario-cornici", n + ".png"))
    un_pixel_su_due(cornice("nicchia"), 0, 1).save(os.path.join(USCITA, "nicchia.png"))
    for n, angolo, dx, dy in (("finestra", 30, 0, 0), ("scheda", 24, 1, 1), ("linguetta", 7, 0, 0), ("linguetta-accesa", 8, 0, 0), ("barra-esperienza", 7, 0, 0)):
        im = quattro_angoli(un_pixel_su_due(cornice(n), dx, dy), angolo)
        # Il filetto destro della scheda cade fra due blocchi: è lo specchio del sinistro.
        if n == "scheda": im.paste(im.crop((0, 0, angolo, im.height)).transpose(Image.FLIP_LEFT_RIGHT), (angolo + 1, 0))
        im.save(os.path.join(USCITA, n + ".png"))
    tavola = lambda t, n: Image.open(os.path.join(PIXEL, t, n + ".png"))
    for n, im, angolo in (("bottone", tavola("pulsanti", "btn-small"), 9), ("bottone-acceso", cornice("linguetta-accesa"), 8), ("bottone-rosso", tavola("notifiche", "notifica-urgente"), 11)):
        im = quattro_angoli(un_pixel_su_due(im, 0, 0), angolo)
        im.save(os.path.join(USCITA, n + ".png")); sotto_il_mouse(im).save(os.path.join(USCITA, n + "-sopra.png"))


if __name__ == "__main__": main()
