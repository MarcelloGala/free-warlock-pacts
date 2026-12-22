"""Scrive Assets/_Project/Resources/UI/FwpPixel.uss dalle tavole generate (Resources/UI/Pixel/*/indice.json).

Ogni pezzo con un "ruolo" diventa lo sfondo 9-slice delle classi del gioco che lo usano;
gli stati (mouse sopra, premuto, disattivato, selezionato) diventano :hover, :active, :disabled
e le classi "--on". Il foglio va caricato DOPO FwpStyles.uss, così vince sugli stili piatti.

Uso: python tools/ui/costruisci_uss.py
"""
import json, os
from PIL import Image

QUI = os.path.dirname(os.path.abspath(__file__))
RADICE = os.path.abspath(os.path.join(QUI, "..", ".."))
RES = os.path.join(RADICE, "Assets", "_Project", "Resources")
PIXEL = os.path.join(RES, "UI", "Pixel")
USCITA = os.path.join(RES, "UI", "FwpPixel.uss")
SCALA = 0.5   # i pezzi sono disegnati a circa il doppio della grandezza a cui li mostra la UI

# ruolo del pezzo -> selettori del gioco. "icona": immagine intera adattata, senza 9-slice.
# "bordi": tiene i bordi colorati del gioco (es. rarità delle carte).
RUOLI = [
    ("panel", [".panel"], {}),
    ("topbar shopbar", [".topbar", ".shopbar"], {}),
    ("clock", [".clock"], {"pad": True}),
    ("power", [".power"], {"pad": True}),
    ("btn", [".btn"], {"pad": True}),
    ("btn--pri", [".btn--pri"], {}),
    ("btn--bad", [".btn--bad"], {}),
    ("btn--gold", [".btn--gold"], {}),
    ("btn--small", [".btn--small"], {}),
    ("tab--on", [".btn--on"], {}),
    ("shop-patti", ["#shop-patti"], {"icona": True}),
    ("shop-benedizioni", ["#shop-benedizioni"], {"icona": True}),
    ("shop-missioni", ["#shop-missioni"], {"icona": True}),
    ("shop-evocazioni", ["#shop-evocazioni"], {"icona": True}),
    ("shop-sigilli", ["#shop-sigilli"], {"icona": True}),
    ("shop-opere", ["#shop-opere"], {"icona": True}),
    ("lord-portrait", [".lord-portrait"], {"icona": True}),
    ("altar", [".altar"], {}),
    ("plea", [".plea"], {"pad": True}),
    ("modal", [".modal"], {}),
    ("answer", [".answer"], {"pad": True}),
    ("whisper-card", [".whisper-card"], {"pad": True}),
    ("card", [".card"], {"pad": True, "bordi": True}),
    ("mark-card", [".mark-card"], {"pad": True}),
    ("notif", [".notif"], {"pad": True}),
    ("notif--urgent", [".notif--urgent"], {}),
    ("ev", [".ev"], {"pad": True}),
    ("ev--gold", [".ev--gold"], {}),
    ("battle-banner", [".battle-banner"], {"pad": True}),
    ("bubble", [".bubble"], {"pad": True, "testo": "#e8e4f0"}),
    ("title-btn", [".title-btn"], {}),
    ("slot", [".slot"], {"pad": True}),
    ("map-legend", [".map-legend"], {"pad": True}),
]
PSEUDO = {"hover": ":hover", "pressed": ":active", "disabled": ":disabled"}
SELEZIONATO = {".answer": ".choice--on", ".slot": ".slot--on", ".card": ".card--on"}

def raccogli():
    """ruolo -> (tavola, pezzo, voce, fattore tela->pixel); vince il primo pezzo per ruolo."""
    out = {}
    for tav in sorted(os.listdir(PIXEL)):
        p = os.path.join(PIXEL, tav, "indice.json")
        if not os.path.exists(p): continue
        ind = json.load(open(p, encoding="utf-8"))
        for elem, voce in ind["pezzi"].items():
            r = voce.get("ruolo")
            if r and r not in out and "normale" in voce["stati"]:
                out[r] = (tav, elem, voce)
    return out

def risorsa(tav, file):
    return f'resource("UI/Pixel/{tav}/{os.path.splitext(file)[0]}")'

def regola(sel, corpo):
    return sel + " { " + " ".join(corpo) + " }"

def main():
    pezzi = raccogli()
    righe = ["/* Generato da tools/ui/costruisci_uss.py: non modificare a mano. Sfondi pixel art PixelLab sopra FwpStyles.uss. */", ""]
    mancano = []
    for ruolo, selettori, opz in RUOLI:
        if ruolo not in pezzi:
            mancano.append(ruolo); continue
        tav, elem, voce = pezzi[ruolo]
        im = Image.open(os.path.join(PIXEL, tav, voce["stati"]["normale"]))
        w, h = im.size
        corpo = [f"background-image: {risorsa(tav, voce['stati']['normale'])};", "background-color: rgba(0, 0, 0, 0);"]
        if opz.get("icona"):
            corpo.append("-unity-background-scale-mode: scale-to-fit;")
        else:
            ns = voce.get("nine_slice") or {}
            s = max(4, min(24, round(min(w, h) * 0.3)))
            l, r, t, b = (ns.get("left", s), ns.get("right", s), ns.get("top", s), ns.get("bottom", s))
            corpo += [f"-unity-slice-left: {l};", f"-unity-slice-right: {r};", f"-unity-slice-top: {t};", f"-unity-slice-bottom: {b};",
                      f"-unity-slice-scale: {SCALA}px;"]
            if opz.get("pad"):
                m = (voce.get("testo") or {}).get("m")
                if m:
                    corpo.append(f"padding: {max(4, round(m[1] * SCALA + 2))}px {max(6, round(m[2] * SCALA + 2))}px {max(4, round(m[3] * SCALA + 2))}px {max(6, round(m[0] * SCALA + 2))}px;")
        if not opz.get("bordi"):
            corpo += ["border-width: 0;", "border-radius: 0;"]
        if opz.get("testo"):
            corpo.append(f"color: {opz['testo']};")
        for sel in selettori:
            righe.append(regola(sel, corpo))
            for stato, ps in PSEUDO.items():
                if stato in voce["stati"]:
                    righe.append(regola(sel + ps, [f"background-image: {risorsa(tav, voce['stati'][stato])};"]))
            if "selected" in voce["stati"] and sel in SELEZIONATO:
                righe.append(regola(sel + SELEZIONATO[sel], [f"background-image: {risorsa(tav, voce['stati']['selected'])};"]))
        righe.append("")
    # La barra del negozio ospita icone quadrate con la scritta sotto.
    righe += ["/* icone del negozio: quadrate, scritta piccola in basso */",
              ".shopbar { height: 76px; }",
              ".shop-ico { min-width: 64px; width: 64px; height: 64px; font-size: 10px; -unity-text-align: lower-center; padding: 0 0 3px 0; margin: 0 4px; }",
              ".shop-ico:hover { -unity-background-image-tint-color: rgb(255, 236, 200); }",
              ".shop-ico:active { -unity-background-image-tint-color: rgb(190, 180, 200); }"]
    with open(USCITA, "w", encoding="utf-8") as f:
        f.write("\n".join(righe) + "\n")
    print(f"scritto {os.path.relpath(USCITA, RADICE)}: {len(RUOLI) - len(mancano)} ruoli" + (f", mancano: {', '.join(mancano)}" if mancano else ""))

if __name__ == "__main__":
    main()
