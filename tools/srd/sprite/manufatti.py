"""Costruisce prompt_manufatti.csv: reliquie e manufatti come oggetti singoli (icone 64x64, senza animazione).
Le prime 9 sono quelle già nel gioco; le altre sono proposte per ricompense future (nomi provvisori).
Uso: python3 -I tools/srd/sprite/manufatti.py"""
import csv, os

QUI = os.path.dirname(os.path.abspath(__file__))
STILE = "dark fantasy pixel art item icon, single object, centered, dark outline, limited palette, simple shading, transparent background"

MANUFATTI = [
    # già nel gioco: oggetti delle missioni reliquia (Simulation.Relics.cs)
    ("ri1", "La campana annegata", "nel gioco", "small bronze bell covered in barnacles and green verdigris, dripping seawater, a frayed rope tied to the top"),
    ("ri2", "Il calice delle offerte", "nel gioco", "ornate golden chalice overflowing with a dark red liquid, engraved with tiny praying figures"),
    ("ri3", "La lingua del profeta", "nel gioco", "withered grey tongue resting on a small purple cushion, wrapped in a gold thread, faint whispering glow"),
    ("ri4", "L'altare spezzato", "nel gioco", "half of a broken black stone altar, carved with runes, candle wax dripping down its cracked edge"),
    ("ri5", "L'occhio del gigante", "nel gioco", "huge milky eyeball with a golden iris, set in a ring of iron claws, veins visible, staring"),
    ("ri6", "Il cuore di palude", "nel gioco", "dark green heart made of mud and roots, still beating, small glowing marsh lights around it"),
    # già nel gioco: reliquie del Lord (GameState.Relic)
    ("altare", "Altare delle offerte", "nel gioco", "small stone offering altar with coins, bones and lit candles on it, faint golden aura"),
    ("occhio", "Occhio insonne", "nel gioco", "glass sphere holding an open blue eye that never closes, on a tarnished silver stand"),
    ("sussurro", "Sussurro rassicurante", "nel gioco", "pale seashell with a soft violet glow, tiny wisps of breath curling out of it"),
    # proposte per ricompense future
    ("m01", "Corona di cenere", "proposta", "crown made of charred black wood with glowing ember cracks, ash falling from it"),
    ("m02", "Fuso della Tessitrice", "proposta", "silver spindle wound with glowing violet dream thread"),
    ("m03", "Chiave immota", "proposta", "heavy iron key covered in frost, with a frozen blue gem in the bow"),
    ("m04", "Dente del Divoratore", "proposta", "huge curved yellowed fang with gold coins fused into its root"),
    ("m05", "Lanterna dei dannati", "proposta", "rusty iron lantern with tiny screaming faces trapped in green ghostly flame"),
    ("m06", "Specchio senza riflesso", "proposta", "oval hand mirror with a black frame, its glass showing only swirling darkness"),
    ("m07", "Spada del giuramento infranto", "proposta", "longsword snapped in half, the blade engraved with a broken oath, dried blood on the hilt"),
    ("m08", "Libro delle firme", "proposta", "thick leather tome sealed with chains, signatures in red ink spilling out from the pages"),
    ("m09", "Anello del patto", "proposta", "gold ring set with a small horned skull, a faint red glow"),
    ("m10", "Clessidra rubata", "proposta", "hourglass with black sand flowing upward, frame of twisted bone"),
    ("m11", "Maschera del falso volto", "proposta", "porcelain mask with a perfect smile, a thin crack across one eye"),
    ("m12", "Sigillo spezzato", "proposta", "round wax seal of red wax with an eldritch rune, split in two"),
    ("m13", "Pugnale del primo sangue", "proposta", "curved obsidian dagger with a blood-red gem pommel"),
    ("m14", "Tamburo di pelle di drago", "proposta", "small war drum covered in red dragon scales, bone drumsticks"),
    ("m15", "Bussola del destino", "proposta", "brass compass whose needle is a tiny pointing finger, glowing faintly"),
    ("m16", "Calderone della fame", "proposta", "black iron cauldron bubbling with a glowing orange stew, bones on the rim"),
    ("m17", "Piuma del corvo bianco", "proposta", "long white raven feather with silver tips, floating with a soft glow"),
    ("m18", "Scettro del re senza terra", "proposta", "tarnished golden scepter with an empty socket where a gem was"),
    ("m19", "Catena del servo", "proposta", "length of heavy rusted chain ending in an open shackle with runes"),
    ("m20", "Fiala di lacrime di stella", "proposta", "small crystal vial filled with glittering starlight liquid"),
    ("m21", "Elmo del caduto", "proposta", "dented knight helmet with a cracked visor, a dried flower stuck in it"),
    ("m22", "Uovo di pietra", "proposta", "large grey stone egg with glowing orange cracks, warm to the touch"),
    ("m23", "Arpa delle ninnenanne", "proposta", "small golden harp with strings made of pale moonlight"),
    ("m24", "Teschio parlante", "proposta", "yellowed human skull with candle on top and a jaw slightly open, green eye glow"),
    ("m25", "Mappa che cambia", "proposta", "rolled parchment map with ink lines that seem to move, wax-sealed"),
    ("m26", "Scudo della rocca", "proposta", "round dwarven shield of iron and stone with a carved mountain emblem"),
    ("m27", "Totem di Zannarossa", "proposta", "wooden orc totem with red painted tusks and feathers"),
    ("m28", "Foglia d'argento di Selvamara", "proposta", "large silver leaf that glows softly, elven runes on its veins"),
    ("m29", "Ingranaggio vivo", "proposta", "brass gear with a tiny glowing heart at its center, ticking"),
    ("m30", "Seme dell'ultimo raccolto", "proposta", "single golden seed sprouting a tiny black flower"),
]

def main():
    righe = [{"id": f"manufatto-{i}", "gruppo": "manufatto", "nome": n, "stato": st, "riquadro": 64,
              "prompt": f"{d}, {STILE}"} for i, n, st, d in MANUFATTI]
    out = os.path.join(QUI, "prompt_manufatti.csv")
    with open(out, "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=list(righe[0].keys())); w.writeheader(); w.writerows(righe)
    print(len(righe), "->", out)

if __name__ == "__main__":
    main()
