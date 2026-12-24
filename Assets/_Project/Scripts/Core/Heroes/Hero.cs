using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Prayers;

namespace FreeWarlockPacts.Core.Heroes
{
    /// <summary>
    /// Un avventuriero del mondo. Vive, viaggia e combatte da solo. Se ha un <see cref="Pact"/> è un warlock
    /// di un Lord (nostro o rivale), e il Lord può solo rispondere alle sue preghiere.
    /// </summary>
    public sealed class Hero
    {
        public const int MaxLevel = 20;
        public const int MaxMemories = 6;

        public string Id { get; }
        public string Name { get; }
        public HeroClass Class { get; }
        public string Quirk { get; }
        public IReadOnlyList<Trait> Traits { get; }
        public string HomeRegionId { get; }

        public int Level { get; private set; } = 1;
        public int Xp { get; set; }
        public int BaseMaxHp { get; private set; }
        public int Hp { get; set; }
        public string RegionId { get; set; }
        public string PartyId { get; set; }
        public bool Alive { get; private set; } = true;
        public int Kills { get; set; }

        /// <summary>A terra in attesa di una Supplica.</summary>
        public bool Dying { get; set; }

        /// <summary>Bloccato al livello attuale finché un Voto o una Rivelazione non ha risposta.</summary>
        public bool LevelLocked { get; set; }

        // Benedizioni temporanee, in tick.
        public int FuryTicks { get; set; }
        public int ShieldTicks { get; set; }
        public int InspiredTicks { get; set; }
        /// <summary>Convinto a seguire il suo warlock in una missione: bonus a colpire e alla CA finché la missione dura.</summary>
        public int Resolve { get; set; }

        public PactBond Pact { get; set; }

        /// <summary>Pozioni di guarigione nello zaino, per tipo (indice = <see cref="Combat.PotionKind"/>).</summary>
        private readonly int[] _potions = new int[Combat.PotionRules.Kinds];
        public int PotionCount => _potions.Sum();
        public int Potions(Combat.PotionKind kind) => _potions[(int)kind];

        /// <summary>Mette una pozione nello zaino, se c'è posto.</summary>
        public bool AddPotion(Combat.PotionKind kind)
        {
            if (PotionCount >= Combat.PotionRules.Cap(Level)) return false;
            _potions[(int)kind]++;
            return true;
        }

        /// <summary>Compra pozioni adatte al suo livello: riempie i posti liberi, poi cambia quelle ormai troppo deboli.</summary>
        public void RestockPotions(int amount)
        {
            if (IsCommoner) return;
            var kind = Combat.PotionRules.ForLevel(Level);
            for (var i = 0; i < amount; i++)
            {
                if (AddPotion(kind)) continue;
                var weakest = Array.FindIndex(_potions, n => n > 0);
                if (weakest < 0 || weakest >= (int)kind) return;
                _potions[weakest]--;
                _potions[(int)kind]++;
            }
        }

        /// <summary>Toglie dallo zaino la pozione da usare: la più debole che copre le ferite, altrimenti la più forte che ha.</summary>
        public Combat.PotionKind? TakePotion(int missingHp)
        {
            var pick = -1;
            for (var i = 0; i < _potions.Length; i++)
            {
                if (_potions[i] == 0) continue;
                pick = i;
                if (Combat.PotionRules.Average((Combat.PotionKind)i) >= missingHp) break;
            }
            if (pick < 0) return null;
            _potions[pick]--;
            return (Combat.PotionKind)pick;
        }

        /// <summary>Scelte di livello ancora da fare (una carta alla volta). Si ricostruiscono rigiocando i comandi.</summary>
        public List<CardKind> PendingChoices { get; } = new List<CardKind>();

        /// <summary>Warlock puro: niente aumenti automatici, le caratteristiche le scegli tu coi talenti.</summary>
        public bool PureWarlock => Class == HeroClass.Warlock && Pact != null;
        /// <summary>Patto della Lama: arma evocata, colpisce col Carisma.</summary>
        public bool PactBlade => Pact != null && Pact.Has("patto_lama");

        /// <summary>Come vive il potere: decide rifiuti e reazioni alle punizioni.</summary>
        public PowerAttitude Attitude { get; set; } = PowerAttitude.Devoto;
        /// <summary>Lo scopo personale per cui usa (o subisce) il patto.</summary>
        public string Ambition { get; set; } = "";
        /// <summary>Razza (dal regno dove è nato; vuota sulla mappa di prova).</summary>
        public string Race { get; set; } = "";
        /// <summary>Stress 0-20: sale con le sfide imposte, scende a riposo. Alto = mani che tremano e più rifiuti.</summary>
        public int Stress { get; private set; }
        public void AddStress(int delta) => Stress = Util.Dice.Clamp(Stress + delta, 0, 20);
        /// <summary>Cacciatore mandato da un Lord: temporaneo, non conta nella Presa e sparisce a caccia finita.</summary>
        public bool IsHunter { get; set; }
        public bool IsWarlock => Pact != null;

        /// <summary>Senza classe e senza patto: un popolano che può diventare solo warlock. Non parte all'avventura.</summary>
        public bool IsCommoner => Class == HeroClass.Warlock && !IsWarlock;

        /// <summary>Nome della classe da mostrare ("Senza classe" per i popolani).</summary>
        public string ClassName => IsCommoner ? "Senza classe" : Class.Name;
        /// <summary>Ex warlock che ha rinnegato un Lord: non accetta patti da lui.</summary>
        public string RenouncedLordId { get; set; }

