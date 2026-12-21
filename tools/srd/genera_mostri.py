"""Converte i mostri dell'SRD 5.1 (monsters-srd51.json, dal pacchetto npm dnd5-srd) in
Assets/_Project/Scripts/Core/Combat/SrdMonsters.g.cs. Uso: python3 tools/srd/genera_mostri.py"""
import json, math, os, re, sys
sys.path.insert(0, os.path.dirname(__file__))
from nomi_it import nome_it, AZIONI

HERE = os.path.dirname(__file__)
OUT = os.path.join(HERE, "../../Assets/_Project/Scripts/Core/Combat/SrdMonsters.g.cs")
XP = {0: 10, 0.125: 25, 0.25: 50, 0.5: 100, 1: 200, 2: 450, 3: 700, 4: 1100, 5: 1800, 6: 2300, 7: 2900, 8: 3900, 9: 5000,
      10: 5900, 11: 7200, 12: 8400, 13: 10000, 14: 11500, 15: 13000, 16: 15000, 17: 18000, 18: 20000, 19: 22000, 20: 25000,
      21: 33000, 22: 41000, 23: 50000, 24: 62000, 25: 75000, 26: 90000, 27: 105000, 28: 120000, 29: 135000, 30: 155000}
NUM = {"one": 1, "two": 2, "three": 3, "four": 4, "five": 5, "six": 6}
VALLE, CRIPTA, PORTO, BOSCO, CITTA, MONTI, PALUDE, ROVINE = 1, 2, 4, 8, 16, 32, 64, 128

PACIFICI = {"Commoner", "Noble", "Camel", "Cat", "Deer", "Draft Horse", "Mule", "Pony", "Riding Horse", "Goat", "Frog", "Lizard",
            "Sea Horse", "Owl", "Hawk", "Raven", "Bat", "Crab", "Elk", "Weasel", "Badger", "Eagle", "Vulture", "Octopus", "Jackal",
            "Baboon", "Shrieker", "Awakened Shrub", "Giant Sea Horse", "Pseudodragon", "Homunculus", "Warhorse", "Mastiff",
            "Giant Goat", "Giant Owl", "Giant Elk", "Pegasus", "Unicorn", "Couatl", "Deva", "Planetar", "Solar", "Sprite",
            "Acolyte", "Priest", "Druid", "Guard", "Knight", "Tribal Warrior", "Scout", "Giant Eagle", "Hippogriff", "Elephant",
            "Blink Dog", "Spy", "Rat", "Spider", "Scorpion", "Poisonous Snake", "Flying Snake", "Giant Fire Beetle"}
# Luoghi per nome (vince sul tipo).
ACQUA = {"Aboleth", "Dragon Turtle", "Giant Octopus", "Giant Shark", "Hunter Shark", "Killer Whale", "Kraken", "Merfolk", "Merrow",
         "Plesiosaurus", "Quipper", "Reef Shark", "Sahuagin", "Sea Hag", "Swarm of Quippers", "Water Elemental", "Giant Crab", "Chuul"}
