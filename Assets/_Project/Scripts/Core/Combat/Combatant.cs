using System;
using System.Linq;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Heroes;

namespace FreeWarlockPacts.Core.Combat
{
    public enum BattleSide
    {
        /// <summary>Il party osservato (in basso a destra nella scena isometrica).</summary>
        Party,
        /// <summary>Gli avversari (in alto a sinistra): mostri o un party di un Lord rivale.</summary>
        Foes
    }

    /// <summary>Condizioni D&D usate in battaglia.</summary>
    [Flags]
    public enum Condition
    {
        Nessuna = 0,
        Prono = 1,
        Paralizzato = 2,
        Avvelenato = 4,
        /// <summary>Beffa crudele: svantaggio al prossimo attacco.</summary>
        Beffato = 8,
        /// <summary>Svenuto a 0 PF: tiri salvezza contro la morte.</summary>
        Svenuto = 16,
        Stabile = 32
    }

    /// <summary>Partecipante a uno scontro: un eroe (stato condiviso con <see cref="Hero"/>) o un mostro.</summary>
    public sealed class Combatant
    {
        public string Id { get; }
        public string Name { get; }
        public BattleSide Side { get; }
        public Hero Hero { get; }
        public MonsterTemplate Monster { get; }

        private int _monsterHp;
        private readonly int _monsterMaxHp;
        private readonly int _danger;

        /// <summary>Casella sulla griglia di battaglia (8x8, caselle da 1,5 m).</summary>
        public int X { get; set; }
        public int Y { get; set; }

        public Condition Conditions { get; set; }
        /// <summary>Round in cui finisce la condizione temporanea (paralisi, veleno).</summary>
        public int ParalyzedUntilRound { get; set; }
        public int PoisonedUntilRound { get; set; }

        // Risorse per scontro.
        public bool UsedArea { get; set; }
        public bool UsedSecondWind { get; set; }
        public bool UsedActionSurge { get; set; }
        public int RageRounds { get; set; }
        public int Slots { get; set; }
        public int MaxSlotLevel { get; set; }
        public int LayOnHands { get; set; }
        public int Inspirations { get; set; }
        /// <summary>Dado d'ispirazione bardica ricevuto (si spende al prossimo tiro per colpire).</summary>
        public int InspirationDie { get; set; }
        public string MarkedTargetId { get; set; }
        public bool BreathReady { get; set; } = true;
        /// <summary>Incantesimi di difesa del patto: punti ferita temporanei e CA in più per lo scontro.</summary>
        public int TempHp { get; set; }
        public int WardArmor { get; set; }
        public bool UsedWard { get; set; }

        // Per turno.
        public bool ReactionUsed { get; set; }
        public bool Disengaged { get; set; }
        public bool SneakUsed { get; set; }
        public bool Reckless { get; set; }

        public int DeathSuccesses { get; set; }
        public int DeathFailures { get; set; }

        private Combatant(string id, string name, BattleSide side, Hero hero, MonsterTemplate monster, int maxHp, int danger)
        {
            Id = id;
            Name = name;
            Side = side;
            Hero = hero;
            Monster = monster;
            _monsterMaxHp = maxHp;
            _monsterHp = maxHp;
            _danger = danger;
            if (hero != null)
            {
                var (slots, max) = DndRules.Slots(hero.Kit.Caster, hero.Level);
                Slots = slots;
                MaxSlotLevel = max;
                if (hero.Class.Name == "Paladina") LayOnHands = 5 * hero.Level;
                if (hero.Class.Name == "Bardo") Inspirations = Math.Max(1, hero.Mod(Ability.Car));
            }
        }

        public static Combatant ForHero(Hero hero, BattleSide side) =>
            new Combatant(hero.Id, hero.Name, side, hero, null, 0, 0);

        public static Combatant ForMonster(string id, string name, MonsterTemplate t, int danger, BattleSide side = BattleSide.Foes)
        {
            // I mostri SRD hanno i loro PF; quelli storici crescono col Pericolo.
            var hp = t.IsSrd ? t.Hp : (int)Math.Round(t.Hp * (1 + danger * 0.04));
            return new Combatant(id, name, side, null, t, hp, danger);
        }

