using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Le prove di caratteristica nelle cinque missioni con un filo.</summary>
    public class ThreadCheckTests
    {
        private static readonly string[] Ids = { Dagna.MillThread, Beast.PoacherThread, StolenCart.Name, ShrineLights.Name, MissingBoy.Name };

        private static Check Of(PhaseOneState s, string id, string what) => s.checks.Find(c => c.what == id + "/" + what);

        /// <summary>La missione è riuscita a metà: bivio fallito di tanto, o di poco senza rimediare.</summary>
        internal static bool Half(PhaseOneState s, string id, bool lost) => Of(s, id, Checks.Turning) is { Passed: false } c && (lost || c.Margin <= -Checks.Wide);

        private static PhaseOneState At(string id, int seed)
        {
            var s = PhaseOneState.New(seed);
            s.power = 9;
            s.errand = id;
            s.facts.Add(Beast.Joined);
            if (id == Dagna.MillThread) return s;
            s.level = 2;
            s.threads.Add(Dagna.MillThread);
            if (id == Beast.PoacherThread) return s;
            s.level = 3;
            s.threads.Add(Beast.PoacherThread);
            return s;
        }

        private static List<Line> Script(PhaseOneState s, string id, bool turn) => id == Dagna.MillThread ? turn ? Dagna.Hut(s) : Dagna.Traces(s)
            : id == Beast.PoacherThread ? turn ? Beast.Den(s) : Beast.Grass(s) : turn ? Errands.Of(s).Decide(s) : Errands.Of(s).Approach(s);

        /// <summary>Fa la scelta, e rende quello che si legge dopo.</summary>
        private static Line[] Choose(PhaseOneState s, string id, bool turn, int pick)
        {
            s.GoTo(id == Dagna.MillThread ? turn ? Steps.Capanna : Steps.Bosco : id == Beast.PoacherThread ? turn ? Steps.Tana : Steps.Pascoli : turn ? Steps.Bivio : Steps.Lavoro);
            var line = Script(s, id, turn).First(l => l.Choices.Length > 0);
            Assert.That(s.Pick(line, pick), Is.True);
            return Script(s, id, turn).First(l => l.Choices.Length > 0).Choices[pick].Then;
        }

        private static void Clean(IEnumerable<Line> lines)
        {
            foreach (var l in lines) Assert.That(l.Text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—"));
        }

        [Test]
        public void TheTraces_HelpOnlyWhenTheCheckSucceeds([ValueSource(nameof(Ids))] string id, [Range(0, 2)] int way)
        {
            bool good = false, bad = false;
            for (var seed = 1; seed <= 60 && !(good && bad); seed++)
            {
                var s = At(id, seed);
                var choice = Script(s, id, false).First(l => l.Choices.Length > 0).Choices[way];
                Assert.That(choice.Kind, Does.Contain("%"));
                var then = Choose(s, id, false, way);
                var c = Of(s, id, Checks.Traces);
                Assert.That(then[0].Text, Does.Contain(c.Passed ? "Riuscita" : "Fallita"));
                if (!string.IsNullOrEmpty(choice.Fact)) Assert.That(s.Has(choice.Fact), Is.EqualTo(c.Passed));
                Clean(then);
                if (c.Passed) good = true;
                else bad = true;
                // Chi ha capito qualcosa tira due dadi al bivio.
                Choose(s, id, true, 1);
                Assert.That(Of(s, id, Checks.Turning).dropped > 0, Is.EqualTo(c.Passed));
            }
            Assert.That(good && bad, Is.True);
        }

        [Test]
        public void WhatThePatronForces_NeverFails([ValueSource(nameof(Ids))] string id)
        {
            for (var seed = 1; seed <= 10; seed++)
            {
                var s = At(id, seed);
                s.bond = 3;
                Clean(Choose(s, id, true, 3));
                Assert.That(Of(s, id, Checks.Turning), Is.Null);
            }
        }

        /// <summary>Preparati bene, ma il bivio va male: si combatte anche dove si poteva parlare, contro gente più dura.</summary>
        [TestCase(Beast.PoacherThread, 1, 1)]
        [TestCase(StolenCart.Name, 1, 2)]
        [TestCase(MissingBoy.Name, 1, 1)]
        public void ABadTurn_EndsInAFight(string id, int way, int pick)
        {
            bool Peaceful(PhaseOneState s) => id == Beast.PoacherThread ? Beast.Peaceful(s) : Errands.Of(s).Peaceful(s);
            int Life(PhaseOneState s) => (id == Beast.PoacherThread ? PastureFight.Fighters(s) : Errands.Of(s).Fighters(s)).Where(f => !f.mine).Sum(f => f.maxHp);
            for (var seed = 1; seed <= 60; seed++)
            {
                var s = At(id, seed);
                Choose(s, id, false, way);
                if (!Of(s, id, Checks.Traces).Passed) continue;
                Choose(s, id, true, pick);
                var turn = Of(s, id, Checks.Turning);
                turn.target = turn.Total;
                Assert.That(Peaceful(s), Is.True);
                var life = Life(s);
                turn.target = turn.Total + 1;
                Assert.That(Peaceful(s), Is.False);
                Assert.That(Life(s), Is.GreaterThan(life));
                return;
            }
            Assert.Fail("mai riuscite le tracce");
        }

        /// <summary>Il filo si prende sempre, se no il gioco si ferma; a metà vale la metà, senza Potere, e chi li ha mandati lo dice.</summary>
        [Test]
        public void HalfDone_PaysHalf_ButTheThreadIsTheirs([ValueSource(nameof(Ids))] string id)
        {
            foreach (var margin in new[] { 0, -Checks.Wide })
            {
                var s = At(id, 5);
                Choose(s, id, false, 0);
                Choose(s, id, true, 1);
                var turn = Of(s, id, Checks.Turning);
                turn.target = turn.Total - margin;
                Clean(Script(s, id, true).First(l => l.Choices.Length > 0).Choices[1].Then);
                var home = id == Dagna.MillThread ? Dagna.Home(s) : id == Beast.PoacherThread ? Beast.Home(s) : Errands.Of(s).Home(s);
                Clean(home);
                var (power, xp, full) = (s.power, s.Experience, id == Dagna.MillThread ? Dagna.Xp : id == Beast.PoacherThread ? Beast.Xp : Errand.Xp);
                if (id == Dagna.MillThread) Dagna.Finish(s);
                else if (id == Beast.PoacherThread) Beast.Finish(s);
                else Errands.Of(s).Finish(s);
                Assert.That(s.threads, Does.Contain(id));
                Assert.That((s.power - power, s.Experience - xp), Is.EqualTo(margin < 0 ? (0, full / 2) : (2, full)));
                Assert.That(Journal.Quests(s).Any(e => e.Lines.Any(l => l.Contains(margin < 0 ? "fallita" : "riuscita"))), Is.True, "si rilegge nel diario");
            }
        }

        /// <summary>Le partite salvate prima delle prove vanno avanti come prima.</summary>
        [Test]
        public void OldGames_WithoutChecks_ArePaidInFull()
        {
            var s = At(Dagna.MillThread, 1);
            Dagna.Finish(s);
            Assert.That((s.xp, s.power), Is.EqualTo((Dagna.Xp, 9 + Dagna.Reward)));
        }
    }
}
