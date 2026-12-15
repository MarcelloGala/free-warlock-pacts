using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Followers;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Battle
{
    public sealed class BattleResult
    {
        public Side? Winner { get; }
        public int Rounds { get; }
        public IReadOnlyList<string> Log { get; }
        public IReadOnlyList<Combatant> Heroes { get; }
        public IReadOnlyList<Combatant> Enemies { get; }

        public bool HeroesWon => Winner == Side.Heroes;
        public IEnumerable<Combatant> SurvivingHeroes => Heroes.Where(h => h.IsAlive);

        public BattleResult(Side? winner, int rounds, IReadOnlyList<string> log,
            IReadOnlyList<Combatant> heroes, IReadOnlyList<Combatant> enemies)
        {
            Winner = winner;
            Rounds = rounds;
            Log = log;
            Heroes = heroes;
            Enemies = enemies;
        }
    }

    /// <summary>
    /// Battaglia automatica a turni. Ogni round tutti i vivi agiscono in ordine di Velocità
    /// e attaccano un nemico vivo a caso. Nessun input del giocatore.
    /// </summary>
    public sealed class BattleSimulator
    {
        /// <summary>Oltre questo numero di round lo scontro finisce in pareggio (nessun vincitore).</summary>
        public int MaxRounds { get; set; } = 50;

        public double CritChance { get; set; } = 0.1;

        private readonly IRandom _random;

        public BattleSimulator(IRandom random) => _random = random;

        public BattleResult Simulate(Party party, Encounter encounter)
        {
            var heroes = party.Members.Select(Combatant.FromFollower).ToList();
            return Simulate(heroes, encounter.Enemies.ToList());
        }

        public BattleResult Simulate(IReadOnlyList<Combatant> heroes, IReadOnlyList<Combatant> enemies)
        {
            var log = new List<string>();
            var everyone = heroes.Concat(enemies).ToList();
            var round = 0;

            while (round < MaxRounds && heroes.Any(h => h.IsAlive) && enemies.Any(e => e.IsAlive))
            {
                round++;
                log.Add($"--- Round {round} ---");

                // A parità di velocità decide un tiro casuale, così l'ordine non dipende dalla lista.
                var turnOrder = everyone
                    .Where(c => c.IsAlive)
                    .Select(c => (c, roll: _random.NextDouble()))
                    .OrderByDescending(t => t.c.Stats.Speed)
                    .ThenBy(t => t.roll)
                    .Select(t => t.c)
                    .ToList();

                foreach (var actor in turnOrder)
                {
                    if (!actor.IsAlive) continue;

                    var foes = (actor.Side == Side.Heroes ? enemies : heroes).Where(f => f.IsAlive).ToList();
                    if (foes.Count == 0) break;

                    var target = _random.Pick(foes);
                    var (damage, crit) = RollDamage(actor, target);
                    var dealt = target.TakeDamage(damage);

                    log.Add($"{actor.Name} colpisce {target.Name} per {dealt}{(crit ? " (critico!)" : "")}" +
                            (target.IsAlive ? $" [{target.CurrentHp}/{target.Stats.MaxHp}]" : " e lo abbatte."));
                }
            }

            Side? winner = null;
            if (!enemies.Any(e => e.IsAlive)) winner = Side.Heroes;
            else if (!heroes.Any(h => h.IsAlive)) winner = Side.Enemies;

            log.Add(winner switch
            {
                Side.Heroes => $"Vittoria degli eroi in {round} round.",
                Side.Enemies => $"Gli eroi cadono al round {round}.",
                _ => $"Stallo dopo {round} round."
            });

            return new BattleResult(winner, round, log, heroes, enemies);
        }

        private (int damage, bool crit) RollDamage(Combatant attacker, Combatant defender)
        {
            // Formula provvisoria: attacco meno metà difesa, ±20% di varianza, minimo 1.
            var raw = attacker.Stats.Attack - defender.Stats.Defense / 2.0;
            var variance = 0.8 + _random.NextDouble() * 0.4;
            var crit = _random.Chance(CritChance);
            var damage = raw * variance * (crit ? 1.5 : 1.0);
            return (Math.Max(1, (int)Math.Round(damage)), crit);
        }
    }
}
