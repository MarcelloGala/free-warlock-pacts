using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Le missioni con un filo: chi le propone, la domanda della sera, il voto della mattina.</summary>
    public class SilkTests
    {
        private const int Yes = 0, NotYet = 1;

        /// <summary>Tutti insieme, con dei soldi in tasca, dopo abbastanza lavori.</summary>
        private static PhaseOneState At(int level, params string[] threads)
        {
            var s = PhaseOneState.New(3);
            s.level = level;
            s.potions = OddJobs.Potions;
            s.Give(Items.Potion);
            s.threads.Add(Dagna.MillThread);
            s.threads.AddRange(threads);
            s.sinceSilk = 9;
            s.day = 10;
            Beast.Join(s);
            s.KitOf(Cast.Ottavia).coins = 50;
            return s;
        }

        private static void Read(PhaseOneState s, Func<IReadOnlyList<Line>> script, int pick, bool alone = false)
        {
            s.line = 0;
            s.picks.Clear();
            var said = new List<string>();
            for (var l = script(); s.line < l.Count; l = script())
            {
                Assert.That(l.Take(said.Count).Select(x => x.Text), Is.EqualTo(said));
                var line = l[s.line];
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                said.Add(line.Text);
                if (line.Choices.Length == 0) s.line++;
                else Assert.That(s.Pick(line, alone ? Timing.Silence(line, s.dice) : pick, alone), Is.True);
            }
        }

        /// <summary>La sera e la mattina dopo: cosa vanno a fare.</summary>
        private static string Decide(PhaseOneState s, int pick, bool alone = false)
        {
            Assert.That(s.step, Is.EqualTo(Steps.SeraFilo));
            Read(s, () => Silk.Evening(s), pick, alone);
            s.GoTo(Quests.EndOfDay(s));
            Assert.That(s.step, Is.Not.EqualTo(Steps.SeraFilo), "una volta per sera");
            s.GoTo(Steps.SognoFogli);
            Errands.Clear(s);
            Quests.Refresh(s, null);
            Clock.Sleep(s);
            s.GoTo(Steps.Bacheca);
            Read(s, () => Errands.Board(s), 0);
            return s.errand;
        }

        [Test]
        public void TheyPropose_OnlyWhenReady_AndAfterEnoughJobs()
        {
            Assert.That(Silk.Propose(At(1)), Is.False, "livello troppo basso");
            var early = At(2);
            early.sinceSilk = Silk.BeforeBeast - 1;
            Assert.That(Silk.Propose(early), Is.False, "troppo presto");
            var s = At(2);
            Assert.That(Silk.Propose(s), Is.True);
            Assert.That(s.asked, Is.EqualTo(Beast.PoacherThread));
            // Senza niente addosso non sono pronti nemmeno al livello giusto.
            var bare = At(2);
            foreach (var who in new[] { Cast.Fosco, Cast.Ottavia, Cast.Nello }) bare.KitOf(who).worn.Clear();
            Assert.That(Danger.Ratio(bare, PastureFight.Foes(bare)), Is.LessThan(Danger.Ratio(s, PastureFight.Foes(s))));
        }

        [Test]
        public void ThePlayerIsAsked_AndCanOnlySayYesOrNotYet()
        {
            var s = At(2);
            s.GoTo(Quests.EndOfDay(s));
            Read(s, () => Silk.Evening(s), Yes);
            s.picks.Clear();
            Assert.That(Timing.Offered(s, Silk.Evening(s).Last()), Is.EqualTo(new[] { Yes, NotYet }));
        }

        [Test]
        public void Yes_AndEveryoneAgrees_TheyGo()
        {
            var s = At(2);
            s.GoTo(Quests.EndOfDay(s));
            Assert.That(Decide(s, Yes), Is.EqualTo(Beast.PoacherThread));
        }

        [Test]
        public void No_FoscoVotesNo_AndTheyAskAgainSomeDaysLater()
        {
            var s = At(2);
            s.GoTo(Quests.EndOfDay(s));
            Assert.That(Decide(s, NotYet), Does.StartWith("foglio-"), "si fa un lavoro qualunque");
            var said = s.day;
            while (s.step != Steps.SeraFilo)
            {
                Clock.Sleep(s);
                s.GoTo(Steps.Bacheca);
                s.GoTo(Quests.EndOfDay(s));
                Assert.That(s.day, Is.LessThan(said + 20));
            }
            Assert.That(s.day - said, Is.EqualTo(Silk.AgainAfter));
            Assert.That(Decide(s, Yes), Is.EqualTo(Beast.PoacherThread));
        }

        [Test]
        public void OneCompanionAgainst_IsEnoughToWait_ButOnlyOnce()
        {
            var s = At(2);
            s.KitOf(Cast.Ottavia).coins = 0;
            s.GoTo(Quests.EndOfDay(s));
            Assert.That(Decide(s, Yes), Is.Not.EqualTo(Beast.PoacherThread));
            s.day += Silk.AgainAfter;
            s.GoTo(Steps.Bacheca);
            s.GoTo(Quests.EndOfDay(s));
            Assert.That(Decide(s, Yes), Is.EqualTo(Beast.PoacherThread));
        }

        [Test]
        public void Silence_FoscoDecides_AndSoonerOrLaterTheyGo()
        {
            var s = At(2);
            for (var i = 0; i < 2 && s.errand != Beast.PoacherThread; i++)
            {
                s.GoTo(Steps.Bacheca);
                s.GoTo(Quests.EndOfDay(s));
                Decide(s, 0, true);
                s.day += Silk.AgainAfter;
            }
            Assert.That(s.errand, Is.EqualTo(Beast.PoacherThread));
        }

        [Test]
        public void TheChief_ComesLast_OrWhenYouPutOffEverythingElse()
        {
            var s = At(5, Beast.PoacherThread, StolenCart.Name);
            Assert.That(Silk.Propose(s), Is.True);
            Assert.That(s.asked, Is.Not.EqualTo(Relic.Name));
            foreach (var e in Errands.All) s.postponed.Add(new Postponed { id = e.Id, day = s.day });
            Assert.That(Silk.Propose(s), Is.True);
            Assert.That(s.asked, Is.EqualTo(Relic.Name));
            var two = At(5, Beast.PoacherThread);
            foreach (var e in Errands.All) two.postponed.Add(new Postponed { id = e.Id, day = two.day });
            Assert.That(Silk.Propose(two), Is.False, "due fili non bastano");
        }
    }
}