        public List<Memory> Memories { get; } = new List<Memory>();

        public Hero(string id, string name, HeroClass heroClass, string quirk, IReadOnlyList<Trait> traits, string regionId)
        {
            Id = id;
            Name = name;
            Class = heroClass ?? throw new ArgumentNullException(nameof(heroClass));
            Quirk = quirk;
            Traits = traits;
            RegionId = regionId;
            HomeRegionId = regionId;
            BaseMaxHp = heroClass.BaseHp;
            Hp = MaxHp;
        }

        /// <summary>Lo sprite fisso di un personaggio scritto a mano (Fosco, Ottavia); vuoto = lo decidono classe, razza e nome.</summary>
        public string Look { get; set; }

        public string FirstName => Name.Split(' ')[0];

        public CombatEffect Effect => Pact?.TotalEffect() ?? default;

        public int MaxHp => Math.Max(1, BaseMaxHp + Effect.MaxHp + Level * (Mod(Combat.Ability.Cos) - Combat.DndRules.Mod(Kit.Scores[(int)Combat.Ability.Cos])));
        public string WeaponName => PactBlade ? "arma del patto" : Kit.Weapon;
        public int WeaponDie => PactBlade ? Math.Max(8, Kit.WeaponDie) : Kit.WeaponDie;
        public int ProficiencyBonus => 2 + (Level - 1) / 4;

        /// <summary>La dotazione D&D della classe: caratteristiche, armatura, arma.</summary>
        public Combat.ClassKit Kit => Combat.ClassKit.For(Class);
        public int Score(Combat.Ability a)
        {
            var s = Combat.DndRules.Score(Kit, a, PureWarlock ? 1 : Level);
            if (Pact != null)
                foreach (var c in Pact.Cards)
                    if (c.Card.Boosts != null)
                        foreach (var (ability, amount) in c.Card.Boosts)
                            if (ability == a) s += amount;
            return Math.Min(20, s);
        }
        public int Mod(Combat.Ability a) => Combat.DndRules.Mod(Score(a));
        /// <summary>Caratteristica con cui colpisce con l'arma (accurata o a distanza: la migliore tra Forza e Destrezza).</summary>
        public Combat.Ability WeaponAbility => PactBlade && Mod(Combat.Ability.Car) >= Math.Max(Mod(Combat.Ability.For), Mod(Combat.Ability.Des)) ? Combat.Ability.Car
            : Kit.WeaponRanged ? Combat.Ability.Des
            : Kit.Finesse && Mod(Combat.Ability.Des) > Mod(Combat.Ability.For) ? Combat.Ability.Des : Combat.Ability.For;

        /// <summary>Classe Armatura alla D&D: armatura + Destrezza (fino al limite dell'armatura); la barbara aggiunge la Costituzione.</summary>
        public int ArmorClass
        {
            get
            {
                var kit = Kit;
                var dex = Math.Min(Mod(Combat.Ability.Des), kit.MaxDexToArmor);
                var ac = kit.BaseArmor + dex + (Class.Name == "Barbara" ? Mod(Combat.Ability.Cos) : 0);
                return ac + Effect.Armor + (ShieldTicks > 0 ? 3 : 0) + Resolve;
            }
        }
        /// <summary>Bonus d'attacco delle reliquie indossate (lo aggiorna la simulazione).</summary>
        public int ItemAttack { get; set; }
        public int AttackBonus => ItemAttack + ProficiencyBonus + Mod(WeaponAbility) + Effect.Attack - (Stress >= 10 ? 1 : 0) - (Stress >= 16 ? 1 : 0) + (FuryTicks > 0 ? 3 : 0) + (InspiredTicks > 0 ? 2 : 0) + Resolve;
        public int DamageBonus => Mod(WeaponAbility) + Math.Max(0, Effect.Damage);
        public int AreaDamage => Effect.AreaDamage;
        public bool CanFight => Alive && !Dying && Hp > 0;

        public static int XpForNextLevel(int level) => level * Simulation.Balance.Current.xpPerLevel;

        public bool CanLevelUp => Alive && !LevelLocked && Level < MaxLevel && Xp >= XpForNextLevel(Level);

        /// <summary>Sale di un livello se può. Il chiamante decide se bloccarlo (Voto/Rivelazione in attesa).</summary>
        public bool TryLevelUp()
        {
            if (!CanLevelUp) return false;
            Xp -= XpForNextLevel(Level);
            Level++;
            var hpGain = Math.Max(1, Class.BaseHp / 4);
            BaseMaxHp += hpGain;
            Hp += hpGain;
            return true;
        }

        public void Remember(Memory memory)
        {
            Memories.Add(memory);
            while (Memories.Count > MaxMemories) Memories.RemoveAt(0);
        }

        public IEnumerable<Tag> RecentTags => Memories.SelectMany(m => m.Tags);

        public void Die()
        {
            Alive = false;
            Dying = false;
            Hp = 0;
        }

        public void HealFull() => Hp = MaxHp;

        public void TickBuffs()
        {
            if (FuryTicks > 0) FuryTicks--;
            if (ShieldTicks > 0) ShieldTicks--;
            if (InspiredTicks > 0) InspiredTicks--;
        }

        public override string ToString() => $"{Name} ({ClassName} liv. {Level})";
    }
}