LUOGHI = {
    "Bandit": VALLE | PORTO | BOSCO, "Bandit Captain": VALLE | PORTO | BOSCO, "Thug": CITTA | PORTO, "Spy": CITTA,
    "Assassin": CITTA, "Cultist": CITTA | CRIPTA | ROVINE, "Cult Fanatic": CITTA | CRIPTA | ROVINE, "Mage": CITTA | ROVINE,
    "Archmage": CITTA | ROVINE, "Gladiator": CITTA, "Veteran": VALLE | CITTA, "Berserker": MONTI | VALLE,
    "Half-Red Dragon Veteran": MONTI, "Drow": CRIPTA, "Duergar": CRIPTA | MONTI, "Deep Gnome (Svirfneblin)": CRIPTA,
    "Goblin": BOSCO | VALLE | CRIPTA | ROVINE, "Hobgoblin": VALLE | ROVINE, "Bugbear": BOSCO | CRIPTA, "Kobold": CRIPTA | MONTI | ROVINE,
    "Orc": VALLE | MONTI, "Gnoll": VALLE, "Ogre": MONTI | VALLE | BOSCO, "Troll": MONTI | PALUDE | BOSCO, "Lizardfolk": PALUDE,
    "Grimlock": CRIPTA, "Wererat": CITTA | CRIPTA, "Werewolf": BOSCO | VALLE, "Wereboar": BOSCO, "Weretiger": BOSCO, "Werebear": BOSCO | MONTI,
    "Green Hag": PALUDE | BOSCO, "Night Hag": PALUDE | ROVINE, "Harpy": MONTI | PORTO, "Lamia": VALLE | ROVINE, "Medusa": ROVINE,
    "Basilisk": MONTI | CRIPTA, "Cockatrice": VALLE | BOSCO, "Gorgon": VALLE, "Manticore": MONTI, "Chimera": MONTI,
    "Griffon": MONTI, "Wyvern": MONTI, "Roc": MONTI, "Owlbear": BOSCO, "Ankheg": VALLE, "Bulette": VALLE | MONTI,
    "Hydra": PALUDE, "Shambling Mound": PALUDE, "Will-o'-Wisp": PALUDE, "Violet Fungus": CRIPTA, "Treant": BOSCO, "Awakened Tree": BOSCO,
    "Dryad": BOSCO, "Satyr": BOSCO, "Centaur": BOSCO | VALLE, "Ettercap": BOSCO, "Giant Spider": BOSCO | CRIPTA,
    "Phase Spider": BOSCO | CRIPTA, "Drider": CRIPTA, "Rust Monster": CRIPTA, "Mimic": CRIPTA | ROVINE, "Roper": CRIPTA,
    "Purple Worm": CRIPTA | MONTI, "Remorhaz": MONTI, "Behir": CRIPTA | MONTI, "Carrion Crawler": CRIPTA, "Otyugh": CRIPTA | CITTA,
    "Gargoyle": ROVINE | CITTA, "Minotaur": ROVINE | CRIPTA, "Ettin": MONTI | VALLE, "Hill Giant": VALLE | MONTI,
    "Death Dog": VALLE | ROVINE, "Hell Hound": ROVINE | MONTI, "Nightmare": ROVINE, "Winter Wolf": MONTI, "Worg": BOSCO | VALLE,
    "Dire Wolf": BOSCO | MONTI, "Wolf": BOSCO | VALLE | MONTI, "Giant Rat": CITTA | CRIPTA, "Giant Rat (Diseased)": CITTA | CRIPTA,
    "Swarm of Rats": CITTA | CRIPTA, "Swarm of Bats": CRIPTA, "Swarm of Ravens": VALLE | ROVINE, "Stirge": PALUDE | CRIPTA,
    "Crocodile": PALUDE, "Giant Crocodile": PALUDE, "Giant Frog": PALUDE, "Giant Toad": PALUDE, "Constrictor Snake": PALUDE | BOSCO,
    "Giant Constrictor Snake": PALUDE | BOSCO, "Giant Poisonous Snake": PALUDE | BOSCO, "Swarm of Poisonous Snakes": PALUDE,
    "Swarm of Insects": PALUDE | BOSCO, "Swarm of Wasps": BOSCO, "Swarm of Beetles": CRIPTA, "Swarm of Centipedes": CRIPTA,
    "Swarm of Spiders": CRIPTA | BOSCO, "Giant Centipede": CRIPTA, "Giant Wasp": BOSCO, "Giant Scorpion": VALLE,
    "Brown Bear": BOSCO | MONTI, "Black Bear": BOSCO, "Cave Bear": MONTI | CRIPTA, "Polar Bear": MONTI, "Boar": BOSCO, "Giant Boar": BOSCO,
    "Lion": VALLE, "Tiger": BOSCO, "Panther": BOSCO, "Saber-Toothed Tiger": MONTI, "Ape": BOSCO, "Giant Ape": BOSCO,
    "Mammoth": MONTI, "Rhinoceros": VALLE, "Triceratops": VALLE, "Tyrannosaurus Rex": VALLE | BOSCO, "Axe Beak": VALLE,
    "Giant Hyena": VALLE, "Hyena": VALLE, "Giant Badger": BOSCO, "Giant Weasel": BOSCO, "Giant Lizard": CRIPTA | PALUDE,
    "Giant Bat": CRIPTA, "Giant Vulture": VALLE | MONTI, "Blood Hawk": MONTI, "Giant Wolf Spider": BOSCO | VALLE,
    "Darkmantle": CRIPTA, "Cloaker": CRIPTA, "Grick": CRIPTA, "Gibbering Mouther": CRIPTA, "Doppelganger": CITTA,
    "Rakshasa": CITTA, "Oni": MONTI | BOSCO, "Vampire": CITTA | ROVINE, "Vampire Spawn": CITTA | ROVINE,
    "Imp": CITTA | CRIPTA, "Quasit": CRIPTA | ROVINE, "Succubus/Incubus": CITTA, "Gelatinous Cube": CRIPTA,
    "Animated Armor": ROVINE, "Flying Sword": ROVINE, "Rug of Smothering": ROVINE | CITTA, "Shield Guardian": ROVINE,
    "Salamander": MONTI, "Azer": MONTI, "Magmin": MONTI, "Xorn": CRIPTA | MONTI, "Invisible Stalker": MONTI | CITTA,
    "Minotaur Skeleton": ROVINE | CRIPTA, "Warhorse Skeleton": ROVINE, "Ogre Zombie": ROVINE | PALUDE,
}
TIPO = {"undead": CRIPTA | ROVINE, "fiend": CRIPTA | ROVINE, "elemental": MONTI | ROVINE, "giant": MONTI, "construct": ROVINE | CRIPTA,
        "ooze": CRIPTA, "plant": BOSCO | PALUDE, "fey": BOSCO, "aberration": CRIPTA, "monstrosity": MONTI | CRIPTA,
        "beast": BOSCO | VALLE, "humanoid": VALLE | CITTA, "celestial": MONTI, "dragon": MONTI}
