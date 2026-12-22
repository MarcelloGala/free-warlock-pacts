"""Stati dei pulsanti fatti dal codice partendo dal pezzo normale: tengono tutti i dettagli e non costano generazioni.
  hover    = un po' più chiaro e un bordo che brilla
  pressed  = più scuro e spostato di 1 pixel in basso
  disabled = grigio e spento
  selected = bordo dorato acceso
"""
from PIL import Image, ImageEnhance, ImageChops, ImageFilter

ORO = (233, 196, 106)
VIOLA = (170, 140, 255)

def _bordo(im, colore, forza):
    a = im.getchannel("A")
    dentro = a.filter(ImageFilter.MinFilter(3))
    anello = ImageChops.subtract(a, dentro)
    luce = Image.new("RGBA", im.size, colore + (0,))
    luce.putalpha(anello.point(lambda v: int(v * forza)))
    out = im.copy(); out.alpha_composite(luce); return out

def stato(im, nome):
    im = im.convert("RGBA")
    a = im.getchannel("A")
    rgb = im.convert("RGB")
    if nome == "hover":
        out = ImageEnhance.Brightness(rgb).enhance(1.18).convert("RGBA"); out.putalpha(a)
        return _bordo(out, VIOLA, 0.7)
    if nome == "pressed":
        out = ImageEnhance.Brightness(rgb).enhance(0.78).convert("RGBA"); out.putalpha(a)
        giu = Image.new("RGBA", im.size, (0, 0, 0, 0)); giu.paste(out, (0, 1)); return giu
    if nome == "disabled":
        g = ImageEnhance.Color(rgb).enhance(0.12)
        g = ImageEnhance.Brightness(g).enhance(0.7).convert("RGBA"); g.putalpha(a.point(lambda v: int(v * 0.85)))
        return g
    if nome == "selected":
        return _bordo(im, ORO, 1.0)
    return im
