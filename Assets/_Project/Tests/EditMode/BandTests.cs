using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Il gruppo del secondo warlock: vive da solo, si può guardare, può morire. E quello di Fosco, quando si guarda l'altro.</summary>
    public class BandTests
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

        /// <summary>Gormash è presa, e qualcuno ha appena firmato.</summary>
        private static (PhaseOneState s, PactedState p) Signed(int seed = 1, string who = Candidates.Isotta, int level = 1, int power = 30)
        {
            var s = PhaseOneState.New(seed);
            (s.power, s.day, s.Hour) = (power, 90, 23);
            s.threads.AddRange(new[] { Dagna.MillThread, Beast.PoacherThread, StolenCart.Name, ShrineLights.Name, MissingBoy.Name });
            var b = Spells.Branches[seed % Spells.Branches.Length];
            Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
            Spells.Specialize(s, b.Id, Spells.Common[0].Act, b.Others[0].Act);
            Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips[1 + seed % 4].Act, Spells.Common[0].Act, Spells.Common[4].Act, b.Others[0].Act);
            s.level = 5;
            Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
            Conquest.Plant(s);
            s.Remember(Conquest.Finished);
            s.nestDay = s.day;
            var city = City.Targets(Map())[0];
            var p = new PactedState { who = who, city = city.Id, cityName = city.Name, level = level, signedOn = s.day };
            s.pacted.Add(p);
            s.GoTo(Steps.Mondo);
            return (s, p);
        }

        /// <summary>Si va avanti fino a questa fase, un'ora alla volta, con la patrona che guarda o no.</summary>
        private static List<string> Until(PhaseOneState s, PactedState p, string phase, bool watched = true, float seconds = 1)
        {
            var told = new List<string>();
            for (var i = 0; i < 4000 && p.band.phase != phase; i++)
            {
                var stuck = Bands.Scene(p);
                told.AddRange(Bands.Advance(s, p, Map(), Math.Max(p.band.clock, Clock.Now(s)) + 1, seconds, watched));
                if (watched && stuck && Bands.Scene(p) && p.band.phase != phase) told.AddRange(Bands.Settle(s, p, Map(), Bands.Stage(s, p)));
                if (p.dead) break;
            }
            Assert.That(p.band.phase, Is.EqualTo(phase));
            return told;
        }

        private static void Play(PactedState p, PhaseOneState g, params int[] picks)
        {
            var n = 0;
            for (var l = Bands.Script(p, g); g.line < l.Count; l = Bands.Script(p, g))
            {
                var line = l[g.line];
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                if (line.Choices.Length > 0) Assert.That(g.Pick(line, picks[n++]), Is.True, line.Text);
                else g.line++;
            }
            Assert.That(n, Is.EqualTo(picks.Length));
        }

        /// <summary>Lo scontro finisce come diciamo noi.</summary>
        private static List<string> Rigged(PhaseOneState s, PactedState p, bool won, bool matesDown = false)
        {
            var g = Bands.Stage(s, p);
            (g.fight.over, g.fight.won) = (true, won);
            foreach (var f in g.fight.fighters.Where(f => f.mine && (!won || matesDown && f.id != p.who))) f.hp = 0;
            return Bands.Finish(s, p, Map(), g);
        }

        // ---------------------------------------------------------------- la vita di tutti i giorni

        [Test]
        public void TheMorningAfter_TheyFindTwoMatesAtTheGuild_AndTakeAJob([ValueSource(nameof(Everyone))] string who)
        {
            var (s, p) = Signed(3, who);
            Until(s, p, Bands.Out);
            Assert.That(p.band.mates.Select(m => m.id).Distinct().Count(), Is.EqualTo(Bands.Mates));
            Assert.That(p.band.mates.All(m => Guild.Find(m.id) != null && m.hp > 0), Is.True);
            Assert.That(p.band.clock % 24, Is.InRange(8.9f, 10.1f), "si parte la mattina");
            Assert.That(Bands.Walking(p), Is.True);
            Assert.That(Bands.Doing(p, Map()), Does.Contain(BandTales.Jobs[p.band.job].Title));
            var from = Bands.Position(p, Map());
            Bands.Advance(s, p, Map(), p.band.until - 0.01f, 0, true);
            var to = Bands.Position(p, Map());
            Assert.That(Math.Abs(from.x - to.x) + Math.Abs(from.y - to.y), Is.GreaterThan(1), "sulla mappa si muovono");
        }

        private static readonly string[] Everyone = Candidates.All.Select(c => c.Id).ToArray();

        [Test]
        public void AfterAFewJobs_TheyMoveToAnotherMainCity_WithTheSameMates()
        {
            var (s, p) = Signed(5, power: 60);
            var first = p.city;
            for (var i = 0; i < 3000 && p.band.phase != Bands.Travel; i++) Bands.Advance(s, p, Map(), Math.Max(p.band.clock, Clock.Now(s)) + 1 + i, 99);
            Assert.That(p.band.phase, Is.EqualTo(Bands.Travel));
            var mates = p.band.mates.Select(m => m.id).ToList();
            Until(s, p, Bands.Rest);
            Assert.That(p.city, Is.Not.EqualTo(first));
            Assert.That(WorldTrip.IsCity(Map().Get(p.city)), Is.True);
            Assert.That(p.band.mates.Select(m => m.id), Is.EqualTo(mates), "ci si lascia solo con un addio");
        }

        [Test]
        public void BackInTheMiddleOfTheNight_TheyGoStraightToSleep()
        {
            var (s, p) = Signed();
            Until(s, p, Bands.Fight);
            Rigged(s, p, true);
            foreach (var hour in new[] { 23.5f, 26 })
            {
                (p.band.phase, p.band.until) = (Bands.Home, (int)(p.band.clock / 24) * 24 + 24 + hour);
                var back = p.band.until;
                Until(s, p, Bands.Dream);
                Assert.That(p.band.clock, Is.EqualTo(back).Within(0.01f));
                Until(s, p, Bands.Out);
                Assert.That(p.band.clock % 24, Is.InRange(8.9f, 10.1f));
                Until(s, p, Bands.Fight);
                Rigged(s, p, true);
            }
        }

        // ---------------------------------------------------------------- guardare o no

        [Test]
        public void AMoment_WaitsAWhile_ThenGoesByItself()
        {
            var (s, p) = Signed();
            Until(s, p, Bands.Ask);
            var later = p.band.clock + 50;
            Assert.That(Bands.Left(p), Is.EqualTo(1).Within(0.1f));
            Bands.Advance(s, p, Map(), later, Bands.Patience / 2);
            Assert.That(p.band.phase, Is.EqualTo(Bands.Ask), "c'è ancora tempo per guardarli");
            Assert.That(Bands.Left(p), Is.InRange(0.3f, 0.6f));
            Bands.Advance(s, p, Map(), later, Bands.Patience);
            Assert.That(p.band.phase, Is.Not.EqualTo(Bands.Ask));
            Assert.That(p.band.order, Is.EqualTo(-1), "nessuno ha ordinato niente");
        }

        [Test]
        public void AMoment_NeverEndsAlone_WhileThePatronWatches()
        {
            var (s, p) = Signed();
            Until(s, p, Bands.Dream);
            Bands.Advance(s, p, Map(), p.band.clock + 100, 1000, true);
            Assert.That(p.band.phase, Is.EqualTo(Bands.Dream));
        }

        [Test]
        public void ADream_MovesTheirDevotion_AndTheRealGameKeepsIt([ValueSource(nameof(Everyone))] string who)
        {
            var c = Candidates.Find(who);
            foreach (var (pick, change) in new[] { ((int)c.Likes, 1), ((int)c.Hates, -1) })
            {
                var (s, p) = Signed(2, who);
                Until(s, p, Bands.Dream);
                var (power, devotion, line, step) = (s.power, p.devotion, s.line, s.step);
                var g = Bands.Stage(s, p);
                Play(p, g, pick);
                Assert.That(p.devotion, Is.EqualTo(devotion), "finché non finisce non è successo niente");
                Bands.Finish(s, p, Map(), g);
                Assert.That(p.devotion, Is.EqualTo(devotion + change));
                Assert.That(s.power, Is.EqualTo(power - (pick == (int)Rite.Manner.Fear ? 1 : 0)));
                Assert.That((s.line, s.step), Is.EqualTo((line, step)), "la partita di Fosco non se ne accorge");
                Assert.That(p.band.phase, Is.EqualTo(Bands.Sleep));
            }
        }

        [Test]
        public void ThePatron_CanOrderOrHelp_AndTheFightShowsIt()
        {
            foreach (var order in new[] { 0, 1, 2 })
            {
                var (s, p) = Signed(4);
                Until(s, p, Bands.Ask);
                var power = s.power;
                var g = Bands.Stage(s, p);
                // Riuscita di misura: si combatte lo stesso.
                foreach (var c in g.checks) c.target = c.Total;
                Play(p, g, order);
                Bands.Finish(s, p, Map(), g);
                Assert.That(p.band.phase, Is.EqualTo(Bands.Fight));
                Assert.That(s.power, Is.EqualTo(power - (order == 2 ? 0 : 1)));
                var f = Bands.Stage(s, p).fight.fighters;
                Assert.That(f.Where(x => !x.mine).All(x => x.hp < x.maxHp), Is.EqualTo(order == 0), "colti di sorpresa");
                Assert.That(f.Find(x => x.id == p.who).maxHp > Bands.MaxHp(p), Is.EqualTo(order == 1), "un filo in più");
            }
        }

        [Test]
        public void TheFight_IsPlayedOnASmallGame_WithTheirNamesAndSpells([ValueSource(nameof(Everyone))] string who, [Values(1, 3, 5)] int level)
        {
            var (s, p) = Signed(6, who, level);
            Until(s, p, Bands.Fight);
            var g = Bands.Stage(s, p);
            // Si salva e si riapre a metà.
            Assert.That(g.fighting, Is.True);
            var f = g.OpenFight();
            var lead = f.S.fighters.Find(x => x.id == who);
            Assert.That(lead.pacted && lead.mine && lead.name == Cast.Name(who), Is.True);
            Assert.That(lead.spells.Count, Is.EqualTo(level == 1 ? 0 : level == 3 ? 4 : 7));
            Assert.That(f.S.fighters.Select(x => x.id).Distinct().Count(), Is.EqualTo(f.S.fighters.Count));
            var arena = BandTales.Jobs[p.band.job].Arena;
            foreach (var x in f.S.fighters) Assert.That(arena.Room.Has(x.At) && !arena.Pit.Has(x.At), Is.True, x.name);
            Bands.Settle(s, p, Map(), g);
            Assert.That(p.band.phase, Is.EqualTo(Bands.Home).Or.EqualTo(Bands.Plea));
        }

        [Test]
        public void AncheLoro_GuadagnanoVendonoEComprano_DavveroComeGliAltri()
        {
            var (s, p) = Signed(3, level: 2);
            for (var i = 0; i < 8; i++)
            {
                Until(s, p, Bands.Fight);
                Rigged(s, p, true);
                Until(s, p, Bands.Dream);
            }
            var kits = Bands.Company(p).Select(who => Bands.KitOf(p, who)).ToList();
            Assert.That(kits.All(k => k.coins > 0), "a ognuno le sue monete");
            Assert.That(kits.Sum(k => k.potions), Is.GreaterThan(1), "le pozioni comprate");
            Assert.That(kits[0].worn.Count(i => i.Length > 0), Is.GreaterThan(BandTales.Voice(p.who).Wears.Length), "roba nuova addosso");
            Assert.That(kits.All(k => k.worn.Where(i => i.Length > 0).All(k.own.Contains)), "indossano solo cose loro");
            // Quello che hanno comprato arriva nello scontro.
            Until(s, p, Bands.Fight);
            var f = Bands.Stage(s, p).fight.fighters;
            foreach (var who in Bands.Company(p)) Assert.That(f.Find(x => x.id == who).potions, Is.EqualTo(Bands.KitOf(p, who).potions), who);
        }

        // ---------------------------------------------------------------- la morte e la supplica

        [Test]
        public void AWonJob_PaysPower_AndNowAndThenALevel_NeverAboveFosco()
        {
            var (s, p) = Signed(1, level: 4);
            for (var i = 0; i < Bands.WinsPerLevel * 3; i++)
            {
                Until(s, p, Bands.Fight);
                var power = s.power;
                Rigged(s, p, true);
                Until(s, p, Bands.Dream);
                Assert.That(s.power, Is.EqualTo(power + Bands.Pay));
            }
            Assert.That(p.level, Is.EqualTo(s.level));
        }

        [Test]
        public void AMateLeftDown_SometimesDies_AndTheGuildFindsAnother()
        {
            var dead = 0;
            for (var seed = 1; seed <= 40; seed++)
            {
                var (s, p) = Signed(seed);
                Until(s, p, Bands.Fight);
                Rigged(s, p, true, matesDown: true);
                dead += p.band.fallen.Count;
                Assert.That(p.band.mates.Count + p.band.fallen.Count, Is.EqualTo(Bands.Mates));
                Until(s, p, Bands.Sleep);
                Until(s, p, Bands.Out);
                Assert.That(p.band.mates.Count, Is.EqualTo(Bands.Mates));
                Assert.That(p.band.mates.Any(m => p.band.fallen.Contains(m.id)), Is.False, "i morti restano morti");
            }
            Assert.That(dead, Is.InRange(5, 32));
        }

        [Test]
        public void AnAnsweredPlea_SavesEveryone_WithAMarkAndADebt()
        {
            var (s, p) = Signed(2);
            var strong = Bands.Warlock(p);
            for (var i = 0; i < Bands.Marks.Length + 1; i++)
            {
                Until(s, p, Bands.Fight);
                Rigged(s, p, false);
                Assert.That(p.band.phase, Is.EqualTo(Bands.Plea));
                Assert.That(Bands.Calls(p) && Bands.WhyNot(s, p) == null, Is.True);
                var (power, devotion, wins) = (s.power, p.devotion, p.band.wins);
                Assert.That(Bands.Save(s, p), Does.Contain(Cast.Name(p.who)));
                Assert.That(s.power, Is.EqualTo(power - 1), "fino al livello 5 costa pochissimo");
                Assert.That(p.devotion, Is.EqualTo(Math.Max(-10, devotion - Bands.Debt)));
                Assert.That(p.band.marks.Count, Is.EqualTo(Math.Min(i + 1, Bands.Marks.Length)));
                Assert.That(p.band.mates.Count, Is.EqualTo(Bands.Mates), "si salvano tutti");
                Assert.That(Bands.Save(s, p), Is.Null, "una volta sola");
                Until(s, p, Bands.Dream);
                Assert.That((s.power, p.band.wins), Is.EqualTo((power - 1, wins)), "un lavoro fallito non rende");
            }
            var now = Bands.Warlock(p);
            Assert.That(now.toHit > strong.toHit && now.maxHp > strong.maxHp && now.speed > strong.speed && now.armor > strong.armor, Is.True);
        }

        [Test]
        public void AnUnansweredPlea_IsTheEnd_AndANewRiteIsPossible()
        {
            var (s, p) = Signed(2);
            s.rite.seats.Add(new Seat { who = Candidates.Corvino, city = p.city, cityName = p.cityName, met = true });
            s.follow = p.who;
            Until(s, p, Bands.Fight);
            Assert.That(Rite.WhyNot(s), Is.Not.Null, "finché è vivo il posto è suo");
            Rigged(s, p, false);
            // Le ore volano, ma un po' di tempo vero per rispondere c'è sempre.
            Bands.Advance(s, p, Map(), p.band.until + 100, 1);
            Assert.That(p.dead, Is.False);
            var told = Bands.Advance(s, p, Map(), p.band.until + 100, Bands.PleaPatience);
            Assert.That(p.dead, Is.True);
            Assert.That(told.Any(x => x.Contains(Cast.Name(p.who))), Is.True);
            Assert.That(s.follow, Is.Empty);
            Assert.That(Bands.Find(s, p.who), Is.Null);
            Assert.That(Bands.Advance(s, p, Map(), 99999, 99), Is.Empty);
            Assert.That(Rite.WhyNot(s), Is.Null);
        }

        [Test]
        public void WithoutPower_NobodyCanBeSaved()
        {
            var (s, p) = Signed();
            Until(s, p, Bands.Fight);
            Rigged(s, p, false);
            s.power = 0;
            Assert.That(Bands.WhyNot(s, p), Is.Not.Null);
            Assert.That(Bands.Save(s, p), Is.Null);
        }

        // ---------------------------------------------------------------- quello che le classi fanno fuori dallo scontro

        /// <summary>Uno scontro vinto in cui Baldo è rimasto a terra: quante volte su quaranta muore, e cosa si racconta.</summary>
        private static (int dead, int told, int coins) Fallen(string other, bool standing, int coins)
        {
            var (dead, told, left) = (0, 0, 0);
            for (var seed = 1; seed <= 40; seed++)
            {
                var (s, p) = Signed(seed, level: 5);
                Until(s, p, Bands.Fight);
                p.band.mates.Clear();
                p.band.mates.Add(new Mate { id = other, hp = 20 });
                p.band.mates.Add(new Mate { id = "baldo", hp = 20 });
                Bands.KitOf(p, other).coins = coins;
                var g = Bands.Stage(s, p);
                (g.fight.over, g.fight.won) = (true, true);
                g.fight.fighters.Find(f => f.id == "baldo").hp = 0;
                if (!standing) g.fight.fighters.Find(f => f.id == other).hp = 0;
                told += Bands.Finish(s, p, Map(), g).Count(t => t.Contains("una gemma e una preghiera"));
                if (p.band.fallen.Contains("baldo")) dead++;
                if (p.band.mates.Any(m => m.id == other)) left += Bands.KitOf(p, other).coins;
            }
            return (dead, told, left);
        }

        [Test]
        public void AClericWhoStands_LetsNobodyDie()
        {
            Assert.That(Fallen("zanna", true, 0).dead, Is.GreaterThan(0), "senza chierico qualcuno muore");
            Assert.That(Fallen("ardesia", true, 0).dead, Is.Zero);
            Assert.That(Fallen("ardesia", false, 0).dead, Is.GreaterThan(0), "a terra non può farci niente");
        }

        [Test]
        public void Teofilo_BringsThemBack_ForAGem()
        {
            var (dead, told, coins) = Fallen("teofilo", true, 25);
            Assert.That((dead, told > 0), Is.EqualTo((0, true)));
            Assert.That(coins, Is.LessThan(25 * 40), "la gemma si paga, ognuno per quello che ha");
            Assert.That(Fallen("teofilo", true, 0).dead, Is.GreaterThan(0), "senza gemma no");
        }

        [Test]
        public void TheRanger_SharesHisBerries()
        {
            var (s, p) = Signed(3, level: 2);
            Until(s, p, Bands.Fight);
            p.band.mates.Clear();
            p.band.mates.Add(new Mate { id = "silvano", hp = 8 });
            p.band.mates.Add(new Mate { id = "baldo", hp = 8 });
            var g = Bands.Stage(s, p);
            (g.fight.over, g.fight.won) = (true, true);
            var knows = g.fight.fighters.Find(f => f.id == "silvano").Knows(Act.Bacche);
            Bands.Finish(s, p, Map(), g);
            Assert.That(p.band.mates.Sum(m => m.hp), knows ? Is.GreaterThan(16) : Is.EqualTo(16));
        }

        // ---------------------------------------------------------------- la prova prima dello scontro

        /// <param name="margin">Di quanto riesce la prova.</param>
        [TestCase(8, 2, Bands.Home, false, 0)]
        [TestCase(7, 2, Bands.Fight, false, 1)]
        [TestCase(-4, 2, Bands.Fight, false, -1)]
        [TestCase(-5, 2, Bands.Home, true, 0)]
        [TestCase(-5, 0, Bands.Fight, false, 0)]
        public void TheCheck_DecidesHowTheJobGoes(int margin, int order, string phase, bool failed, int luck)
        {
            for (var job = 0; job < BandTales.Jobs.Length; job++)
            {
                var (s, p) = Signed(4);
                Until(s, p, Bands.Ask);
                p.band.job = job;
                var g = Bands.Stage(s, p);
                Assert.That((g.checks.Count, g.checks[1].roll >= g.checks[0].roll), Is.EqualTo((2, true)), "con l’aiuto della patrona non va mai peggio");
                foreach (var c in g.checks) c.target = c.Total - margin;
                var asked = Bands.Script(p, g).First(l => l.Choices.Length > 0);
                Assert.That(asked.Choices[2].Kind, Does.Contain("%"));
                foreach (var l in asked.Choices[2].Then) Assert.That(l.Text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—"));
                Play(p, g, order);
                var (power, jobs) = (s.power, p.band.jobs);
                Bands.Finish(s, p, Map(), g);
                Assert.That((p.band.phase, p.band.failed), Is.EqualTo((phase, failed)));
                if (phase == Bands.Fight) Assert.That(p.band.luck, Is.EqualTo(luck));
                else
                {
                    while (p.band.phase == Bands.Home) Bands.Advance(s, p, Map(), p.band.clock + 1, 1, true);
                    Assert.That((s.power, p.band.jobs), Is.EqualTo((power + (failed ? 0 : Bands.Pay), jobs + 1)));
                }
            }
        }

        // ---------------------------------------------------------------- i numeri

        [Test]
        public void TheirJobs_AreMostlyWon_AtEveryLevel([Values(1, 2, 3, 4, 5)] int level)
        {
            int won = 0, all = 0;
            foreach (var who in Everyone)
                for (var seed = 1; seed <= 90; seed++)
                {
                    var (s, p) = Signed(seed, who, level);
                    Until(s, p, Bands.Fight);
                    var g = Bands.Stage(s, p);
                    Bands.Settle(s, p, Map(), g);
                    all++;
                    if (g.fight.won) won++;
                    else TestContext.WriteLine($"{who} perde: {BandTales.Jobs[p.band.job].Title}");
                }
            TestContext.WriteLine($"livello {level}: {100f * won / all:0}%");
            Assert.That(100f * won / all, Is.InRange(82, 97));
        }

        // ---------------------------------------------------------------- Fosco da solo

        [Test]
        public void WhileThePatronWatchesTheOther_FoscoLivesByHimself()
        {
            for (var seed = 1; seed <= 6; seed++)
            {
                var (s, p) = Signed(seed);
                var t = new WorldTrip(s, Map());
                var auto = new Autopilot(t, Map());
                s.follow = p.who;
                var end = Clock.Now(s) + 24 * 40;
                var steps = new HashSet<string>();
                for (var now = Clock.Now(s); now < end && Autopilot.Knows(s.step); now += 0.5f)
                {
                    steps.Add(s.step);
                    City.Tick(s, Map());
                    Bands.Advance(s, p, Map(), now, 2, true);
                    if (Bands.Scene(p)) Bands.Settle(s, p, Map(), Bands.Stage(s, p));
                    if (p.band.phase == Bands.Plea) Bands.Save(s, p);
                    auto.Advance(now, 2);
                }
                Assert.That(Autopilot.Knows(s.step), Is.True, "si è fermato in " + s.step);
                Assert.That(Clock.Now(s), Is.GreaterThan(end - 30), "non resta indietro");
                Assert.That(steps.Count, Is.GreaterThan(5), string.Join(" ", steps));
                TestContext.WriteLine($"{seed}: Fosco {s.power} Potere, {s.world.trips} viaggi; {p.who} livello {p.level}, {p.band.wins} lavori, segni {p.band.marks.Count}, caduti {p.band.fallen.Count}");
            }
        }

        [Test]
        public void FoscosDream_WaitsForThePatron_ThenEndsByItself()
        {
            var (s, _) = Signed(1);
            var auto = new Autopilot(new WorldTrip(s, Map()), Map());
            for (var i = 0; i < 4000 && !auto.Calls; i++) auto.Advance(Clock.Now(s) + 0.5f, 0);
            Assert.That(auto.Calls, Is.True);
            var step = s.step;
            auto.Advance(Clock.Now(s) + 5, Bands.Patience / 2);
            Assert.That(s.step, Is.EqualTo(step));
            Assert.That(auto.Left, Is.InRange(0.3f, 0.7f));
            auto.Advance(Clock.Now(s) + 5, Bands.Patience);
            Assert.That(s.step, Is.Not.EqualTo(step));
        }
    }
}
