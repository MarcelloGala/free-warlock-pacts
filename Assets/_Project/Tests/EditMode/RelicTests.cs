using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class RelicTests
    {
        /// <summary>Fosco con tre fili e i doni del livello 4.</summary>
        private static PhaseOneState At(string step, int seed = 1, int level = 4)
        {
            var s = PhaseOneState.New(seed);
            s.power = 6;
            s.potions = OddJobs.Potions;
            s.threads.AddRange(new[] { Dagna.MillThread, Beast.PoacherThread, StolenCart.Name });
            Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
            var b = Spells.Branches[seed % Spells.Branches.Length];
            Spells.Specialize(s, b.Id, Spells.Common[0].Act, b.Others[0].Act);
            Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips[1 + seed % 4].Act, Spells.Common[0].Act, Spells.Common[4].Act, b.Others[0].Act);
            s.level = level;
            if (level >= 5) Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
            s.GoTo(step);
            return s;
        }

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

        private static Fight Finish(PhaseOneState s, Action<List<FightEvent>> seen = null)
        {
            var f = s.OpenFight();
            foreach (var a in f.S.fighters) Assert.That(f.Arena.Blocked(a.At), Is.False, a.name);
            void Do(List<FightEvent> events) => seen?.Invoke(events);
            Do(f.NextTurn());
            for (var i = 0; i < 500 && !f.S.over; i++)
            {
                Do(f.AutoTurn());
                Do(f.NextTurn());
            }
            Assert.That(f.S.over, Is.True);
            return f;
        }

        private static Fighter Foe(string id, float x, float d, int hp = 40)
        {
            var f = Bestiary.Skeleton(id, id, hp);
            f.MoveTo(new Spot(x, d));
            return f;
        }

        /// <summary>Fosco al livello 5 con una magia sola, di turno, contro qualcuno che non si muove ancora.</summary>
        private static Fight Alone(int seed, int branch, Act spell, params Fighter[] foes)
        {
            var s = At(Steps.Fine, branch, 5);
            s.spells.Add(spell.ToString());
            s.dice = new SavedDice(seed);
            var fosco = s.Fosco();
            fosco.MoveTo(new Spot(-3.6f, 1));
            var f = Fight.Start(Arena.Crypt, s.dice, foes.Prepend(fosco), fosco.id);
            f.NextTurn();
            return f;
        }

        [Test]
        public void TheChiefCalls_OnlyWithThreeThreads()
        {
            var s = At(Steps.SognoFogli);
            Assert.That(Errands.Open(s), Does.Contain(Relic.Name));
            s.threads.RemoveAt(2);
            Assert.That(Errands.Open(s), Has.No.Member(Relic.Name));
        }

        [Test]
        public void TheChiefsSheet_GetsPicked_WhenYouSuggestIt_OrWhenNothingElseIsLeft()
        {
            string Vote(int whisper, Action<PhaseOneState> before = null)
            {
                var s = At(Steps.SognoFogli);
                s.posted.AddRange(Errands.All.Select(e => e.Id));
                before?.Invoke(s);
                Read(s, () => Errands.Night(s), whisper);
                s.GoTo(Steps.Bacheca);
                Read(s, () => Errands.Board(s));
                return s.errand;
            }
            Assert.That(Vote(3), Is.EqualTo(Relic.Name));
            Assert.That(Vote(1), Is.EqualTo(ShrineLights.Name));
            Assert.That(Vote(0), Is.Not.EqualTo(Relic.Name));
            // Chi non ti dà più retta non ci va proprio perché gliel'hai detto tu.
            Assert.That(Vote(3, x => x.devotion = -4), Is.Not.EqualTo(Relic.Name));
            var last = At(Steps.Bacheca);
            last.threads.AddRange(new[] { ShrineLights.Name, MissingBoy.Name });
            Read(last, () => Errands.Board(last));
            Assert.That(last.errand, Is.EqualTo(Relic.Name));
        }

        [Test]
        public void OldGames_GoOnFromTheNotices()
        {
            var s = At(Steps.JobsEnd);
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.SognoFogli));
        }

        [Test]
        public void TheWholeQuest_ReachesTheOrder_WhateverYouWhisper()
        {
            var endings = new HashSet<Relic.Ending>();
            foreach (var mood in new[] { -4, 0, 5 })
            for (var a = 0; a < 3; a++)
            for (var b = 0; b < 4; b++)
            {
                var s = At(Steps.DalCapo, 1 + a + b * 3);
                s.errand = Relic.Name;
                s.devotion = mood;
                Read(s, () => Relic.AtTheChief(s), a);
                Relic.Leave(s);
                s.GoTo(Steps.Cripta);
                Read(s, () => Relic.Crypt(s), a);
                var won = Finish(s).S.won;
                s.CloseFight();
                Assert.That((s.step, s.Has(Relic.LostCrypt)), Is.EqualTo((Steps.Reliquia, !won)));
                Read(s, () => Relic.Found(s), b);
                endings.Add(Relic.Result(s));
                s.GoTo(Steps.Tradimento);
                Read(s, () => Relic.Betrayal(s), a);
                s.GoTo(Steps.Scorta);
                foreach (var l in Relic.Before(s)) Assert.That(Cast.Name(l.Who).Length > 0 || l.Who.Length == 0, Is.True);
                Finish(s);
                s.CloseFight();
                Assert.That(s.step, Is.EqualTo(Steps.FuocoScorta));
                Read(s, () => Relic.Camp(s), a);
                var (power, xp) = (s.power, s.Experience);
                Relic.Finish(s);
                Relic.Finish(s);
                Assert.That((s.level, s.Experience, s.power), Is.EqualTo((4, xp + Relic.Xp, power + Relic.Reward)));
                s.GoTo(Steps.QuintaNotte);
                s.power = 8;
                Read(s, () => Relic.FifthNight(s));
                Assert.That(s.Has(Relic.Ordered), Is.True);
                Assert.That(Relic.Outcome(s), Is.Not.Empty);
            }
            Assert.That(endings.Count, Is.EqualTo(3));
        }

        [Test]
        public void TheOrder_CostsMoreAndLeavesAMark_WhenHeIsForced()
        {
            foreach (var (devotion, price, marks) in new[] { (5, 4, 0), (0, 6, 0), (-3, 8, 1) })
            {
                var s = At(Steps.QuintaNotte);
                s.devotion = devotion;
                s.power = 8;
                Read(s, () => Relic.FifthNight(s));
                Assert.That((s.power, s.corruption), Is.EqualTo((8 - price, marks)));
            }
        }

        [Test]
        public void TheOrder_CannotBeGivenOnCredit_ButYouCanAlwaysWait()
        {
            var s = At(Steps.QuintaNotte);
            s.power = 5;
            var line = Relic.FifthNight(s).Last();
            Assert.That(s.Pick(line, 0), Is.False);
            Assert.That(s.Pick(line, 1), Is.True);
            Assert.That(s.Has(Relic.Ordered), Is.False);
        }

        [Test]
        public void Bones_DontMindPoison_ButMacesBreakThem()
        {
            var bones = Foe("a", -2.6f, 1, 200);
            var f = Alone(3, 1, Act.MorsoVedova, bones);
            for (var i = 0; i < 6; i++)
            {
                f.Current.charges = 4;
                f.Use(Act.MorsoVedova, "a");
                f.S.action = true;
            }
            Assert.That((bones.poison, bones.hp < 200), Is.EqualTo((0, true)));
            var s = At(Steps.Cripta, 7);
            var cracks = 0;
            Finish(s, all => cracks += all.Count(e => e.Who == Cast.Nello && e.Text?.Contains("si spezza") == true));
            Assert.That(cracks, Is.GreaterThan(0));
        }

        [Test]
        public void TwoBlasts_WithOneAction()
        {
            Fighter a = Foe("a", 2, 1), b = Foe("b", 2, 2.4f);
            var f = Alone(1, 0, Act.Teatrino, a, b);
            var shots = f.Use(Act.Deflagrazione, "a").Concat(f.Use(Act.Deflagrazione, "b")).Count(e => e.Kind == FightEventKind.Deflagrazione);
            Assert.That(shots, Is.EqualTo(2));
            Assert.That(f.WhyNot(Act.Deflagrazione), Is.Not.Null);
            Assert.That(f.WhyNot(Act.Lama), Is.Not.Null);
            Assert.That(f.CanTargetLamp, Is.False);
        }

        [Test]
        public void Teatrino_DrawsThreeEnemiesTowardsAPoint()
        {
            var moved = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                var foes = new[] { Foe("a", 0.4f, 3.4f), Foe("b", 3, 0.6f), Foe("c", 6, 2.6f), Foe("d", 8, 4) };
                var f = Alone(seed, 0, Act.Teatrino, foes);
                var from = foes.Select(x => x.At).ToArray();
                var charges = f.Current.charges;
                f.UseAt(Act.Teatrino, new Spot(3, 2.6f));
                Assert.That(f.Find("fosco").charges, Is.EqualTo(charges - 1));
                Assert.That(foes[3].At, Is.EqualTo(from[3]));
                moved += foes.Where((x, i) => x.At.To(from[i]) > 0.1f).Count();
            }
            Assert.That(moved, Is.GreaterThan(15));
        }

        [Test]
        public void EmptyPuppet_FightsForYou_ThenFallsForGood()
        {
            Fighter dead = Foe("a", 1, 1), other = Foe("b", 7, 1, 300);
            var f = Alone(2, 0, Act.BurattinoVuoto, dead, other);
            f.Current.hp = f.Current.maxHp = 500;
            dead.hp = 0;
            f.Use(Act.BurattinoVuoto, "a");
            Assert.That((dead.mine, dead.hp), Is.EqualTo((true, 20)));
            for (var i = 0; i < 40 && dead.Alive && !f.S.over; i++)
            {
                if (!f.Current.pacted) f.AutoTurn();
                f.NextTurn();
            }
            Assert.That(dead.Alive, Is.False);
            Assert.That(Fight.CanRise(dead) || Fight.Remains(dead), Is.False);
        }

        [Test]
        public void BitterKiss_HealsHim()
        {
            var healed = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                var f = Alone(seed, 1, Act.BacioAmaro, Foe("a", -2.6f, 1));
                f.Current.hp = 5;
                f.Use(Act.BacioAmaro, "a");
                if (f.Find("fosco").hp > 5) healed++;
            }
            Assert.That(healed, Is.InRange(8, 20));
        }

        [Test]
        public void SameNightmare_MakesThemRunAway()
        {
            var ran = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                Fighter a = Foe("a", -1.6f, 1), b = Foe("b", -1.6f, 2.6f);
                var f = Alone(seed, 2, Act.StessoIncubo, a, b);
                f.Use(Act.StessoIncubo, "a");
                var scared = new[] { a, b }.Where(x => x.fleeing > 0).ToList();
                var from = scared.Select(x => x.At.To(f.Find("fosco").At)).ToList();
                for (var i = 0; i < 2; i++)
                {
                    f.NextTurn();
                    if (!f.Current.pacted) f.AutoTurn();
                }
                ran += scared.Where((x, i) => x.At.To(f.Find("fosco").At) > from[i] + 1).Count();
            }
            Assert.That(ran, Is.GreaterThan(10));
        }

        [Test]
        public void CutTheThread_StopsGorroksCall()
        {
            var dead = Foe("a", 5, 3);
            var gorrok = Bestiary.Gorrok(200);
            gorrok.MoveTo(new Spot(5, 1));
            var f = Alone(1, 0, Act.TagliaFilo, dead, gorrok);
            dead.hp = 0;
            f.NextTurn();
            Assert.That(f.Current, Is.EqualTo(gorrok));
            var all = f.AutoTurn();
            Assert.That(all.Any(e => e.Act == Act.TagliaFilo), Is.True);
            Assert.That(dead.Alive, Is.False);
            // Senza una carica in tasca il richiamo funziona.
            f.Find("fosco").charges = 0;
            f.NextTurn();
            f.NextTurn();
            f.AutoTurn();
            Assert.That(dead.Alive, Is.True);
        }

        [Test]
        public void TheFights_AreFair([Values(Steps.Cripta, Steps.Scorta, Steps.ProvaUltima)] string step)
        {
            var won = 0;
            const int games = 150;
            for (var seed = 1; seed <= games; seed++) if (Finish(At(step, seed, step == Steps.ProvaUltima ? 5 : 4)).S.won) won++;
            Assert.That(100 * won / games, Is.InRange(55, 90));
        }
    }
}
