using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>La città che vive da sola: un anno di Gormash, con tanti semi diversi.</summary>
    public sealed class LifeTests
    {
        private const int Seeds = 60;
        private static readonly Dictionary<int, Town> Years = new Dictionary<int, Town>();

        private static Town Gormash(int seed) => Settlers.Found("Gormash", "orchi", 30, seed, Settlers.Gormash);

        private static Town Year(Town t, int days = 365)
        {
            for (var i = 0; i < days; i++) t.Pass();
            return t;
        }

        private static IEnumerable<Town> All()
        {
            for (var s = 0; s < Seeds; s++) yield return Years.TryGetValue(s, out var t) ? t : Years[s] = Year(Gormash(s));
        }

        [Test]
        public void EveryoneIsACharacter()
        {
            var t = Gormash(3);
            Assert.That(t.people.Count, Is.EqualTo(30));
            Assert.That(t.people.Select(p => p.name).Distinct().Count(), Is.EqualTo(30));
            Assert.That(t.Chief.name, Is.EqualTo("Ulmak"));
            foreach (var p in t.people)
            {
                Assert.That(p.traits.Count, Is.EqualTo(2), p.name);
                Assert.That(Races.All, Does.Contain(p.race));
                Assert.That(p.age, Is.LessThan(Races.Span(p.race)), p.name);
                Assert.That(p.cls.Length > 0 && p.job.Length > 0, Is.EqualTo(p.Adult), p.name);
            }
            var dagna = t.people.First(p => p.name == "Dagna");
            Assert.That(dagna.Calls(t.people.First(p => p.name == "Tarsk")), Is.EqualTo("suo padre"));
        }

        [Test]
        public void WhatTheyDoFitsWhatTheyAre()
        {
            foreach (var t in Enumerable.Range(0, 20).Select(Gormash))
            {
                foreach (var p in t.people.Where(p => p.Adult)) Assert.That(p.past, Is.Not.Empty, p.name);
                Assert.That(t.people.Any(p => p.job.StartsWith("cacciat") && p.cls != "ranger"), Is.False);
                Assert.That(t.people.Any(p => p.job.StartsWith("sacerdot") && p.cls != "chierico" && p.cls != "paladino"), Is.False);
            }
        }

        [Test]
        public void FreePartiesRoamFromTheStart_SomeOfThemStrong()
        {
            var early = Enumerable.Range(0, Seeds).Select(s => Year(Gormash(s), 90)).SelectMany(t => t.bands).ToList();
            Assert.That(early.Count, Is.GreaterThan(Seeds / 3));
            var strong = All().Count(t => t.bands.Any(b => b.who.Average(id => t.Get(id).level) >= 6));
            Assert.That(strong, Is.GreaterThan(Seeds / 3));
            Assert.That(All().Any(t => t.deeds.Any(d => d.kind == "si-ferma")) && All().Any(t => t.deeds.Any(d => d.kind == "riparte")));
        }

        [Test]
        public void ABattleKillsOneOrTwo_AndDamageIsMendedInDays()
        {
            foreach (var t in Enumerable.Range(100, 150).Select(s => Year(Gormash(s))))
            {
                foreach (var d in t.deeds.Where(d => d.kind == "battaglia-persa")) Assert.That(t.people.Count(p => p.dead && t.deeds.Last(x => x.cast.Contains(p.id)) == d), Is.InRange(1, 2), d.text);
                foreach (var d in t.deeds.Where(d => d.kind == "riparato")) Assert.That(d.day - t.deeds[d.cause].day, Is.LessThan(10), d.text);
            }
        }

        [Test]
        public void SameSeed_SameYear() => Assert.That(string.Join("\n", Year(Gormash(5)).deeds.Select(d => d.text)), Is.EqualTo(string.Join("\n", Year(Gormash(5)).deeds.Select(d => d.text))));

        [Test]
        public void EveryDeedComesAfterItsCause()
        {
            foreach (var t in All())
                foreach (var d in t.deeds)
                {
                    Assert.That(t.deeds[d.id], Is.SameAs(d));
                    if (d.cause < 0) continue;
                    Assert.That(d.cause, Is.LessThan(d.id), d.text);
                    Assert.That(t.deeds[d.cause].day, Is.LessThanOrEqualTo(d.day), d.text);
                }
        }

        [Test]
        public void TheDeadStayDead()
        {
            foreach (var t in All())
                foreach (var p in t.people.Where(p => p.dead))
                {
                    // L'ultimo fatto in cui c'è è la sua morte: dopo non fa più niente.
                    var last = t.deeds.Last(d => d.cast.Contains(p.id));
                    Assert.That(last.weight, Is.GreaterThanOrEqualTo(7), $"{t.seed}: {p.name}, {last.text}");
                    Assert.That(p.traces, Is.Empty, p.name);
                }
        }

        [Test]
        public void TheTownLivesOn_AndDeedsBreedDeeds()
        {
            foreach (var t in All())
            {
                Assert.That(t.Living.Count(), Is.InRange(20, 40), $"seme {t.seed}");
                Assert.That(t.deeds.Count, Is.InRange(200, 700), $"seme {t.seed}");
                Assert.That(t.deeds.Count(d => d.cause >= 0), Is.GreaterThan(t.deeds.Count / 2), $"seme {t.seed}");
                Assert.That(Tales.Of(t).Count(x => x.Deeds.Count >= 5), Is.GreaterThan(5), $"seme {t.seed}");
                Assert.That(t.Chief == null || t.Chief.job == "capo del paese");
                Assert.That(t.Living.Count(p => p.job == "capo del paese"), Is.LessThanOrEqualTo(1), $"seme {t.seed}");
            }
            Assert.That(All().Average(t => t.people.Count(p => p.dead)), Is.InRange(1.5, 5));
        }

        [Test]
        public void OneHugeEventAtATime()
        {
            foreach (var t in All())
            {
                var on = false;
                foreach (var d in t.deeds)
                {
                    if (d.kind == "faida" || d.kind == "rivolta")
                    {
                        Assert.That(on, Is.False, d.text);
                        on = true;
                    }
                    if (d.kind == "faida-finita" || d.kind == "rivolta-finita" || d.kind == "rivolta-spenta" || d.kind == "capo-caduto") on = false;
                }
            }
            Assert.That(All().Any(t => t.deeds.Any(d => d.kind == "faida")) && All().Any(t => t.deeds.Any(d => d.kind == "rivolta")));
        }

        [Test]
        public void TheWordsAreClean()
        {
            foreach (var d in All().SelectMany(t => t.deeds))
            {
                Assert.That(d.text, Does.Not.Contain("  ").And.Not.Contain("{").And.Not.Contain(" ad B").And.Not.Contain(".."), d.text);
                Assert.That(char.IsUpper(d.text[0]) || d.text[0] == 'È', d.text);
                Assert.That(".”?".Contains(d.text[d.text.Length - 1]), d.text);
            }
        }

        [Test]
        public void EveryWhisperCanStartAStory()
        {
            foreach (var w in Whispers.All.Where(w => w != Whispers.Recall))
            {
                var best = 0;
                for (var s = 0; s < 8; s++)
                {
                    var t = Year(Gormash(s), 1);
                    if (!(Whispers.Send(t, t.people[1], w) is { } d)) continue;
                    Year(t, 200);
                    best = System.Math.Max(best, Tales.Of(t).First(x => x.Root == d).Deeds.Count);
                }
                Assert.That(best, Is.GreaterThan(5), w);
            }
        }

        [Test]
        public void AnOldGrudgeCanBeWokenUp()
        {
            var woken = 0;
            for (var s = 0; s < 8; s++)
            {
                var t = Year(Gormash(s), 120);
                var a = t.people.FirstOrDefault(p => t.Here(p) && p.Adult && Whispers.Ember(p)?.mark == Mark.Wrong && t.Here(t.Get(Whispers.Ember(p).about)));
                if (a == null) continue;
                var old = Whispers.Ember(a);
                var d = Whispers.Send(t, a, Whispers.Recall);
                Assert.That(d.cause, Is.EqualTo(old.cause), "la storia riprende da dov'era");
                Assert.That(a.Has(Mark.Wrong, old.about), Is.Not.Null);
                woken++;
            }
            Assert.That(woken, Is.GreaterThan(3));
        }

        [Test]
        public void TheFilterKeepsFewNews()
        {
            foreach (var t in All().Take(10))
                for (var w = 0; w < 52; w++)
                {
                    Assert.That(Tales.News(t, w).Count, Is.LessThanOrEqualTo(3));
                    var mine = t.deeds.Where(d => d.day > w * 7 && d.day <= w * 7 + 7 && d.weight >= 3 && d.cast.Contains(4)).ToList();
                    Assert.That(mine, Is.SubsetOf(Tales.News(t, w, 3, new[] { 4 })), "chi si segue passa sempre");
                }
        }

        [Test]
        public void ItWorksInAVillage_AndInACrowd()
        {
            Assert.That(Tales.Of(Year(Settlers.Found("Paesino", "halfling", 9, 1))).Max(x => x.Deeds.Count), Is.GreaterThan(5));
            var big = Year(Settlers.Found("Altamura", "umani", 300, 1), 60);
            Assert.That(big.people.Select(p => p.name).Distinct().Count(), Is.EqualTo(big.people.Count));
        }
    }
}
