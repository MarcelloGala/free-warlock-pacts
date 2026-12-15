using System;
using FreeWarlockPacts.Core.Followers;

namespace FreeWarlockPacts.Core.Battle
{
    public enum Side
    {
        Heroes,
        Enemies
    }

    /// <summary>Stato di un partecipante durante uno scontro. Vive solo per la durata della battaglia.</summary>
    public sealed class Combatant
    {
        public string Name { get; }
        public Side Side { get; }
        public Stats Stats { get; }
        public int CurrentHp { get; private set; }

        /// <summary>Il seguace d'origine, null per i nemici.</summary>
        public Follower Source { get; }

        public bool IsAlive => CurrentHp > 0;

        public Combatant(string name, Side side, Stats stats, Follower source = null)
        {
            Name = name;
            Side = side;
            Stats = stats.Clamped();
            CurrentHp = Stats.MaxHp;
            Source = source;
        }

        public static Combatant FromFollower(Follower follower) =>
            new Combatant(follower.Name, Side.Heroes, follower.EffectiveStats, follower);

        /// <summary>Applica danno e ritorna quanto ne è stato effettivamente inflitto.</summary>
        public int TakeDamage(int amount)
        {
            var dealt = Math.Min(CurrentHp, Math.Max(0, amount));
            CurrentHp -= dealt;
            return dealt;
        }

        public override string ToString() => $"{Name} ({CurrentHp}/{Stats.MaxHp})";
    }
}
