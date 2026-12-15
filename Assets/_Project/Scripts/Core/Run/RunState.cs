using System.Collections.Generic;
using FreeWarlockPacts.Core.Battle;
using FreeWarlockPacts.Core.Followers;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Run
{
    /// <summary>
    /// Loop minimale di una run: il party affronta scontri sempre più duri finché non cade.
    /// Ogni vittoria rende Fede all'entità in base ai tributi dei patti.
    /// </summary>
    public sealed class RunState
    {
        public Party Party { get; }
        public int Depth { get; private set; }
        public int Faith { get; private set; }
        public bool IsOver { get; private set; }
        public IReadOnlyList<BattleResult> History => _history;

        private readonly List<BattleResult> _history = new List<BattleResult>();
        private readonly EncounterGenerator _encounters;
        private readonly BattleSimulator _simulator;

        public RunState(Party party, IRandom random)
            : this(party, new EncounterGenerator(random), new BattleSimulator(random))
        {
        }

        public RunState(Party party, EncounterGenerator encounters, BattleSimulator simulator)
        {
            Party = party;
            _encounters = encounters;
            _simulator = simulator;
        }

        /// <summary>Gioca il prossimo scontro. Ritorna null se la run è già finita.</summary>
        public BattleResult PlayNextEncounter()
        {
            if (IsOver) return null;

            var result = _simulator.Simulate(Party, _encounters.Generate(Depth));
            _history.Add(result);

            if (result.HeroesWon)
            {
                // Pagano tributo solo i seguaci sopravvissuti allo scontro.
                foreach (var hero in result.SurvivingHeroes)
                    Faith += hero.Source?.TributePerVictory ?? 0;
                Depth++;
            }
            else
            {
                IsOver = true;
            }

            return result;
        }

        /// <summary>Gioca finché il party non cade o si raggiunge il limite di sicurezza.</summary>
        public void PlayUntilDefeat(int maxEncounters = 100)
        {
            for (var i = 0; i < maxEncounters && !IsOver; i++) PlayNextEncounter();
        }
    }
}
