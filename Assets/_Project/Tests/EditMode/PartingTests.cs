using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>La supplica di Fosco, gli addii dei compagni, e la gilda.</summary>
    public class PartingTests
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

        [TearDown]
        public void EveryoneBackToTheirSeat() => PhaseOneState.New(1);

        private static string CityId => City.Targets(Map())[0].Id;

        /// <summary>Tutti e tre in una città con la gilda, a metà di un viaggio qualunque.</summary>
        private static WorldTrip InTheCity(int seed = 1, int level = 5, int day = 1000)
        {
            var s = PhaseOneState.New(seed);
            s.threads.AddRange(new[] { Dagna.MillThread, Beast.PoacherThread, StolenCart.Name, ShrineLights.Name, MissingBoy.Name });
            var b = Spells.Branches[seed % Spells.Branches.Length];
            Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
            Spells.Specialize(s, b.Id, Spells.Common[0].Act, b.Others[0].Act);
            Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips[1 + seed % 4].Act, Spells.Common[0].Act, Spells.Common[4].Act, b.Others[0].Act);
            s.level = 5;
            Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
            (s.level, s.power, s.day, s.Hour) = (level, 20, day, 12);
            s.world.at = CityId;
            s.world.visited.Add(CityId);
            s.world.ambushes = 1;
            // Un'idea che non vale: aprendo il mondo ne trovano di vere.
            s.world.ideas.Add(WorldTrip.Ruin);
            s.GoTo(Steps.Mondo);
            return new WorldTrip(s, Map());
        }

        /// <summary>In paese Nello si chiama in un altro modo: a Gormash conquistata si entra anche con lui nel gruppo.</summary>
        [Test]
        public void Gormash_IsEnteredWithNelloInTheParty()
        {
            var trip = InTheCity();
            var s = trip.S;
            s.Remember(Conquest.Planted);
            s.Remember(Conquest.Finished);
            s.nestDay = s.day;
            s.world.at = WorldTrip.Home;
            trip.Open();
            Routine.Arrive(s.life, WorldTrip.Home);
            Routine.Plan(s, s.life, Journal.Party(s), Clock.Now(s));
            Assert.That(s.WithNello && trip.InTown && s.life.town == WorldTrip.Home, Is.True);
            trip.Stroll();
            var town = new TownDay(s.town, s.dice);
            Assert.That(() => trip.Guide(town), Throws.Nothing);
            Assert.That(town.Where(Cast.Nello), Is.Not.Empty, "Nello in paese ha un altro nome");
            Assert.That(town.Rounds("nello"), Is.EqualTo(Routine.Heading(s.life, Cast.Nello, Clock.Now(s))));
        }

        /// <summary>Ha già detto cosa vuole, e insieme sono stati abbastanza.</summary>
        private static Companion Ready(PhaseOneState s, string seat)
        {
            var c = Partings.Seat(s, seat);
            (c.hints, c.since, c.hintDay) = (Partings.Hints, s.day - 600, s.day - 5);
            return c;
        }

        private static List<Line> Read(PhaseOneState s, Func<List<Line>> script, params int[] picks)
        {
            var said = new List<Line>();
            var n = 0;
            for (var l = script(); s.line < l.Count; l = script())
            {
                for (var i = 0; i < said.Count; i++) Assert.That(l[i].Text, Is.EqualTo(said[i].Text));
                var line = l[s.line];
                Assert.That(line.Text, Is.Not.Empty);
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                said.Add(line);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, picks[n++]), Is.True);
                else s.line++;
            }
            Assert.That(n, Is.EqualTo(picks.Length));
            return said;
        }

        private static string StayOn(WorldTrip t)
        {
            for (var i = 0; i < 5000; i++)
                if (t.Stay(0.05f) is { } next) return next;
            Assert.Fail("Non decidono mai");
            return null;
        }

        /// <summary>Fino alla sera dell'addio, e poi come dice il giocatore.</summary>
        private static List<Line> Supper(WorldTrip t, params int[] picks)
        {
            Assert.That(StayOn(t), Is.EqualTo(Steps.Addio));
            Assert.That(t.S.Hour, Is.InRange(19, 20));
            t.S.GoTo(Steps.Addio);
            var said = Read(t.S, () => Partings.Farewell(t.S, Map()), picks);
            t.S.GoTo(Partings.Close(t.S, Map()));
            return said;
        }

        private static void Hire(PhaseOneState s, int pick)
        {
            Assert.That(s.step, Is.EqualTo(Steps.Gilda));
            Read(s, () => Partings.AtTheGuild(s, Map()), pick);
            s.GoTo(Partings.Settle(s));
            Assert.That(s.step, Is.EqualTo(Steps.Mondo));
        }

        // ---------------------------------------------------------------- la supplica di Fosco

        private static PhaseOneState Fallen(int level, int power)
        {
            var s = InTheCity(level: level).S;
            s.power = power;
            s.step = Steps.Cammino;
            var f = s.OpenFight();
            foreach (var x in f.S.fighters.Where(x => x.mine)) x.hp = 0;
            (f.S.over, f.S.won) = (true, false);
            return s;
        }

        [Test]
        public void PayingThePlea_SavesTheWholeParty_WithAMarkAndADebt()
        {
            var s = Fallen(5, 3);
            var (day, life, deaths) = (s.day, s.MaxHp, s.deaths);
            Assert.That(Plea.Open(s), Is.True);
            Assert.That(Plea.Pay(s), Does.Contain("Fosco"));
            Assert.That(s.power, Is.EqualTo(2));
            Assert.That(s.devotion, Is.EqualTo(-2));
            Assert.That(s.marks, Has.Count.EqualTo(1));
            Assert.That(Plea.Pay(s), Is.Null, "si paga una volta sola");
            s.CloseFight();
            Assert.That(s.deaths, Is.EqualTo(deaths), "non si è disfatto");
            Assert.That(s.day, Is.LessThanOrEqualTo(day + 1));
            Assert.That(s.spared, Is.False);
            foreach (var who in Journal.Party(s)) Assert.That(Rest.Hp(s, who), Is.InRange(1, Rest.MaxHp(s, who) - 1), who);
            Assert.That(s.Fosco().toHit + s.Fosco().boltHit, Is.GreaterThan(InTheCity().S.Fosco().toHit + InTheCity().S.Fosco().boltHit), "il segno lo rende più forte");
            Assert.That(s.MaxHp, Is.EqualTo(life));
        }

        [Test]
        public void WithoutPower_OrWithoutAnAnswer_FoscoIsRemade()
        {
            var s = Fallen(8, 4);
            Assert.That(Plea.Cost(s), Is.EqualTo(5));
            Assert.That(Plea.WhyNot(s), Is.Not.Null);
            Assert.That(Plea.Pay(s), Is.Null);
            var deaths = s.deaths;
            s.CloseFight();
            Assert.That(s.deaths, Is.EqualTo(deaths + 1));
            Assert.That(s.marks, Is.Empty);
        }

        [Test]
        public void EveryMark_IsWorn_ThenThereIsNoMoreRoom()
        {
            var s = Fallen(5, 20);
            for (var i = 0; i < 6; i++)
            {
                (s.fighting, s.spared, s.step, s.fight.over, s.fight.won) = (true, false, Steps.Agguato, true, false);
                Assert.That(Plea.Pay(s), Is.Not.Null);
            }
            Assert.That(s.marks.Distinct().Count(), Is.EqualTo(4));
            Assert.That(s.marks, Has.Count.EqualTo(4));
        }

        // ---------------------------------------------------------------- gli addii

        [Test]
        public void NobodyLeaves_BeforeSayingWhatTheyWant_OrTooSoon()
        {
            var t = InTheCity();
            t.S.bond = -10;
            Assert.That(StayOn(t), Is.Not.EqualTo(Steps.Addio), "litigare non basta");
            t = InTheCity();
            Ready(t.S, Cast.Ottavia).since = t.S.day - Partings.AtLeast + 1;
            Partings.Seat(t.S, Cast.Nello).since = t.S.day;
            Assert.That(StayOn(t), Is.Not.EqualTo(Steps.Addio), "troppo presto");
        }

        [Test]
        public void LetGo_AsAFriend_LeavesAKeepsake_AndSomeoneNewTakesTheSeat([Values(Cast.Ottavia, Cast.Nello)] string seat)
        {
            var t = InTheCity();
            var s = t.S;
            Ready(s, seat);
            (s.bond, s.nello) = (4, 4);
            var old = Cast.Name(seat);
            s.KitOf(seat).coins = 77;
            var life = s.MaxHp;
            Supper(t, 0);
            Assert.That(s.MaxHp, Is.EqualTo(life + Partings.KeepsakeLife));
            Assert.That(s.gone.Single().who, Is.EqualTo(seat));
            Assert.That(s.offered, Has.Count.EqualTo(2));
            var second = s.offered[1];
            Hire(s, 1);
            Assert.That(Partings.Holder(s, seat), Is.EqualTo(second));
            Assert.That(Cast.Name(seat), Is.EqualTo(Guild.Find(second).Name));
            Assert.That(Cast.Said($"Lo dice {old}."), Is.EqualTo($"Lo dice {Cast.Name(seat)}."));
            var f = seat == Cast.Ottavia ? s.Ottavia() : s.Nello();
            Assert.That((f.id, f.kind, f.name), Is.EqualTo((seat, second, Cast.Name(seat))));
            Assert.That(f.hp, Is.EqualTo(f.maxHp).And.GreaterThan(20));
            Assert.That(s.KitOf(seat).coins, Is.Zero, "le monete se l’è portate via");
            Assert.That(seat == Cast.Ottavia ? s.bond : s.nello, Is.Zero, "si ricomincia da sconosciuti");
            Assert.That(Journal.Company(s).Last().Lines.Single(), Does.StartWith(old));
            // La vita continua: dormono, e il giorno dopo decidono.
            Assert.That(StayOn(t), Is.Not.EqualTo(Steps.Addio).And.Not.EqualTo(Steps.Gilda));
        }

        [Test]
        public void HeldBack_TheyStayOneSeason_AndLeaveBadly()
        {
            var t = InTheCity();
            var s = t.S;
            Ready(s, Cast.Ottavia);
            s.bond = 5;
            var power = s.power;
            Supper(t, 2);
            Assert.That(s.power, Is.EqualTo(power - Partings.HoldCost));
            Assert.That(s.step, Is.EqualTo(Steps.Mondo));
            Assert.That(s.gone, Is.Empty);
            s.day += 90;
            s.Hour = 12;
            s.world.slept = false;
            s.life.plannedOn = 0;
            Supper(t);
            Assert.That(s.gone.Single().how, Is.EqualTo(Partings.Sour));
            Assert.That(s.step, Is.EqualTo(Steps.Gilda));
        }

        [Test]
        public void OneMoreJob_ThenTheyGo()
        {
            var t = InTheCity();
            var s = t.S;
            Ready(s, Cast.Nello);
            Supper(t, 1);
            Assert.That(Partings.Seat(s, Cast.Nello).bye, Is.EqualTo(Partings.Last));
            s.quests.Add(new Quest { id = "prova", done = true });
            s.Hour = 12;
            Supper(t);
            Assert.That(s.step, Is.EqualTo(Steps.Gilda));
        }

        [Test]
        public void Accompanied_ThePartyGoesOnlyThere_AndSaysGoodbyeOnArrival()
        {
            var t = InTheCity();
            var s = t.S;
            Ready(s, Cast.Ottavia);
            Supper(t, 4);
            var to = Partings.Seat(s, Cast.Ottavia).toward;
            Assert.That(WorldTrip.IsCity(Map().Get(to)), Is.True);
            Assert.That(to, Is.Not.EqualTo(CityId));
            Assert.That(s.world.ideas, Is.EqualTo(new[] { to }));
            var auto = new Autopilot(t, Map());
            for (var i = 0; i < 1000 && s.gone.Count == 0; i++) auto.Advance(Clock.Now(s) + 0.5f, 99);
            Assert.That(s.gone.Single().city, Is.EqualTo(Map().Get(to).Name));
            // Strada facendo il legame può crescere: quel che conta è che non si lascino male.
            Assert.That(s.gone[0].how, Is.Not.EqualTo(Partings.Sour));
        }

        [Test]
        public void WithoutAWord_FriendsWalkTogether_AndEnemiesCutItShort()
        {
            foreach (var (bond, bye, gone) in new[] { (5, Partings.Road, 0), (0, Partings.Last, 0), (-5, "", 1) })
            {
                var t = InTheCity();
                Ready(t.S, Cast.Ottavia);
                t.S.bond = bond;
                Supper(t, 3);
                Assert.That(t.S.gone, Has.Count.EqualTo(gone));
                if (gone == 0) Assert.That(Partings.Seat(t.S, Cast.Ottavia).bye, Is.EqualTo(bye));
            }
        }

        [Test]
        public void EveryGuildMember_HasAGoal_AndAFarewell()
        {
            foreach (var who in Guild.All.Select(m => m.Id).Append(Cast.Ottavia).Append(Cast.Nello))
            {
                var g = Goals.Of(who);
                Assert.That(g.Hints, Has.Length.EqualTo(Partings.Hints), who);
                foreach (var x in new[] { g.Wish, g.News, g.Asks, g.Warm, g.Plain, g.Sour, g.Keepsake, g.After }) Assert.That(x, Is.Not.Empty, who);
                if (Guild.Find(who) != null) Assert.That(g.Hello.Length * g.Coins.Length, Is.GreaterThan(0), who);
            }
        }

        [Test]
        public void News_ArrivesMonthsLater()
        {
            var t = InTheCity();
            var s = t.S;
            Conquest.Plant(s);
            s.Remember(Conquest.Finished);
            s.gone.Add(new Gone { who = Cast.Nello, day = s.day - 59 });
            Assert.That(City.Tick(s, Map()).Any(x => x.Contains("Nello")), Is.False);
            s.day += 2;
            Assert.That(City.Tick(s, Map()).Count(x => x.Contains("Nello")), Is.EqualTo(1));
            Assert.That(City.Tick(s, Map()).Any(x => x.Contains("Nello")), Is.False, "una volta sola");
        }

        // ---------------------------------------------------------------- il cambio per un lavoro

        [Test]
        public void ALoan_LastsOneJob_AndEverythingComesBack()
        {
            var t = InTheCity(3);
            var s = t.S;
            s.bond = 4;
            s.KitOf(Cast.Ottavia).coins = 50;
            Quests.Refresh(s, Map());
            s.errand = s.quests.First(q => q.Open).id;
            var step = "";
            for (var i = 0; i < 200 && step != Steps.Gilda; i++) step = Partings.BeforeJob(s, Map(), Steps.VersoLavoro);
            Assert.That(step, Is.EqualTo(Steps.Gilda));
            s.GoTo(step);
            var guest = Partings.Offered(s)[0];
            var seat = Partings.Vacant(s);
            Read(s, () => Partings.AtTheGuild(s, Map()), 0);
            var walk = Partings.Settle(s);
            Assert.That(walk, Is.EqualTo(Errands.Of(s).Walk));
            Assert.That(Cast.Name(seat), Is.EqualTo(Guild.Find(guest).Name));
            Assert.That(s.KitOf(seat).coins, Is.Zero);
            Assert.That(Partings.BeforeJob(s, Map(), walk), Is.EqualTo(walk), "uno alla volta");
            s.GoTo(Steps.Mondo);
            t.Stay(0.05f);
            Assert.That(Cast.Replaced(seat), Is.False);
            Assert.That(s.bond, Is.EqualTo(4));
            Assert.That(s.KitOf(Cast.Ottavia).coins, Is.EqualTo(50));
        }

        // ---------------------------------------------------------------- gli altri gruppi, e tutto insieme

        [Test]
        public void YearsGoBy_InBothParties_PeopleLeaveAndArrive()
        {
            const int Days = 1080;
            int byes = 0, others = 0, loans = 0, both = 0, nello = 0;
            for (var seed = 1; seed <= 2; seed++)
            {
                var t = InTheCity(seed, 5, 1);
                var s = t.S;
                s.power = 60;
                Conquest.Plant(s);
                s.Remember(Conquest.Finished);
                var c = City.Targets(Map())[1];
                var p = new PactedState { who = Candidates.All[seed % Candidates.All.Length].Id, city = c.Id, cityName = c.Name, level = 3, signedOn = s.day };
                s.pacted.Add(p);
                var auto = new Autopilot(t, Map());
                var end = Clock.Now(s) + 24 * Days;
                for (var now = Clock.Now(s); now < end && Autopilot.Knows(s.step); now += 0.5f)
                {
                    City.Tick(s, Map());
                    Bands.Advance(s, p, Map(), now, 20);
                    if (p.band.phase == Bands.Plea) (s.power, _) = (s.power + 5, Bands.Save(s, p));
                    auto.Advance(now, 20);
                    s.power = Math.Max(s.power, 5);
                    if (s.company.Any(x => x.guest.Length > 0)) loans++;
                    var everyone = s.company.Select(x => Partings.Holder(s, x.seat)).Concat(p.band.mates.Select(m => m.id)).ToList();
                    if (everyone.Distinct().Count() != everyone.Count) both++;
                    Assert.That(p.band.mates.Count, Is.LessThanOrEqualTo(Bands.Mates));
                }
                Assert.That(Autopilot.Knows(s.step), Is.True, "si è fermato in " + s.step);
                byes += s.notes.Count(n => n.Contains("se n’è andat"));
                nello += s.notes.Count(n => n.StartsWith("Nello se n’è andat"));
                others += s.notes.Count(n => n.Contains("ha salutato"));
                TestContext.WriteLine($"giorni {string.Join(" ", s.gone.Select(g => $"{g.with}{g.who}{g.day}:{g.how}"))} lavori {string.Join(" ", p.band.mates.Select(m => $"{m.id} {m.jobs} dal {m.since}"))}");
                TestContext.WriteLine(string.Join("\n", s.notes.Where(n => n.Contains("se n’è") || n.Contains("salutato") || n.Contains("gilda") || n.Contains("saputo") || n.Contains("posto di"))));
            }
            // Tre anni, due partite: circa un addio all'anno per gruppo, mai uno al mese.
            Assert.That(byes, Is.InRange(3, 8));
            Assert.That(others, Is.InRange(3, 8));
            Assert.That(loans, Is.GreaterThan(0));
            Assert.That(nello, Is.GreaterThan(0), "partono da tutti e due i posti");
            Assert.That(both, Is.Zero, "nessuno sta in due gruppi");
        }

        [Test]
        public void InAnotherParty_ThePatronSpeaks_AndChoosesWhoComesNext()
        {
            var t = InTheCity();
            var s = t.S;
            var p = new PactedState { who = Candidates.Isotta, city = CityId, cityName = Map().Get(CityId).Name, level = 5, signedOn = s.day };
            s.pacted.Add(p);
            Bands.Advance(s, p, Map(), Clock.Now(s) + 0.01f, 0, true);
            var m = p.band.mates[0];
            (m.hints, m.since, m.jobs) = (Partings.Hints, m.since - 600, 60);
            var life = Bands.MaxHp(p);
            Bands.Advance(s, p, Map(), Clock.Now(s) + 48, 0, true);
            Assert.That(p.band.phase, Is.EqualTo(Bands.Bye));
            var g = Bands.Stage(s, p);
            Read(g, () => Bands.Script(p, g), 0);
            Bands.Finish(s, p, Map(), g);
            Assert.That(p.band.mates.Any(x => x.id == m.id), Is.False);
            Assert.That(Bands.MaxHp(p), Is.EqualTo(life + Partings.KeepsakeLife));
            Bands.Advance(s, p, Map(), Clock.Now(s) + 48, 0, true);
            Assert.That(p.band.phase, Is.EqualTo(Bands.Pick));
            var wanted = p.band.offered[1];
            g = Bands.Stage(s, p);
            Read(g, () => Bands.Script(p, g), 1);
            Bands.Finish(s, p, Map(), g);
            Assert.That(p.band.mates.Last().id, Is.EqualTo(wanted));
        }
    }
}
