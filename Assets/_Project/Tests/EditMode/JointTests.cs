using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I lavori che due gruppi fanno insieme: quelli grossi, e quelli in cui l'altro gruppo è vicino.</summary>
    public class JointTests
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

        private const string Here = "zuggul", NextDoor = "porto_grashrok";

        /// <summary>Fosco in una città dopo la conquista, un altro warlock in un'altra (o nella stessa), e un foglio in mano.</summary>
        private static WorldTrip Ready(bool big, string where, int seed = 1)
        {
            var s = PhaseOneState.New(seed);
            s.threads.AddRange(new[] { Dagna.MillThread, Beast.PoacherThread, StolenCart.Name, ShrineLights.Name, MissingBoy.Name });
            var b = Spells.Branches[seed % Spells.Branches.Length];
            Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
            Spells.Specialize(s, b.Id, Spells.Common[0].Act, b.Others[0].Act);
            Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips[1 + seed % 4].Act, Spells.Common[0].Act, Spells.Common[4].Act, b.Others[0].Act);
            s.level = 5;
            Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
            (s.power, s.day, s.Hour) = (20, 1000, 9);
            s.Remember(Conquest.Finished);
            s.world.at = Here;
            s.world.visited.Add(Here);
            s.world.ambushes = 1;
            s.world.ideas.Add(WorldTrip.Ruin);
            var p = new PactedState { who = Candidates.All[seed % Candidates.All.Length].Id, city = where, cityName = Map().Get(where).Name, level = 4, signedOn = s.day };
            s.pacted.Add(p);
            s.GoTo(Steps.Mondo);
            Bands.Advance(s, p, Map(), Clock.Now(s) + 0.01f, 0, true);
            var story = Story.All[seed % Story.All.Length];
            s.quests.Add(new Quest { id = "prova", story = story.Truth, town = Here, giver = "oste", place = story.Places[0], blame = story.Blames[0], big = big, born = s.day, force = big ? 1.6f : 0 });
            s.errand = "prova";
            return new WorldTrip(s, Map());
        }

        private static PactedState Other(WorldTrip t) => t.S.pacted[0];

        /// <summary>Si fa quella scelta, e si va dove dice.</summary>
        private static void Choose(PhaseOneState s, int pick)
        {
            s.GoTo(Joint.BeforeJob(s, Map()));
            Assert.That(s.step, Is.EqualTo(Steps.Alleati));
            var ask = Joint.Council(s, Map());
            Assert.That(ask.Last().Choices.Length, Is.EqualTo(3));
            if (pick >= 0) s.picks.Add(pick);
            s.GoTo(Joint.Settle(s, Map()));
        }

        /// <summary>Sul posto scelgono da soli come finisce.</summary>
        private static void Decided(PhaseOneState s)
        {
            s.GoTo(Steps.Lavoro);
            s.GoTo(Steps.Bivio);
            for (var l = Errands.Of(s).Decide(s); s.line < l.Count; l = Errands.Of(s).Decide(s))
                if (l[s.line].Choices.Length > 0) s.Pick(l[s.line], l[s.line].Choices.Length - 1);
                else s.line++;
            s.GoTo(Steps.AttesaLavoro);
        }

        /// <summary>Il mondo va avanti da solo finché non succede.</summary>
        private static void Until(WorldTrip t, Func<bool> done, int days = 40)
        {
            var auto = new Autopilot(t, Map());
            var end = Clock.Now(t.S) + days * 24;
            for (var i = 0; i < 200000 && !done() && Clock.Now(t.S) < end; i++)
            {
                City.Tick(t.S, Map());
                foreach (var p in Bands.Living(t.S).ToList())
                {
                    Bands.Advance(t.S, p, Map(), Clock.Now(t.S), 20);
                    // Chi cade si salva sempre: qui conta chi si incontra, non chi muore.
                    if (p.band.phase == Bands.Plea && (t.S.power += 9) > 0) Bands.Save(t.S, p);
                }
                // Una tappa si può voler guardare: ci si ferma lì.
                if (!done()) auto.Advance(Clock.Now(t.S) + 0.5f, 0.25f);
            }
        }

        [Test]
        public void ABigJob_AsksForTheOtherParty_AndFoscoWaitsForThem()
        {
            var t = Ready(true, NextDoor);
            var s = t.S;
            Choose(s, 0);
            Assert.That(s.joint.phase, Is.EqualTo(Joint.Coming));
            Assert.That(s.step, Is.EqualTo(Steps.Mondo));
            Until(t, () => s.joint.phase == Joint.Here, 15);
            Assert.That(s.joint.phase, Is.EqualTo(Joint.Here), "l'altro gruppo non è mai arrivato");
            Assert.That(s.world.at, Is.EqualTo(Here), "Fosco doveva aspettarli in città");
            Assert.That(Other(t).city, Is.EqualTo(Here));
            Assert.That(s.errand, Is.EqualTo("prova"));
            Assert.That(Joint.Allies(s), Is.EquivalentTo(new[] { Other(t) }));
        }

        [Test]
        public void WhenTheyAreInTheSameTown_TheyLeaveTogetherAtOnce()
        {
            var t = Ready(false, Here);
            Choose(t.S, 0);
            Assert.That(t.S.joint.phase, Is.EqualTo(Joint.Here));
            Assert.That(t.S.step, Is.EqualTo(Steps.VersoLavoro));
        }

        [Test]
        public void ThePatronCanSendThemAlone([Values(true, false)] bool big)
        {
            var t = Ready(big, big ? NextDoor : Here);
            Choose(t.S, 1);
            Assert.That(t.S.joint.phase, Is.Empty);
            Assert.That(t.S.step, Is.EqualTo(Steps.VersoLavoro));
            Assert.That(Joint.Allies(t.S), Is.Empty);
        }

        [Test]
        public void AnOrdinaryJob_IsSharedOnlyWithWhoIsNear()
        {
            var t = Ready(false, "gorthar");
            Assert.That(Joint.Hours(t.S, Other(t), Map(), Here), Is.GreaterThan(Joint.Near));
            Assert.That(Joint.BeforeJob(t.S, Map()), Is.Not.EqualTo(Steps.Alleati));
            t = Ready(true, "gorthar");
            Assert.That(Joint.BeforeJob(t.S, Map()), Is.EqualTo(Steps.Alleati), "per un lavoro grosso si chiama anche chi è lontano");
        }

        [Test]
        public void TheyDoNotAskAgainTheDayAfter()
        {
            var t = Ready(false, Here);
            Choose(t.S, 1);
            t.S.GoTo(Steps.Mondo);
            t.S.day++;
            t.S.errand = "prova";
            Assert.That(Joint.BeforeJob(t.S, Map()), Is.Not.EqualTo(Steps.Alleati));
        }

        [Test]
        public void Together_BothPartiesFight_NobodyOnTopOfAnother([Range(1, 12)] int seed)
        {
            var t = Ready(true, Here, seed);
            var s = t.S;
            Choose(s, 0);
            s.GoTo(Steps.AttesaLavoro);
            var f = s.OpenFight();
            var all = f.S.fighters;
            Assert.That(all.Select(x => x.id).Distinct().Count(), Is.EqualTo(all.Count), "due con lo stesso nome");
            foreach (var who in Bands.Company(Other(t))) Assert.That(all.Any(x => x.id == who && x.mine), who);
            Assert.That(all.Count(x => !x.mine), Is.InRange(3, 8));
            foreach (var a in all)
                foreach (var b in all.Where(b => string.CompareOrdinal(a.id, b.id) < 0))
                    Assert.That(a.At.To(b.At), Is.GreaterThan(0.6f), a.id + " e " + b.id);
        }

        /// <summary>Un lavoro grosso si fa in due: insieme si vince quasi sempre, da soli quasi mai.</summary>
        [Test]
        public void BigJobs_AreForTwoParties()
        {
            int together = 0, alone = 0;
            const int tries = 24;
            for (var seed = 1; seed <= tries; seed++)
                foreach (var both in new[] { true, false })
                {
                    var t = Ready(false, Here, seed);
                    var s = t.S;
                    // Il foglio nasce come nel gioco, con la forza giusta per due gruppi.
                    s.quests.Clear();
                    for (var i = 0; i < 400 && !s.quests.Any(q => q.big); i++)
                    {
                        s.quests.Clear();
                        s.day++;
                        Quests.Refresh(s, Map());
                    }
                    var big = s.quests.Find(q => q.big);
                    Assert.That(big, Is.Not.Null, "in 400 giorni nessun lavoro grosso");
                    s.power = 0;
                    s.errand = big.id;
                    Choose(s, both ? 0 : 1);
                    s.GoTo(Steps.AttesaLavoro);
                    var f = s.OpenFight();
                    if (f.Current == null) f.NextTurn();
                    for (var i = 0; i < 900 && !f.S.over; i++)
                    {
                        f.AutoTurn();
                        if (!f.S.over) f.NextTurn();
                    }
                    if (!f.S.won) continue;
                    if (both) together++;
                    else alone++;
                }
            TestContext.WriteLine($"insieme {together}/{tries}, da soli {alone}/{tries}");
            Assert.That(together, Is.GreaterThanOrEqualTo(tries * 0.65f));
            Assert.That(alone, Is.LessThanOrEqualTo(tries * 0.4f));
        }

        [Test]
        public void TheJobPaysBoth_AndTheOtherPartyGoesBackToItsLife([Values(true, false)] bool big)
        {
            var t = Ready(big, Here);
            var s = t.S;
            var p = Other(t);
            var story = Errands.Of(s) as Story;
            Choose(s, 0);
            Decided(s);
            int theirs = p.band.kits.Find(k => k.who == p.who)?.coins ?? 0, power = s.power, jobs = p.band.jobs;
            var paid = story.Coins(s);
            Assert.That(paid, Is.GreaterThan(0));
            story.Finish(s);
            Assert.That(p.band.kits.Find(k => k.who == p.who).coins, Is.EqualTo(theirs + paid));
            Assert.That(s.power, Is.GreaterThanOrEqualTo(power + (big ? Joint.BigPower : Bands.Pay)));
            Assert.That(p.band.jobs, Is.EqualTo(jobs + 1));
            Assert.That(s.joint.phase, Is.Empty);
            Assert.That(s.joint.met, Has.Member(p.who));
            Assert.That(p.city, Is.EqualTo(Here));
            var from = p.band.clock;
            for (var i = 0; i < 60; i++) Bands.Advance(s, p, Map(), from + i * 4, 20);
            Assert.That(p.band.phase, Is.Not.EqualTo(Bands.Together));
        }

        [Test]
        public void SharingAnOrdinaryJob_HalvesThePay()
        {
            var t = Ready(false, Here);
            var story = Errands.Of(t.S) as Story;
            Decided(t.S);
            var whole = story.Coins(t.S);
            t.S.GoTo(Steps.Mondo);
            Choose(t.S, 0);
            Assert.That(story.Coins(t.S), Is.EqualTo((whole + 1) / 2));
        }

        [Test]
        public void TheOtherWarlockWrites_AndFoscoGoesThere()
        {
            var t = Ready(false, NextDoor);
            var s = t.S;
            var p = Other(t);
            s.quests[0].big = true;
            s.quests[0].town = NextDoor;
            s.errand = "";
            (s.joint.phase, s.joint.quest, s.joint.who, s.joint.town, s.joint.since) = (Joint.Asked, "prova", p.who, NextDoor, Clock.Now(s));
            p.band.phase = Bands.Together;
            Until(t, () => s.step == Steps.Alleati, 5);
            Assert.That(s.step, Is.EqualTo(Steps.Alleati), "la lettera non è mai stata letta");
            s.picks.Clear();
            s.picks.Add(0);
            s.GoTo(Joint.Settle(s, Map()));
            Assert.That(s.joint.phase, Is.EqualTo(Joint.Going));
            Until(t, () => s.joint.phase == Joint.Here);
            Assert.That(s.joint.phase, Is.EqualTo(Joint.Here));
            Assert.That(s.world.at, Is.EqualTo(NextDoor));
        }

        [Test]
        public void SayingNo_LeavesTheBandFree_AndTheSheetIsGone()
        {
            var t = Ready(true, NextDoor);
            var s = t.S;
            var p = Other(t);
            (s.joint.phase, s.joint.quest, s.joint.who, s.joint.town, s.joint.since) = (Joint.Asked, "prova", p.who, NextDoor, Clock.Now(s));
            s.joint.big = s.day;
            p.band.phase = Bands.Together;
            s.GoTo(Steps.Alleati);
            s.picks.Add(1);
            s.GoTo(Joint.Settle(s, Map()));
            Assert.That(s.joint.phase, Is.Empty);
            Assert.That(s.quests[0].gone);
            var from = p.band.clock;
            for (var i = 0; i < 20; i++) Bands.Advance(s, p, Map(), from + i * 4, 20);
            Assert.That(p.band.phase, Is.Not.EqualTo(Bands.Together));
        }

        /// <summary>Se chi doveva venire muore, o arriva un ordine, Fosco non resta ad aspettare.</summary>
        [Test]
        public void NobodyWaitsForever([Values("morto", "tempo")] string why)
        {
            var t = Ready(true, NextDoor);
            var s = t.S;
            Choose(s, 0);
            if (why == "morto") Other(t).dead = true;
            else s.joint.since = Clock.Now(s) - 24 * 60;
            Until(t, () => s.joint.phase.Length == 0, 5);
            Assert.That(s.joint.phase, Is.Empty);
        }

        /// <summary>
        /// Mesi di gioco da soli: i lavori insieme capitano, finiscono, e nessuno resta bloccato. In una partita sola possono anche non capitare
        /// (una su ventiquattro), quindi si contano su quattro.
        /// </summary>
        [Test]
        public void MonthsOfPlay_JointJobsHappenAndEnd()
        {
            var all = Enumerable.Range(1, 4).Sum(Months);
            Assert.That(all, Is.GreaterThanOrEqualTo(4));
        }

        private static int Months(int seed)
        {
            var t = Ready(false, NextDoor, seed);
            var s = t.S;
            s.errand = "";
            s.quests.Clear();
            var stuck = 0f;
            int started = 0;
            var phase = "";
            var since = Clock.Now(s);
            Until(t, () =>
            {
                if (s.joint.phase != phase)
                {
                    if (s.joint.phase == Joint.Here) started++;
                    (phase, since) = (s.joint.phase, Clock.Now(s));
                }
                if (phase.Length > 0) stuck = Math.Max(stuck, Clock.Now(s) - since);
                return false;
            }, 240);
            TestContext.WriteLine($"insieme {started} volte, attesa più lunga {stuck / 24:0.0} giorni, giorno {s.day}, tappa {s.step}, a {s.world.at}, ordine {s.world.order}, assedio {s.siege.phase}, lavori fatti {s.quests.Count(q => q.done)}, altro {Other(t).dead} {Other(t).city} {Other(t).band.phase}");
            Assert.That(stuck, Is.LessThan(24 * 21));
            return started;
        }
    }
}
