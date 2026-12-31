using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class DagnaTests
    {
        private static PhaseOneState At(string step, int seed = 1)
        {
            var s = PhaseOneState.New(seed);
            s.GoTo(step);
            return s;
        }

        /// <summary>Legge un discorso fino in fondo, come fa la scena: il copione si rifà a ogni battuta e non deve mai cambiare quello già letto.</summary>
        private static List<Line> Read(PhaseOneState s, System.Func<List<Line>> script, params int[] picks)
        {
            var said = new List<Line>();
            var n = 0;
            for (var l = script(); s.line < l.Count; l = script())
            {
                for (var i = 0; i < said.Count; i++) Assert.That(l[i].Text, Is.EqualTo(said[i].Text));
                var line = l[s.line];
                said.Add(line);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, picks[n++]), Is.True);
                else s.line++;
            }
            Assert.That(n, Is.EqualTo(picks.Length));
            return said;
        }

        [Test]
        public void OnATie_TheyDecide_AndPotsWinOnlyBetweenFriends()
        {
            foreach (var pots in new[] { false, true })
            {
                var s = At(Steps.Colazione);
                s.bond = pots ? 2 : 0;
                Assert.That(Dreams.VotesForest(s), Is.False);
                Read(s, () => Dreams.Breakfast(s), 0);
                Dreams.CloseVote(s);
                Assert.That(s.Has(Dagna.Late), Is.EqualTo(pots));
                Assert.That((s.WithNello, s.nello), Is.EqualTo((true, 1)), "da qui sono in tre");
            }
            var agreed = At(Steps.Colazione);
            agreed.forest = Dreams.Fear;
            Read(agreed, () => Dreams.Breakfast(agreed), 0);
        }

        [Test]
        public void OldFinishedGames_GoOnFromTheVote()
        {
            var s = At(Steps.OldEnd);
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.Colazione));
            s = At(Steps.OldEnd);
            s.forest = Dreams.Lie;
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.VersoBosco));
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.VersoBosco));
        }

        /// <param name="whisper">0 = scegli tu, 1 = a casa, 2 = lasciala andare, 3 = la bugia.</param>
        [TestCase(0, 0, 1, Dagna.Ending.Back, 1)]
        [TestCase(0, 2, 1, Dagna.Ending.Free, 2)]
        [TestCase(1, 5, 5, Dagna.Ending.Back, 5)]
        [TestCase(2, 0, 1, Dagna.Ending.Free, 2)]
        [TestCase(2, 0, 0, Dagna.Ending.Back, -1)]
        [TestCase(2, -3, 4, Dagna.Ending.Back, 4)]
        [TestCase(3, -5, 1, Dagna.Ending.Lie, -1)]
        [TestCase(3, 0, 0, Dagna.Ending.Back, -1)]
        public void TheEnding_DependsOnFoscoAndOnOttavia(int whisper, int devotion, int bond, Dagna.Ending ending, int bondAfter)
        {
            foreach (var thread in new[] { 0, 1 })
            foreach (var before in new[] { new string[0], new[] { Dagna.Late, Dagna.Called }, new[] { Dagna.Lost, Dagna.Quiet } })
            {
                var s = At(Steps.Capanna);
                (s.devotion, s.bond, s.power) = (devotion, bond, 2);
                s.facts.AddRange(before);
                Read(s, () => Dagna.Hut(s), whisper, thread);
                Assert.That((Dagna.Result(s), s.bond), Is.EqualTo((ending, bondAfter)));
                Assert.That(s.Has(Dagna.Dreaming), Is.EqualTo(thread == 0));
                s.GoTo(Steps.Ritorno);
                Assert.That(Dagna.Home(s).Count, Is.GreaterThan(6));
                var power = s.power;
                Dagna.Finish(s);
                Dagna.Finish(s);
                Assert.That((s.level, s.xp, s.power - power, s.threads.Count), Is.EqualTo((1, Dagna.Xp, Dagna.Reward, 1)));
            }
        }

        /// <summary>In tre; e in due, nelle partite in cui Nello arrivava dopo.</summary>
        [Test]
        public void TheWolves_AreFair([Values(0, 1, 2)] int whisper, [Values] bool nello)
        {
            var wins = 0;
            const int n = 300;
            for (var seed = 1; seed <= n; seed++)
            {
                var s = At(Steps.Bosco, seed);
                if (nello) Beast.Join(s);
                Read(s, () => Dagna.Traces(s), whisper);
                s.line = 0;
                var f = s.OpenFight();
                foreach (var a in f.S.fighters) Assert.That(Arena.Woods.Blocked(a.At), Is.False, a.name);
                Assert.That(f.S.fighters.Count, Is.EqualTo((s.Has(Dagna.Quiet) ? 4 : 5) + (nello ? 2 : 0)));
                f.NextTurn();
                for (var i = 0; i < 400 && !f.S.over; i++)
                {
                    f.AutoTurn();
                    f.NextTurn();
                }
                Assert.That(f.S.over, Is.True, "seed " + seed);
                foreach (var a in f.Living) Assert.That(Arena.Woods.Blocked(a.At), Is.False, $"seed {seed}: {a.name} dentro un ostacolo");
                var won = f.S.won;
                s.CloseFight();
                Assert.That((s.step, s.Has(Dagna.Lost), s.deaths, s.day), Is.EqualTo((Steps.Capanna, !won, won ? 0 : 1, won ? 1 : 3)));
                if (won) wins++;
            }
            TestContext.WriteLine($"Vittorie in automatico contro i lupi: {wins * 100 / n}%");
            Assert.That(wins * 100 / n, Is.InRange(55, 90));
        }
    }
}
