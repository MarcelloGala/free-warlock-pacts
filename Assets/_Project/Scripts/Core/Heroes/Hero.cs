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

        public PactBond Pact { get; set; }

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

        public string FirstName => Name.Split(' ')[0];

        public CombatEffect Effect => Pact?.TotalEffect() ?? default;

        public int MaxHp => Math.Max(1, BaseMaxHp + Effect.MaxHp);
        public int ProficiencyBonus => 2 + (Level - 1) / 4;

        /// <summary>La dotazione D&D della classe: caratteristiche, armatura, arma.</summary>
        public Combat.ClassKit Kit => Combat.ClassKit.For(Class);
        public int Score(Combat.Ability a) => Combat.DndRules.Score(Kit, a, Level);
        public int Mod(Combat.Ability a) => Combat.DndRules.Mod(Score(a));
        /// <summary>Caratteristica con cui colpisce con l'arma (accurata o a distanza: la migliore tra Forza e Destrezza).</summary>
        public Combat.Ability WeaponAbility => Kit.WeaponRanged ? Combat.Ability.Des
            : Kit.Finesse && Mod(Combat.Ability.Des) > Mod(Combat.Ability.For) ? Combat.Ability.Des : Combat.Ability.For;

        /// <summary>Classe Armatura alla D&D: armatura + Destrezza (fino al limite dell'armatura); la barbara aggiunge la Costituzione.</summary>
        public int ArmorClass
        {
            get
            {
                var kit = Kit;
                var dex = Math.Min(Mod(Combat.Ability.Des), kit.MaxDexToArmor);
                var ac = kit.BaseArmor + dex + (Class.Name == "Barbara" ? Mod(Combat.Ability.Cos) : 0);
                return ac + Effect.Armor + (ShieldTicks > 0 ? 3 : 0);
            }
        }
        /// <summary>Bonus d'attacco delle reliquie indossate (lo aggiorna la simulazione).</summary>
        public int ItemAttack { get; set; }
        public int AttackBonus => ItemAttack + ProficiencyBonus + Mod(WeaponAbility) + Effect.Attack - (Stress >= 10 ? 1 : 0) - (Stress >= 16 ? 1 : 0) + (FuryTicks > 0 ? 3 : 0) + (InspiredTicks > 0 ? 2 : 0);
        public int DamageBonus => Mod(WeaponAbility) + Math.Max(0, Effect.Damage);
        public int AreaDamage => Effect.AreaDamage;
        public bool CanFight => Alive && !Dying && Hp > 0;

        public static int XpForNextLevel(int level) => level * 8;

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
