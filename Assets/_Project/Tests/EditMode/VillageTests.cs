using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I paesini dopo Gormash: arrivarci, farsi degli amici con i lavori generati, l'ordine, l'assalto e il nido, sulla mappa vera.</summary>
    public class VillageTests
    {
        private static WorldMap _map;

        private static WorldMap Map()
        {
            if (_map != null) return _map;
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "Assets", "_Project", "Resources", "Map", "world.json");
                if (File.Exists(p)) return _map = WorldMap.FromJson(File.ReadAllText(p), 1600f / 480f);
            }
            Assert.Ignore("world.json non trovato");
            return null;
        }

        /// <summary>Gormash è presa, Fosco è al livello 5, e il mondo si apre.</summary>
        private static WorldTrip After(int seed = 1, int power = 30)
        {
            var s = PhaseOneState.New(seed);
            s.power = power;
            s.day = 70;
            s.Give(Items.Potion);
            s.threads.AddRange(new[] { Dagna.MillThread, Beast.PoacherThread, StolenCart.Name, ShrineLights.Name, MissingBoy.Name });
            var b = Spells.Branches[seed % Spells.Branches.Length];
            Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
            Spells.Specialize(s, b.Id, Spells.Common[0].Act, b.Others[0].Act);
            Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips[1 + seed % 4].Act, Spells.Common[0].Act, Spells.Common[4].Act, b.Others[0].Act);
            s.level = 5;
            Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
            Conquest.Plant(s);
            s.Remember(Conquest.Finished);
            s.nestDay = s.day;
            s.GoTo(Steps.Mondo);
            return new WorldTrip(s, Map());
        }

        /// <summary>Come <see cref="After"/>, già nel paesino e con questi amici.</summary>
        private static WorldTrip Settled(int seed, int which, params string[] friends)
        {
            var t = After(seed);
            var v = t.S.villages[which];
            v.seen = true;
            v.threads.AddRange(friends);
            t.W.at = v.id;
            t.W.since = Clock.Now(t.S);
            return t;
        }

        private static List<string> Read(PhaseOneState s, Func<IReadOnlyList<Line>> script, int pick = 0)
        {
            var said = new List<string>();
            for (var l = script(); s.line < l.Count; l = script())
            {
                Assert.That(l.Take(said.Count).Select(x => x.Text), Is.EqualTo(said));
                var line = l[s.line];
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                said.Add(line.Text);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, pick % line.Choices.Length), Is.True);
                else s.line++;
            }
            Assert.That(said, Is.Not.Empty);
            return said;
        }

        private static bool Fought(PhaseOneState s)
        {
            var f = s.OpenFight();
            Assert.That(s.step, Is.EqualTo(Steps.ScontroPaesino));
            foreach (var a in f.S.fighters) Assert.That(f.Arena.Blocked(a.At), Is.False, a.name);
            f.NextTurn();
            for (var i = 0; i < 500 && !f.S.over; i++)
            {
                f.AutoTurn();
                f.NextTurn();
            }
            Assert.That(f.S.over, Is.True);
            var won = f.S.won;
            s.CloseFight();
            return won;
        }

        private static void Decide(PhaseOneState s, bool won)
        {
            var f = s.OpenFight();
            f.S.over = true;
            f.S.won = won;
            s.CloseFight();
        }

        /// <summary>Le ore passano, e camminano: fino alla prima tappa che non è la mappa.</summary>
        private static string Until(WorldTrip t, params string[] steps)
        {
            var s = t.S;
            for (var i = 0; i < 200000; i++)
            {
                var next = s.step == Steps.Mondo ? t.Stay(0.1f) : t.Walk(0.2f);
                if (next == null) continue;
                if (steps.Contains(next)) return next;
                switch (next)
                {
                    case Steps.Mondo: case Steps.Cammino: s.GoTo(next); break;
                    case Steps.Agguato: case Steps.Gufo: t.W.ambushAt = -1; s.GoTo(Steps.Cammino); break;
                    case Steps.Riposo: case Steps.RiposoLungo: Rest.Mend(s); s.GoTo(t.Walking ? Steps.Cammino : Steps.Mondo); break;
                    default: Assert.Fail("Si sono fermati per " + next); break;
                }
            }
            Assert.Fail("Non arrivano mai");
            return null;
        }

        [Test]
        public void TheVillages_AppearOnlyAfterGormash_AndAreTheNearestByLand()
        {
            var before = PhaseOneState.New(1);
            before.level = 2;
            before.GoTo(Steps.Mondo);
            Assert.That(new WorldTrip(before, Map()).S.villages, Is.Empty);

            var t = After();
            Assert.That(t.S.villages.Count, Is.EqualTo(Villages.Count));
            Assert.That(t.S.villages.Select(v => v.id), Is.Unique);
            Assert.That(t.S.villages.Select(v => v.tale), Is.Unique);
            var lengths = t.S.villages.Select(v => Map().PathLength(Map().Path(WorldTrip.Home, v.id))).ToList();
            Assert.That(lengths, Is.Ordered);
            foreach (var v in t.S.villages)
            {
                Assert.That(Map().Get(v.id).SiteType, Is.EqualTo("villaggio"));
                Assert.That(v.id, Is.Not.EqualTo(WorldTrip.Home));
                Assert.That(t.Known(), Does.Contain(v.id));
            }
            t.Open();
            Assert.That(t.S.villages.Count, Is.EqualTo(Villages.Count), "una volta sola");
        }

        [Test]
        public void FoscoWantsTheNearestVillage_AndTheDreamCanPushToAnother()
        {
            var t = After();
            Assert.That(t.W.ideas[0], Is.EqualTo(t.S.villages[0].id));
            Assert.That(WorldTrip.IsCity(Map().Get(t.W.ideas[1])), Is.True, "Ottavia vuole una città");
            Assert.That(t.W.ideas[2], Is.EqualTo(t.S.villages[1].id));
        }

        [Test]
        public void IfTheyDoNotGetAlong_OttaviaProposesTheVillage_AndWins()
        {
            var t = After();
            t.S.bond = -4;
            t.W.ideas[0] = t.W.at; // un’idea che non vale più: ne riparlano da capo
            t.Open();
            Assert.That(t.S.villages.Select(v => v.id), Does.Contain(t.OttaviaVote));
            Assert.That(t.S.villages.Select(v => v.id), Does.Not.Contain(t.FoscoVote));
            Assert.That(t.W.ideas, Is.Unique);
            Assert.That(t.FoscoWins, Is.False);
        }

        [Test]
        public void ArrivingInAVillage_TheyLookAround_ThenTakeItsJobs()
        {
            for (var seed = 1; seed <= 6; seed++)
            {
                var t = After(seed);
                var v = t.S.villages[0];
                t.W.push = "";
                t.W.ideas.Clear();
                t.W.ideas.Add(v.id);
                t.S.GoTo(Steps.VotoMondo);
                t.S.GoTo(t.Depart());
                Assert.That(Until(t, Steps.Paesino), Is.EqualTo(Steps.Paesino));
                Assert.That(t.W.at, Is.EqualTo(v.id));
                t.S.GoTo(Steps.Paesino);
                Read(t.S, () => VillageTales.Arrival(t.S));
                VillageTales.Seen(t.S);
                t.S.GoTo(Steps.Mondo);
                Assert.That(t.StayLeft, Is.GreaterThan(20), "almeno un giorno");
                Assert.That(Until(t, Steps.Bacheca), Is.EqualTo(Steps.Bacheca));
                Quests.Look(t.S, Map());
                var sheets = Quests.Here(t.S).ToList();
                Assert.That(sheets.Count, Is.EqualTo(Quests.Sheets));
                Assert.That(sheets.All(q => q.town == v.id), Is.True);
            }
        }

        [Test]
        public void AJobWellDone_TiesWhoAskedForIt_AndThreeAreEnough()
        {
            var t = Settled(3, 0);
            var v = t.S.villages[0];
            for (var i = 0; i < 40 && Villages.Unsettled(v); i++)
            {
                t.W.jobs = 0;
                Assert.That(t.Offers, Is.True);
                var before = v.threads.ToList();
                var q = Quests.Invent(t.S, Map());
                Assert.That(v.threads, Does.Not.Contain(q.giver), "chi ha già un filo non chiede altro");
                t.S.quests.Add(q);
                t.S.errand = q.id;
                t.S.GoTo(Steps.Bivio);
                var story = Story.Of(q);
                Read(t.S, () => story.Decide(t.S), i);
                story.Finish(t.S);
                Assert.That(v.threads.Take(before.Count), Is.EqualTo(before));
                Assert.That(v.threads.Count - before.Count, Is.InRange(0, 1));
                if (v.threads.Count > before.Count) Assert.That(v.threads.Last(), Is.EqualTo(q.giver));
                t.S.GoTo(Steps.Mondo);
            }
            Assert.That(v.threads.Count, Is.EqualTo(Villages.Needed));
            Assert.That(t.Offers, Is.False, "qui hanno finito");
        }

        [Test]
        public void TheOrder_NeedsThreadsAndPower_AndIsPaidOnce()
        {
            var t = After(1, 0);
            var s = t.S;
            var v = s.villages[1];
            Assert.That(Villages.Order(s, v.id), Is.False, "nessun filo");
            s.power = 40;
            v.threads.AddRange(new[] { "oste", "fabbro" });
            Assert.That(Villages.Order(s, v.id), Is.False, "due fili non bastano");
            s.power = 0;
            v.threads.Clear();
            v.threads.AddRange(new[] { "oste", "fabbro", "mugnaio" });
            Assert.That(Villages.Order(s, v.id), Is.False, "niente Potere");
            s.power = 40;
            s.devotion = 5;
            var willing = Villages.Price(s, v);
            s.devotion = -5;
            Assert.That(Villages.Price(s, v), Is.GreaterThan(willing));
            s.villages[0].taken = true;
            var price = Villages.Price(s, v);
            int bond = s.bond, marks = s.corruption;
            Assert.That(Villages.Order(s, v.id), Is.True);
            Assert.That(s.power, Is.EqualTo(40 - price));
            Assert.That((s.corruption, s.bond), Is.EqualTo((marks + 1, bond - 1)), "controvoglia resta un segno");
            Assert.That(Villages.Order(s, v.id), Is.False);
            s.villages[2].threads.AddRange(new[] { "oste", "fabbro", "mugnaio" });
            Assert.That(Villages.Order(s, s.villages[2].id), Is.False, "uno alla volta");
            Assert.That(Relic.Marks(s), Is.Not.EqualTo("Nessuno"));
        }

        [Test]
        public void WithAnOrder_TheyGoStraightThere_FromWhereverTheyAre()
        {
            for (var seed = 1; seed <= 12; seed++)
            {
                var t = After(seed);
                var s = t.S;
                var v = s.villages[seed % Villages.Count];
                v.seen = true;
                v.threads.AddRange(new[] { "oste", "fabbro", "mugnaio" });
                // Metà delle volte l'ordine arriva mentre stanno andando da un'altra parte.
                if (seed % 2 == 0)
                {
                    var city = t.W.ideas[1];
                    t.W.ideas.Clear();
                    t.W.ideas.Add(city);
                    s.GoTo(Steps.VotoMondo);
                    s.GoTo(t.Depart());
                    for (var i = 0; i < 40 * seed && s.step == Steps.Cammino; i++)
                        if (t.Walk(0.2f) is { } next && next != Steps.Agguato && next != Steps.Gufo) s.GoTo(next == Steps.VotoMondo ? Steps.Mondo : next);
                    t.W.ambushAt = -1;
                    if (t.Deciding) continue;
                }
                if (seed % 3 == 0) s.wounds.Add(new Wound { who = Cast.Ottavia, lost = 5 });
                Assert.That(Villages.Order(s, v.id), Is.True);
                Assert.That(Until(t, Steps.Vigilia), Is.EqualTo(Steps.Vigilia));
                Assert.That(t.W.at, Is.EqualTo(v.id));
            }
        }

        [Test]
        public void TheWholeConquest_ReachesTheEnd_WhateverYouChoose()
        {
            var friends = new[] { "oste", "erborista", "fabbro", "ortolana", "mugnaio", Cast.Shepherd, "mercante", Cast.Trader };
            for (var seed = 0; seed < 24; seed++)
            {
                var t = Settled(seed, seed % 3, friends[seed % 8], friends[(seed + 1 + seed / 8) % 8], friends[(seed + 5) % 8]);
                var s = t.S;
                var v = s.villages[seed % 3];
                s.devotion = seed % 2 == 0 ? 0 : -4;
                Assert.That(Villages.Order(s, v.id), Is.True);
                for (var tries = 0; !v.taken; tries++)
                {
                    Assert.That(tries, Is.LessThan(30));
                    Assert.That(Until(t, Steps.Vigilia), Is.EqualTo(Steps.Vigilia));
                    s.GoTo(Steps.Vigilia);
                    var said = Read(s, () => VillageTales.Council(s), seed / 2);
                    foreach (var f in v.threads) Assert.That(said, Does.Contain(Villages.Effect(f)));
                    s.GoTo(Steps.Assalto);
                    Read(s, () => VillageTales.Assault(s));
                    int day = s.day, had = v.threads.Count;
                    if (Fought(s))
                    {
                        Assert.That(s.step, Is.EqualTo(Steps.CullaPaesino));
                        Read(s, () => VillageTales.Cradle(s), seed / 4);
                        int before = s.power, gain = Villages.Gain(s);
                        Assert.That(Villages.Take(s), Is.EqualTo(gain));
                        Assert.That(s.power, Is.EqualTo(before + gain));
                        break;
                    }
                    Assert.That(s.step, Is.EqualTo(Steps.RitirataPaesino));
                    Assert.That((s.day, v.threads.Count), Is.EqualTo((day + 2, had - 1)));
                    Read(s, () => VillageTales.Retreat(s));
                    s.GoTo(Steps.Mondo);
                    Assert.That(t.Offers, Is.True, "serve un altro amico");
                    v.threads.Add(friends.First(f => !v.threads.Contains(f) && f != v.torn));
                    var power = s.power;
                    Assert.That(Villages.Order(s, v.id), Is.True);
                    Assert.That(s.power, Is.EqualTo(power), "l'ordine era già pagato");
                }
                Assert.That(v.taken && s.world.order.Length == 0, Is.True);
                Assert.That(Villages.Order(s, v.id), Is.False);
                Assert.That(VillageTales.Morning(v), Is.Not.Empty);
                Assert.That(Journal.Quests(s).Any(e => e.Title == v.name && e.State == JournalEntry.Mark.Done), Is.True);
            }
        }

        [Test]
        public void TheFight_IsHardButFair_AndEveryHelpMakesItEasier()
        {
            float Wins(int tale, bool night, params string[] friends)
            {
                var won = 0;
                const int Tries = 40;
                for (var seed = 1; seed <= Tries; seed++)
                {
                    var s = Settled(seed, tale, friends).S;
                    s.world.order = s.villages[tale].id;
                    s.Remember(night ? Villages.ByNight : Villages.ByDay);
                    s.GoTo(Steps.Assalto);
                    if (Fought(s)) won++;
                }
                return won / (float)Tries;
            }
            for (var tale = 0; tale < 3; tale++)
            {
                float alone = Wins(tale, false), day = Wins(tale, false, "oste", "mugnaio", Cast.Shepherd), night = Wins(tale, true, "fabbro", "mercante", "erborista");
                TestContext.WriteLine($"{tale}: senza aiuti {alone:0.00}, di giorno con tre fili {day:0.00}, di notte con tre fili {night:0.00}");
                Assert.That(day, Is.InRange(0.6f, 0.97f));
                Assert.That(night, Is.GreaterThanOrEqualTo(0.7f));
                Assert.That(alone, Is.LessThan(night));
                Assert.That(alone, Is.LessThan(day));
            }
        }

        // ---------------------------------------------------------------- un rivale nel nido bruciato

        /// <summary>Il primo paesino era della patrona, il nido è bruciato, e il Divoratore, se c'è, beve in una città lontana.</summary>
        private static (PhaseOneState s, VillageState v) Burned(int seed, bool devourer, int tale = 0)
        {
            var s = Settled(seed, tale, "oste", "mugnaio", Cast.Shepherd).S;
            var v = s.villages[tale];
            (v.burned, v.vacant) = (true, s.day);
            foreach (var next in new Action[] { () => s.devourer.next = s.day + 900, () => s.ashKing.next = s.day + 900, () => s.warden.next = s.day + 900 }) next();
            if (devourer) (s.devourer.city, s.devourer.since) = ("zuggul", s.day - 3);
            return (s, v);
        }

        private static List<string> Days(PhaseOneState s, int days)
        {
            var told = new List<string>();
            for (var i = 0; i < days; i++)
            {
                s.day++;
                told.AddRange(City.Tick(s, Map()));
            }
            return told;
        }

        [Test]
        public void ABurnedNest_CallsTheNearestRival_WhoGainsTimeInHisCity()
        {
            var (s, v) = Burned(1, true);
            Assert.That(Villages.Report(s, v).Any(l => l.Contains("Era tuo")), Is.True);
            Assert.That(Days(s, Squatters.After - 1), Is.Empty);
            Assert.That(v.rival, Is.Empty);
            var since = s.devourer.since;
            var told = Days(s, 1);
            Assert.That(v.rival, Is.EqualTo(Core.Life.Rivals.Hunger));
            Assert.That(s.devourer.since, Is.EqualTo(since - Squatters.Leap));
            Assert.That(told.Count(x => x.Contains(v.name)), Is.EqualTo(1));
            // Si vedono i segni, mai il nome: quello lo sa chi l'ha scoperto.
            var said = string.Join(" ", told.Concat(Villages.Report(s, v)));
            Assert.That(said, Does.Not.Contain("Divoratore"));
            s.Remember(Devourer.Known);
            Assert.That(string.Join(" ", Villages.Report(s, v)), Does.Contain("Divoratore"));
            Days(s, 10);
            Assert.That(s.devourer.since, Is.EqualTo(since - Squatters.Leap), "una volta sola");
        }

        [Test]
        public void WithNoRivalAtWork_OrWithATruce_TheVillageStaysEmpty()
        {
            var (s, v) = Burned(1, false);
            Days(s, 20);
            Assert.That(v.rival, Is.Empty);
            (s, v) = Burned(1, true);
            s.truces.Add(new Truce { who = Core.Life.Rivals.Hunger, city = "zuggul", name = "Zuggul", on = true, since = s.day, last = s.day, until = s.day + 60, breaks = s.day + 50 });
            Days(s, 20);
            Assert.That(v.rival, Is.Empty);
        }

        [Test]
        public void TakingItBack_SendsHimAway_AndPaysALittleMore()
        {
            foreach (var who in Core.Life.Rivals.All)
            {
                var (s, v) = Burned(2, true);
                (v.vacant, v.rival) = (0, who);
                s.world.order = v.id;
                Assert.That(VillageTales.Assault(s).Any(l => l.Who == Squatters.Envoy(v)), Is.True);
                Assert.That(VillageTales.Council(s).Any(l => l.Text.Contains("riprenderci")), Is.True);
                Assert.That(VillageFight.Foes(s).Count(f => f.id == "inviato"), Is.EqualTo(1));
                var before = s.power;
                var gain = Villages.Take(s);
                Assert.That(gain, Is.EqualTo(Villages.Reward + Squatters.Loot));
                Assert.That(s.power, Is.EqualTo(before + gain));
                Assert.That((v.taken, v.rival, v.burned), Is.EqualTo((true, "", false)));
            }
        }

        [Test]
        public void WithHisEnvoy_TheFightIsHarder_ButStillFair()
        {
            for (var tale = 0; tale < 3; tale++)
            {
                var won = 0;
                for (var seed = 1; seed <= 40; seed++)
                {
                    var (s, v) = Burned(seed, true, tale);
                    v.rival = Core.Life.Rivals.All[seed % 3];
                    s.world.order = v.id;
                    s.Remember(Villages.ByDay);
                    s.GoTo(Steps.Assalto);
                    if (Fought(s)) won++;
                }
                TestContext.WriteLine($"da solo {tale}: con l’inviato, di giorno con tre fili, {won * 100 / 40}");
                Assert.That(won * 100 / 40, Is.InRange(40, 95));
            }
        }

        [Test]
        public void ATakenVillage_GivesPowerEveryDay()
        {
            var t = Settled(1, 0, "oste", "fabbro", "mugnaio");
            var s = t.S;
            Villages.Order(s, s.villages[0].id);
            Villages.Take(s);
            s.GoTo(Steps.Mondo);
            var before = s.power;
            Clock.Pass(s, 72);
            s.GoTo(Steps.Mondo);
            Assert.That(s.power - before, Is.EqualTo(3 * (Nest.PerDay(s) + Villages.PerDay)));
            Assert.That(t.StayLeft, Is.Zero);
            Assert.That(Villages.Unsettled(s.villages[0]), Is.False);
        }

        [Test]
        public void ALostFight_CostsAThread_AndTheOrderFalls()
        {
            var t = Settled(1, 2, "oste", "mugnaio", "fabbro");
            var s = t.S;
            Assert.That(Villages.Order(s, s.villages[2].id), Is.True);
            s.Remember(Villages.ByDay);
            s.GoTo(Steps.Assalto);
            Decide(s, false);
            Assert.That(s.villages[2].threads, Is.EqualTo(new[] { "oste", "mugnaio" }));
            Assert.That(s.world.order, Is.Empty);
            Assert.That(s.Has(Villages.ByDay), Is.False);
            Assert.That(Villages.Price(s, s.villages[2]), Is.Zero);
        }
    }
}
