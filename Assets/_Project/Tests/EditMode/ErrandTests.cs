using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class ErrandTests
    {
        /// <summary>Fosco dopo la terza notte: livello 3, un ramo e due magie.</summary>
        private static PhaseOneState At(string step, int seed = 1)
        {
            var s = PhaseOneState.New(seed);
            s.level = 3;
            s.power = 5;
            s.threads.Add(Dagna.MillThread);
            s.threads.Add(Beast.PoacherThread);
            Spells.Learn(s, Spells.Cantrips[seed % Spells.Cantrips.Length].Act, Spells.Common[seed / 5 % Spells.Common.Length].Act);
            var b = Spells.Branches[seed % Spells.Branches.Length];
            Spells.Specialize(s, b.Id, b.Others[0].Act, Spells.Common[seed % Spells.Common.Length].Act);
            s.GoTo(step);
            return s;
        }

        /// <summary>Legge una scena fino in fondo; quello che è già stato detto non deve cambiare, o ricaricando si perderebbe il filo.</summary>
        private static void Read(PhaseOneState s, Func<IReadOnlyList<Line>> script, params int[] picks)
        {
            var said = new List<string>();
            var n = 0;
            for (var l = script(); s.line < l.Count; l = script())
            {
                Assert.That(l.Take(said.Count).Select(x => x.Text), Is.EqualTo(said));
                var line = l[s.line];
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                said.Add(line.Text);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, n < picks.Length ? picks[n++] : 0), Is.True);
                else s.line++;
            }
        }

        private static string Vote(int whisper, Action<PhaseOneState> before = null)
        {
            var s = At(Steps.SognoFogli);
            before?.Invoke(s);
            Errands.Clear(s);
            Read(s, () => Errands.Night(s), whisper);
            s.GoTo(Steps.Bacheca);
            Read(s, () => Errands.Board(s));
            return s.errand;
        }

        [Test]
        public void OldGames_GoOnFromTheOddJobs()
        {
            var s = At(Steps.BranchEnd);
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.MattinaLavori));
        }

        [Test]
        public void OddJobs_EachMorningLeadsToItsOwnWork()
        {
            var rooms = new List<string>();
            for (var pick = 0; pick < 3; pick++)
            {
                var s = At(Steps.MattinaLavori);
                Read(s, () => OddJobs.Morning(s), pick);
                rooms.Add(OddJobs.Followed(s).room);
                s.GoTo(Steps.GiroLavori);
                Read(s, () => OddJobs.Work(s), 1);
                s.GoTo(Steps.SeraLavori);
                Read(s, () => OddJobs.Evening(s));
                var power = s.power;
                OddJobs.Finish(s);
                OddJobs.Finish(s);
                Assert.That((s.potions, s.power), Is.EqualTo((OddJobs.Potions, power + OddJobs.Reward)));
            }
            Assert.That(rooms, Is.EqualTo(new[] { "fabbro", "erborista", "ortolana" }));
        }

        [Test]
        public void Board_IsDecidedByTheirVotes_AndOnlyTheDreamCanWeighOnIt()
        {
            void All(PhaseOneState x) => x.posted.AddRange(Errands.All.Select(e => e.Id));
            var s = At(Steps.Bacheca);
            All(s);
            Assert.That(Errands.Board(s).All(l => l.Choices.Length == 0), Is.True);
            // Un sussurro sposta uno su tre: basta quando gli altri non hanno di molto un’altra idea.
            Assert.That(Vote(1, All), Is.EqualTo(StolenCart.Name));
            Assert.That(Vote(2, All), Is.EqualTo(ShrineLights.Name));
            Assert.That(Vote(3, All), Is.EqualTo(MissingBoy.Name));
            // Chi non ti dà più retta fa il contrario.
            Assert.That(Vote(3, x =>
            {
                All(x);
                x.devotion = -4;
            }), Is.Not.EqualTo(MissingBoy.Name));
        }

        [Test]
        public void EveryErrand_ReachesTheEnd_WhateverYouWhisper()
        {
            var endings = new HashSet<(string, int)>();
            foreach (var errand in Errands.All)
            for (var mood = -1; mood <= 1; mood++)
            for (var trace = 0; trace < 3; trace++)
            for (var pick = 0; pick < 4; pick++)
            {
                var s = At(Steps.Lavoro, 1 + trace + pick * 3);
                s.errand = errand.Id;
                s.devotion = mood * 3;
                s.bond = mood * 3;
                Read(s, () => errand.Approach(s), trace);
                s.GoTo(Steps.Bivio);
                Read(s, () => errand.Decide(s), pick);
                Assert.That(errand.End(s), Is.InRange(0, 2));
                endings.Add((errand.Id, errand.End(s)));
                if (errand.Peaceful(s)) s.GoTo(Steps.DopoLavoro);
                else
                {
                    s.GoTo(Steps.AttesaLavoro);
                    foreach (var l in errand.Before(s)) Assert.That(l.Text, Is.Not.Empty);
                    var f = s.OpenFight();
                    foreach (var a in f.S.fighters) Assert.That(errand.Arena.Blocked(a.At), Is.False, errand.Id + " " + a.name);
                    f.NextTurn();
                    for (var i = 0; i < 400 && !f.S.over; i++)
                    {
                        f.AutoTurn();
                        f.NextTurn();
                    }
                    Assert.That(f.S.over, Is.True);
                    s.CloseFight();
                    Assert.That(s.Has(errand.Lost), Is.EqualTo(!f.S.won));
                }
                Assert.That(s.step, Is.EqualTo(Steps.DopoLavoro));
                Read(s, () => errand.After(s));
                s.GoTo(Steps.RitornoLavoro);
                Read(s, () => errand.Home(s));
                var (power, xp) = (s.power, s.Experience);
                errand.Finish(s);
                errand.Finish(s);
                Assert.That((s.level, s.Experience, s.power, s.threads.Count), Is.EqualTo((3, xp + Errand.Xp, power + Errand.Reward, 3)));
                Assert.That(errand.Outcome(s), Is.Not.Empty);
            }
            Assert.That(endings.Count, Is.EqualTo(9));
        }

        [Test]
        public void Growth_GivesTheGiftAndAThirdSpell()
        {
            foreach (var gift in Gifts.All)
            {
                var s = At(Steps.QuartaNotte);
                var plain = s.Fosco();
                s.errand = StolenCart.Name;
                s.level = 4;
                Read(s, () => Lesson.FourthNight(s));
                s.GoTo(Steps.Crescita);
                var spells = Spells.Choices(Spells.BranchOf(s.branch)).Take(3).Select(x => x.Act).ToArray();
                Spells.Grow(s, gift.Id, Spells.Cantrips.First(c => !s.spells.Contains(c.Act.ToString())).Act, spells);
                s.GoTo(Steps.DopoCrescita);
                Read(s, () => Lesson.AfterGrowth(s));
                var f = s.Fosco();
                Assert.That(s.spells.Distinct().Count(), Is.EqualTo(s.spells.Count));
                Assert.That(s.spells.Count, Is.EqualTo(plain.spells.Count + 2));
                Assert.That(f.maxHp > plain.maxHp + 6 || f.armor > plain.armor || f.damageDie > plain.damageDie || f.art > plain.art, Is.True, gift.Name);
            }
        }
    }
}
