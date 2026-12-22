"""Scrive Assets/_Project/Resources/UI/FwpPixel.uss: le cornici pixel art (PixelLab) sopra FwpStyles.uss.

Regole che evitano cornici stirate o sfocate:
  - nessun rimpicciolimento in Unity (-unity-slice-scale 1): i pezzi piccoli usano le versioni
    dimezzate fatte da tools/ui/mezzi.py, i pannelli grandi l'immagine intera;
  - 9-slice largo quanto gli angoli decorati;
  - pulsanti con cornici semplici: niente gemme o fregi al centro sotto la scritta;
  - padding almeno quanto il bordo, così il testo non lo tocca.
Uso: python tools/ui/mezzi.py && python tools/ui/costruisci_uss.py
"""
import os
from PIL import Image

QUI = os.path.dirname(os.path.abspath(__file__))
RADICE = os.path.abspath(os.path.join(QUI, "..", ".."))
RES = os.path.join(RADICE, "Assets", "_Project", "Resources")
PIXEL = os.path.join(RES, "UI", "Pixel")
USCITA = os.path.join(RES, "UI", "FwpPixel.uss")

# selettore -> pezzo (tavola/file senza .png), stati, padding?, frazione del lato corto per il 9-slice
VOCI = [
    (".panel",          "pannelli/cornice-piccola",          [], False, 0.22),
    (".topbar",         "barra-negozio/barra__mezzo",        [], False, 0.45),
    (".shopbar",        "barra-negozio/barra__mezzo",        [], False, 0.45),
    (".clock",          "barra-negozio/potere__mezzo",     [], True, 0.36),
    (".power",          "barra-negozio/potere__mezzo",       [], True, 0.36),
    (".btn",            "pulsanti/btn__mezzo",               ["hover", "pressed", "disabled"], True, 0.36),
    (".btn--pri",       "pulsanti/tab-on__mezzo",            ["hover", "pressed", "disabled"], False, 0.36),
    (".btn--bad",       "notifiche/notifica-urgente__mezzo", ["hover", "pressed", "disabled"], False, 0.3),
    (".btn--gold",      "notifiche/evento-oro__mezzo",       ["hover", "pressed", "disabled"], False, 0.3),
    (".btn--small",     "pulsanti/btn-small__mezzo",         ["hover", "pressed", "disabled"], False, 0.36),
    (".btn--on",        "pulsanti/tab-on__mezzo",            [], False, 0.36),
    (".altar",          "pannelli/cornice-piccola",          [], False, 0.22),
    (".plea",           "lord/supplica__mezzo",              [], True, 0.3),
    (".modal",          "pannelli/cornice-grande",           [], False, 0.14),
    (".answer",         "pulsanti/btn__mezzo",               ["hover"], True, 0.36),
    (".whisper-card",   "pannelli/cornice-piccola",          [], True, 0.22),
    (".mark-card",      "pannelli/cornice-piccola",          [], True, 0.22),
    (".notif",          "pannelli/cornice-piccola",          [], True, 0.22),
    (".notif--urgent",  "notifiche/notifica-urgente__mezzo", [], False, 0.3),
    (".ev",             "notifiche/evento__mezzo",           [], True, 0.3),
    (".ev--gold",       "notifiche/evento-oro__mezzo",       [], False, 0.3),
    (".battle-banner",  "notifiche/evento__mezzo",           [], True, 0.3),
    (".bubble",         "battaglia/fumetto__mezzo",          [], True, 0.36),
    (".title-btn",      "titolo/menu__mezzo",                ["hover", "pressed"], False, 0.36),
    (".slot",           "titolo/slot",                       [], True, 0.12),
    (".map-legend",     "notifiche/evento__mezzo",           [], True, 0.3),
]
SELEZIONATO = {".answer": ".choice--on", ".slot": ".slot--on"}
ICONE = ["patti", "benedizioni", "missioni", "evocazioni", "sigilli", "opere"]
PSEUDO = {"hover": ":hover", "pressed": ":active", "disabled": ":disabled"}

def esiste(p): return os.path.exists(os.path.join(PIXEL, p + ".png"))

def risorsa(p): return f'resource("UI/Pixel/{p}")'

def stato_di(p, s):
    q = f"{p}__{s}"
    return q if esiste(q) else None

def main():
    righe = ["/* Generato da tools/ui/costruisci_uss.py: non modificare a mano. Cornici pixel art sopra FwpStyles.uss. */", ""]
    for sel, p, stati, pad, frazione in VOCI:
        if not esiste(p):
            print("manca", p); continue
        w, h = Image.open(os.path.join(PIXEL, p + ".png")).size
        s = max(4, min(26, round(min(w, h) * frazione)))
        corpo = [f"background-image: {risorsa(p)};", "background-color: rgba(0, 0, 0, 0);",
                 f"-unity-slice-left: {s};", f"-unity-slice-right: {s};", f"-unity-slice-top: {s};", f"-unity-slice-bottom: {s};",
                 "-unity-slice-scale: 1px;", "border-width: 0;", "border-radius: 0;"]
        if pad:
            v = max(4, min(10, s - 2)); o = max(8, min(16, s + 2))
            corpo.append(f"padding: {v}px {o}px {v}px {o}px;")
        righe.append(sel + " { " + " ".join(corpo) + " }")
        for st in stati:
            f = stato_di(p, st)
            if f: righe.append(f"{sel}{PSEUDO[st]} {{ background-image: {risorsa(f)}; }}")
        if sel in SELEZIONATO:
            f = stato_di(p, "selected")
            if f: righe.append(f"{SELEZIONATO[sel]} {{ background-image: {risorsa(f)}; }}")
        righe.append("")
    righe.append("/* icone del negozio: disegno intero in alto, nome sotto senza sovrapporsi */")
    for n in ICONE:
        p = f"barra-negozio/ico-{n}"
        if not esiste(p): continue
        righe.append(f"#shop-{n} {{ background-image: {risorsa(p)}; background-color: rgba(0, 0, 0, 0); border-width: 0; "
                     "background-size: 48px 48px; background-position-x: center; background-position-y: top 2px; background-repeat: no-repeat no-repeat; }")
        for st in ("hover", "pressed"):
            f = stato_di(p, st)
            if f: righe.append(f"#shop-{n}{PSEUDO[st]} {{ background-image: {risorsa(f)}; }}")
    righe += ["",
              ".shopbar { height: 84px; }",
              ".shop-ico { min-width: 68px; width: 68px; height: 70px; font-size: 11px; -unity-text-align: lower-center; padding: 0 0 2px 0; margin: 0 3px; }",
              "/* altezze minime: la cornice non viene schiacciata */",
              ".btn { min-height: 26px; }",
              ".btn--small { min-height: 24px; padding: 3px 9px; }",
              ".panel { padding: 14px; }",
              ".topbar { padding: 4px 12px; }"]
    with open(USCITA, "w", encoding="utf-8") as f:
        f.write("\n".join(righe) + "\n")
    print("scritto", os.path.relpath(USCITA, RADICE))

if __name__ == "__main__":
    main()
