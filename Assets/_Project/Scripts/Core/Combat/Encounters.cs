using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Combat
{
    /// <summary>Le difficoltà degli scontri. Facile, Media e Difficile sono quelle dell'SRD 5.2 (bassa, moderata, alta);
    /// Letale è nostra: una volta e mezza la Difficile, rara.</summary>
    public enum EncounterDifficulty
    {
        Facile,
        Media,
        Difficile,
        Letale
    }

    /// <summary>Uno scontro pronto: i mostri e quanto valgono.</summary>
    public sealed class Encounter
    {
        public EncounterDifficulty Difficulty { get; set; }
        public int Budget { get; set; }
        public int Xp => Monsters.Sum(m => m.Xp);
        public List<MonsterTemplate> Monsters { get; } = new List<MonsterTemplate>();
    }

    /// <summary>
    /// Il generatore di scontri, con le regole di costruzione dell'SRD 5.2: ogni personaggio porta un budget di punti
    /// esperienza (per livello e difficoltà), il totale si riempie di mostri senza superarlo.
    /// </summary>
    public static class Encounters
    {
        /// <summary>Budget per personaggio, livelli 1-20: bassa, moderata, alta (SRD 5.2, "Combat Encounters").</summary>
        private static readonly int[,] PerCharacter =
        {
            { 50, 75, 100 }, { 100, 150, 200 }, { 150, 225, 400 }, { 250, 375, 500 }, { 500, 750, 1100 },
            { 600, 1000, 1400 }, { 750, 1300, 1700 }, { 1000, 1700, 2100 }, { 1300, 2000, 2600 }, { 1600, 2300, 3100 },
            { 1900, 2900, 4100 }, { 2200, 3700, 4700 }, { 2600, 4200, 5400 }, { 2900, 4900, 6200 }, { 3300, 5400, 7800 },
            { 3800, 6100, 9800 }, { 4500, 7200, 11700 }, { 5000, 8700, 14200 }, { 5500, 10700, 17200 }, { 6400, 13200, 22000 }
        };

        /// <summary>Al massimo tanti mostri: la griglia è 8×8.</summary>
        public const int MaxFoes = 6;

        public static int BudgetFor(int level, EncounterDifficulty d)
        {
            var l = Math.Max(1, Math.Min(20, level)) - 1;
            return d switch
            {
                EncounterDifficulty.Facile => PerCharacter[l, 0],
                EncounterDifficulty.Media => PerCharacter[l, 1],
                EncounterDifficulty.Difficile => PerCharacter[l, 2],
                _ => PerCharacter[l, 2] * 3 / 2
            };
        }

        public static int BudgetFor(IEnumerable<int> levels, EncounterDifficulty d) => levels.Sum(l => BudgetFor(l, d));

        /// <summary>
        /// Pesca la difficoltà: gli scontri facili e medi sono la regola, i difficili capitano, i letali sono rari.
        /// La minaccia del luogo (0-100) sposta i pesi verso l'alto.
        /// </summary>
        public static EncounterDifficulty PickDifficulty(IRandom random, IReadOnlyList<double> weights, int threat = 0, double lethalMax = 0.04)
        {
            var w = new double[4];
            for (var i = 0; i < 4; i++) w[i] = i < weights.Count ? Math.Max(0, weights[i]) : 0;
            // Ogni 25 punti di minaccia un quinto del peso facile passa ai difficili.
            var shift = Math.Min(w[0], w[0] * 0.2 * (threat / 25));
            w[0] -= shift;
            w[2] += shift * 0.9;
            w[3] += shift * 0.1;
            var total = w.Sum();
            // Il letale resta raro anche nelle zone peggiori: l'eccesso diventa difficile.
            if (total > 0 && w[3] > total * lethalMax)
            {
                var excess = w[3] - total * lethalMax;
                w[3] -= excess;
                w[2] += excess;
            }
            if (total <= 0) return EncounterDifficulty.Media;
            var roll = random.Range(0, 10000) / 10000.0 * total;
            for (var i = 0; i < 4; i++)
            {
                if (roll < w[i]) return (EncounterDifficulty)i;
                roll -= w[i];
            }
            return EncounterDifficulty.Media;
        }

        /// <summary>I mostri che si incontrano in quel tipo di luogo (o tutti gli ostili se sono troppo pochi).</summary>
        public static List<MonsterTemplate> PoolFor(RegionKind? place)
        {
            var hostile = MonsterTemplate.SrdAll.Where(m => m.Hostile).ToList();
            if (place == null) return hostile;
            var local = hostile.Where(m => m.LivesIn(place.Value)).ToList();
            return local.Count >= 8 ? local : hostile;
        }

        /// <summary>Costruisce uno scontro per una compagnia con questi livelli.</summary>
        public static Encounter Build(IRandom random, IReadOnlyList<int> levels, EncounterDifficulty d, RegionKind? place)
        {
            var enc = new Encounter { Difficulty = d, Budget = BudgetFor(levels, d) };
            var pool = PoolFor(place);
            var budget = enc.Budget;
            var maxCr = MaxLeaderCr(levels, d);
            var maxFoes = MaxFoesFor(levels);
            pool = pool.Where(m => m.Cr <= maxCr).ToList();
            if (pool.Count == 0) pool = PoolFor(place).OrderBy(m => m.Cr).ThenBy(m => m.Id).Take(5).ToList();

            // Il capo: un mostro che da solo vale tra un terzo e tutto il budget, e alla portata del gruppo.
            var leaders = pool.Where(m => m.Xp <= budget && m.Xp * 3 >= budget).ToList();
            var leader = leaders.Count > 0 ? random.Pick(leaders)
                : pool.Where(m => m.Xp <= budget).OrderByDescending(m => m.Xp).ThenBy(m => m.Id).FirstOrDefault()
                  ?? pool.OrderBy(m => m.Xp).ThenBy(m => m.Id).First();
            enc.Monsters.Add(leader);
            var left = budget - leader.Xp;

            // Gregari: dello stesso tipo se si può (lupi coi lupi, non morti coi non morti), finché il budget regge.
            var floor = Math.Max(1, budget / 20);
            while (enc.Monsters.Count < maxFoes && left >= floor)
            {
                var fit = pool.Where(m => m.Xp <= left && m.Xp >= floor).ToList();
                if (fit.Count == 0) break;
                var kin = fit.Where(m => m.Type == leader.Type).ToList();
                // Spesso è un altro come il capo, o uno della sua specie.
                var pick = fit.Contains(leader) && random.Range(0, 100) < 40 ? leader
                    : kin.Count > 0 && random.Range(0, 100) < 75 ? random.Pick(kin) : random.Pick(fit);
                enc.Monsters.Add(pick);
                left -= pick.Xp;
            }
            enc.Monsters.Sort((a, b) => b.Xp.CompareTo(a.Xp));
            return enc;
        }

        /// <summary>
        /// Il mostro più forte che un gruppo può incontrare. Il budget SRD conta i punti esperienza, ma un solo mostro
        /// che picchia due volte a turno stende un gruppo piccolo di livello basso: chi è in pochi incontra mostri più deboli.
        /// </summary>
        public static double MaxLeaderCr(IReadOnlyList<int> levels, EncounterDifficulty d)
        {
            var avg = levels.DefaultIfEmpty(1).Average();
            var size = Math.Max(1, levels.Count);
            var cap = size <= 2 ? avg / 2 : size == 3 ? avg * 0.75 : avg;
            cap += d switch { EncounterDifficulty.Difficile => 1, EncounterDifficulty.Letale => 2, _ => 0 } * (avg >= 3 ? 1 : 0.25);
            return Math.Max(0.25, cap);
        }

        /// <summary>Quanti nemici al massimo: ai livelli bassi mai troppi più dei membri del gruppo.</summary>
        public static int MaxFoesFor(IReadOnlyList<int> levels)
        {
            var size = Math.Max(1, levels.Count);
            var avg = levels.DefaultIfEmpty(1).Average();
            return Math.Min(MaxFoes, avg <= 2 ? size + 1 : size * 2);
        }

        /// <summary>Un gruppo ferito non va cercato da mostri duri: la difficoltà scende di un passo sotto i tre quarti dei PF.</summary>
        public static EncounterDifficulty Soften(EncounterDifficulty d, double hpFraction) =>
            hpFraction < 0.75 && d > EncounterDifficulty.Facile ? d - 1 : d;

        /// <summary>Uno scontro fisso (per le reliquie): mostri per id SRD.</summary>
        public static Encounter Preset(IReadOnlyList<int> levels, params string[] ids)
        {
            var enc = new Encounter { Difficulty = EncounterDifficulty.Difficile };
            foreach (var id in ids)
            {
                var m = MonsterTemplate.ById(id);
                if (m != null) enc.Monsters.Add(m);
            }
            enc.Budget = enc.Xp;
            enc.Difficulty = Rate(levels, enc.Xp);
            return enc;
        }

        /// <summary>Quanto è dura una certa somma di punti esperienza per questa compagnia.</summary>
        public static EncounterDifficulty Rate(IReadOnlyList<int> levels, int xp)
        {
            if (xp <= BudgetFor(levels, EncounterDifficulty.Facile)) return EncounterDifficulty.Facile;
            if (xp <= BudgetFor(levels, EncounterDifficulty.Media)) return EncounterDifficulty.Media;
            if (xp <= BudgetFor(levels, EncounterDifficulty.Difficile)) return EncounterDifficulty.Difficile;
            return EncounterDifficulty.Letale;
        }

        /// <summary>Il livello minimo per cui uno scontro di questi punti esperienza è al più Difficile per un gruppo di tanti.</summary>
        public static int RecommendedLevel(int xp, int partySize = 4)
        {
            for (var l = 1; l <= 20; l++)
                if (BudgetFor(l, EncounterDifficulty.Difficile) * partySize >= xp) return l;
            return 20;
        }

        /// <summary>I combattenti per la battaglia: nomi con lettera se ce n'è più d'uno uguale.</summary>
        public static List<Combatant> Spawn(Encounter enc, int danger)
        {
            var list = new List<Combatant>();
            var counts = enc.Monsters.GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.Count());
            var seen = new Dictionary<string, int>();
            for (var i = 0; i < enc.Monsters.Count; i++)
            {
                var t = enc.Monsters[i];
                seen[t.Id] = seen.TryGetValue(t.Id, out var n) ? n + 1 : 1;
                var name = counts[t.Id] > 1 ? $"{t.Name} {(char)('A' + seen[t.Id] - 1)}" : t.Name;
                list.Add(Combatant.ForMonster("m" + i, name, t, danger));
            }
            return list;
        }
    }
}
