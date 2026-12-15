using System;

namespace FreeWarlockPacts.Core.Followers
{
    public enum StatType
    {
        MaxHp,
        Attack,
        Defense,
        Speed
    }

    /// <summary>Statistiche di combattimento. Immutabile: ogni modifica produce una nuova istanza.</summary>
    [Serializable]
    public readonly struct Stats : IEquatable<Stats>
    {
        public readonly int MaxHp;
        public readonly int Attack;
        public readonly int Defense;
        public readonly int Speed;

        public Stats(int maxHp, int attack, int defense, int speed)
        {
            MaxHp = maxHp;
            Attack = attack;
            Defense = defense;
            Speed = speed;
        }

        public int Get(StatType type) => type switch
        {
            StatType.MaxHp => MaxHp,
            StatType.Attack => Attack,
            StatType.Defense => Defense,
            StatType.Speed => Speed,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        public Stats With(StatType type, int value) => type switch
        {
            StatType.MaxHp => new Stats(value, Attack, Defense, Speed),
            StatType.Attack => new Stats(MaxHp, value, Defense, Speed),
            StatType.Defense => new Stats(MaxHp, Attack, value, Speed),
            StatType.Speed => new Stats(MaxHp, Attack, Defense, value),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        /// <summary>Garantisce valori minimi sensati (vita almeno 1, il resto non negativo).</summary>
        public Stats Clamped() => new Stats(
            Math.Max(1, MaxHp),
            Math.Max(0, Attack),
            Math.Max(0, Defense),
            Math.Max(0, Speed));

        public Stats Scaled(double factor) => new Stats(
            (int)Math.Round(MaxHp * factor),
            (int)Math.Round(Attack * factor),
            (int)Math.Round(Defense * factor),
            (int)Math.Round(Speed * factor));

        public bool Equals(Stats other) =>
            MaxHp == other.MaxHp && Attack == other.Attack && Defense == other.Defense && Speed == other.Speed;

        public override bool Equals(object obj) => obj is Stats other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(MaxHp, Attack, Defense, Speed);

        public override string ToString() => $"PV {MaxHp} | ATT {Attack} | DIF {Defense} | VEL {Speed}";
    }
}
