using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Combat
{
    public enum MonsterShape
    {
        Goblinoid,
        Beast,
        Humanoid
    }

    /// <summary>Effetto aggiuntivo di un attacco andato a segno (come nei blocchi statistiche SRD).</summary>
    public enum AttackRider
    {
        Nessuno,
        /// <summary>Tiro salvezza su Forza o finisce prono.</summary>
        Prono,
        /// <summary>Tiro salvezza su Costituzione o paralizzato fino alla fine del suo prossimo turno.</summary>
        Paralisi,
        /// <summary>Tiro salvezza su Costituzione o avvelenato (svantaggio agli attacchi).</summary>
        Veleno
    }

    /// <summary>Un attacco di un mostro: "Morso. +4 al tiro per colpire, portata 1,5 m. 2d4+2 perforanti."</summary>
    public sealed class MonsterAttack
    {
        public string Name { get; }
        public int Bonus { get; }
        public int Dice { get; }
        public int Die { get; }
        public int Plus { get; }
        public bool Ranged { get; }
        public AttackRider Rider { get; }
        public int RiderDc { get; }

        public MonsterAttack(string name, int bonus, int dice, int die, int plus, bool ranged = false, AttackRider rider = AttackRider.Nessuno, int riderDc = 0)
        {
            Name = name;
            Bonus = bonus;
            Dice = dice;
            Die = die;
            Plus = plus;
            Ranged = ranged;
            Rider = rider;
            RiderDc = riderDc;
        }
    }

    /// <summary>Capacità speciali dei mostri (SRD), usate dall'IA di battaglia.</summary>
    [System.Flags]
    public enum MonsterTrait
    {
        Nessuno = 0,
        /// <summary>Tattiche del branco: vantaggio se un alleato è accanto al bersaglio.</summary>
        Branco = 1,
        /// <summary>Fuga agile: dopo l'attacco si disimpegna come azione bonus.</summary>
        Agile = 2,
        /// <summary>Rigenerazione all'inizio del turno.</summary>
        Rigenera = 4,
        /// <summary>Soffio: area, tiro salvezza su Destrezza, si ricarica con 5-6.</summary>
        Soffio = 8,
        /// <summary>Incantatore: una volta per scontro un incantesimo ad area.</summary>
        Incantatore = 16
    }

    /// <summary>Mostri da SRD 5.1, nomi in italiano, statistiche semplificate. Ordinati per pericolo crescente.</summary>
    public sealed partial class MonsterTemplate
    {
        // ---- dati SRD (vuoti per i mostri storici delle evocazioni)
        public string Id { get; private set; } = "";
        public string EnglishName { get; private set; } = "";
        /// <summary>Tipo SRD: beast, undead, dragon...</summary>
        public string Type { get; private set; } = "";
        public string Size { get; private set; } = "Medium";
        /// <summary>Grado di Sfida (0.125 = 1/8).</summary>
        public double Cr { get; private set; }
        /// <summary>Punti esperienza che vale (regole di costruzione degli scontri).</summary>
        public int Xp { get; private set; }
        /// <summary>Dove si incontra: bit di <see cref="World.RegionKind"/> (1 &lt;&lt; kind).</summary>
        public int Places { get; private set; }
        /// <summary>Attacca le compagnie (i cavalli e i popolani no).</summary>
        public bool Hostile { get; private set; }
        /// <summary>Quale disegno usare finché non ha il suo.</summary>
        public string Sprite { get; private set; } = "";
        public bool IsSrd => Id.Length > 0;
        public bool IsBig => Size == "Large" || Size == "Huge" || Size == "Gargantuan";
        public bool LivesIn(World.RegionKind kind) => (Places & (1 << (int)kind)) != 0;

        private static MonsterTemplate Srd(string id, string name, string en, string type, string size, double cr, int xp, int hp, int ac,
            int speed, int saves, int multi, MonsterTrait traits, int regen, (int, int, int, string) area, int places, bool hostile,
            string sprite, string color, params MonsterAttack[] attacks)
        {
            var main = attacks.Length > 0 ? attacks[0] : new MonsterAttack("colpo", 0, 1, 2, 0);
            var shape = sprite == "lupo" ? MonsterShape.Beast : sprite == "goblin" || sprite == "troll" ? MonsterShape.Goblinoid : MonsterShape.Humanoid;
            var t = new MonsterTemplate(name, hp, ac, main.Bonus, main.Die, color, shape)
            {
                Id = id, EnglishName = en, Type = type, Size = size, Cr = cr, Xp = xp, Places = places, Hostile = hostile, Sprite = sprite
            };
            t.With(speed, saves, attacks.Length > 0 ? attacks : new[] { main }).Multi(multi);
            if (traits != MonsterTrait.Nessuno || regen > 0) t.Trait(traits, regen, area);
            return t;
        }

        public static MonsterTemplate ById(string id)
        {
            foreach (var m in SrdAll) if (m.Id == id) return m;
            return null;
        }

        public string Name { get; }
        public int Hp { get; }
        public int ArmorClass { get; }
        /// <summary>Bonus d'attacco principale (per chi chiede un numero solo).</summary>
        public int Attack { get; }
        public int DamageDie { get; }
        public string ColorHex { get; }
        public MonsterShape Shape { get; }

        public int Speed { get; private set; } = 6;
        public int Multiattack { get; private set; } = 1;
        public int SaveBonus { get; private set; }
        public MonsterTrait Traits { get; private set; }
        public IReadOnlyList<MonsterAttack> Attacks { get; private set; }
        /// <summary>Area (soffio o incantesimo): dadi, facce, CD del tiro salvezza su Destrezza, nome.</summary>
        public (int dice, int die, int dc, string name) Area { get; private set; }
        public int Regeneration { get; private set; }

        public MonsterTemplate(string name, int hp, int ac, int attack, int die, string color, MonsterShape shape)
        {
            Name = name;
            Hp = hp;
            ArmorClass = ac;
            Attack = attack;
            DamageDie = die;
            ColorHex = color;
            Shape = shape;
            Attacks = new[] { new MonsterAttack("attacco", attack, 1, die, 0) };
        }

        private MonsterTemplate With(int speed, int saves, params MonsterAttack[] attacks)
        {
            Speed = speed;
            SaveBonus = saves;
            Attacks = attacks;
            return this;
        }

        private MonsterTemplate Multi(int n)
        {
            Multiattack = n;
            return this;
        }

        private MonsterTemplate Trait(MonsterTrait t, int regen = 0, (int, int, int, string) area = default)
        {
            Traits |= t;
            if (regen > 0) Regeneration = regen;
            if (area.Item1 > 0) Area = area;
            return this;
        }

        public bool Has(MonsterTrait t) => (Traits & t) != 0;
        public bool RangedOnly => Attacks.Count > 0 && Attacks[0].Ranged;

        public static readonly IReadOnlyList<MonsterTemplate> All = new[]
        {
            new MonsterTemplate("Goblin", 7, 15, 4, 6, "#6f9a3a", MonsterShape.Goblinoid)
                .With(6, 1, new MonsterAttack("scimitarra", 4, 1, 6, 2), new MonsterAttack("arco corto", 4, 1, 6, 2, ranged: true))
                .Trait(MonsterTrait.Agile),
            new MonsterTemplate("Lupo", 11, 13, 4, 4, "#7a7a80", MonsterShape.Beast)
                .With(8, 1, new MonsterAttack("morso", 4, 2, 4, 2, rider: AttackRider.Prono, riderDc: 11))
                .Trait(MonsterTrait.Branco),
            new MonsterTemplate("Bandito", 11, 12, 3, 6, "#8a5a3a", MonsterShape.Humanoid)
                .With(6, 1, new MonsterAttack("scimitarra", 3, 1, 6, 1), new MonsterAttack("balestra leggera", 3, 1, 8, 1, ranged: true)),
            new MonsterTemplate("Ghoul", 22, 12, 4, 4, "#8fa08a", MonsterShape.Humanoid)
                .With(6, 2, new MonsterAttack("artigli", 4, 2, 4, 2, rider: AttackRider.Paralisi, riderDc: 10), new MonsterAttack("morso", 2, 2, 6, 2)),
            new MonsterTemplate("Troll", 40, 15, 7, 6, "#4f7a5a", MonsterShape.Goblinoid)
                .With(6, 3, new MonsterAttack("artigli", 7, 2, 6, 4), new MonsterAttack("morso", 7, 1, 6, 4))
                .Multi(2).Trait(MonsterTrait.Rigenera, regen: 5),
            new MonsterTemplate("Cavaliere decaduto", 36, 18, 6, 6, "#4a4a5a", MonsterShape.Humanoid)
                .With(6, 4, new MonsterAttack("spadone", 6, 2, 6, 4))
                .Multi(2),
            new MonsterTemplate("Viverna", 50, 13, 7, 6, "#7a3a3a", MonsterShape.Beast)
                .With(8, 4, new MonsterAttack("pungiglione", 7, 2, 6, 4, rider: AttackRider.Veleno, riderDc: 15), new MonsterAttack("morso", 7, 2, 6, 4))
                .Multi(2),
            new MonsterTemplate("Negromante", 40, 12, 7, 8, "#3a2a4a", MonsterShape.Humanoid)
                .With(6, 5, new MonsterAttack("raggio di gelo", 7, 2, 8, 0, ranged: true))
                .Trait(MonsterTrait.Incantatore, area: (4, 6, 15, "nube mefitica")),
            new MonsterTemplate("Lich", 70, 17, 9, 8, "#b0c0d0", MonsterShape.Humanoid)
                .With(6, 7, new MonsterAttack("raggio di sventura", 9, 3, 8, 0, ranged: true), new MonsterAttack("tocco paralizzante", 9, 3, 6, 0, rider: AttackRider.Paralisi, riderDc: 18))
                .Trait(MonsterTrait.Incantatore, area: (8, 6, 18, "palla di fuoco")),
            new MonsterTemplate("Drago antico", 110, 19, 11, 10, "#a02a2a", MonsterShape.Beast)
                .With(8, 8, new MonsterAttack("morso", 11, 2, 10, 6), new MonsterAttack("artigli", 11, 2, 6, 6))
                .Multi(3).Trait(MonsterTrait.Soffio, area: (10, 6, 19, "soffio di fuoco")),
        };

        public static int TierFor(int danger) => System.Math.Min(All.Count - 1, (int)(danger * 0.62f));
    }
}
