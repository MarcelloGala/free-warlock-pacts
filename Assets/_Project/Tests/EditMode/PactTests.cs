using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I ragni ricognitori, il rito, la lettera e il sogno del secondo patto, sulla mappa vera.</summary>
    public class PactTests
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
        private static WorldTrip After(int seed = 1, int power = 30)
        {
            var s = PhaseOneState.New(seed);
            s.power = power;
            s.day = 70;
            s.Give(Items.Potion);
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
            s.GoTo(Steps.Mondo);
            return new WorldTrip(s, Map());
        }

        /// <summary>Hanno già incontrato questo candidato, in una città vicina.</summary>
        private static Seat Know(PhaseOneState s, string who, int city = 0, bool asked = false)
        {
            var r = City.Targets(Map())[city];
            var seat = new Seat { who = who, city = r.Id, cityName = r.Name, met = true, asked = asked, day = s.day };
            s.rite.seats.Add(seat);
            return seat;
        }

        private static List<string> Pass(PhaseOneState s, float hours)
        {
            var told = new List<string>();
            for (var h = 0f; h < hours; h += 0.5f)
            {
                Clock.Pass(s, 0.5f);
                told.AddRange(City.Tick(s, Map()));
            }
            return told;
        }

        private static void Read(PhaseOneState s, Func<IReadOnlyList<Line>> script, params int[] picks)
        {
            var said = new List<string>();
            var n = 0;
            for (var l = script(); s.line < l.Count; l = script())
            {
                Assert.That(l.Take(said.Count).Select(x => x.Text), Is.EqualTo(said), "quello già detto non cambia");
                var line = l[s.line];
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                said.Add(line.Text);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, n < picks.Length ? picks[n++] : 0), Is.True, line.Text);
                else s.line++;
            }
            Assert.That(said, Is.Not.Empty);
        }

        /// <summary>Dal rito al sogno, con queste due risposte. Rende se ha firmato.</summary>
        private static bool Write(PhaseOneState s, string who, int manner, int answer)
        {
            Assert.That(Rite.Begin(s), Is.True, Rite.WhyNot(s));
            Pass(s, 24.5f);
            Assert.That(Rite.Choose(s, Map(), who), Is.True);
            for (var i = 0; i < 1000 && s.step != Steps.Lettera; i++)
            {
                Pass(s, 0.5f);
                if (Rite.Calls(s, Map()) is { } next) s.GoTo(next);
            }
            Assert.That(s.step, Is.EqualTo(Steps.Lettera));
            Read(s, () => Rite.Evening(s));
            s.GoTo(Steps.SognoPatto);
            Read(s, () => Rite.Dream(s), manner, answer);
            var signed = Rite.Signs(s);
            Assert.That(Rite.Epilogue(s), Does.Contain(Cast.Name(who)));
            s.GoTo(Rite.Close(s));
            return signed;
        }

        // ---------------------------------------------------------------- i ragni

        [Test]
        public void AnEgg_CostsPower_HatchesInADay_AndTheNestHasRoomForTwo()
        {
            var s = After(1, 5).S;
            Assert.That(Scouts.Lay(s, s.villages[0].id), Is.False, "lì non c'è un nido");
            Assert.That(Scouts.Lay(s, WorldTrip.Home) && Scouts.Lay(s, WorldTrip.Home), Is.True);
            Assert.That(s.power, Is.EqualTo(5 - 2 * Scouts.Cost));
            s.power = 50;
            Assert.That(Scouts.Lay(s, WorldTrip.Home), Is.False, "il nido è pieno");
            s.villages[0].taken = true;
            Assert.That(Scouts.Lay(s, s.villages[0].id), Is.True, "ogni paesino preso ha il suo");
            var x = s.brood.scouts[0];
            Assert.That(Scouts.Send(s, Map(), x.name, Scouts.Targets(s, Map())[0].Id), Is.False, "è ancora un uovo");
            Assert.That(Pass(s, 25).Count(n => n.Contains("schiuso")), Is.EqualTo(3));
            Assert.That(s.brood.scouts.All(o => o.phase == Scouts.Ready), Is.True);
            Assert.That(s.brood.scouts.Select(o => o.name), Is.Unique);
        }

        [Test]
        public void AScout_ComesBackWithAStory_OrIsCrushed()
        {
            int crushed = 0, met = 0, jobs = 0;
            for (var seed = 1; seed <= 60; seed++)
            {
                var s = After(seed).S;
                Scouts.Lay(s, WorldTrip.Home);
                Pass(s, 25);
                var x = s.brood.scouts[0];
                var to = Scouts.Targets(s, Map())[seed % City.Reachable].Id;
                Assert.That(Scouts.Send(s, Map(), x.name, to), Is.True);
                var told = Pass(s, 24 * 14);
                if (s.brood.scouts.Count == 0)
                {
                    crushed++;
                    Assert.That(told.Any(n => n.Contains("schiacciato")), Is.True);
                    continue;
                }
                Assert.That((x.phase, x.route.Count), Is.EqualTo((Scouts.Ready, 0)));
                Assert.That(x.story, Is.Not.Empty);
                Assert.That(told.Any(n => n.Contains(x.story)), Is.True);
                // La prima volta in una città c'è sempre qualcuno di cui si parla.
                Assert.That(s.rite.seats.Single().heard, Is.True);
                Assert.That(s.brood.tips, Does.Contain(to));
                Assert.That(new WorldTrip(s, Map()).Known(), Does.Contain(to));
                met++;
                Assert.That(Scouts.Send(s, Map(), x.name, to), Is.True);
                Pass(s, 24 * 14);
                if (to != Scouts.Altamura && s.quests.Any(q => q.whispered && q.town == to && q.Open)) jobs++;
                if (to == Scouts.Altamura && s.brood.scouts.Count > 0) Assert.That(s.Has(Scouts.KingFact(0)), Is.True);
            }
            Assert.That(crushed, Is.InRange(3, 20));
            Assert.That(met, Is.GreaterThan(30));
            Assert.That(jobs, Is.GreaterThan(15));
        }

        [Test]
        public void InAVillage_AScoutBringsOneThread_AndOnlyOne()
        {
            for (var seed = 1; seed <= 12; seed++)
            {
                var s = After(seed).S;
                var v = s.villages[seed % 3];
                for (var i = 0; i < 4; i++)
                {
                    if (s.brood.scouts.Count == 0)
                    {
                        s.power = 10;
                        Scouts.Lay(s, WorldTrip.Home);
                        Pass(s, 25);
                    }
                    Scouts.Send(s, Map(), s.brood.scouts[0].name, v.id);
                    Pass(s, 24 * 5);
                }
                Assert.That(v.threads.Count, Is.EqualTo(v.spied ? 1 : 0));
            }
        }

        [Test]
        public void ACityWithAStory_IsAmongTheGoals()
        {
            var t = After();
            var city = City.Targets(Map()).Select(r => r.Id).First(id => !t.W.ideas.Contains(id));
            t.S.brood.tips.Add(city);
            t.W.ideas[0] = t.W.at;
            t.Open();
            Assert.That(t.W.ideas, Does.Contain(city));
            Assert.That(t.W.ideas, Is.Unique);
        }

        // ---------------------------------------------------------------- l'incontro

        [Test]
        public void InACity_OneSheetHangsFromAThread_AndLeadsToSomeone()
        {
            for (var seed = 1; seed <= 8; seed++)
            {
                var t = After(seed);
                var s = t.S;
                t.W.at = City.Targets(Map())[seed % City.Reachable].Id;
                Quests.Look(s, Map());
                var silk = Quests.Here(s).Single(q => q.meets.Length > 0);
                s.errand = silk.id;
                s.GoTo(Steps.Bivio);
                var story = Story.Of(silk);
                var line = story.Decide(s).Last();
                Assert.That(Timing.Offered(s, line), Is.Not.Empty, "nei lavori con un filo la patrona può parlare");
                Read(s, () => story.Decide(s));
                story.Finish(s);
                Assert.That(Quests.EndOfDay(s), Is.EqualTo(Steps.Incontro));
                s.GoTo(Steps.Incontro);
                Read(s, () => Candidates.Meet(s), seed % 2);
                Candidates.Met(s);
                Assert.That(Quests.EndOfDay(s), Is.Not.EqualTo(Steps.Incontro));
                var seat = Rite.Met(s).Single();
                Assert.That((seat.who, seat.asked), Is.EqualTo((silk.meets, seed % 2 == 0)));
                s.boardDay = 0;
                Quests.Refresh(s, Map());
                Assert.That(Quests.Here(s).All(q => q.meets.Length == 0), Is.True, "si incontra una volta sola");
            }
        }

        [Test]
        public void IfNobodySpeaks_TheMeetingGoesOnByItself()
        {
            var s = After().S;
            Know(s, Candidates.Grumo).met = false;
            s.rite.passing = Candidates.Grumo;
            s.GoTo(Steps.Incontro);
            var line = Candidates.Meet(s).Last();
            Assert.That(line.Choices[Timing.Silence(line, s.dice)].Fact, Is.Null);
        }

        // ---------------------------------------------------------------- il rito e la lettera

        [Test]
        public void TheRite_TakesADay_AndStopsTheWorks()
        {
            var s = After(1, 60).S;
            Assert.That(Rite.Begin(s), Is.False, "non conoscono nessuno");
            Know(s, Candidates.Isotta);
            City.Order(s, City.Stable);
            Pass(s, 24);
            var done = City.Progress(s);
            var power = s.power;
            Assert.That(Rite.Begin(s), Is.True);
            Assert.That(s.power, Is.EqualTo(power - Rite.Cost));
            Assert.That(Rite.Begin(s), Is.False);
            Pass(s, 23);
            Assert.That(City.Progress(s), Is.EqualTo(done).Within(0.02f), "le opere aspettano");
            Assert.That(s.rite.phase, Is.EqualTo(Rite.Running));
            Assert.That(Pass(s, 1.5f).Any(n => n.Contains("Il rito è finito")), Is.True);
            Assert.That(s.rite.phase, Is.EqualTo(Rite.Choosing));
            Pass(s, 48);
            Assert.That(s.rite.phase, Is.EqualTo(Rite.Choosing), "aspetta il giocatore");
            Assert.That(City.Progress(s), Is.GreaterThan(done + 0.4f), "le opere sono ripartite");
            Assert.That(Rite.Choose(s, Map(), Candidates.Pepita), Is.False, "non l'hanno mai incontrata");
        }

        [Test]
        public void AlsoWhenTimeJumps_TheWorksLoseExactlyOneDay()
        {
            var s = After(1, 60).S;
            Know(s, Candidates.Isotta);
            City.Order(s, City.Stable);
            Rite.Begin(s);
            Clock.Pass(s, City.Find(City.Stable).Days * 24 + 23);
            City.Tick(s, Map());
            Assert.That(City.Has(s, City.Stable), Is.False);
            Pass(s, 1.5f);
            Assert.That(City.Has(s, City.Stable), Is.True);
        }

        [Test]
        public void TheLetter_IsReadTheNightItArrives()
        {
            for (var hour = 0; hour < 24; hour += 3)
            {
                var s = After(1, 60).S;
                Know(s, Candidates.Corvino, hour % 4);
                Rite.Begin(s);
                Pass(s, 24.5f + hour);
                Rite.Choose(s, Map(), Candidates.Corvino);
                Assert.That(Rite.Travelling(s), Is.True);
                var arrives = Clock.Now(s) + Map().PathLength(s.rite.route) / WorldTrip.UnitsPerHour;
                var reads = Rite.ReadAt(s, Map());
                Assert.That(reads - arrives, Is.InRange(-0.01f, 22), "la notte stessa");
                Assert.That(reads % 24 >= 21.9f || reads % 24 <= 4, Is.True);
                Assert.That(Rite.Calls(s, Map()), Is.Null);
                while (Clock.Now(s) < reads) Pass(s, 0.5f);
                Assert.That(Rite.Calls(s, Map()), Is.EqualTo(Steps.Lettera));
                Assert.That(s.rite.back, Is.EqualTo(Steps.Mondo));
            }
        }

        [Test]
        public void IfTheyGoToSleep_TheLetterComesFirst()
        {
            var s = After(1, 60).S;
            Know(s, Candidates.Corvino);
            Rite.Begin(s);
            Pass(s, 24.5f);
            Rite.Choose(s, Map(), Candidates.Corvino);
            while (Clock.Now(s) < Rite.ReadAt(s, Map()) - 2) Pass(s, 0.5f);
            Assert.That(Rite.Calls(s, Map()), Is.Null);
            s.GoTo(Steps.RiposoLungo);
            Assert.That(Rite.Calls(s, Map()), Is.EqualTo(Steps.Lettera));
            Assert.That(s.rite.back, Is.EqualTo(Steps.RiposoLungo));
        }

        [Test]
        public void IfTheyWereBusyAllNight_TheLetterWaitsForTheNextOne()
        {
            var s = After(1, 60).S;
            Know(s, Candidates.Corvino);
            Rite.Begin(s);
            Pass(s, 24.5f);
            Rite.Choose(s, Map(), Candidates.Corvino);
            s.GoTo(Steps.Lavoro);
            while (Clock.Now(s) < Rite.ReadAt(s, Map())) Pass(s, 0.5f);
            Assert.That(Rite.Calls(s, Map()), Is.Null, "un lavoro non si interrompe");
            Assert.That(Rite.ReadLate(s, Map()), Is.False);
            while (s.Hour < 12 || s.Hour > 13) Pass(s, 0.5f);
            s.GoTo(Steps.DalLavoro);
            Assert.That(Rite.Calls(s, Map()), Is.Null, "a mezzogiorno non dorme nessuno");
            while (Rite.Calls(s, Map()) == null) Pass(s, 0.5f);
            Assert.That(s.Hour, Is.InRange(21.9f, 23));
            Assert.That(s.rite.back, Is.EqualTo(Steps.DalLavoro));
            Assert.That(Rite.ReadLate(s, Map()), Is.True);
        }

        // ---------------------------------------------------------------- il sogno

        [Test]
        public void EveryCandidate_CanBeWon_AndCanRefuse_AndThePowerComesBack()
        {
            foreach (var c in Candidates.All)
            {
                var s = After(3, 100).S;
                Know(s, c.Id);
                var (power, devotion) = (s.power, s.devotion);
                Assert.That(Write(s, c.Id, (int)c.Hates, 1), Is.False, c.Id);
                // Nel frattempo i nidi hanno reso.
                Assert.That(s.power, Is.GreaterThanOrEqualTo(power), "torna tutto");
                Assert.That(s.pacted, Is.Empty);
                Assert.That(s.rite.seats[0].refused, Is.EqualTo(1));
                Assert.That(Rite.Met(s).Count, Is.EqualTo(1), "si può riscrivergli");
                Assert.That(Write(s, c.Id, (int)c.Likes, 0), Is.True, c.Id);
                Assert.That(s.devotion, Is.EqualTo(devotion), "Fosco non c'entra");
                var p = s.pacted.Single();
                Assert.That((p.who, p.level, p.city), Is.EqualTo((c.Id, s.level - 1, s.rite.seats[0].city)));
                Assert.That(p.devotion, Is.GreaterThan(0));
                Assert.That(Rite.Begin(s), Is.False, "per ora due bastano");
                Assert.That(Journal.Pacts(s).Any(e => e.Who == c.Id), Is.True);
            }
        }

        [Test]
        public void TheRefund_CountsWhatWasSpentInTheDream()
        {
            var s = After(3, 100).S;
            var seat = Know(s, Candidates.Grumo);
            seat.refused = 3;
            Assert.That(Rite.Begin(s), Is.True);
            Pass(s, 24.5f);
            Rite.Choose(s, Map(), Candidates.Grumo);
            while (Rite.Calls(s, Map()) == null) Pass(s, 0.5f);
            s.GoTo(Steps.SognoPatto);
            var before = s.power;
            Read(s, () => Rite.Dream(s), 0, 0);
            Assert.That(s.power, Is.EqualTo(before - Candidates.Find(Candidates.Grumo).Price));
            Assert.That(Rite.Signs(s), Is.False);
            Rite.Close(s);
            Assert.That(s.power, Is.EqualTo(before + Rite.Cost));
        }

        [Test]
        public void ALie_WorksAlmostAlways_AndIsFoundOutLater()
        {
            var s = After(5, 100).S;
            Know(s, Candidates.Pepita);
            Assert.That(Write(s, Candidates.Pepita, 1, 2), Is.True);
            var p = s.pacted.Single();
            var trusted = p.devotion;
            Assert.That(Pass(s, 24 * 9).Any(n => n.Contains("mentito")), Is.False);
            Assert.That(Pass(s, 24 * 13).Count(n => n.Contains("mentito")), Is.EqualTo(1));
            Assert.That(p.devotion, Is.EqualTo(trusted - Rite.Betrayed));
        }

        // ---------------------------------------------------------------- la partita intera

        /// <summary>Tutto quello che il gruppo fa da solo nel mondo, senza nessuno che guardi: una tappa alla volta.</summary>
        private static void Live(WorldTrip t)
        {
            var s = t.S;
            City.Tick(s, Map());
            if (Rite.Calls(s, Map()) is { } letter)
            {
                s.GoTo(letter);
                return;
            }
            void Fought()
            {
                var f = s.OpenFight();
                if (f.Current == null) f.NextTurn();
                for (var i = 0; i < 500 && !f.S.over; i++)
                {
                    f.AutoTurn();
                    f.NextTurn();
                }
                f.S.over = true;
                s.CloseFight();
            }
            var job = Errands.Of(s);
            switch (s.step)
            {
                case Steps.Mondo: if (t.Stay(0.5f) is { } then) s.GoTo(then); break;
                case Steps.Cammino: case Steps.VersoLavoro: case Steps.DalLavoro: if (t.Walk(1) is { } next) s.GoTo(next); break;
                case Steps.VotoMondo: Read(s, t.Morning); s.GoTo(t.Depart()); break;
                case Steps.SognoMondo: Read(s, t.Night); s.GoTo(t.EndNight()); break;
                case Steps.Agguato: case Steps.ScontroPaesino: Fought(); break;
                case Steps.Gufo: t.W.ambushAt = -1; s.GoTo(Steps.Cammino); break;
                case Steps.Riposo: s.GoTo(t.Rested()); break;
                case Steps.RiposoLungo: s.GoTo(Rest.FallAsleep(s)); break;
                case Steps.SognoRiposo: Read(s, () => Rest.Dream(s)); Rest.WakeUp(s); s.GoTo(s.afterRest); break;
                case Steps.SognoFogli: Errands.Clear(s); Quests.Refresh(s, Map()); Read(s, () => Errands.Night(s)); Rest.WakeUp(s); s.sheetsDreamt = true; s.GoTo(Steps.Bacheca); break;
                case Steps.Bacheca:
                    Quests.Look(s, Map());
                    Read(s, () => Errands.Board(s));
                    s.sheetsDreamt = false;
                    if (s.errand != Errands.Leave) s.GoTo(Errands.Of(s).Walk);
                    else
                    {
                        t.Enough();
                        s.GoTo(Steps.Mondo);
                    }
                    break;
                case Steps.Lavoro: Read(s, () => job.Approach(s)); s.GoTo(Steps.Bivio); break;
                case Steps.Bivio: Read(s, () => job.Decide(s)); s.GoTo(job.Peaceful(s) ? Steps.DopoLavoro : Steps.AttesaLavoro); break;
                case Steps.AttesaLavoro: Fought(); break;
                case Steps.DopoLavoro: Read(s, () => job.After(s)); s.GoTo(Steps.DalLavoro); break;
                case Steps.RitornoLavoro: Read(s, () => job.Home(s)); job.Finish(s); s.GoTo(Quests.EndOfDay(s)); break;
                case Steps.Incontro: Read(s, () => Candidates.Meet(s)); Candidates.Met(s); s.GoTo(Quests.EndOfDay(s)); break;
                case Steps.Lettera: Read(s, () => Rite.Evening(s)); s.GoTo(Steps.SognoPatto); break;
                case Steps.SognoPatto:
                    var c = Candidates.Find(s.rite.chosen);
                    Read(s, () => Rite.Dream(s), s.power > 0 ? (int)c.Likes : 0, s.power > c.Price ? 0 : 1);
                    s.GoTo(Rite.Close(s));
                    break;
                case Steps.Addio: Read(s, () => Partings.Farewell(s, Map())); s.GoTo(Partings.Close(s, Map())); break;
                case Steps.Gilda: Read(s, () => Partings.AtTheGuild(s, Map())); s.GoTo(Partings.Settle(s)); break;
                case Steps.Paesino: Read(s, () => VillageTales.Arrival(s)); VillageTales.Seen(s); s.GoTo(Steps.Mondo); break;
                case Steps.Vigilia: Read(s, () => VillageTales.Council(s)); s.GoTo(Steps.Assalto); break;
                case Steps.Assalto: Read(s, () => VillageTales.Assault(s)); Fought(); break;
                case Steps.CullaPaesino: Read(s, () => VillageTales.Cradle(s)); Clock.Sleep(s); Villages.Take(s); s.GoTo(Steps.Mondo); break;
                case Steps.RitirataPaesino: Read(s, () => VillageTales.Retreat(s)); Clock.Sleep(s); s.GoTo(Steps.Mondo); break;
                default: Assert.Fail("Tappa inattesa: " + s.step); break;
            }
        }

        [Test]
        public void AWholeGame_GetsToTheSecondPact()
        {
            var signed = new List<int>();
            for (var seed = 1; seed <= 6; seed++)
            {
                var t = After(seed, 6);
                var s = t.S;
                var log = new List<string>();
                int first = 0, rite = 0, mark = 80;
                for (var i = 0; i < 200000 && s.day < 160; i++)
                {
                    Live(t);
                    if (first == 0 && Rite.Met(s).Count > 0) first = s.day;
                    // Come giocherebbe qualcuno che spende: ordini, opere, uova, il rito.
                    foreach (var v in s.villages) Villages.Order(s, v.id);
                    if (s.step == Steps.Mondo || s.step == Steps.Cammino)
                    {
                        if (s.pacted.Count == 0 && Rite.Begin(s)) rite = s.day;
                        if (s.rite.phase == Rite.Choosing) Rite.Choose(s, Map(), Rite.Met(s)[0].who);
                        if (s.power > 12)
                        {
                            foreach (var w in City.Works) City.Order(s, w.Id);
                            foreach (var nest in Scouts.Nests(s)) Scouts.Lay(s, nest);
                        }
                        foreach (var x in s.brood.scouts.Where(x => x.phase == Scouts.Ready).ToList())
                        {
                            var goals = Scouts.Targets(s, Map());
                            Scouts.Send(s, Map(), x.name, goals[s.dice.Range(0, goals.Count)].Id);
                        }
                    }
                    if (s.day >= mark)
                    {
                        log.Add($"g{mark}: {s.power}");
                        mark += 10;
                    }
                }
                TestContext.WriteLine($"{seed}: primo incontro g{first}, rito g{rite}, firma g{s.pacted.Select(p => p.signedOn).DefaultIfEmpty(0).First()}, paesini {s.villages.Count(v => v.taken)}, opere {s.city.built.Count}, uova {s.brood.laid}, vivi {s.brood.scouts.Count}. Potere {string.Join(", ", log)}");
                if (s.pacted.Count > 0) signed.Add(s.pacted[0].signedOn);
            }
            Assert.That(signed.Count, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void AnOldSave_StartsWithoutAnyOfThis()
        {
            var s = After().S;
            Assert.That((s.rite.phase, s.rite.passing, s.pacted.Count, s.brood.scouts.Count), Is.EqualTo(("", "", 0, 0)));
            Assert.That(Clock.Dreams(Steps.SognoPatto), Is.True);
            Assert.That(Clock.Dreams(Steps.Lettera), Is.False, "chi legge è ancora sveglio");
        }
    }
}