DRAGHI = {"Black": PALUDE, "Green": BOSCO, "Blue": VALLE, "Brass": VALLE, "White": MONTI, "Red": MONTI, "Gold": MONTI | VALLE,
          "Silver": MONTI, "Bronze": PORTO, "Copper": MONTI}
SOFFIO = {"Acid": "acido", "Lightning": "fulmine", "Fire": "fuoco", "Cold": "gelo", "Poison": "veleno"}
COLORE = {"undead": "#8fa08a", "fiend": "#a03a3a", "elemental": "#c07a3a", "giant": "#7a6a5a", "construct": "#7a7a8a",
          "ooze": "#5a8a5a", "plant": "#4f7a3a", "fey": "#9a7ac0", "aberration": "#6a4a7a", "monstrosity": "#8a6a4a",
          "beast": "#7a7a80", "humanoid": "#8a5a3a", "celestial": "#e0d080", "dragon": "#a02a2a"}

def mod(x): return (x - 10) // 2
def prof(cr): return 2 + max(0, math.ceil(cr) - 1) // 4
def ft(s):
    m = re.match(r"(\d+)", s or "")
    return int(m.group(1)) if m else 0

def sprite(m, typ, size):
    big = size in ("Large", "Huge", "Gargantuan")
    if typ in ("undead", "fiend", "aberration", "ooze", "plant"): return "ghoul"
    if typ in ("giant", "construct", "elemental") or (big and typ in ("humanoid", "monstrosity")): return "troll"
    if typ == "humanoid": return "goblin" if size in ("Small", "Tiny") or m["name"] in ("Goblin", "Kobold", "Hobgoblin", "Bugbear") else "bandito"
    if typ == "fey": return "goblin"
    return "lupo"

