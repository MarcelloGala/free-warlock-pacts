using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Gli eroi chiamati quando il Sospetto è pieno: la chiamata, la caccia, la difesa, la sorte; e poi i conti dell'esercito e la rivolta.</summary>
    public class HuntTests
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
        private static WorldTrip After(int seed = 1, int power = 60, string second = null)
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
            var t = new WorldTrip(s, Map());
            if (second == null) return t;
            var city = City.Targets(Map())[0];
            s.pacted.Add(new PactedState { who = second, city = city.Id, cityName = city.Name, level = 4, signedOn = s.day });
            Bands.Advance(s, s.pacted[0], Map(), Clock.Now(s), 0);
            return t;
        }

        /// <summary>A Gormash ne hanno abbastanza.</summary>
        private static LivingTown Full(WorldTrip t, string town = WorldTrip.Home)
        {
            var l = Residents.Open(t.S, Map(), town);
            l.suspicion = Residents.Full;
            City.Tick(t.S, Map());
            return l;
        }

        /// <summary>Passano le ore, un po' alla volta, e il gruppo resta dov'è.</summary>
        private static List<string> Pass(PhaseOneState s, float hours, Func<bool> until = null)
        {
            var told = new List<string>();
            for (var h = 0f; h < hours && (until == null || !until()); h += 2)
            {
                Clock.Pass(s, 2);
                told.AddRange(City.Tick(s, Map()));
            }
            return told;
        }

        /// <summary>Gli eroi sono davanti a Fosco, a Gormash, di mattina.</summary>
        private static WorldTrip Found(int seed = 1, string second = null)
        {
            var t = After(seed, second: second);
            Full(t);
            Pass(t.S, 40 * 24, () => t.S.hunt.phase == Hunt.Gate);
            Assert.That(t.S.hunt.phase, Is.EqualTo(Hunt.Gate));
            Clock.Until(t.S, 9);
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
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, pick), Is.True);
                else s.line++;
            }
            return said;
        }

        private static bool Fought(PhaseOneState s, bool? force = null)
        {
            var f = s.OpenFight();
            foreach (var a in f.S.fighters) Assert.That(f.Arena.Blocked(a.At), Is.False, a.name);
            foreach (var a in f.S.fighters)
            foreach (var b in f.S.fighters.Where(b => b != a)) Assert.That(a.At.To(b.At), Is.GreaterThan(0.5f), a.name + " e " + b.name);
            if (force is { } won)
            {
                foreach (var a in f.S.fighters.Where(a => a.mine != won)) a.hp = 0;
                (f.S.over, f.S.won) = (true, won);
                return won;
            }
            f.NextTurn();
            for (var i = 0; i < 900 && !f.S.over; i++)
            {
                f.AutoTurn();
                f.NextTurn();
            }
            Assert.That(f.S.over, Is.True);
            return f.S.won;
        }

        /// <summary>La sfida fino alla scelta, che è quella di <paramref name="pick"/>.</summary>
        private static WorldTrip Beaten(int pick, int seed = 1)
        {
            var t = Found(seed);
            var s = t.S;
            Assert.That(t.Stay(0.1f), Is.EqualTo(Steps.Cacciatori));
            s.GoTo(Steps.Cacciatori);
            Assert.That(Read(s, () => HuntTales.Meet(s)), Is.Not.Empty);
            Fought(s, true);
            s.CloseFight();
            Assert.That(s.step, Is.EqualTo(Steps.DopoCacciatori));
            Read(s, () => HuntTales.After(s), pick);
            s.GoTo(t.Hunted());
            Assert.That(s.step, Is.EqualTo(Steps.Mondo));
            return t;
        }

        [Test]
        public void The_town_calls_them_only_when_suspicion_is_full()
        {
            var t = After();
            var town = Residents.Open(t.S, Map(), WorldTrip.Home);
            town.suspicion = Residents.Full - 1;
            City.Tick(t.S, Map());
            Assert.That(t.S.hunt.phase, Is.Empty);
            Full(t);
            var h = t.S.hunt;
            Assert.That(h.phase, Is.EqualTo(Hunt.Called));
            Assert.That(h.party.Distinct().Count(), Is.EqualTo(Hunt.Party));
            Assert.That(h.until - Clock.Now(t.S), Is.GreaterThanOrEqualTo(Hunt.Answer));
            Assert.That(Hunt.News(t.S, Map()), Is.Null, "nessuno avvisa la patrona");
        }

        [Test]
        public void They_ask_around_then_reach_him_and_challenge_him_by_day()
        {
            var t = Found();
            Assert.That(t.S.hunt.prey, Is.EqualTo(Cast.Fosco));
            Assert.That(Hunt.Doing(t.S, Map()), Does.Contain("Gormash"));
            Clock.Until(t.S, 2);
            Assert.That(t.Stay(0.01f), Is.Not.EqualTo(Steps.Cacciatori), "di notte no");
        }

        [Test]
        public void They_wait_if_he_can_barely_stand()
        {
            var t = Found();
            t.S.wounds.Add(new Wound { who = Cast.Fosco, lost = 999 });
            Assert.That(t.Stay(0.01f), Is.Not.EqualTo(Steps.Cacciatori));
        }

        [Test]
        public void They_walk_after_him_and_meet_him_on_the_road()
        {
            var t = After();
            var s = t.S;
            Full(t);
            Pass(s, 40 * 24, () => Hunt.Hunting(s));
            // Fosco parte verso una città, e gli eroi gli vengono incontro da lì.
            var to = City.Targets(Map())[0].Id;
            var way = Map().Path(WorldTrip.Home, to);
            var w = s.world;
            (w.goal, w.target, w.route, w.last, w.walked, w.ambushAt, w.rollAt) = (to, to, way, WorldTrip.Home, 0, -1, 9999);
            s.step = Steps.Cammino;
            var h = s.hunt;
            (h.phase, h.at, h.route, h.since) = (Hunt.March, to, Enumerable.Reverse(way).ToList(), Clock.Now(s));
            h.until = h.since + Map().PathLength(way) / WorldTrip.UnitsPerHour;
            string next = null;
            for (var i = 0; i < 20000 && next != Steps.Cacciatori; i++)
            {
                next = t.Walk(0.5f);
                // Bivi e soste non c'entrano: si tira dritto.
                (w.fork, w.target, w.goal, w.route) = ("", to, to, way);
                s.step = Steps.Cammino;
                City.Tick(s, Map());
            }
            Assert.That(next, Is.EqualTo(Steps.Cacciatori));
            Assert.That(w.walked, Is.LessThan(Map().PathLength(way)));
            s.GoTo(Steps.Cacciatori);
            Fought(s, false);
            s.CloseFight();
            Read(s, () => HuntTales.After(s));
            Assert.That(t.Hunted(), Is.EqualTo(Steps.Cammino));
            Assert.That(w.limping, Is.True);
        }

        [Test]
        public void Losing_ends_the_hunt_and_the_town_calms_down()
        {
            var t = Found();
            var s = t.S;
            s.GoTo(t.Stay(0.1f));
            Fought(s, false);
            Assert.That(Plea.Open(s), Is.True, "la supplica vale anche qui");
            s.CloseFight();
            Assert.That(Residents.Find(s, WorldTrip.Home).suspicion, Is.LessThanOrEqualTo(Hunt.AfterRelief));
            Assert.That(s.hunt.phase, Is.Empty);
            Read(s, () => HuntTales.After(s));
            Assert.That(t.Hunted(), Is.EqualTo(Steps.Mondo));
            // Per un po' nessuno ne chiama altri.
            Residents.Find(s, WorldTrip.Home).suspicion = Residents.Full;
            City.Tick(s, Map());
            Assert.That(s.hunt.phase, Is.Empty);
        }

        [Test]
        public void Winning_kills_some_and_the_one_let_go_comes_back_stronger()
        {
            var t = Beaten(Hunt.Free);
            var h = t.S.hunt;
            Assert.That(h.dead, Is.Not.Empty);
            Assert.That(h.phase, Is.EqualTo(Hunt.Away));
            var fled = h.party.ToList();
            Assert.That(fled, Does.Contain(h.last));
            var told = Pass(t.S, (Hunt.Grudge + 1) * 24, () => Hunt.Hunting(t.S));
            Assert.That(told.Any(x => x.Contains("tornati")), Is.True);
            Assert.That(h.party.Take(fled.Count), Is.EqualTo(fled));
            Assert.That(h.party.Count, Is.GreaterThanOrEqualTo(Hunt.Again));
            Assert.That(h.party.Intersect(h.dead), Is.Empty);
            var angry = Hunt.Foes(t.S);
            var before = angry.Sum(f => f.maxHp) / (float)angry.Count;
            var toHit = angry[0].toHit;
            h.returns = 0;
            Assert.That(before, Is.GreaterThan(Hunt.Foes(t.S).Average(f => f.maxHp)));
            Assert.That(toHit, Is.GreaterThan(Hunt.Foes(t.S)[0].toHit));
        }

        [Test]
        public void The_last_one_can_be_killed()
        {
            var h = Beaten(Hunt.Finish).S.hunt;
            Assert.That(h.dead, Does.Contain(h.last));
            Assert.That(h.party, Does.Not.Contain(h.last));
        }

        [Test]
        public void The_last_one_can_be_offered_a_pact_and_covers_the_tracks()
        {
            var power = Beaten(Hunt.Free).S.power;
            var t = Beaten(Hunt.Sign);
            var s = t.S;
            Assert.That(s.power, Is.EqualTo(power - Hunt.Pact));
            Assert.That(s.hunt.sworn.Single().id, Is.EqualTo(s.hunt.last));
            Assert.That(Hunt.Covered(s, WorldTrip.Home), Is.True);
            int Cools(PhaseOneState x)
            {
                var town = Residents.Find(x, WorldTrip.Home);
                town.suspicion = 9;
                x.day += 24;
                Residents.Open(x, Map(), WorldTrip.Home);
                return 9 - town.suspicion;
            }
            var other = After().S;
            Residents.Open(other, Map(), WorldTrip.Home);
            Assert.That(Cools(s), Is.GreaterThan(Cools(other)));
        }

        [Test]
        public void Soldiers_can_be_sent_and_the_fallen_do_not_return()
        {
            var t = After();
            var s = t.S;
            Full(t);
            for (var i = 0; i < 4; i++) s.army.Add(new TroopState { phase = Army.Ready, nest = WorldTrip.Home });
            Assert.That(Hunt.SendGuards(s, Map()), Is.False, "nessuno da fermare, ancora");
            Pass(s, 40 * 24, () => s.hunt.phase == Hunt.Gate);
            Clock.Until(s, 9);
            Assert.That(Hunt.SendGuards(s, Map()), Is.True, Hunt.WhyNotGuards(s));
            Assert.That(Hunt.Arrived(s), Is.EqualTo(Hunt.Guards));
            s.GoTo(t.Stay(0.1f));
            var f = s.OpenFight();
            Assert.That(f.S.fighters.Count(x => x.mine && x.kind == SiegeFight.Soldier), Is.EqualTo(Hunt.Guards));
            f.S.fighters.First(x => x.kind == SiegeFight.Soldier).hp = 0;
            foreach (var x in f.S.fighters.Where(x => !x.mine)) x.hp = 0;
            (f.S.over, f.S.won) = (true, true);
            s.CloseFight();
            Read(s, () => HuntTales.After(s));
            t.Hunted();
            Assert.That(s.army.Count, Is.EqualTo(3));
            Assert.That(s.army.All(x => x.phase == Army.Ready), Is.True);
        }

        [Test]
        public void The_other_warlock_can_be_called_to_help_and_then_goes_back_to_work()
        {
            var t = After(second: Candidates.Isotta);
            var s = t.S;
            var p = s.pacted[0];
            Full(t);
            Pass(s, 40 * 24, () => Hunt.Hunting(s));
            var power = s.power;
            Assert.That(Hunt.Summon(s), Is.True, Hunt.WhyNotAlly(s));
            Assert.That(s.power, Is.EqualTo(power - Hunt.Summons));
            for (var i = 0; i < 400 && Hunt.Ally(s) == null; i++)
            {
                Clock.Pass(s, 2);
                City.Tick(s, Map());
                Bands.Advance(s, p, Map(), Clock.Now(s), 60);
            }
            Assert.That(Hunt.Ally(s), Is.SameAs(p));
            Assert.That(Hunt.Fighters(s).Count(f => f.guest), Is.EqualTo(3));
            Pass(s, 40 * 24, () => s.hunt.phase == Hunt.Gate);
            Clock.Until(s, 9);
            s.GoTo(t.Stay(0.1f));
            Assert.That(s.step, Is.EqualTo(Steps.Cacciatori));
            Fought(s, true);
            s.CloseFight();
            Read(s, () => HuntTales.After(s));
            s.GoTo(t.Hunted());
            for (var i = 0; i < 200; i++) Bands.Advance(s, p, Map(), p.band.clock + 4, 60);
            Assert.That(p.dead || WorldTrip.IsCity(Map().Get(p.city)), Is.True, "è tornato in una città: " + p.city);
        }

        [Test]
        public void They_can_hunt_the_second_warlock_too()
        {
            var t = After(second: Candidates.Grumo);
            var s = t.S;
            var p = s.pacted[0];
            Full(t, p.city);
            Pass(s, 15 * 24, () => Hunt.Hunting(s));
            Assert.That(s.hunt.prey, Is.EqualTo(p.who));
            for (var i = 0; i < 800 && !p.band.hunted; i++)
            {
                Clock.Pass(s, 1);
                // Resta in città ad aspettare: con i lavori potrebbe morire prima, e per altri motivi.
                p.band.phase = Bands.Rest;
                City.Tick(s, Map());
            }
            Assert.That(p.band.hunted, Is.True, $"{s.hunt.phase} {s.hunt.at} {p.city} {p.band.phase} {p.dead} {s.hunt.prey} giorno {s.day - s.hunt.started}");
            Assert.That(Bands.PlaceOf(p), Is.EqualTo("strada"));
            var g = Bands.Stage(s, p);
            Assert.That(g.OpenFight().S.fighters.Count(f => !f.mine), Is.EqualTo(s.hunt.party.Count));
            Bands.Settle(s, p, Map(), g);
            Assert.That(p.band.hunted, Is.False);
            Assert.That(s.hunt.phase, Is.Not.EqualTo(Hunt.Duel));
            for (var i = 0; i < 100; i++) Bands.Advance(s, p, Map(), p.band.clock + 4, 60);
        }

        [Test]
        public void They_get_tired_of_chasing_someone_who_never_stops()
        {
            var t = After();
            var s = t.S;
            Full(t);
            Pass(s, 40 * 24, () => Hunt.Hunting(s));
            var cities = City.Targets(Map()).Select(r => r.Id).ToList();
            // Ogni volta che stanno per arrivare è già in un'altra città.
            var i = 0;
            var told = new List<string>();
            while (Hunt.Hunting(s) && i < 2000)
            {
                s.world.at = cities.First(c => c != s.hunt.at && (s.hunt.route.Count == 0 || c != s.hunt.route.Last()));
                told.AddRange(Pass(s, 2));
                i++;
            }
            Assert.That(s.hunt.phase, Is.Empty);
            Assert.That(told.Any(x => x.Contains("volpe")), Is.True);
        }

        /// <summary>Quante volte su cento vince Fosco, in automatico: da solo, e con chi gli si manda.</summary>
        private static int Wins(int soldiers, bool ally, int returns = 0, int games = 40)
        {
            var won = 0;
            var odds = new int[4];
            for (var seed = 1; seed <= games; seed++)
            {
                var t = Found(seed, ally ? Candidates.All[seed % Candidates.All.Length].Id : null);
                var s = t.S;
                s.hunt.returns = returns;
                for (var i = 0; i < soldiers; i++) s.army.Add(new TroopState { phase = Army.Guard, nest = WorldTrip.Home });
                if (ally)
                {
                    s.hunt.ally = s.pacted[0].who;
                    (s.pacted[0].city, s.pacted[0].band.phase) = (WorldTrip.Home, Bands.Together);
                }
                s.GoTo(t.Stay(0.1f));
                Assert.That(s.step, Is.EqualTo(Steps.Cacciatori));
                odds[(int)Hunt.Odds(s)]++;
                if (Fought(s)) won++;
            }
            TestContext.WriteLine($"da solo sulla scheda: {string.Join(" ", odds)}, vinte {won * 100 / games}");
            return won * 100 / games;
        }

        [Test]
        public void Alone_it_is_hard_and_with_help_it_is_not()
        {
            int alone = Wins(0, false), soldiers = Wins(Hunt.Guards, false), ally = Wins(0, true), both = Wins(Hunt.Guards, true);
            TestContext.WriteLine($"da solo {alone}, soldati {soldiers}, warlock {ally}, tutti {both}");
            Assert.That(alone, Is.InRange(25, 60));
            Assert.That(soldiers, Is.GreaterThan(alone + 10));
            Assert.That(ally, Is.GreaterThan(alone + 10));
            Assert.That(both, Is.GreaterThanOrEqualTo(80));
        }

        [Test]
        public void The_second_warlock_has_a_chance_at_every_level()
        {
            var said = new List<string>();
            foreach (var (level, soldiers) in new[] { (2, 0), (2, 3), (4, 0), (4, 3) })
            {
                var won = 0;
                for (var seed = 1; seed <= 40; seed++)
                {
                    var t = Found(seed, Candidates.All[seed % Candidates.All.Length].Id);
                    var (s, p) = (t.S, t.S.pacted[0]);
                    (p.level, p.band.phase, p.band.hunted, s.hunt.prey, s.hunt.phase) = (level, Bands.Fight, true, p.who, Hunt.Duel);
                    p.band.hp = 99;
                    foreach (var m in p.band.mates) m.hp = 99;
                    for (var i = 0; i < soldiers; i++) s.army.Add(new TroopState { phase = Army.Guard, nest = WorldTrip.Home });
                    if (Fought(Bands.Stage(s, p))) won++;
                }
                said.Add($"livello {level} con {soldiers} soldati {won * 100 / 40}");
                Assert.That(won * 100 / 40, soldiers == 0 ? Is.InRange(35, 80) : Is.GreaterThan(45), said.Last());
            }
            TestContext.WriteLine("da solo il secondo: " + string.Join(", ", said));
        }

        // ---------------------------------------------------------------- i conti e la rivolta

        private static WorldTrip Lord(int soldiers, int power, bool ram = false)
        {
            var t = After(power: power);
            var s = t.S;
            foreach (var v in s.villages) (v.seen, v.taken, v.nestDay) = (true, true, s.day);
            for (var i = 0; i < soldiers; i++) s.army.Add(new TroopState { phase = Army.Ready, nest = Scouts.Nests(s)[i % 4] });
            if (ram) s.army.Add(new TroopState { phase = Army.Ready, ram = true, nest = WorldTrip.Home });
            s.GoTo(Steps.Mondo);
            return t;
        }

        private static void Live(PhaseOneState s, int days, List<string> told = null)
        {
            for (var i = 0; i < days; i++)
            {
                s.day++;
                (told ?? new List<string>()).AddRange(City.Tick(s, Map()));
            }
        }

        [Test]
        public void A_full_army_almost_breaks_even_and_never_rebels()
        {
            var t = Lord(12, 0);
            Assert.That(Upkeep.PerDay(t.S), Is.LessThanOrEqualTo(Upkeep.Yield(t.S) * 10));
            Assert.That(Upkeep.PerDay(t.S), Is.GreaterThan(Upkeep.Yield(t.S) * 8));
            Live(t.S, 60);
            Assert.That(t.S.army.Count, Is.EqualTo(12));
            Assert.That(t.S.upkeep.town, Is.Empty);
            Assert.That(t.S.power, Is.GreaterThan(0));
        }

        [Test]
        public void Old_saves_do_not_pay_for_the_past()
        {
            var s = Lord(12, 50).S;
            Assert.That(s.power, Is.EqualTo(50));
        }

        /// <summary>Chi spende tutto, sempre, con un esercito che non può mantenere.</summary>
        private static WorldTrip Broke(int days, List<string> told = null)
        {
            var t = Lord(12, 0, true);
            for (var i = 0; i < days; i++)
            {
                Live(t.S, 1, told);
                t.S.power = 0;
                t.S.nestDay = t.S.day + 1;
                foreach (var v in t.S.villages) v.nestDay = t.S.day + 1;
            }
            return t;
        }

        [Test]
        public void Unpaid_soldiers_leave_and_then_a_village_rebels()
        {
            var told = new List<string>();
            var s = Broke(8, told).S;
            Assert.That(s.army.Count(x => !x.ram), Is.LessThan(12));
            Assert.That(s.upkeep.town, Is.Empty);
            s = Broke(13, told).S;
            Assert.That(s.upkeep.town, Is.Not.Empty);
            Assert.That(told.Any(x => x.Contains("ribellato")), Is.True);
            Assert.That(Villages.Report(s, Villages.Find(s, s.upkeep.town))[0], Does.Contain("rivolta"));
        }

        [TestCase(Upkeep.Pays, 1, true)]
        [TestCase(Upkeep.Talks, 20, true)]
        [TestCase(Upkeep.Talks, 1, false)]
        [TestCase(Upkeep.Scares, 20, true)]
        [TestCase(Upkeep.Scares, 1, false)]
        [TestCase(3, 20, true)]
        public void Fosco_can_calm_the_village(int pick, int roll, bool calm)
        {
            var t = Broke(13);
            var s = t.S;
            // Prima si paga il debito, poi c'è da avere ancora qualcosa da ridare.
            s.power = 200;
            var id = s.upkeep.town;
            Assert.That(Upkeep.Order(s), Is.True, Upkeep.WhyNot(s));
            Assert.That(s.world.order, Is.EqualTo(id));
            (s.world.at, s.world.target, s.world.goal) = (id, "", "");
            Clock.Until(s, 9);
            s.wounds.Clear();
            Assert.That(t.Stay(0.1f), Is.EqualTo(Steps.Rivolta));
            s.GoTo(Steps.Rivolta);
            s.upkeep.roll = roll;
            Read(s, () => Upkeep.Scene(s), pick);
            s.GoTo(t.Parleyed());
            Assert.That(s.world.order, Is.Empty);
            Assert.That(s.upkeep.town, calm ? (NUnit.Framework.Constraints.IResolveConstraint)Is.Empty : Is.EqualTo(id));
            if (!calm) Assert.That(Upkeep.WhyNot(s), Is.Not.Null, "bisogna aspettare");
            Assert.That(t.Stay(0.1f), Is.Not.EqualTo(Steps.Vigilia));
        }

        [Test]
        public void After_a_month_rebels_and_heroes_burn_the_nest()
        {
            var t = Broke(13);
            var s = t.S;
            var v = Villages.Find(s, s.upkeep.town);
            v.threads.AddRange(new[] { "oste", "fabbro", "mugnaio" });
            s.army.Clear();
            var told = new List<string>();
            Live(s, Upkeep.Storm + 1, told);
            Assert.That(told.Any(x => x.Contains("bruciato il nido")), Is.True);
            Assert.That(v.taken, Is.False);
            Assert.That(v.threads, Is.Empty);
            Assert.That((v.burned, v.vacant > 0), Is.EqualTo((true, true)), "il posto è libero, e a qualcuno serve");
            Assert.That(s.upkeep.town, Is.Empty);
        }

        [Test]
        public void Enough_soldiers_hold_the_nest()
        {
            int Held(int soldiers) => Enumerable.Range(1, 30).Count(seed =>
            {
                var t = Broke(13);
                var s = t.S;
                s.dice.state += seed * 977;
                s.army.Clear();
                for (var i = 0; i < soldiers; i++) s.army.Add(new TroopState { phase = Army.Ready, nest = WorldTrip.Home });
                var v = Villages.Find(s, s.upkeep.town);
                s.power = 200;
                s.day = s.upkeep.began + Upkeep.Storm;
                City.Tick(s, Map());
                return v.taken;
            });
            int few = Held(2), many = Held(8);
            TestContext.WriteLine($"due soldati {few} su 30, otto {many} su 30");
            Assert.That(few, Is.LessThan(10));
            Assert.That(many, Is.GreaterThan(18));
        }

        [Test]
        public void The_other_threads_autopilot_goes_through_the_whole_hunt()
        {
            var t = Found();
            var s = t.S;
            var auto = new Autopilot(t, Map());
            var seen = new HashSet<string>();
            for (var i = 0; i < 400 && !(seen.Contains(Steps.DopoCacciatori) && s.step == Steps.Mondo); i++)
            {
                auto.Advance(Clock.Now(s) + 0.2f, 60);
                seen.Add(s.step);
                City.Tick(s, Map());
            }
            Assert.That(s.hunt.phase, Is.Not.EqualTo(Hunt.Duel).And.Not.EqualTo(Hunt.Gate));
        }
    }
}
