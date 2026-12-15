using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Pacts;

namespace FreeWarlockPacts.Core.Followers
{
    /// <summary>Un avventuriero. Il giocatore non lo controlla: può solo concedergli patti.</summary>
    public sealed class Follower
    {
        private readonly List<Pact> _pacts = new List<Pact>();

        public string Name { get; }
        public string Archetype { get; }
        public Stats BaseStats { get; }
        public IReadOnlyList<Pact> Pacts => _pacts;

        /// <summary>Quanti patti un seguace può reggere prima di spezzarsi. Valore provvisorio.</summary>
        public int MaxPacts { get; }

        public Follower(string name, string archetype, Stats baseStats, int maxPacts = 3)
        {
            Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Serve un nome.", nameof(name)) : name;
            Archetype = archetype ?? string.Empty;
            BaseStats = baseStats.Clamped();
            MaxPacts = Math.Max(0, maxPacts);
        }

        public bool CanAcceptPact(Pact pact) =>
            pact != null && _pacts.Count < MaxPacts && _pacts.All(p => p.Id != pact.Id);

        /// <summary>Stringe un patto. Ritorna false se il seguace ne ha già troppi o ha già questo.</summary>
        public bool GrantPact(Pact pact)
        {
            if (!CanAcceptPact(pact)) return false;
            _pacts.Add(pact);
            return true;
        }

        public bool RevokePact(string pactId) => _pacts.RemoveAll(p => p.Id == pactId) > 0;

        /// <summary>Statistiche effettive: base + doni e prezzi di tutti i patti.</summary>
        public Stats EffectiveStats => StatModifier.Apply(BaseStats, _pacts.SelectMany(p => p.AllModifiers));

        /// <summary>Fede che l'entità riceve quando questo seguace vince uno scontro.</summary>
        public int TributePerVictory => _pacts.Sum(p => p.Tribute);

        public override string ToString() => $"{Name} il {Archetype} ({EffectiveStats})";
    }
}