def attacks(m):
    out = []
    for a in m.get("actions", []):
        if "attack_bonus" not in a or not a.get("damage"): continue
        dmg = a["damage"]
        if isinstance(dmg, dict): dmg = [dmg] if "damage_dice" in dmg else [o for o in dmg.get("from", []) if isinstance(o, dict)][:1]
        flat = []
        for d in dmg:
            if isinstance(d, dict) and "damage_dice" in d: flat.append(d)
            elif isinstance(d, dict) and "from" in d: flat.extend([o for o in d["from"] if isinstance(o, dict) and "damage_dice" in o][:1])
        dmg = flat
        a = dict(a, damage=dmg)
        d0 = dmg[0] if dmg else None
        if d0 is None: continue
        mm = re.match(r"(\d+)d(\d+)(?:\s*\+\s*(\d+))?", d0["damage_dice"])
        if not mm: continue
        dice, die = int(mm.group(1)), int(mm.group(2))
        plus = int(d0.get("damage_bonus", 0) or 0) + int(mm.group(3) or 0)
        # Danni aggiuntivi (es. +1d6 fuoco): la media si aggiunge al bonus.
        for d in a["damage"][1:]:
            m2 = re.match(r"(\d+)d(\d+)", d.get("damage_dice", ""))
            if m2: plus += int(int(m2.group(1)) * (int(m2.group(2)) + 1) / 2)
        desc = a.get("desc", "")
        ranged = desc.startswith("Ranged")
        rider, dc = "Nessuno", 0
        mdc = re.search(r"DC (\d+)", desc)
        if "prone" in desc: rider = "Prono"
        elif "paralyzed" in desc: rider = "Paralisi"
        elif "poisoned" in desc: rider = "Veleno"
        if rider != "Nessuno": dc = int(mdc.group(1)) if mdc else 10 + prof(m["challenge_rating"])
        name = a["name"].split("(")[0].strip().lower()
        out.append((AZIONI.get(name, "attacco"), int(a["attack_bonus"]), dice, die, plus, ranged, rider, dc))
    out.sort(key=lambda x: x[5])  # prima il corpo a corpo
    return out[:3]

def multi(m):
    for a in m.get("actions", []):
        if a["name"] == "Multiattack":
            desc = a["desc"].lower()
            mm = re.search(r"makes (\w+)", desc)
            n = NUM.get(mm.group(1), 0) if mm else 0
            if n == 0:
                n = sum(NUM.get(w, 0) for w in re.findall(r"\b(one|two|three|four)\b", desc)) or 2
            return max(1, min(4, n))
    return 1

def area(m, cr, p):
    for a in m.get("actions", []):
        if "Breath" in a["name"] and a.get("damage") or ("Recharge" in a["name"] and "saving throw" in a.get("desc", "") and a.get("damage")):
            d = next((x for x in a["damage"] if isinstance(x, dict) and "damage_dice" in x), None) if isinstance(a["damage"], list) else None
            if not d: continue
            mm = re.match(r"(\d+)d(\d+)", d["damage_dice"])
            dc = a.get("dc", {}).get("dc_value") or 10 + p
            mt = re.search(r"\(\d+d\d+\) (\w+) damage", a.get("desc", ""))
            tipo = mt.group(1).capitalize() if mt else d.get("damage_type", {}).get("name", "")
            nome = "soffio di " + SOFFIO[tipo] if "Breath" in a["name"] and tipo in SOFFIO else a["name"].split("(")[0].strip().lower()
            return "Soffio", (int(mm.group(1)), int(mm.group(2)), int(dc), AZIONI.get(nome, nome))
    for s in m.get("special_abilities", []) or []:
        if "Spellcasting" in s["name"]:
            mdc = re.search(r"spell save DC (\d+)", s["desc"])
            dc = int(mdc.group(1)) if mdc else 10 + p
            return "Incantatore", (min(10, max(2, int(cr / 2) + 2)), 6, dc, "incantesimo")
    return None, (0, 0, 0, "")

