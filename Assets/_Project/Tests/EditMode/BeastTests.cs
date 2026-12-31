using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class BeastTests
    {
        /// <summary>Fosco dopo la seconda notte, con due poteri scelti a caso fra quelli buoni.</summary>
        private static PhaseOneState At(string step, int seed = 1)
        {
            var s = PhaseOneState.New(seed);
            s.level = 2;
            s.power = 5;
            Spells.Learn(s, Spells.Cantrips[seed % Spells.Cantrips.Length].Act, Spells.Common[seed / 5 % Spells.Common.Length].Act);
            s.GoTo(step);
            return s;
        }

        private static void Read(PhaseOneState s, System.Func<IReadOnlyList<Line>> script, params int[] picks)
        {
            var said = new List<string>();
            var n = 0;
            for (var l = script(); s.line < l.Count; l = script())
            {
                Assert.That(l.Take(said.Count).Select(x => x.Text), Is.EqualTo(said));
                var line = l[s.line];
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                said.Add(line.Text);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, picks[n++]), Is.True);
                else s.line++;
            }
            Assert.That(n, Is.EqualTo(picks.Length));
        }

        private static bool Fight(PhaseOneState s)
        {
            var f = s.OpenFight();
            foreach (var a in f.S.fighters) Assert.That(Arena.Pastures.Blocked(a.At), Is.False, a.name);
            f.NextTurn();
            for (var i = 0; i < 400 && !f.S.over; i++)
            {
                f.AutoTurn();
                f.NextTurn();
            }
            Assert.That(f.S.over, Is.True);
            foreach (var a in f.S.fighters.Where(a => a.yields > 0)) Assert.That(a.Alive, Is.True, "chi si arrende non muore");
            var won = f.S.won;
            s.CloseFight();
            Assert.That((s.step, s.Has(Beast.Lost), s.deaths), Is.EqualTo((Steps.Cuccioli, !won, won ? 0 : 1)));
            return won;
        }

        [Test]
        public void FinishedGames_GoOnFromTheShepherd()
        {
            var s = At(Steps.PowersEnd);
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.Mattina));
        }

        [Test]
        public void EveryRoad_ReachesTheEnd()
        {
            for (var morning = 0; morning < 3; morning++)
            for (var grass = 0; grass < 3; grass++)
            for (var den = 0; den < 4; den++)
            for (var hand = 0; hand < 3; hand++)
            {
                var s = At(Steps.Mattina, 1 + morning + grass * 3 + den * 9 + hand * 36);
                Read(s, () => Beast.Morning(s), morning);
                Beast.Leave(s);
                Assert.That(s.day, Is.EqualTo(morning == 2 ? 2 : 1));
                s.GoTo(Steps.Pascoli);
                Read(s, () => Beast.Grass(s), grass);
                s.GoTo(Steps.Tana);
                Read(s, () => Beast.Den(s), den);
                if (Beast.Peaceful(s)) s.GoTo(Steps.Cuccioli);
                else
                {
                    s.GoTo(Steps.Attesa);
                    Read(s, () => Beast.Before(s));
                    Fight(s);
                }
                Read(s, () => Beast.After(s), hand);
                Beast.Descend(s);
                s.GoTo(Steps.RitornoPascoli);
                Read(s, () => Beast.Home(s));
                var (power, xp) = (s.power, s.Experience);
                Beast.Finish(s);
                Beast.Finish(s);
                Assert.That((s.level, s.Experience - xp, s.power - power, s.threads.Count), Is.EqualTo(ThreadCheckTests.Half(s, Beast.PoacherThread, s.Has(Beast.Lost)) ? (2, Beast.Xp / 2, 0, 1) : (2, Beast.Xp, Beast.Reward, 1)));
                Assert.That(Beast.Outcome(s), Is.Not.Empty);
            }
        }

        /// <param name="whisper">0 = scegli tu, 1 = curala, 2 = aspetta il padrone della freccia, 3 = uccidila.</param>
        [TestCase(0, 0, Beast.Ending.Kill)]
        [TestCase(0, 2, Beast.Ending.Heal)]
        [TestCase(1, -1, Beast.Ending.Heal)]
        [TestCase(1, -2, Beast.Ending.Kill)]
        [TestCase(2, 0, Beast.Ending.Hunt)]
        [TestCase(2, -5, Beast.Ending.Kill)]
        [TestCase(3, -5, Beast.Ending.Kill)]
        public void TheEnding_DependsOnFosco(int whisper, int devotion, Beast.Ending ending)
        {
            var s = At(Steps.Tana);
            s.devotion = devotion;
            Read(s, () => Beast.Den(s), whisper);
            Assert.That(Beast.Result(s), Is.EqualTo(ending));
            Assert.That(s.nello, Is.EqualTo(ending == Beast.Ending.Heal ? 2 : ending == Beast.Ending.Hunt ? 1 : -2));
        }

        [Test]
        public void GoingGently_NobodyFights()
        {
            var s = At(Steps.Tana);
            s.Remember(Beast.Calm);
            Assert.That(Beast.Peaceful(s), Is.False);
            Read(s, () => Beast.Den(s), 1);
            Assert.That(Beast.Peaceful(s), Is.True);
        }

        [TestCase(3, "")]
        [TestCase(3, Beast.Ambush)]
        [TestCase(1, "")]
        [TestCase(2, "")]
        [TestCase(2, Beast.Arrow)]
        public void TheFights_AreFair(int whisper, string fact)
        {
            const int n = 300;
            var wins = 0;
            for (var seed = 1; seed <= n; seed++)
            {
                var s = At(Steps.Tana, seed);
                s.Remember(fact);
                Read(s, () => Beast.Den(s), whisper);
                s.GoTo(Steps.Attesa);
                if (Fight(s)) wins++;
            }
            TestContext.WriteLine($"Vittorie in automatico ({whisper} {fact}): {wins * 100 / n}%");
            Assert.That(wins * 100 / n, Is.InRange(55, 90));
        }

        [Test]
        public void NelloHeals_WhenSomeoneAnswers()
        {
            int answered = 0, ignored = 0;
            for (var seed = 1; seed <= 200; seed++)
            {
                var fosco = Bestiary.Fosco(20, 20, 0);
                fosco.hp = 5;
                fosco.MoveTo(new Spot(-6, 3));
                var bear = Bestiary.Bear(40);
                bear.MoveTo(new Spot(7, 0));
                var f = FreeWarlockPacts.Core.PhaseOne.Fight.Start(Arena.Pastures, new SavedDice(seed), new[] { Bestiary.Nello(), fosco, bear }, Cast.Nello);
                f.NextTurn();
                var events = f.AutoTurn();
                Assert.That(f.Find(Cast.Nello).prayers, Is.EqualTo(2));
                if (events.Any(e => e.Kind == FightEventKind.Cura && e.Who == Cast.Fosco)) answered++;
                else ignored++;
                Assert.That(fosco.hp > 5, Is.EqualTo(events.Any(e => e.Kind == FightEventKind.Cura)));
            }
            Assert.That(answered / 2, Is.InRange(65, 85));
            Assert.That(ignored, Is.GreaterThan(0));
        }
    }
}
