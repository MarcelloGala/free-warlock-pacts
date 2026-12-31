using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I guai veri degli abitanti che diventano fogli, e i sussurri che decidono come vanno a finire.</summary>
    public partial class QuestTests
    {
        /// <summary>Una sera a Gormash con i fogli già appesi, e gli abitanti che hanno chiesto qualcosa.</summary>
        private static (PhaseOneState s, List<Quest> lived) Lived(int seed, bool nello = true)
        {
            var s = At(Steps.SognoFogli, seed, nello ? 3 : 2, nello);
            Errands.Clear(s);
            Residents.Open(s, Map, WorldTrip.Home);
            s.day += seed % 5 * 30;
            Quests.Refresh(s, Map);
            return (s, Quests.Here(s).Where(q => q.lived).ToList());
        }

        private static string World(PhaseOneState s) => string.Join("\n", Residents.Find(s, WorldTrip.Home).town.deeds.Select(d => d.day + d.kind + string.Join(",", d.cast)));

        /// <summary>La notte: sussurra quel foglio e quel finale. Rende la scelta che hanno fatto la mattina.</summary>
        private static string Whisper(PhaseOneState s, Quest q, int aim)
        {
            Read(s, () => Errands.Night(s), Errands.Open(s).IndexOf(q.id) + 1, aim + 1);
            Rest.WakeUp(s);
            s.GoTo(Steps.Bacheca);
            Read(s, () => Errands.Board(s));
            return s.errand;
        }

        [Test]
        public void EveryTrouble_OfTheResidents_ReachesTheEnd([Values] bool nello)
        {
            var seen = new HashSet<(string, int)>();
            int boards = 0, sheets = 0;
            // I guai dei Lord rivali a Gormash non ci sono mai: hanno le loro prove in QuestTests.Devourer e QuestTests.King.
            var all = LifeStory.Lives.Where(l => !Trouble.OfHim(l.Truth) && l.Truth != Trouble.Lines && l.Truth != Trouble.Stone).SelectMany(l => new[] { 0, 1, LifeStory.Dark }.Select(e => (l.Truth, e))).ToList();
            // Dopo le prime cento partite si cercano solo i guai rari che mancano ancora: i delitti non capitano tutti i giorni.
            for (var seed = 1; seed <= 1500 && (seed <= 100 || !all.All(seen.Contains)); seed++)
            {
                var (s0, lived0) = Lived(seed, nello);
                if (seed <= 100) (boards, sheets) = (boards + 1, sheets + lived0.Count);
                for (var i = 0; i < lived0.Count; i++)
                {
                    var end = (seed + i) % 3;
                    if (seed > 100)
                    {
                        end = Enumerable.Range(0, 3).FirstOrDefault(e => !seen.Contains((lived0[i].story, e)));
                        if (seen.Contains((lived0[i].story, end))) continue;
                    }
                    var (s, lived) = Lived(seed, nello);
                    var q = lived[i];
                    Assert.That((q.giver, q.story, q.deed), Is.EqualTo((lived0[i].giver, lived0[i].story, lived0[i].deed)), "stessa partita, stessi guai");
                    s.errand = q.id;
                    var errand = Story.Of(q);
                    foreach (var text in new[] { errand.Title, errand.Sheet, errand.TooLate, errand.OnTheWay(s) }) Assert.That(text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—"));
                    Assert.That(Cast.Name(errand.Found).Length > 0 || new[] { "lupo", "scheletro", "bandito" }.Contains(errand.Found), Is.True, errand.Found);
                    var deeds = Residents.Find(s, WorldTrip.Home).town.deeds.Count;
                    Do(s, seed % 3, end + 1);
                    seen.Add((q.story, errand.End(s)));
                    Assert.That((q.done, errand.Outcome(s).Length > 0), Is.EqualTo((true, true)));
                    Assert.That(Residents.Find(s, WorldTrip.Home).town.deeds.Count, Is.GreaterThan(deeds), q.story + ": il finale deve lasciare un segno in paese");
                    Assert.That(s.plots.Count, Is.EqualTo(1), "il finale l’ha detto la patrona: è un piano");
                }
            }
            TestContext.WriteLine($"{sheets / (float)boards:0.00} fogli su 3 vengono dagli abitanti; visti {string.Join(", ", seen.OrderBy(x => x).Select(x => x.Item1 + x.Item2))}");
            Assert.That(sheets / (float)boards, Is.GreaterThan(0.8f));
            Assert.That(all.Where(e => !seen.Contains(e)), Is.Empty);
        }

        [Test]
        public void AWhisper_OnHow_IsFollowed_AndGivenBackIfTheyGoElsewhere()
        {
            int followed = 0, elsewhere = 0;
            for (var seed = 1; seed <= 60; seed++)
            for (var aim = 0; aim < 3; aim++)
            {
                var (s, lived) = Lived(seed);
                if (lived.Count == 0) continue;
                var q = lived[seed % lived.Count];
                s.devotion = seed % 3 == 0 ? -4 : 2;
                var power = s.power;
                if (Whisper(s, q, aim) == q.id)
                {
                    followed++;
                    Do(s, 0, 0);
                    Assert.That(Story.Of(q).End(s), Is.EqualTo(aim), q.story);
                    Assert.That(s.plots.Count, Is.EqualTo(1));
                    Assert.That((s.plots[0].aim, s.plots[0].due - s.day), Is.EqualTo((aim, s.plots[0].due - s.day)));
                    Assert.That(s.plots[0].due, Is.GreaterThan(s.day + 1), "mai subito");
                }
                else
                {
                    elsewhere++;
                    Assert.That(s.power, Is.EqualTo(power), "il Potere speso torna indietro");
                }
            }
            TestContext.WriteLine($"seguito {followed}, altrove {elsewhere}");
            Assert.That(followed, Is.GreaterThan(elsewhere));
            Assert.That(elsewhere, Is.GreaterThan(0));
        }

        [Test]
        public void AloneTheyNeverChoose_TheDarkEnding()
        {
            for (var seed = 1; seed <= 60; seed++)
            {
                var (s, lived) = Lived(seed);
                if (lived.Count == 0) continue;
                s.errand = lived[0].id;
                Do(s, seed % 3, 0);
                Assert.That(Story.Of(lived[0]).End(s), Is.Not.EqualTo(LifeStory.Dark));
            }
        }

        [Test]
        public void APlot_RipensAfterDays_AndCanGoWrong()
        {
            var tally = new Dictionary<bool, int[]> { [true] = new int[3], [false] = new int[3] };
            var gained = 0;
            var kinds = new SortedDictionary<string, int[]>();
            for (var seed = 1; seed <= 200; seed++)
            {
                var (s, lived) = Lived(seed);
                if (lived.Count == 0) continue;
                var aim = seed % 2 == 0 ? LifeStory.Dark : seed / 2 % 2;
                var q = lived[seed % lived.Count];
                if (Whisper(s, q, aim) != q.id) continue;
                Do(s, seed % 3, 0);
                var plot = s.plots.Single();
                var (power, suspicion) = (s.power, Residents.Find(s, q.town).suspicion);
                s.GoTo(Steps.Mattina);
                Assert.That((plot.over, s.power), Is.EqualTo((false, power)), "non succede niente subito");
                for (var d = 0; d < 40 && !plot.over; d++)
                {
                    s.day++;
                    s.GoTo(Steps.Mattina);
                }
                Assert.That(plot.over, Is.True);
                Assert.That(plot.told, Is.Not.Empty);
                Assert.That(s.notes.Any(n => n.Contains(plot.title)), Is.True);
                Assert.That(Math.Sign(s.power - power), Is.EqualTo(plot.result));
                if (plot.result < 0) Assert.That(power - s.power, Is.EqualTo(1), "si rischia poco Potere");
                gained += s.power - power;
                var kind = q.story + (aim == LifeStory.Dark ? " oscuro" : " buono");
                if (!kinds.ContainsKey(kind)) kinds[kind] = new int[3];
                kinds[kind][plot.result + 1]++;
                tally[aim == LifeStory.Dark][plot.result + 1]++;
            }
            foreach (var (dark, n) in tally) TestContext.WriteLine($"{(dark ? "oscuri" : "buoni")}: rivoltati {n[0]}, spenti {n[1]}, riusciti {n[2]}");
            foreach (var (kind, n) in kinds) TestContext.WriteLine($"  {kind}: {n[0]} {n[1]} {n[2]}");
            TestContext.WriteLine($"Potere in tutto {gained}");
            foreach (var n in tally.Values)
            {
                Assert.That(n[2] / (float)n.Sum(), Is.InRange(0.5f, 0.9f));
                Assert.That(n[0], Is.GreaterThan(0), "il rischio è vero");
                Assert.That(n[1] / (float)n.Sum(), Is.LessThan(0.25f));
            }
        }

        [Test]
        public void ASuspiciousTown_StopsAsking_ThenForgets()
        {
            for (var seed = 1; seed <= 20; seed++)
            {
                var s = At(Steps.SognoFogli, seed);
                var t = Residents.Open(s, Map, WorldTrip.Home);
                t.suspicion = Residents.Full;
                Quests.Refresh(s, Map);
                Assert.That(Quests.Here(s).Count(q => q.lived), Is.EqualTo(0));
                Assert.That(Quests.Here(s).Count(), Is.EqualTo(3), "la bacheca non resta vuota");
                s.day += 90;
                Residents.Open(s, Map, WorldTrip.Home);
                Assert.That(t.suspicion, Is.EqualTo(0));
            }
        }

        [Test]
        public void WhoTheStoryNeeds_StaysAliveAndHome()
        {
            for (var seed = 1; seed <= 12; seed++)
            {
                var s = At(Steps.SognoFogli, seed);
                var t = Residents.Open(s, Map, WorldTrip.Home);
                for (var m = 0; m < 24; m++)
                {
                    s.day += 30;
                    Residents.Open(s, Map, WorldTrip.Home);
                    foreach (var p in t.town.people.Where(p => p.bound)) Assert.That((p.dead, p.gone), Is.EqualTo((false, false)), $"{seed}: {p.name}");
                }
                Assert.That(t.town.people.Count(p => p.bound), Is.EqualTo(9));
            }
        }

        [Test]
        public void SavingAndReloading_ChangesNothing_ForTheResidents()
        {
            for (var seed = 1; seed <= 6; seed++)
            {
                var s = Lived(seed).s;
                var copy = (PhaseOneState)PhaseOneTests.Photo(s);
                foreach (var x in new[] { s, copy })
                {
                    x.day += 45;
                    Quests.Refresh(x, Map);
                }
                Assert.That(World(copy), Is.EqualTo(World(s)));
                Assert.That(Quests.Here(copy).Select(q => q.story + q.giver), Is.EqualTo(Quests.Here(s).Select(q => q.story + q.giver)));
            }
        }

        [Test]
        public void ACity_LivesFastEnough_AndKeepsTheSaveSmall()
        {
            var s = At(Steps.Mondo, 4, 5);
            var city = Map.Regions.First(WorldTrip.IsCity);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var t = Residents.Open(s, Map, city.Id);
            var open = clock.ElapsedMilliseconds;
            Assert.That(t.town.Living.Count(), Is.InRange(80, 120));
            clock.Restart();
            s.day += 365;
            Residents.Open(s, Map, city.Id);
            var year = clock.ElapsedMilliseconds;
            // Quasi tutto il peso del salvataggio sono i testi e i numeri dei fatti e delle tracce.
            var size = (t.town.deeds.Sum(d => d.text.Length + 110 + 4 * d.cast.Count) + t.town.people.Sum(p => 500 + 40 * p.bonds.Count + 90 * p.traces.Count)) / 1024;
            TestContext.WriteLine($"primo arrivo {open} ms, un anno {year} ms, {size} KB");
            Assert.That(open, Is.LessThan(1500));
            Assert.That(size, Is.LessThan(2500));
        }
    }
}
