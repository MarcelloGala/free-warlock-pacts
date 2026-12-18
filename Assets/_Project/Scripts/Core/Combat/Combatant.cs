using System;
using FreeWarlockPacts.Core.Heroes;

namespace FreeWarlockPacts.Core.Combat
{
    public enum BattleSide
    {
        /// <summary>Il party osservato (a destra nella scena isometrica).</summary>
        Party,
        /// <summary>Gli avversari (a sinistra): mostri o un party di un Lord rivale.</summary>
        Foes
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

        public bool UsedArea { get; set; }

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
        }

        public static Combatant ForHero(Hero hero, BattleSide side) =>
            new Combatant(hero.Id, hero.Name, side, hero, null, 0, 0);

        public static Combatant ForMonster(string id, string name, MonsterTemplate t, int danger)
        {
            var hp = (int)Math.Round(t.Hp * (1 + danger * 0.08));
            return new Combatant(id, name, BattleSide.Foes, null, t, hp, danger);
        }

        public bool IsHero => Hero != null;
        public int Hp => IsHero ? Hero.Hp : _monsterHp;
        public int MaxHp => IsHero ? Hero.MaxHp : _monsterMaxHp;
        public int ArmorClass => IsHero ? Hero.ArmorClass : Monster.ArmorClass;
        public int AttackBonus => IsHero ? Hero.AttackBonus : Monster.Attack;
        public int DamageDie => IsHero ? Hero.Class.DamageDie : Monster.DamageDie;
        public int DamageBonus => IsHero ? Hero.DamageBonus : _danger / 3;
        public int CritOn => IsHero ? Hero.Class.CritOn : 20;
        public bool Standing => IsHero ? Hero.CanFight : _monsterHp > 0;
        public bool Down => IsHero ? Hero.Dying : false;

        public int TakeDamage(int amount)
        {
            var dealt = Math.Min(Hp, Math.Max(0, amount));
            if (IsHero) Hero.Hp -= dealt;
            else _monsterHp -= dealt;
            return dealt;
        }

        public int Heal(int amount)
        {
            var healed = Math.Min(MaxHp - Hp, Math.Max(0, amount));
            if (IsHero) Hero.Hp += healed;
            else _monsterHp += healed;
            return healed;
        }

        public override string ToString() => $"{Name} {Hp}/{MaxHp}";
    }
}
