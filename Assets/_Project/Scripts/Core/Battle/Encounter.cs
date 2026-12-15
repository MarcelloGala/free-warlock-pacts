using System.Collections.Generic;
using FreeWarlockPacts.Core.Followers;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Battle
{
    public sealed class Encounter
    {
        public int Depth { get; }
        public IReadOnlyList<Combatant> Enemies { get; }

        public Encounter(int depth, IReadOnlyList<Combatant> enemies)
        {
            Depth = depth;
            Enemies = enemies;
        }
    }

    /// <summary>Genera scontri casuali la cui difficoltà cresce con la profondità della run.</summary>
    public sealed class EncounterGenerator
    {
        public readonly struct EnemyTemplate
        {
            public readonly string Name;
            public readonly Stats BaseStats;

            public EnemyTemplate(string name, Stats baseStats)
            {
                Name = name;
                BaseStats = baseStats;
            }
        }

        public static readonly IReadOnlyList<EnemyTemplate> DefaultEnemies = new[]
        {
            new EnemyTemplate("Goblin", new Stats(14, 5, 1, 6)),
            new EnemyTemplate("Lupo famelico", new Stats(18, 6, 1, 8)),
            new EnemyTemplate("Scheletro", new Stats(20, 5, 3, 3)),
            new EnemyTemplate("Cultista", new Stats(16, 7, 1, 5)),
            new EnemyTemplate("Orco", new Stats(32, 8, 3, 2)),
        };

        /// <summary>Crescita delle statistiche nemiche per ogni livello di profondità.</summary>
        public double StatGrowthPerDepth { get; set; } = 0.12;

        private readonly IRandom _random;
        private readonly IReadOnlyList<EnemyTemplate> _templates;

        public EncounterGenerator(IRandom random, IReadOnlyList<EnemyTemplate> templates = null)
        {
            _random = random;
            _templates = templates ?? DefaultEnemies;
        }

        public int EnemyCountFor(int depth) => System.Math.Min(2 + depth / 3, 6);

        public double ScaleFor(int depth) => 1.0 + StatGrowthPerDepth * System.Math.Max(0, depth);

        public Encounter Generate(int depth)
        {
            var scale = ScaleFor(depth);
            var count = EnemyCountFor(depth);
            var enemies = new List<Combatant>(count);
            for (var i = 0; i < count; i++)
            {
                var template = _random.Pick(_templates);
                enemies.Add(new Combatant($"{template.Name} #{i + 1}", Side.Enemies, template.BaseStats.Scaled(scale)));
            }
            return new Encounter(depth, enemies);
        }
    }
}
