"""Scrive Resources/UI/FwpFonts.uss: i caratteri scelti (proposta A, stile Octopath).

Testo normale = Crimson Pro Regular (messo sulla radice da GameController).
Titoli = Cinzel Bold. Le classi in grassetto o corsivo di FwpStyles.uss prendono
il file vero di Crimson Pro (Bold / Italic) invece del grassetto finto di Unity.
Rilanciare dopo aver aggiunto classi a FwpStyles.uss.
"""
import re
from pathlib import Path

UI = Path(__file__).resolve().parents[2] / "Assets/_Project/Resources/UI"
TITOLI = [".panel-title", ".modal-title", ".shop-title", ".title-logo", ".select-title",
          ".intro-title", ".preview-name", ".lord-name", ".item-title", ".region-label",
          ".region-label--hover", ".card-name", ".hero-pick-name", ".slot-lord",
          ".notif-title", ".campfire-name", ".statbox-value"]
PULSANTI = [".btn", ".title-btn", ".select-go", ".shop-ico"]
PICCOLI = [".region-label--small"]  # Cinzel sotto i 12px non si legge

def font(nome):
    return f'-unity-font-definition: resource("Fonts/{nome}"); -unity-font-style: normal;'

uss = (UI / "FwpStyles.uss").read_text(encoding="utf-8")
righe = ["/* Generato da tools/ui/costruisci_font.py: non modificare a mano. */"]
visti = set()
for sel, corpo in re.findall(r"^([^{}\n]+?)\s*\{([^}]*)\}", uss, re.M):
    sel = sel.strip()
    if sel in TITOLI or sel in PICCOLI or sel in PULSANTI:
        continue
    if "-unity-font-style: bold" in corpo and "italic" not in corpo:
        righe.append(f"{sel} {{ {font('CrimsonPro-Bold')} }}")
    elif "-unity-font-style: italic" in corpo:
        righe.append(f"{sel} {{ {font('CrimsonPro-Italic')} }}")
    elif "-unity-font-style: bold-and-italic" in corpo:
        righe.append(f"{sel} {{ {font('CrimsonPro-Bold')} }}")
for sel in PULSANTI:
    righe.append(f"{sel} {{ {font('CrimsonPro-SemiBold')} }}")
for sel in TITOLI:
    righe.append(f"{sel} {{ {font('Cinzel-Bold')} }}")
for sel in PICCOLI:
    righe.append(f"{sel} {{ {font('CrimsonPro-SemiBold')} }}")
(UI / "FwpFonts.uss").write_text("\n".join(righe) + "\n", encoding="utf-8")
print("scritto", UI / "FwpFonts.uss", len(righe) - 1, "regole")
