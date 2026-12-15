using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.Followers
{
    /// <summary>Modifica a una statistica: prima si sommano i flat, poi si applicano le percentuali.</summary>
    [Serializable]
    public readonly struct StatModifier
    {
        public readonly StatType Stat;
        public readonly int Flat;
        /// <summary>Percentuale additiva: 0.2 = +20%, -0.1 = -10%.</summary>
        public readonly double Percent;

        public StatModifier(StatType stat, int flat = 0, double percent = 0)
        {
            Stat = stat;
            Flat = flat;
            Percent = percent;
        }

        public static Stats Apply(Stats baseStats, IEnumerable<StatModifier> modifiers)
        {
            var list = modifiers as IReadOnlyCollection<StatModifier> ?? modifiers.ToList();
            var result = baseStats;
            foreach (StatType type in Enum.GetValues(typeof(StatType)))
            {
                int flat = 0;
                double percent = 0;
                foreach (var m in list)
                {
                    if (m.Stat != type) continue;
                    flat += m.Flat;
                    percent += m.Percent;
                }
                var value = (baseStats.Get(type) + flat) * (1.0 + percent);
                result = result.With(type, (int)Math.Round(value));
            }
            return result.Clamped();
        }

        public override string ToString()
        {
            var parts = new List<string>();
            if (Flat != 0) parts.Add($"{Flat:+0;-0} {Stat}");
            if (Percent != 0) parts.Add($"{Percent * 100:+0;-0}% {Stat}");
            return parts.Count == 0 ? $"nessun effetto su {Stat}" : string.Join(", ", parts);
        }
    }
}
