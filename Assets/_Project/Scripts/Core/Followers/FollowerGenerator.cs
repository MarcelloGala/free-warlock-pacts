using System.Collections.Generic;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Followers
{
    /// <summary>Genera avventurieri casuali. Nomi e archetipi sono segnaposto da sostituire con dati veri.</summary>
    public sealed class FollowerGenerator
    {
        public readonly struct Archetype
        {
            public readonly string Name;
            public readonly Stats BaseStats;

            public Archetype(string name, Stats baseStats)
            {
                Name = name;
                BaseStats = baseStats;
            }
        }

        public static readonly IReadOnlyList<Archetype> DefaultArchetypes = new[]
        {
            new Archetype("Guerriero", new Stats(40, 9, 5, 4)),
            new Archetype("Ladro", new Stats(28, 8, 2, 9)),
            new Archetype("Chierico", new Stats(34, 6, 4, 5)),
            new Archetype("Bardo", new Stats(26, 6, 2, 7)),
            new Archetype("Paladino", new Stats(42, 7, 6, 3)),
        };

        public static readonly IReadOnlyList<string> DefaultNames = new[]
        {
            "Aldric", "Brisa", "Corvo", "Delfina", "Eustachio", "Fiammetta", "Gaspare",
            "Ilaria", "Lucano", "Morgana", "Nestore", "Ortensia", "Pellegrino", "Quirina"
        };

        private readonly IRandom _random;
        private readonly IReadOnlyList<Archetype> _archetypes;
        private readonly IReadOnlyList<string> _names;

        public FollowerGenerator(IRandom random, IReadOnlyList<Archetype> archetypes = null, IReadOnlyList<string> names = null)
        {
            _random = random;
            _archetypes = archetypes ?? DefaultArchetypes;
            _names = names ?? DefaultNames;
        }

        public Follower Generate()
        {
            var archetype = _random.Pick(_archetypes);
            // Piccola variazione individuale, così due guerrieri non sono identici.
            var jitter = 0.9 + _random.NextDouble() * 0.2;
            return new Follower(_random.Pick(_names), archetype.Name, archetype.BaseStats.Scaled(jitter));
        }

        public Party GenerateParty(int size)
        {
            var members = new List<Follower>();
            for (var i = 0; i < size; i++) members.Add(Generate());
            return new Party(members);
        }
    }
}
