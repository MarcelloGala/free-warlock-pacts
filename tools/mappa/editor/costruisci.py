"""Crea l'editor pronto da aprire: editor.html con dentro world.json e le immagini di Resources/Map.
uso: python tools/mappa/editor/costruisci.py [uscita.html]
"""
import base64
import json
import os
import sys

qui = os.path.dirname(os.path.abspath(__file__))
radice = os.path.abspath(os.path.join(qui, "..", "..", ".."))
mappa = os.path.join(radice, "Assets", "_Project", "Resources", "Map")
uscita = sys.argv[1] if len(sys.argv) > 1 else os.path.join(qui, "editor-mappa.html")

html = open(os.path.join(qui, "editor.html"), encoding="utf-8").read()
mondo = json.dumps(json.load(open(os.path.join(mappa, "world.json"), encoding="utf-8")), ensure_ascii=False, separators=(",", ":"))
mondo = mondo.replace("<", "\\u003c")


def png(nome):
    return "data:image/png;base64," + base64.b64encode(open(os.path.join(mappa, nome), "rb").read()).decode()


decori = {n[:-4]: png(os.path.join("decori", n)) for n in sorted(os.listdir(os.path.join(mappa, "decori"))) if n.endswith(".png")}
html = html.replace("{/*DECORI*/}", json.dumps(decori)).replace("/*ALBERI_HD*/", png("alberi_hd.png"))
html = html.replace("/*MONDO*/", mondo).replace("/*SITI*/", png("siti.png")).replace("/*ALBERI*/", png("alberi.png"))
open(uscita, "w", encoding="utf-8").write(html)
print(uscita, len(html) // 1024, "KB")
