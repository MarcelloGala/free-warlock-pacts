using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class ConquestTests
    {
        private static readonly string[] Jobs = { StolenCart.Name, ShrineLights.Name, MissingBoy.Name };

        /// <summary>Fosco al livello 5, con l'ordine in tasca, la mattina del consiglio.</summary>
        private static PhaseOneState Ready(int seed, params string[] jobs)
        {
            var s = PhaseOneState.New(seed);
            s.power = 9;
            s.potions = OddJobs.Potions;
            s.Give(Items.Potion);
            s.threads.AddRange(new[] { Dagna.MillThread, Beast.PoacherThread });
            s.threads.AddRange(jobs);
            var b = Spells.Branches[seed % Spells.Branches.Length];
            Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
            Spells.Specialize(s, b.Id, Spells.Common[0].Act, b.Others[0].Act);
            Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips[1 + seed % 4].Act, Spells.Common[0].Act, Spells.Common[4].Act, b.Others[0].Act);
            s.level = 5;
            Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
            Conquest.Begin(s);
            return s;
        }

        private static void Read(PhaseOneState s, Func<IReadOnlyList<Line>> script, int pick = 0)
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
        }

        private static Fight Finish(PhaseOneState s, Action<List<FightEvent>> seen = null)
        {
            var f = s.OpenFight();
            foreach (var a in f.S.fighters.Concat(f.S.reserves)) Assert.That(f.Arena.Blocked(a.At), Is.False, a.name);
            seen?.Invoke(f.NextTurn());
            for (var i = 0; i < 500 && !f.S.over; i++)
            {
                var turn = f.AutoTurn();
                var next = f.NextTurn();
                seen?.Invoke(turn);
                seen?.Invoke(next);
            }
            Assert.That(f.S.over, Is.True);
            return f;
        }

        /// <summary>Chiude lo scontro di questa tappa con l'esito che serve alla prova.</summary>
        private static void Decide(PhaseOneState s, bool won)
        {
            var f = s.OpenFight();
            f.S.over = true;
            f.S.won = won;
            s.CloseFight();
        }

        private static int Choice(IReadOnlyList<Line> l, string fact) => Array.FindIndex(l[l.Count - 1].Choices, c => c.Fact == fact);

        [Test]
        public void TheWholeAssault_ReachesTheEnd_WhateverYouChoose()
        {
            int fallen = 0, taken = 0;
            for (var seed = 1; seed <= 24; seed++)
            {
                var s = Ready(seed, Jobs.Where((_, i) => ((seed % 7 + 1) >> i & 1) == 1).ToArray());
                s.Remember(seed % 3 == 0 ? "reliquia-tenuta" : seed % 3 == 1 ? "reliquia-annodata" : "reliquia-data");
                for (var guard = 0; s.step != Steps.Fine && guard < 80; guard++)
                    switch (s.step)
                    {
                        case Steps.Consiglio:
                            Read(s, () => Conquest.Council(s), seed);
                            s.GoTo(Conquest.Next(s));
                            break;
                        case Steps.Ingresso:
                            Read(s, () => Conquest.Gate(s));
                            Finish(s);
                            s.CloseFight();
                            break;
                        case Steps.Piazza:
                            Read(s, () => Conquest.Square(s));
                            Finish(s);
                            s.CloseFight();
                            break;
                        case Steps.Salone:
                            Read(s, () => Conquest.Hall(s), seed);
                            Finish(s);
                            s.CloseFight();
                            break;
                        case Steps.Ritirata:
                            fallen++;
                            s.power = Math.Max(s.power, 2);
                            Read(s, () => Conquest.Retreat(s), guard);
                            Conquest.Regroup(s);
                            break;
                        case Steps.DiNascosto:
                            Read(s, () => Conquest.InSecret(s), seed);
                            s.GoTo(Steps.Culla);
                            break;
                        case Steps.Culla:
                            s.power = Math.Max(s.power, 2);
                            Read(s, () => Conquest.Cradle(s), seed);
                            Conquest.Plant(s);
                            Clock.Sleep(s);
                            s.GoTo(Steps.Saluto);
                            break;
                        case Steps.Saluto:
                            Read(s, () => Conquest.Greeting(s), seed);
                            Conquest.Finish(s);
                            s.GoTo(Steps.Fine);
                            taken++;
                            break;
                        default:
                            Assert.Fail(s.step);
                            break;
                    }
                Assert.That((s.step, s.Has(Conquest.HallWon) || s.Has(Conquest.Secret), s.Has(Conquest.Finished)), Is.EqualTo((Steps.Fine, true, true)));
                Assert.That(s.broken, Has.No.Member(Beast.PoacherThread));
            }
            Assert.That(taken, Is.EqualTo(24));
            Assert.That(fallen, Is.GreaterThan(0));
        }

        [Test]
        public void WithFiveThreads_NobodyFights()
        {
            var s = Ready(3, Jobs);
            Assert.That(Conquest.Council(s).Last().Choices.Length, Is.EqualTo(4));
            Read(s, () => Conquest.Council(s), Choice(Conquest.Council(s), Conquest.Secret));
            Assert.That(Conquest.Next(s), Is.EqualTo(Steps.DiNascosto));
            s.GoTo(Steps.DiNascosto);
            Read(s, () => Conquest.InSecret(s));
            s.GoTo(Steps.Culla);
            Read(s, () => Conquest.Cradle(s), 1);
            Conquest.Plant(s);
            Assert.That(s.Has(Conquest.HallWon), Is.False);
            Assert.That(Choice(Conquest.Council(Ready(3, Jobs[0], Jobs[1])), Conquest.Secret), Is.LessThan(0));
        }

        [Test]
        public void EachThread_ChangesTheAssault()
        {
            var none = Ready(1);
            Assert.That(Conquest.Next(none), Is.EqualTo(Steps.Ingresso));
            Assert.That(Conquest.Next(Ready(1, ShrineLights.Name)), Is.EqualTo(Steps.Piazza));
            Assert.That(ConquestFight.Reserves(none).Count, Is.EqualTo(2));
            Assert.That(ConquestFight.Reserves(Ready(1, StolenCart.Name)), Is.Empty);
            Assert.That(ConquestFight.InTheSquare(none).Any(f => f.brittle), Is.False);
            Assert.That(ConquestFight.InTheSquare(Ready(1, MissingBoy.Name)).Any(f => f.brittle), Is.True);
            var fed = Ready(1);
            fed.broken.Add(Dagna.MillThread);
            Assert.That(ConquestFight.AtTheGate(fed)[0].maxHp, Is.GreaterThan(ConquestFight.AtTheGate(none)[0].maxHp));
            none.Remember(Conquest.Blackmail);
            Assert.That(ConquestFight.InTheHall(none).Select(f => f.id), Is.EqualTo(new[] { "capo" }));
        }

        [Test]
        public void ALostAssault_TearsAThread_AndStartsAgainFromTheSameFight()
        {
            var s = Ready(2, StolenCart.Name);
            s.GoTo(Steps.Ingresso);
            Decide(s, true);
            Assert.That(s.step, Is.EqualTo(Steps.Piazza));
            var (day, deaths) = (s.day, s.deaths);
            Decide(s, false);
            Assert.That((s.step, s.day, s.deaths), Is.EqualTo((Steps.Ritirata, day + 2, deaths + 1)));
            Assert.That(s.broken, Is.EqualTo(new[] { StolenCart.Name }));
            Assert.That((Conquest.Held(s), s.WithNello), Is.EqualTo((2, true)));
            s.power = 2;
            Read(s, () => Conquest.Retreat(s));
            Assert.That(Conquest.Regroup(s), Is.True);
            Assert.That((s.step, s.power, s.broken.Count, s.day), Is.EqualTo((Steps.Piazza, 0, 0, day + 4)));
            Decide(s, false);
            Read(s, () => Conquest.Retreat(s), 1);
            Assert.That(Conquest.Regroup(s), Is.False);
            Decide(s, false);
            Read(s, () => Conquest.Retreat(s), 1);
            Conquest.Regroup(s);
            Assert.That(s.broken, Is.EqualTo(new[] { StolenCart.Name, Dagna.MillThread }));
            // Il bracconiere resta: sul suo filo c'è Nello.
            Decide(s, false);
            Assert.That(s.broken.Count, Is.EqualTo(2));
        }

        [Test]
        public void TheChief_DropsHisShield_CallsForHelp_AndGivesUpAlive()
        {
            int won = 0, helped = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                var s = Ready(seed, ShrineLights.Name);
                s.Remember(Conquest.Blackmail);
                s.GoTo(Steps.Salone);
                var events = new List<FightEvent>();
                var f = Finish(s, events.AddRange);
                var chief = f.Find("capo");
                Assert.That(chief.Alive, Is.True);
                if (chief.rage == 0) Assert.That((chief.armor, f.S.reserves.Count), Is.EqualTo((13, 0)));
                if (events.Any(e => e.Kind == FightEventKind.Arriva && e.Who == "rinforzo2")) helped++;
                if (f.S.won) won++;
            }
            Assert.That(won, Is.GreaterThan(8));
            Assert.That(helped, Is.GreaterThan(12));
        }

        /// <summary>Il capo con la pietra in mano, e Fosco a tiro, nel giro in cui la alza.</summary>
        private static Fight Stone(Relic.Ending kind, bool cuts, out Fighter chief, out Fighter fosco)
        {
            var s = Ready(1);
            s.spells.Remove(Act.TagliaFilo.ToString());
            if (cuts) s.spells.Add(Act.TagliaFilo.ToString());
            fosco = s.Fosco();
            fosco.MoveTo(new Spot(-1.8f, 2.9f));
            chief = Bestiary.Chief(80);
            chief.MoveTo(new Spot(2, -1));
            chief.stoneKind = (int)kind;
            var f = Fight.Start(Arena.Hall, new SavedDice(4), new[] { chief, fosco }, chief.id);
            f.NextTurn();
            f.S.round = 2;
            return f;
        }

        [Test]
        public void TheStone_ObeysHimOnlyIfItIsHis()
        {
            Stone(Relic.Ending.Give, false, out var chief, out var fosco).AutoTurn();
            Assert.That((fosco.hp < fosco.maxHp, chief.hp), Is.EqualTo((true, 80)));
            Stone(Relic.Ending.Thread, false, out chief, out fosco).AutoTurn();
            Assert.That((fosco.hp, chief.hp < 80, chief.stone), Is.EqualTo((fosco.maxHp, true, 0)));
            Stone(Relic.Ending.Swap, false, out chief, out fosco).AutoTurn();
            Assert.That((fosco.hp, chief.hp, chief.stone), Is.EqualTo((fosco.maxHp, 80, 0)));
        }

        [Test]
        public void TheStone_CanBeCut()
        {
            var charges = Stone(Relic.Ending.Give, true, out _, out var fosco);
            var before = fosco.charges;
            Assert.That(charges.AutoTurn().Any(e => e.Act == Act.TagliaFilo), Is.True);
            Assert.That((fosco.hp, fosco.charges), Is.EqualTo((fosco.maxHp, before - 1)));
        }

        [Test]
        public void FiledWeapons_BreakAtTheFirstHit()
        {
            var s = Ready(5, MissingBoy.Name);
            s.GoTo(Steps.Ingresso);
            var snaps = 0;
            var f = Finish(s, e => snaps += e.Count(x => x.Text == "L’arma si spezza"));
            Assert.That(snaps, Is.GreaterThan(0));
            Assert.That(f.S.fighters.Count(x => !x.mine && x.weapon == "il manico"), Is.EqualTo(snaps));
        }

        [Test]
        public void Ottavia_StaysOutside_IfTheyCannotStandEachOther()
        {
            var s = Ready(1);
            s.facts.Clear();
            s.bond = -3;
            Conquest.Begin(s);
            Assert.That(s.Has(Conquest.Alone), Is.True);
            Read(s, () => Conquest.Council(s));
            Assert.That(ConquestFight.Party(s, Steps.Ingresso).Select(f => f.id), Is.EqualTo(new[] { Cast.Fosco, Cast.Nello }));
            var loyal = Ready(1);
            loyal.facts.Clear();
            loyal.bond = -3;
            loyal.Remember(Relic.OneOfHers);
            Conquest.Begin(loyal);
            Assert.That(loyal.Has(Conquest.Alone), Is.False);
        }

        [Test]
        public void TheTrueStone_LeavesTheBag_WhenTheCradleIsPlanted()
        {
            var s = PhaseOneState.New(3);
            s.Remember("reliquia-tenuta");
            s.Remember(Relic.Finished);
            s.PackStory();
            Assert.AreEqual(1, s.Count("pietra-tiepida"));
            s.Remember(Conquest.Planted);
            s.PackStory();
            Assert.AreEqual(0, s.Count("pietra-tiepida"));
        }

        [Test]
        public void TheNest_PaysEveryDay_AndDaylightPaysOnce()
        {
            var s = Ready(1);
            s.Remember(Conquest.ByDay);
            s.power = 0;
            Conquest.Plant(s);
            s.GoTo(Steps.Saluto);
            Assert.That(s.power, Is.EqualTo(0));
            Conquest.Finish(s);
            Conquest.Finish(s);
            Assert.That(s.power, Is.EqualTo(Conquest.Reward + Conquest.Feared));
            s.day += 3;
            s.GoTo(Steps.Mondo);
            s.GoTo(Steps.Mondo);
            Assert.That(s.power, Is.EqualTo(Conquest.Reward + Conquest.Feared + 3 * Nest.PerDay(s)));
        }

        [Test]
        public void OldGames_GoOnFromTheCouncil()
        {
            var s = Ready(1);
            s.GoTo(Steps.RelicEnd);
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.Consiglio));
        }
    }
}
