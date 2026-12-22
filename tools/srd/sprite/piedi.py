"""Aggiunge a sprites_index.json "foot": le righe vuote sotto i piedi in ogni striscia (il minimo tra i frame).
Il gioco abbassa lo sprite di tanto, così i piedi toccano il punto dove sta il personaggio (e la sua ombra).
Uso: python3 piedi.py   (lo chiama anche genera_pixellab.salva per gli sprite nuovi)"""
import json, os
from PIL import Image

QUI = os.path.dirname(os.path.abspath(__file__))
SPRITES = os.path.abspath(os.path.join(QUI, "..", "..", "..", "Assets", "_Project", "Resources", "Sprites"))
INDICE = os.path.join(SPRITES, "sprites_index.json")

def piede(img, frames):
    """Righe trasparenti in fondo, le meno tra tutti i frame."""
    a = img.convert("RGBA").split()[3]
    fw = img.width // max(1, frames)
    pad = img.height
    for k in range(frames):
        bb = a.crop((k * fw, 0, (k + 1) * fw, img.height)).point(lambda v: 255 if v > 40 else 0).getbbox()
        if bb: pad = min(pad, img.height - bb[3])
    return 0 if pad == img.height else pad

def main():
    indice = json.load(open(INDICE))
    for e in indice:
        p = os.path.join(SPRITES, e["file"])
        if os.path.exists(p): e["foot"] = piede(Image.open(p), e.get("frames", 1))
    json.dump(indice, open(INDICE, "w"), indent=1, ensure_ascii=False)
    print(len(indice), "strisce")

if __name__ == "__main__":
    main()