        public bool IsHero => Hero != null;
        public int Level => IsHero ? Hero.Level : Monster.IsSrd ? Math.Max(1, (int)Math.Ceiling(Monster.Cr)) : 1 + _danger;
        /// <summary>Quanto il Pericolo rinforza un mostro storico (i mostri SRD hanno già i loro bonus).</summary>
        private int Boost => Monster?.IsSrd == true ? 0 : _danger / 4;
        public int Hp => IsHero ? Hero.Hp : _monsterHp;
        public int MaxHp => IsHero ? Hero.MaxHp : _monsterMaxHp;
        public int ArmorClass => (IsHero ? Hero.ArmorClass : Monster.ArmorClass) + WardArmor;
        public int AttackBonus => IsHero ? Hero.AttackBonus : Monster.Attack;
        public int DamageDie => IsHero ? Hero.WeaponDie : Monster.DamageDie;
        public int DamageBonus => IsHero ? Hero.DamageBonus : Boost;
        public int CritOn => IsHero ? Hero.Class.CritOn : 20;
        public int Speed => IsHero ? Hero.Kit.Speed : Monster.Speed;
        /// <summary>È fuggito dallo scontro (Fuga nell'Ombra): non combatte, non si colpisce, non tiene aperta la battaglia.</summary>
        public bool Fled { get; set; }
        public bool Standing => !Fled && (IsHero ? Hero.CanFight : _monsterHp > 0);
        /// <summary>A terra in attesa di una Supplica (solo chi ha un patto).</summary>
        public bool Down => !Fled && IsHero && Hero.Dying;
        /// <summary>Svenuto: 0 PF, tira contro la morte (chi non ha un patto).</summary>
        public bool Unconscious => !Fled && IsHero && Hero.Alive && !Hero.Dying && Hero.Hp <= 0;
        public bool Raging => RageRounds > 0;
        public bool Has(Condition c) => (Conditions & c) != 0;
        public bool IsRanged => IsHero ? Hero.Kit.WeaponRanged : Monster.RangedOnly;

        public int Proficiency => IsHero ? Hero.ProficiencyBonus : Monster.IsSrd ? 2 + Math.Max(0, (int)Math.Ceiling(Monster.Cr) - 1) / 4 : 2 + _danger / 4;

        /// <summary>Bonus al tiro salvezza: caratteristica + competenza se la classe ce l'ha; i mostri hanno un bonus unico.</summary>
        public int SaveBonus(Ability a)
        {
            if (!IsHero) return Monster.SaveBonus + Boost;
            var bonus = Hero.Mod(a);
            if (Array.IndexOf(Hero.Kit.Saves, a) >= 0) bonus += Hero.ProficiencyBonus;
            return bonus;
        }

        public int SpellMod => IsHero ? Hero.Mod(Hero.Kit.SpellAbility) : Monster.SaveBonus;
        public int SpellDc => 8 + Proficiency + SpellMod;
        public int SpellAttack => Proficiency + SpellMod;

        /// <summary>Per la deflagrazione occulta: il warlock usa la migliore tra Carisma, Intelligenza e Saggezza.</summary>
        public int PactDc => 8 + Proficiency + PactMod;

        /// <summary>Le carte del patto che sono incantesimi con questo uso in battaglia.</summary>
        public IEnumerable<Prayers.Card> PactSpells(Prayers.SpellUse use) =>
            IsHero && Hero.Pact != null
                ? Hero.Pact.Cards.Select(o => o.Card).Where(k => k.Spell != null && k.Spell.Use == use)
                : Enumerable.Empty<Prayers.Card>();

        public bool Knows(string cardId) => IsHero && Hero.Pact != null && Hero.Pact.Has(cardId);

        public int PactMod => IsHero ? Math.Max(Hero.Mod(Ability.Car), Math.Max(Hero.Mod(Ability.Int), Hero.Mod(Ability.Sag))) : 0;

        public int TakeDamage(int amount)
        {
            if (Raging) amount = (amount + 1) / 2; // resistenza della furia
            if (TempHp > 0 && amount > 0)
            {
                var absorbed = Math.Min(TempHp, amount);
                TempHp -= absorbed;
                amount -= absorbed;
            }
            var dealt = Math.Min(Hp, Math.Max(0, amount));
            if (IsHero) Hero.Hp -= dealt;
            else _monsterHp -= dealt;
            return dealt;
        }

        public int Heal(int amount)
        {
            var healed = Math.Min(MaxHp - Math.Max(0, Hp), Math.Max(0, amount));
            if (IsHero)
            {
                Hero.Hp = Math.Max(0, Hero.Hp) + healed;
                if (Hero.Hp > 0)
                {
                    Hero.Dying = false;
                    Conditions &= ~(Condition.Svenuto | Condition.Stabile);
                    DeathSuccesses = 0;
                    DeathFailures = 0;
                }
            }
            else _monsterHp += healed;
            return healed;
        }

        public string ConditionText
        {
            get
            {
                var list = new List<string>();
                if (Raging) list.Add("in furia");
                if (Has(Condition.Prono)) list.Add("prono");
                if (Has(Condition.Paralizzato)) list.Add("paralizzato");
                if (Has(Condition.Avvelenato)) list.Add("avvelenato");
                if (Has(Condition.Beffato)) list.Add("beffato");
                if (Unconscious) list.Add(Has(Condition.Stabile) ? "stabile" : $"morte {DeathSuccesses}✓ {DeathFailures}✗");
                if (InspirationDie > 0) list.Add("ispirato");
                return string.Join(", ", list);
            }
        }

        public override string ToString() => $"{Name} {Hp}/{MaxHp}";
    }
}
