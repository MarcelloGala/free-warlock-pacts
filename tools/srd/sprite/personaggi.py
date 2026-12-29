"""Costruisce prompt_personaggi.csv: avventurieri, popolani, warlock, notabili e re del mondo.
Combina razza x ruolo x sesso; ogni pezzo è una descrizione originale. Tutti a 48x48, di lato, rivolti a destra.
Uso: python3 -I tools/srd/sprite/personaggi.py"""
import csv, os

QUI = os.path.dirname(os.path.abspath(__file__))
STILE = "dark fantasy pixel art game sprite, single character, full body, side view facing right, dark outline, limited palette, simple shading, transparent background"

# Le 8 razze dei regni (Resources/Map/world.json).
RAZZE = {
    "umani": ("umano", "umana", "human {s} with {pelle} skin", ["fair", "olive", "tan", "dark brown"]),
    "nani": ("nano", "nana", "stocky short dwarf {s} with a thick braided beard and broad shoulders", ["ruddy", "tan", "pale", "brown"]),
    "elfi": ("elfo", "elfa", "slender tall elf {s} with long pointed ears and fine features", ["pale", "golden", "light brown", "dark"]),
    "halfling": ("halfling", "halfling", "small cheerful halfling {s} with curly hair and bare hairy feet", ["rosy", "tan", "olive", "brown"]),
    "gnomi": ("gnomo", "gnoma", "tiny gnome {s} with a big nose, bright eyes and wild hair", ["pale", "tan", "light brown", "brown"]),
    "dragonidi": ("dragonide", "dragonide", "tall dragonborn {s} with a scaly reptilian dragon head, no hair, small horns", ["bronze-scaled", "red-scaled", "blue-scaled", "green-scaled"]),
    "tiefling": ("tiefling", "tiefling", "tiefling {s} with curved horns, a thin devilish tail and solid-colored eyes", ["crimson", "purple", "ashen grey", "deep blue"]),
    "orchi": ("orco", "orca", "muscular half-orc {s} with small tusks, heavy brow and rough features", ["grey-green", "olive", "grey", "dark green"]),
}
# La barba dei nani vale per i maschi: alle donne naniche diamo trecce.
SESSI = {"m": ("man", "male"), "f": ("woman", "female")}

CLASSI = {
    "guerriero": ("Guerriero", "Guerriera", "fighter in dented chainmail with a kite shield and a longsword, battle-worn"),
    "paladino": ("Paladino", "Paladina", "paladin in shining plate armor with a holy sun symbol on the tabard, warhammer and shield"),
    "barbaro": ("Barbaro", "Barbara", "barbarian with fur cloak, bare scarred arms, war paint, huge two-handed axe"),
    "ranger": ("Ranger", "Ranger", "ranger in a green hooded cloak and leather armor, longbow and quiver, short sword at the hip"),
    "ladro": ("Ladro", "Ladra", "rogue in dark close-fitting leathers, hood and face scarf, two daggers"),
    "chierico": ("Chierico", "Chierica", "cleric in white and grey vestments over chainmail, mace and a glowing holy symbol"),
    "mago": ("Mago", "Maga", "wizard in long blue robes with arcane runes, pointed hat, wooden staff and spellbook"),
    "bardo": ("Bardo", "Barda", "bard in colorful slashed doublet and feathered cap, lute on the back, rapier"),
}

# I warlock portano il segno del loro Lord (Lords/LordCatalog.cs).
LORD = {
    "divoratore": ("del Divoratore", "warlock touched by a hungry god: gaunt cheeks, ragged ochre cloak, golden teeth, a bone-and-coin amulet, faint orange glow in the eyes, clawed rune on the palm"),
    "tessitrice": ("della Tessitrice", "warlock touched by a dream goddess: pale lilac robes with silver thread, glowing violet eyes, butterfly-shaped veil, wisps of mist around the hands"),
    "cenere": ("del Re di Cenere", "warlock touched by a king of ash: soot-stained red coat, smoldering embers on the shoulders, cracked burning skin on one arm, ash crown mark on the brow"),
    "custode": ("del Custode", "warlock touched by an unmoving guardian: grey stone-like patches on the skin, heavy hooded cloak, still cold blue eyes, a key-shaped pendant, frost on the fingertips"),
}

NOTABILI = {
    "popolano": ("Popolano", "Popolana", "simple villager in a patched brown tunic and trousers, worn boots, a satchel"),
    "mercante": ("Mercante", "Mercante", "wealthy merchant in a rich green and gold coat, purse of coins at the belt, ledger under the arm, rings on fingers"),
    "prete": ("Vescovo", "Badessa", "high priest in tall mitre and white and red vestments, golden crozier staff, stern holy look"),
    "signore": ("Signore", "Signora", "castle lord in a fur-trimmed cloak over fine armor, family crest on the chest, sword at the side, proud"),
}