def main():
    src = json.load(open(os.path.join(HERE, "monsters-srd51.json")))
    rows = []
    for m in src:
        cr = float(m["challenge_rating"])
        typ = m["type"].replace("swarm of Tiny beasts", "beast")
        size = m["size"]
        p = prof(cr)
        sp = m.get("speed", {})
        speed = max(ft(sp.get("walk")), ft(sp.get("fly")), 10) // 5
        if m["name"] in ACQUA: speed = max(speed, ft(sp.get("swim")) // 5)
        atk = attacks(m)
        traits, regen = [], 0
        for s in m.get("special_abilities", []) or []:
            if s["name"] == "Pack Tactics": traits.append("Branco")
            if s["name"] == "Nimble Escape": traits.append("Agile")
            if s["name"].startswith("Regeneration"):
                mm = re.search(r"regains (\d+) hit points", s["desc"])
                if mm: regen = int(mm.group(1)); traits.append("Rigenera")
        kind, ar = area(m, cr, p)
        if kind: traits.append(kind)
        saves = (mod(m["dexterity"]) + mod(m["constitution"]) + mod(m["wisdom"])) // 3 + p // 2
        if m["name"] in ACQUA: where = PORTO
        elif m["name"] in LUOGHI: where = LUOGHI[m["name"]]
        elif typ == "dragon" and m["name"].split()[0] in ("Adult", "Ancient", "Young"): where = DRAGHI[m["name"].split()[1]]
        elif typ == "dragon" and "Wyrmling" in m["name"]: where = DRAGHI[m["name"].split()[0]]
        else: where = TIPO.get(typ, VALLE)
        hostile = m["name"] not in PACIFICI and typ != "celestial" and len(atk) > 0 and cr > 0
        rows.append(dict(id=re.sub(r"[^a-z0-9]+", "-", m["name"].lower()).strip("-"), it=nome_it(m["name"]), en=m["name"],
                         type=typ, size=size, cr=cr, xp=XP[cr if cr < 1 else int(cr)], hp=m["hit_points"],
                         ac=m["armor_class"] if isinstance(m["armor_class"], int) else m["armor_class"][0]["value"],
                         speed=speed, saves=max(0, saves), multi=multi(m), atk=atk, traits=traits, regen=regen, area=ar,
                         where=where, hostile=hostile, sprite=sprite(m, typ, size), color=COLORE.get(typ, "#7a7a80")))
    rows.sort(key=lambda r: (r["cr"], r["it"]))
    def s(x): return '"' + x.replace('\\', '\\\\').replace('"', '\\"') + '"'
    lines = []
    for r in rows:
        atks = ", ".join(f"new MonsterAttack({s(a[0])}, {a[1]}, {a[2]}, {a[3]}, {a[4]}, {str(a[5]).lower()}, AttackRider.{a[6]}, {a[7]})" for a in r["atk"])
        tr = " | ".join("MonsterTrait." + t for t in r["traits"]) or "MonsterTrait.Nessuno"
        a = r["area"]
        lines.append(f'            Srd({s(r["id"])}, {s(r["it"])}, {s(r["en"])}, {s(r["type"])}, {s(r["size"])}, {r["cr"]}, {r["xp"]}, {r["hp"]}, {r["ac"]}, '
                     f'{r["speed"]}, {r["saves"]}, {r["multi"]}, {tr}, {r["regen"]}, ({a[0]}, {a[1]}, {a[2]}, {s(a[3])}), {r["where"]}, '
                     f'{str(r["hostile"]).lower()}, {s(r["sprite"])}, {s(r["color"])}{", " + atks if atks else ""}),')
    with open(OUT, "w", encoding="utf-8") as f:
        f.write("// <auto-generated> Da tools/srd/genera_mostri.py: non modificare a mano.\n"
                "// Contiene materiale dal System Reference Document 5.1 di Wizards of the Coast LLC, licenza CC-BY-4.0\n"
                "// (https://creativecommons.org/licenses/by/4.0/). Nomi tradotti in italiano da noi.\n"
                "using System.Collections.Generic;\n\nnamespace FreeWarlockPacts.Core.Combat\n{\n"
                "    public sealed partial class MonsterTemplate\n    {\n"
                "        /// <summary>Tutti i mostri dell'SRD 5.1, ordinati per Grado di Sfida.</summary>\n"
                "        public static readonly IReadOnlyList<MonsterTemplate> SrdAll = new[]\n        {\n")
        f.write("\n".join(lines))
        f.write("\n        };\n    }\n}\n")
    print(len(rows), "mostri;", sum(r["hostile"] for r in rows), "ostili")

if __name__ == "__main__":
    main()
