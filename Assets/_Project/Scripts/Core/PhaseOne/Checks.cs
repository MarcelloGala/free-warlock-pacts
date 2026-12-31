using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Le caratteristiche di D&amp;D, nell'ordine in cui stanno sulla scheda (<see cref="Talent.Scores"/>).</summary>
    public enum Ability
    {
        Forza,
        Destrezza,
        Costituzione,
        Intelligenza,
        Saggezza,
        Carisma
    }

    /// <summary>Le abilità che servono nelle missioni, con i nomi del SRD 5.2.1 in italiano.</summary>
    public enum Skill
    {
        Persuasione,
        Inganno,
        Intimidire,
        Intrattenere,
        Furtivita,
        RapiditaDiMano,
        Atletica,
        Indagare,
        Arcano,
        Storia,
        Religione,
        Percezione,
        Intuizione,
        Medicina,
        Sopravvivenza,
        AddestrareAnimali
    }

    /// <summary>In cosa è bravo qualcuno, fuori dallo scontro.</summary>
    public sealed class Talent
    {
        /// <summary>I modificatori, da Forza a Carisma.</summary>
        public int[] Scores;
        public Skill[] Knows;
        /// <summary>Le "mani esperte" del ladro: qui la competenza vale doppio.</summary>
        public Skill[] Expert = Array.Empty<Skill>();
    }

    /// <summary>Una prova già tirata, com'è salvata.</summary>
    [Serializable]
    public sealed class Check
    {
        /// <summary>Quale momento della missione decide: <see cref="Checks.Traces"/>, <see cref="Checks.Extra"/> o <see cref="Checks.Turning"/>.</summary>
        public string what = "";
        public string who = "";
        public Skill skill;
        /// <summary>Il d20 che vale, quello scartato (0 = tiro senza vantaggio), e il d4 di Guida (0 = nessuno).</summary>
        public int roll, dropped, guide;
        public int bonus, target;

        public int Total => roll + bonus + guide;
        public bool Passed => Total >= target;
        /// <summary>Di quanto è riuscita, o fallita se è sotto zero.</summary>
        public int Margin => Total - target;
    }

    /// <summary>
    /// Le prove di caratteristica delle missioni: 1d20 più il modificatore, più la competenza, contro una difficoltà. Tira chi è più bravo del gruppo. Quello che
    /// ne viene fuori lo decide <see cref="Story"/>; qui ci sono i numeri, tutti da ritoccare qui.
    /// </summary>
    public static class Checks
    {
        /// <summary>Le tracce; quello che nota in più chi ha l'occhio giusto; il momento che decide la missione.</summary>
        public const string Traces = "tracce", Extra = "indizio", Turning = "svolta";

        /// <summary>La difficoltà di partenza a ogni livello: in D&amp;D 10 è facile e 15 è media.</summary>
        private static readonly int[] Base = { 12, 13, 13, 14, 14 };
        /// <summary>Quanto è più difficile un guaio lasciato peggiorare o uno per due gruppi, e quanto è più facile se un ragno ha già guardato.</summary>
        private const int Worse = 1, Big = 2, Whispered = 2;
        /// <summary>Con questo margine la prova va benissimo, o malissimo.</summary>
        public const int Wide = 5;
        /// <summary>Quanto aggiunge un bardo a ogni prova del gruppo.</summary>
        private const int Factotum = 1;

        private static Talent T(int str, int dex, int con, int wit, int wis, int cha, params Skill[] knows) => new Talent { Scores = new[] { str, dex, con, wit, wis, cha }, Knows = knows };

        private static readonly Talent Nobody = T(0, 0, 0, 0, 0, 0);

        private static readonly Dictionary<string, Talent> People = new Dictionary<string, Talent>
        {
            [Cast.Fosco] = T(0, 2, 2, 0, 0, 3, Skill.Inganno, Skill.Furtivita),
            [Cast.Ottavia] = T(3, 1, 2, 0, 1, 0, Skill.Atletica, Skill.Percezione, Skill.Intimidire),
            [Cast.Nello] = T(1, 0, 1, 0, 3, 2, Skill.Medicina, Skill.Intuizione, Skill.Religione),
            ["brunilde"] = T(3, 1, 2, 0, 1, 0, Skill.Atletica, Skill.Sopravvivenza, Skill.Intimidire),
            ["teofilo"] = T(2, 0, 1, 0, 3, 1, Skill.Religione, Skill.Storia, Skill.Intuizione),
            ["zanna"] = T(3, 2, 3, 0, 1, 1, Skill.Intimidire, Skill.Persuasione, Skill.AddestrareAnimali),
            ["silvano"] = T(1, 3, 1, 0, 2, 0, Skill.Sopravvivenza, Skill.Percezione, Skill.Furtivita, Skill.AddestrareAnimali),
            ["ardesia"] = T(2, 0, 2, 1, 3, 0, Skill.Medicina, Skill.Intuizione, Skill.Intimidire),
            ["baldo"] = T(3, 2, 2, 0, 1, 0, Skill.Atletica, Skill.Percezione, Skill.Intimidire),
            ["ombretta"] = new Talent
            {
                Scores = new[] { 1, 3, 1, 1, 1, 1 }, Knows = new[] { Skill.Furtivita, Skill.RapiditaDiMano, Skill.Indagare, Skill.Percezione }, Expert = new[] { Skill.Furtivita, Skill.Indagare }
            },
            ["costanza"] = T(3, 0, 2, 0, 1, 2, Skill.Persuasione, Skill.Atletica, Skill.Religione),
            ["ermete"] = T(0, 1, 1, 3, 1, 0, Skill.Arcano, Skill.Storia, Skill.Indagare),
            ["fiorello"] = T(0, 2, 1, 1, 0, 3, Skill.Intrattenere, Skill.Persuasione, Skill.Inganno),
            [Candidates.Isotta] = T(0, 2, 1, 2, 0, 3, Skill.Arcano, Skill.Indagare, Skill.Storia),
            [Candidates.Grumo] = T(3, 0, 2, 0, 1, 2, Skill.Atletica, Skill.Intimidire),
            [Candidates.Pepita] = T(0, 3, 1, 0, 0, 3, Skill.Intrattenere, Skill.Inganno),
            [Candidates.Corvino] = T(1, 3, 1, 1, 1, 2, Skill.Furtivita, Skill.RapiditaDiMano, Skill.Percezione)
        };

        public static Talent Of(string who) => People.TryGetValue(who ?? "", out var t) ? t : Nobody;

        public static Ability AbilityOf(Skill skill) => skill switch
        {
            Skill.Atletica => Ability.Forza, Skill.Furtivita => Ability.Destrezza, Skill.RapiditaDiMano => Ability.Destrezza, Skill.Indagare => Ability.Intelligenza, Skill.Arcano => Ability.Intelligenza,
            Skill.Storia => Ability.Intelligenza, Skill.Religione => Ability.Intelligenza, Skill.Percezione => Ability.Saggezza, Skill.Intuizione => Ability.Saggezza, Skill.Medicina => Ability.Saggezza,
            Skill.Sopravvivenza => Ability.Saggezza, Skill.AddestrareAnimali => Ability.Saggezza, _ => Ability.Carisma
        };

        public static string Name(Skill skill) => skill switch
        {
            Skill.Furtivita => "Furtività", Skill.RapiditaDiMano => "Rapidità di mano", Skill.AddestrareAnimali => "Addestrare animali", _ => skill.ToString()
        };

        // ---------------------------------------------------------------- i numeri

        /// <summary>Quanto aggiunge al d20, da solo.</summary>
        public static int Bonus(string who, int level, Skill skill)
        {
            var t = Of(who);
            var ability = (int)AbilityOf(skill);
            var mine = t.Scores[ability];
            // Al livello 4 sale la caratteristica in cui è più bravo.
            if (level >= 4 && ability == Array.IndexOf(t.Scores, t.Scores.Max())) mine++;
            var proficiency = 2 + (Math.Max(1, level) - 1) / 4;
            return mine + (t.Expert.Contains(skill) ? 2 * proficiency : t.Knows.Contains(skill) ? proficiency : 0);
        }

        /// <summary>Chi c'è: il gruppo di Fosco, e quelli venuti ad aiutarlo.</summary>
        private static List<(string who, int level)> Company(PhaseOneState s) =>
            Journal.Party(s).Select(seat => (Partings.Holder(s, seat), s.level)).Concat(Joint.Allies(s).SelectMany(p => Bands.Company(p).Select(who => (who, p.level)))).ToList();

        /// <summary>Il più bravo di tutti in questa cosa, e il suo bonus con quello che ci mette il bardo.</summary>
        public static (string who, int bonus) Best(PhaseOneState s, Skill skill) => Best(Company(s), skill);

        private static (string who, int bonus) Best(List<(string who, int level)> all, Skill skill)
        {
            var (who, level) = all.OrderByDescending(p => Bonus(p.who, p.level, skill)).First();
            return (who, Bonus(who, level, skill) + (all.Any(p => Classes.Of(p.who) == Classes.Bard && p.level >= 2) ? Factotum : 0));
        }

        /// <summary>Un chierico che conosce Guida ci mette un d4, ma non per se stesso.</summary>
        private static bool Guided(PhaseOneState s, string who) => Guided(Company(s), who);
        private static bool Guided(List<(string who, int level)> all, string who) => all.Any(p => p.who != who && Classes.KnowsCantrip(p.who, Act.Guida));

        /// <summary>La difficoltà normale a questo livello.</summary>
        public static int Level(int level) => Base[Math.Max(1, Math.Min(Base.Length, level)) - 1];

        public static int Target(PhaseOneState s, Quest q) =>
            Level(s.level) + (q.worse > 0 ? Worse : 0) + (q.big ? Big : 0) - (q.whispered ? Whispered : 0);

        /// <summary>Chi nota una cosa in più senza che nessuno gliela chieda: il ladro sempre, il mago dove ci sono libri e rovine. Null se non c'è.</summary>
        internal static string Sharp(PhaseOneState s, Quest q) => Company(s).Where(p => Classes.Of(p.who) == Classes.Rogue || Classes.Of(p.who) == Classes.Wizard && p.level >= 2 && q.place == "santuario")
            .OrderByDescending(p => Bonus(p.who, p.level, Skill.Indagare)).Select(p => p.who).FirstOrDefault();

        /// <summary>Si tira, e resta scritto nella missione.</summary>
        /// <param name="edge">Con vantaggio: due dadi, vale il più alto.</param>
        /// <param name="who">Chi la fa; null = il più bravo.</param>
        internal static Check Roll(PhaseOneState s, Quest q, string what, Skill skill, bool edge, string who = null) => Roll(s, q.checks, what, skill, Target(s, q), edge, who);

        internal static Check Roll(PhaseOneState s, List<Check> kept, string what, Skill skill, int target, bool edge, string who = null)
        {
            var (best, bonus) = Best(s, skill);
            if (who != null && who != best) bonus += Bonus(who, LevelOf(s, who), skill) - Bonus(best, LevelOf(s, best), skill);
            who ??= best;
            var c = new Check { what = what, who = who, skill = skill, roll = s.dice.Die(20), bonus = bonus, target = target };
            if (edge)
            {
                var other = s.dice.Die(20);
                (c.roll, c.dropped) = (Math.Max(c.roll, other), Math.Min(c.roll, other));
            }
            if (Guided(s, who)) c.guide = s.dice.Die(4);
            kept.Add(c);
            return c;
        }

        private static int LevelOf(PhaseOneState s, string who) => Company(s).First(p => p.who == who).level;

        /// <summary>Quante volte su cento riesce.</summary>
        public static int Chance(PhaseOneState s, Quest q, Skill skill, bool edge) => Chance(s, Target(s, q), skill, edge);

        internal static int Chance(PhaseOneState s, int target, Skill skill, bool edge)
        {
            var (who, bonus) = Best(s, skill);
            return Chance(bonus, Guided(s, who), target, edge);
        }

        private static int Chance(int bonus, bool guided, int target, bool edge)
        {
            var guides = guided ? new[] { 1, 2, 3, 4 } : new[] { 0 };
            return (int)Math.Round(100 * guides.Average(g =>
            {
                var fail = Math.Max(0, Math.Min(20, target - bonus - g - 1)) / 20.0;
                return 1 - (edge ? fail * fail : fail);
            }));
        }

        // ---------------------------------------------------------------- gli altri gruppi

        /// <summary>La prova di un altro gruppo, tirata prima che la patrona parli: senza aiuto, e con il suo (stesso dado, più uno).</summary>
        internal static (Check plain, Check helped) Roll(PactedState p, SavedDice dice, Skill skill)
        {
            var all = Bands.Company(p).Select(who => (who, p.level)).ToList();
            var (best, bonus) = Best(all, skill);
            int roll = dice.Die(20), other = dice.Die(20), guide = Guided(all, best) ? dice.Die(4) : 0;
            return (new Check { what = Traces, who = best, skill = skill, roll = roll, guide = guide, bonus = bonus, target = Level(p.level) },
                new Check { what = Traces, who = best, skill = skill, roll = Math.Max(roll, other), dropped = Math.Min(roll, other), guide = guide, bonus = bonus, target = Level(p.level) });
        }

        /// <summary>«Abilità, quante volte su cento», per il gruppo di un altro warlock.</summary>
        internal static string Odds(PactedState p, Skill skill, bool edge)
        {
            var all = Bands.Company(p).Select(who => (who, p.level)).ToList();
            var (best, bonus) = Best(all, skill);
            return $"{Name(skill)}, {Chance(bonus, Guided(all, best), Level(p.level), edge)}%";
        }

        // ---------------------------------------------------------------- a parole

        /// <summary>Il tiro, come si legge nella scena.</summary>
        internal static Line Told(Check c)
        {
            var sum = $"{c.roll}{(c.dropped > 0 ? $" (scartato {c.dropped})" : "")} {(c.bonus < 0 ? "-" : "+")} {Math.Abs(c.bonus)}{(c.guide > 0 ? $" + {c.guide} di Guida" : "")}";
            return new Line("", $"{Name(c.skill)}, tira {Cast.True(c.who)}: {sum} = {c.Total}, serviva {c.target}. {(c.Passed ? "<color=#7ddc8a>Riuscita.</color>" : "<color=#ff5a5a>Fallita.</color>")}").Exactly();
        }

        /// <summary>La stessa cosa in due parole, per il diario.</summary>
        internal static string Short(Check c) => $"{Name(c.skill)}, {Cast.True(c.who)}: {c.Total} su {c.target}, {(c.Passed ? "riuscita" : "fallita")}.";

        /// <summary>In cosa è bravo, sulla scheda.</summary>
        public static string About(string who, int level)
        {
            var knows = Of(who).Knows.OrderByDescending(k => Bonus(who, level, k)).Select(k => $"{Name(k)} +{Bonus(who, level, k)}").ToList();
            return knows.Count == 0 ? "" : "Fuori dallo scontro: " + string.Join(", ", knows) + ".";
        }
    }
}
