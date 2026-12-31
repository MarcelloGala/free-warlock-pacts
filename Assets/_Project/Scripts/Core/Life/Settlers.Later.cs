using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Lo stesso paese dopo molti anni: chi ha una razza che dura è ancora lì, gli altri hanno lasciato qualcuno con il loro nome in bocca.</summary>
    public static partial class Settlers
    {
        /// <summary>Quanti dei nuovi discendono da qualcuno che si conosceva: uno su tanti.</summary>
        private const int Heirs = 3;

        /// <summary>Ha lo stesso nome e la stessa faccia di cento anni fa, e non è la stessa persona.</summary>
        private static readonly string[] Namesakes =
        {
            "Porta il nome di chi faceva questo mestiere cento anni fa. Ha ereditato anche l’insegna, e le lamentele.", "Si chiama come il bisnonno, e fa lo stesso lavoro. Così non hanno dovuto rifare i cartelli.",
            "C’è un ritratto di cento anni fa con la stessa faccia. È venuto male già allora.", "In famiglia il nome passa al primo che nasce, insieme al mutuo.",
            "Cento anni fa qui c’era già uno con questo nome. Pare fosse più simpatico."
        };

        /// <summary>Campa ancora tutti questi anni?</summary>
        public static bool Outlives(string race, int age, int years) => age + years < Races.Span(race);

        /// <summary>
        /// Gli anni non si vivono uno per uno: si fonda di nuovo il paese, e poi ci si rimette dentro chi è sopravvissuto e il sangue di chi non c'è più.
        /// </summary>
        /// <param name="known">Chi in paese c'è di sicuro: i nipoti hanno lo stesso mestiere, lo stesso nome e la stessa faccia.</param>
        public static Town Later(Town old, int years, int size, int seed, IReadOnlyList<Known> known = null)
        {
            var fixedOnes = known?.Count ?? 0;
            var stays = old.people.Where(p => old.Here(p) && !p.guest && Outlives(p.race, p.age, years)).ToList();
            var t = Found(old.name, old.race, size, seed, known);
            var f = new Fate(seed, years, -1, 2);
            var now = new Dictionary<int, int>();
            // Chi ha una faccia nota tiene il suo posto: gli altri prendono quello di uno nuovo.
            foreach (var p in stays.Where(p => p.id < fixedOnes)) now[p.id] = p.id;
            var free = t.people.Skip(fixedOnes).Where(p => p.id != t.chief).ToList();
            foreach (var (p, i) in stays.Where(p => p.id >= fixedOnes).Take(free.Count).Select((p, i) => (p, i))) now[p.id] = free[i].id;
            foreach (var (was, id) in now.Select(x => (x.Key, x.Value))) Return(t, old.Get(was), t.Get(id), years);
            foreach (var (was, id) in now.Select(x => (x.Key, x.Value)))
                foreach (var b in old.Get(was).bonds.Where(b => now.ContainsKey(b.who) && b.who > was))
                {
                    Person p = t.Get(id), q = t.Get(now[b.who]);
                    if (b.kin != Kin.None && p.KinOf(q) == Kin.None) t.Tie(p, q, b.kin);
                    t.Warm(p, q, b.value - p.Feels(q));
                }
            foreach (var p in t.people.Take(fixedOnes).Where(p => !now.ContainsValue(p.id)))
                p.past = p.Adult ? Namesakes[p.id % Namesakes.Length] : "In famiglia i nomi si riusano, come i vestiti. Questo è un po’ largo.";
            Descend(t, old, f, now.Values, fixedOnes);
            return t;
        }

        /// <summary>È ancora qui, con gli anni in più e la stessa sedia.</summary>
        private static void Return(Town t, Person was, Person p, int years)
        {
            foreach (var b in p.bonds.ToList())
                if (t.Get(b.who).With(p.id) is { } back) t.Get(b.who).bonds.Remove(back);
            p.bonds.Clear();
            p.traces.Clear();
            p.embers.Clear();
            // Uno nuovo che si chiama come lui: è lui quello che c'era prima.
            foreach (var same in t.people.Where(x => x != p && x.name == was.name)) same.name = p.name;
            (p.name, p.race, p.female, p.age, p.birthday, p.cls, p.level, p.xp, p.money) = (was.name, was.race, was.female, was.age + years, was.birthday, was.cls, was.level, was.xp, was.money);
            (p.job, p.past, p.desire, p.likesMen, p.likesWomen) = (was.job, was.past, was.desire, was.likesMen, was.likesWomen);
            p.traits = was.traits.ToList();
            // I bambini di allora adesso sono grandi.
            if (p.Adult && p.cls.Length == 0) GrowUp(t, p, new Fate(t.seed, years, p.id, 3));
            if (p.id != t.chief && p.job == "capo del paese") Settle(t, p, new Fate(t.seed, years, p.id, 4));
        }

        /// <summary>Qualcuno discende da chi si conosceva: ne ha un tratto, il mestiere a volte, e i nemici sempre.</summary>
        private static void Descend(Town t, Town old, Fate f, ICollection<int> taken, int fixedOnes)
        {
            var blood = new List<(Person was, Person p)>();
            var dead = old.people.Where(p => !p.guest && p.cls.Length > 0 && !taken.Contains(p.id) && !Outlives(p.race, p.age, 100)).OrderByDescending(p => p.bonds.Count(b => b.value <= -5)).ThenBy(p => p.id).ToList();
            foreach (var p in t.people.Skip(fixedOnes).Where(p => p.Adult && !taken.Contains(p.id)))
            {
                if (blood.Count >= t.people.Count / Heirs) break;
                if (dead.Find(x => x.race == p.race) is not { } was) continue;
                dead.Remove(was);
                blood.Add((was, p));
                if (!p.Is(was.traits[0]) && !Clash(was.traits[0], p.traits[1])) p.traits[0] = was.traits[0];
                p.past = f.Pick(new[]
                {
                    $"Discende da {was.name}. Ne ha il naso, e qualche conto in sospeso.", $"In casa c’è un ritratto di {was.name}. Lo guardano tutti male, a turno.",
                    $"{was.name} era della sua famiglia. Racconta la storia sempre uguale, e sempre a chi non l’ha chiesta."
                });
            }
            foreach (var (was, p) in blood)
                foreach (var (foe, q) in blood.Where(x => x.p.id > p.id && was.Feels(x.was) <= -5)) t.Warm(p, q, -7 - p.Feels(q));
        }
    }
}