# Un sovrano per ogni regno: nome del regno, razza, aspetto.
RE = [
    ("vallargento", "Regno di Vallargento", "umani", "m", "old human king with a silver crown, white beard, royal blue mantle with ermine, scepter"),
    ("khazdur", "Rocca di Khazdur", "nani", "m", "dwarf king with a heavy iron crown, long braided red beard with gold rings, rune-carved armor, great hammer"),
    ("brago", "Principato di Brago", "tiefling", "f", "tiefling princess with long black horns adorned with gold, dark crimson gown, cruel smile, jeweled dagger"),
    ("scagliarossa", "Clan Scagliarossa", "dragonidi", "m", "red dragonborn warchief with a crown of horns and bones, scarred scales, heavy red armor, greatsword"),
    ("giuncheto", "Signoria del Giuncheto", "tiefling", "m", "purple tiefling lord in reed-green silk robes, long curled horns, holding a lantern and a cane"),
    ("ingranaggi", "Contea degli Ingranaggi", "gnomi", "f", "gnome countess with brass goggles on her head, gear-shaped crown, leather apron over a fancy dress, clockwork scepter"),
    ("pratoquieto", "Colli di Pratoquieto", "halfling", "f", "halfling queen in a flower crown, plump and kind, green and yellow dress, wooden staff with a lantern"),
    ("zannarossa", "Orda di Zannarossa", "orchi", "m", "huge orc khan with big tusks, bone crown, red war paint, furs and spiked armor, enormous cleaver"),
    ("selvamara", "Reame di Selvamara", "elfi", "f", "ageless elf queen with a crown of silver leaves, long white hair, flowing green gown, bow of white wood"),
    ("marinalta", "Marca di Marinalta", "umani", "m", "human sea margrave with a tricorne crown, weathered face, navy coat with gold buttons, cutlass"),
]

# I 4 Lord (Lords/LordCatalog.cs): ritratto frontale 128x128, solo idle lungo, per il pannello in basso a destra.
STILE_LORD = "dark fantasy pixel art, eldritch god portrait, front view facing the viewer, upper body filling the frame, dark outline, limited palette, dramatic shading, transparent background"
LORDS = [
    ("divoratore", "Il Divoratore", "ancient bloated eldritch god of hunger and greed, enormous mouth splitting its torso lined with rows of golden teeth, many small hungry eyes, ochre and rust colored skin, gold coins and bones sinking into its flesh, spindly clawed arms reaching forward, orange glow from inside the mouth"),
    ("tessitrice", "La Tessitrice di Sogni", "ancient spider goddess in the shape of a regal adult woman, pale face with two glowing violet eyes and six tiny ones on the forehead, long black hair, crown of thin gold needles, floor-length high-collared black gown with crimson lining and gold web embroidery, black spider legs with crimson tips arching from her back, cobweb lace sleeves, one finger near her lips as if whispering, a small spindle of glowing violet thread in the other hand"),
    ("re_di_cenere", "Il Re di Cenere", "towering eldritch king of fury and change, a body of cracked black charcoal with molten orange veins, a crown of burning embers, blazing white eyes, mantle of smoke and falling ash, one hand holding a broken scepter of fire"),
    ("custode", "Il Custode Immoto", "colossal silent eldritch guardian of fear and stasis, a hooded figure of grey stone and frost, no face only a dark void with one cold blue eye, chains and keys hanging from its robes, hands clasped over a great iron lock, icy mist at its base"),
]

def razza(r, sesso, k):
    m, f, testo, pelli = RAZZE[r]
    pelle = pelli[k % len(pelli)]
    s = SESSI[sesso][0]
    t = testo.format(s=s, pelle=pelle)
    if r == "nani" and sesso == "f":
        t = "stocky short dwarf woman with thick braided hair and broad shoulders"
    if r != "umani":
        t += f", {pelle} skin" if "scaled" not in pelle else f", {pelle}"
    return t, (m if sesso == "m" else f)

def riga(id_, gruppo, nome, prompt, corpo="mannequin"):
    return {"id": id_, "gruppo": gruppo, "nome": nome, "riquadro": 48, "corpo": corpo,
            "attacco": "weapon", "prompt": f"{prompt}, {STILE}"}

def main():
    righe = []
    for i, r in enumerate(RAZZE):
        for j, s in enumerate(SESSI):
            # la carnagione cambia da un personaggio all'altro, non solo per razza
            for x, (c, (cm, cf, testo)) in enumerate(CLASSI.items()):
                corpo_r, nome_r = razza(r, s, i + j + x)
                righe.append(riga(f"avv-{c}-{r}-{s}", "avventuriero", f"{cm if s == 'm' else cf} {nome_r}", f"{corpo_r}, {testo}"))
            for x, (l, (nome_l, testo)) in enumerate(LORD.items()):
                corpo_r, nome_r = razza(r, s, i + j + x + 1)
                righe.append(riga(f"warlock-{l}-{r}-{s}", "warlock", f"Warlock {nome_l} ({nome_r})", f"{corpo_r}, {testo}"))
            for x, (n, (nm, nf, testo)) in enumerate(NOTABILI.items()):
                corpo_r, nome_r = razza(r, s, i + j + x + 2)
                righe.append(riga(f"{n}-{r}-{s}", "notabile" if n != "popolano" else "popolano",
                                  f"{nm if s == 'm' else nf} {nome_r}", f"{corpo_r}, {testo}"))
    for id_, regno, r, s, testo in RE:
        righe.append(riga(f"sovrano-{id_}", "sovrano", f"Sovrano: {regno}", testo))
    for id_, nome, testo in LORDS:
        righe.append({"id": f"lord-{id_}", "gruppo": "lord", "nome": nome, "riquadro": 128, "corpo": "custom",
                      "attacco": "", "prompt": f"{testo}, {STILE_LORD}"})
    out = os.path.join(QUI, "prompt_personaggi.csv")
    with open(out, "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=list(righe[0].keys())); w.writeheader(); w.writerows(righe)
    from collections import Counter
    print(len(righe), dict(Counter(r["gruppo"] for r in righe)), "->", out)

if __name__ == "__main__":
    main()
