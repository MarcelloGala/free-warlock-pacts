using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I soldati e l'ariete, la marcia, i warlock chiamati in tempo, le mura, il re deposto e il regno, sulla mappa vera.</summary>
    public class SiegeTests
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
        private static WorldTrip After(int seed = 1, int power = 60)
        {
            var s = PhaseOneState.New(seed);
            s.power = power;
            s.day = 120;
            s.Give(Items.Potion);
            s.threads.AddRange(new[] { Dagna.MillThread, Beast.PoacherThread, StolenCart.Name, ShrineLights.Name, MissingBoy.Name });
            var b = Spells.Branches[Math.Abs(seed) % Spells.Branches.Length];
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

        /// <summary>Come <see cref="After"/>, con tutto quello che serve per dare l'ordine.</summary>
        private static WorldTrip Armed(int seed = 1, int soldiers = 5, int secrets = 3, int level = 3, string who = Candidates.Isotta)
        {
            var t = After(seed);
            var s = t.S;
            s.city.built.AddRange(new[] { City.Stable, City.Den });
            foreach (var v in s.villages) (v.seen, v.taken, v.nestDay) = (true, true, s.day);
            for (var i = 0; i < soldiers; i++) s.army.Add(new TroopState { phase = Army.Ready, nest = Scouts.Nests(s)[i % 4] });
            s.army.Add(new TroopState { phase = Army.Ready, ram = true, nest = WorldTrip.Home });
            foreach (var x in Siege.All.Take(secrets)) s.Remember(x.Fact);
            var city = City.Targets(Map())[0];
            s.pacted.Add(new PactedState { who = who, city = city.Id, cityName = city.Name, level = level, signedOn = s.day });
            Bands.Advance(s, s.pacted[0], Map(), Clock.Now(s), 0);
            return t;
        }

        /// <summary>Tutti sotto le mura, pronti per la vigilia.</summary>
        private static WorldTrip AtTheWalls(int seed = 1, int soldiers = 5, int secrets = 3, int level = 3, string who = Candidates.Isotta)
        {
            var t = Armed(seed, soldiers, secrets, level, who);
            var s = t.S;
            Assert.That(Siege.Order(s, Map()), Is.True, Siege.WhyNot(s));
            s.siege.phase = Siege.Outside;
            s.world.at = s.world.order = Scouts.Altamura;
            foreach (var p in s.pacted) (p.city, p.cityName, p.band.phase, p.band.until) = (Scouts.Altamura, "Altamura", Bands.Siege, Clock.Now(s) + 1);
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
            foreach (var a in f.S.fighters) Assert.That(f.Arena.Blocked(a.At), Is.False, a.name);
            foreach (var a in f.S.fighters)
            foreach (var b in f.S.fighters.Where(b => b != a)) Assert.That(a.At.To(b.At), Is.GreaterThan(0.5f), a.name + " e " + b.name);
            f.NextTurn();
            for (var i = 0; i < 900 && !f.S.over; i++)
            {
                f.AutoTurn();
                f.NextTurn();
            }
            Assert.That(f.S.over, Is.True);
            var won = f.S.won;
            s.CloseFight();
            return won;
        }

        private static void Decide(PhaseOneState s, bool won, Action<FightState> change = null)
        {
            var f = s.OpenFight();
            change?.Invoke(f.S);
            f.S.over = true;
            f.S.won = won;
            s.CloseFight();
        }

        [Test]
        public void Soldiers_NeedTheDen_ANest_AndPower_AndHatchInThreeDays()
        {
            var t = After(1, 100);
            var s = t.S;
            Assert.That(Army.Lay(s, WorldTrip.Home), Is.False, "senza covo");
            s.city.built.AddRange(new[] { City.Stable, City.Den });
            Assert.That(Army.Lay(s, s.villages[0].id), Is.False, "lì non c’è un nido");
            for (var i = 0; i < Army.PerNest; i++) Assert.That(Army.Lay(s, WorldTrip.Home), Is.True);
            Assert.That(Army.Lay(s, WorldTrip.Home), Is.False, "pieno");
            Assert.That(s.power, Is.EqualTo(100 - 3 * Army.Cost));
            Assert.That(Scouts.Lay(s, WorldTrip.Home), Is.True, "i ragni hanno il loro posto");
            Clock.Pass(s, Army.Hatch - 1);
            City.Tick(s, Map());
            Assert.That(Army.Fit(s), Is.Zero);
            Clock.Pass(s, 2);
            Assert.That(City.Tick(s, Map()).Count(x => x.Contains("soldato")), Is.EqualTo(3));
            Assert.That(Army.Fit(s), Is.EqualTo(3));
        }

        [Test]
        public void TheRam_WantsThreeVillages_AndThereIsOnlyOne()
        {
            var t = After(1, 100);
            var s = t.S;
            s.city.built.AddRange(new[] { City.Stable, City.Den });
            Assert.That(Army.LayRam(s), Is.False);
            foreach (var v in s.villages) (v.taken, v.nestDay) = (true, s.day);
            Assert.That(Army.LayRam(s), Is.True);
            Assert.That(Army.LayRam(s), Is.False);
            Clock.Pass(s, Army.RamHatch + 1);
            City.Tick(s, Map());
            Assert.That(Army.Ram(s).phase, Is.EqualTo(Army.Ready));
            Assert.That(Army.Fit(s), Is.Zero, "l’ariete non è un soldato");
        }

        [Test]
        public void ASoldierWithTheCaravan_KeepsTheThievesAway()
        {
            for (var seed = 1; seed <= 30; seed++)
            {
                var s = After(seed).S;
                s.city.built.Add(City.Stable);
                s.city.caravan.since = Clock.Now(s);
                s.army.Add(new TroopState { phase = Army.Ready, nest = WorldTrip.Home });
                Assert.That(Army.Assign(s, WorldTrip.Home), Is.True);
                Assert.That(Army.Fit(s), Is.Zero);
                for (var i = 0; i < 40; i++)
                {
                    Clock.Pass(s, 24);
                    Assert.That(City.Tick(s, Map()).Any(x => x.Contains("derubato")), Is.False);
                }
                Assert.That(Army.Assign(s, WorldTrip.Home), Is.True, "torna a casa");
                Assert.That(Army.Fit(s), Is.EqualTo(1));
            }
        }

        [Test]
        public void TheOrder_NeedsEverything_AndIsPaidOnce()
        {
            Assert.That(Siege.WhyNot(Armed().S), Is.Null);
            void Without(Action<PhaseOneState> take)
            {
                var s = Armed().S;
                take(s);
                Assert.That(Siege.Order(s, Map()), Is.False);
                Assert.That(s.siege.phase, Is.Empty);
            }
            Without(s => s.villages[0].taken = false);
            Without(s => s.army.RemoveAll(t => t.ram));
            Without(s => s.army.RemoveRange(0, 2));
            Without(s => s.pacted[0].dead = true);
            Without(s => s.facts.RemoveAll(f => Siege.All.Any(x => x.Fact == f)));
            Without(s => s.power = Siege.Price(s) - 1);

            var x = Armed().S;
            x.devotion = -4;
            int price = Siege.Price(x), power = x.power, marks = x.corruption;
            Assert.That(Siege.Order(x, Map()), Is.True);
            Assert.That((x.power, x.corruption), Is.EqualTo((power - price, marks + 1)));
            Assert.That(Siege.Order(x, Map()), Is.False);
            Assert.That(Siege.Price(x), Is.Zero);
        }

        [Test]
        public void ASpider_AndGoodJobsInAltamura_TellAboutTheKing()
        {
            var t = After();
            var s = t.S;
            void Job(string town)
            {
                s.world.at = town;
                t.W.jobs = 0;
                var q = Quests.Invent(s, Map());
                s.quests.Add(q);
                s.errand = q.id;
                s.GoTo(Steps.Bivio);
                var story = Story.Of(q);
                Read(s, () => story.Decide(s));
                story.Finish(s);
                s.GoTo(Steps.Mondo);
            }
            Job(WorldTrip.Home);
            Assert.That(Siege.Told(s), Is.Empty);
            for (var i = 0; i < 25; i++) Job(Scouts.Altamura);
            Assert.That(Siege.Told(s).Count(), Is.EqualTo(3), "il resto lo sentono solo i ragni");
            Assert.That(Siege.All.Select(x => x.Fact), Is.Unique);
        }

        /// <summary>Dall'ordine alla fine, lasciando fare tutto a loro: arrivano insieme, e la storia non si ferma mai.</summary>
        [Test]
        public void FromTheOrderToTheKingdom_AllByThemselves()
        {
            var taken = 0;
            for (var seed = 11; seed <= 18; seed++)
            {
                var t = Armed(seed, 6, seed % 4 + 1, 2 + seed % 3, new[] { Candidates.Isotta, Candidates.Grumo, Candidates.Pepita, Candidates.Corvino }[seed % 4]);
                var s = t.S;
                var auto = new Autopilot(t, Map());
                Assert.That(Siege.Order(s, Map()), Is.True);
                float from = Clock.Now(s), army = -1, here = -1;
                var before = s.siege.failed;
                for (var i = 0; i < 24 * 120 && !s.siege.taken && s.siege.failed == before; i++)
                {
                    auto.Advance(Clock.Now(s) + 0.5f, 20);
                    City.Tick(s, Map());
                    foreach (var p in Bands.Living(s).ToList()) Bands.Advance(s, p, Map(), Clock.Now(s), 20);
                    if (army < 0 && s.siege.phase == Siege.Outside) army = Clock.Now(s);
                    if (here < 0 && s.world.order == Scouts.Altamura && s.world.at == Scouts.Altamura) here = Clock.Now(s);
                    Assert.That(auto.Stuck, Is.False, s.step);
                }
                Assert.That(s.siege.taken || s.siege.failed > 0, Is.True, $"{seed}: {s.step}, {s.siege.phase}, {s.world.at}, {string.Join(",", s.pacted.Select(p => p.band.phase))}");
                TestContext.WriteLine($"{seed}: esercito dopo {(army - from) / 24:0.0} giorni, Fosco {(here - army) / 24:0.0} rispetto all’esercito, {(s.siege.taken ? "presa" : "persa in " + (s.Has(SiegeTales.Fell) ? "sala" : "porta"))} dopo {(Clock.Now(s) - from) / 24:0.0}");
                if (s.siege.taken) taken++;
            }
            Assert.That(taken, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void TheWholeSiege_ReachesTheEnd_WhateverYouChoose()
        {
            for (var seed = 0; seed < 16; seed++)
            {
                var t = AtTheWalls(seed, 4 + seed % 6, 1 + seed % 6);
                var s = t.S;
                Assert.That(t.Stay(0.1f), Is.EqualTo(Steps.VigiliaAltamura));
                s.GoTo(Steps.VigiliaAltamura);
                var said = Read(s, () => SiegeTales.Council(s), seed);
                foreach (var x in Siege.Told(s)) Assert.That(said, Does.Contain(x.Text));
                s.GoTo(Steps.Mura);
                Read(s, () => SiegeTales.Walls(s));
                Decide(s, true, f => f.fighters.First(x => x.kind == SiegeFight.Soldier).hp = 0);
                Assert.That(s.army.Count(x => !x.ram), Is.EqualTo(3 + seed % 6), "chi muore alle mura è morto");
                Assert.That(s.step, Is.EqualTo(Steps.PiazzaAltamura));
                Read(s, () => SiegeTales.Square(s), seed / 2);
                var struck = s.Has(Siege.Struck);
                Assert.That(s.army.Count(x => !x.ram), Is.EqualTo(Math.Max(0, 3 + seed % 6 - (struck ? Siege.Sacrifice : 0))));
                s.GoTo(Steps.Trono);
                Read(s, () => SiegeTales.Hall(s));
                Decide(s, true);
                Assert.That(s.step, Is.EqualTo(Steps.ReDeposto));
                Read(s, () => SiegeTales.Deposed(s), seed / 4);
                int power = s.power, gain = Siege.Gain(s);
                Assert.That(Siege.Take(s), Is.EqualTo(gain));
                Assert.That(s.power, Is.EqualTo(power + gain));
                Assert.That(Siege.Take(s), Is.Zero, "una volta sola");
                Assert.That(Scouts.Nests(s), Does.Contain(Scouts.Altamura));
                Assert.That(s.army.Where(x => !x.ram).All(x => x.nest == Scouts.Altamura && x.phase == Army.Ready), Is.True);
                Assert.That(Siege.Order(s, Map()), Is.False);
                Assert.That(s.world.order, Is.Empty);
                s.GoTo(Steps.Mondo);
                Bands.Advance(s, s.pacted[0], Map(), Clock.Now(s) + 48, 60);
                Assert.That(s.pacted[0].band.phase, Is.Not.EqualTo(Bands.Siege));
                Assert.That(Journal.Quests(s).Any(e => e.Title == "Altamura" && e.State == JournalEntry.Mark.Done), Is.True);
            }
        }

        [Test]
        public void AltamuraGivesPower_AndTheKingdomTakesTheNameYouLike()
        {
            var s = AtTheWalls().S;
            Assert.That(Siege.Name(s, "Troppo presto"), Is.False);
            Siege.Take(s);
            s.GoTo(Steps.Mondo);
            var before = s.power;
            Clock.Pass(s, 48);
            s.GoTo(Steps.Mondo);
            Assert.That(s.power - before, Is.EqualTo(2 * (Nest.PerDay(s) + 3 * Villages.PerDay + Siege.PerDay) - 2 * Upkeep.PerDay(s) / 10).Within(1), "quello che rendono, meno la paga dell’esercito");
            Assert.That(s.power, Is.GreaterThan(before), "il regno rende più di quello che costa");
            Assert.That(Siege.Kingdom(s), Does.Contain("senza nome"));
            Assert.That(Siege.Name(s, "   "), Is.False);
            Assert.That(Siege.Name(s, "  Regno <b>  dei Bottoni molto molto lungo  "), Is.True);
            Assert.That(s.siege.kingdom.Length, Is.InRange(5, Siege.NameLength));
            Assert.That(s.siege.kingdom, Does.Not.Contain("<"));
            foreach (var idea in Siege.Ideas) Assert.That(idea.Length, Is.LessThanOrEqualTo(Siege.NameLength));
        }

        [Test]
        public void LosingAtTheWalls_SendsTheArmyHome_AndTheOrderStaysPaid()
        {
            var t = AtTheWalls(1, 5);
            var s = t.S;
            s.GoTo(Steps.Mura);
            Decide(s, false, f =>
            {
                foreach (var x in f.fighters.Where(x => x.mine && x.id != SiegeFight.Soldier + "1")) x.hp = 0;
            });
            Assert.That((s.step, s.deaths), Is.EqualTo((Steps.RitirataAltamura, 0)), "Fosco non c’era");
            Read(s, () => SiegeTales.Retreat(s));
            s.GoTo(Steps.Mondo);
            Assert.That(s.army.Count, Is.EqualTo(1));
            Assert.That(s.siege.phase, Is.EqualTo(Siege.Back));
            Assert.That((s.world.order, Siege.Price(s)), Is.EqualTo(("", 0)));
            Clock.Pass(s, 24 * 6);
            City.Tick(s, Map());
            Assert.That(Army.Fit(s), Is.EqualTo(1));
            Assert.That(Siege.WhyNot(s), Does.Contain("Manca"));
        }

        [Test]
        public void LosingToTheKing_CostsTime_ButNotWhatTheyKnow()
        {
            var s = AtTheWalls().S;
            s.Remember(Siege.Late);
            s.GoTo(Steps.Trono);
            var day = s.day;
            Decide(s, false);
            Assert.That((s.step, s.day), Is.EqualTo((Steps.RitirataAltamura, day + 2)));
            Assert.That(Siege.Told(s).Count(), Is.EqualTo(3));
            Assert.That(s.Has(Siege.Late), Is.False);
            Assert.That(Siege.Order(s, Map()), Is.False, "l’esercito deve prima tornare");
            Clock.Pass(s, 24 * 6);
            City.Tick(s, Map());
            Assert.That(Siege.Order(s, Map()), Is.True);
        }

        [Test]
        public void IfTheOtherWarlockFalls_TheFightGoesOn_ButNotWithoutFosco()
        {
            var s = AtTheWalls().S;
            s.GoTo(Steps.Trono);
            var f = s.OpenFight();
            var guest = f.S.fighters.Single(x => x.guest && x.pacted);
            guest.hp = 0;
            f.NextTurn();
            f.AutoTurn();
            Assert.That(f.S.over, Is.False);
            f.S.over = f.S.won = true;
            s.CloseFight();
            Assert.That(s.pacted[0].band.hp, Is.EqualTo(1), "ma si rialza");
            Assert.That(s.pacted[0].dead, Is.False);
        }

        /// <summary>Le mura con pochi soldati sono un rischio, con tanti no; e ogni segreto rende il re più facile.</summary>
        [Test]
        public void TheFights_AreHardButFair()
        {
            const int Tries = 40;
            float Wins(string step, int soldiers, int secrets, bool late = false)
            {
                var won = 0;
                for (var seed = 1; seed <= Tries; seed++)
                {
                    var s = AtTheWalls(seed, soldiers, secrets, 3 + seed % 2).S;
                    if (late) s.Remember(Siege.Late);
                    s.GoTo(step);
                    if (Fought(s)) won++;
                }
                return won / (float)Tries;
            }
            float few = Wins(Steps.Mura, 4, 1), some = Wins(Steps.Mura, 6, 1), many = Wins(Steps.Mura, 8, 1);
            float one = Wins(Steps.Trono, 4, 1), three = Wins(Steps.Trono, 4, 3), all = Wins(Steps.Trono, 4, 6);
            TestContext.WriteLine($"mura: 4 soldati {few:0.00}, 6 {some:0.00}, 8 {many:0.00}; trono: un segreto {one:0.00}, tre {three:0.00}, sei {all:0.00}");
            Assert.That(few, Is.InRange(0.3f, 0.8f));
            Assert.That(some, Is.GreaterThanOrEqualTo(Math.Max(few, 0.75f)));
            Assert.That(many, Is.GreaterThanOrEqualTo(0.95f));
            Assert.That(one, Is.InRange(0.35f, 0.8f));
            Assert.That(three, Is.InRange(0.7f, 0.97f));
            Assert.That(all, Is.GreaterThanOrEqualTo(0.9f));
        }
    }
}
