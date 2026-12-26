using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Il mondo aperto dopo la fine del racconto: mete, sogno, voto, strada e agguati, sulla mappa vera.</summary>
    public class WorldTripTests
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

        private static WorldTrip New(int seed = 1)
        {
            var s = PhaseOneState.New(seed);
            s.level = 2;
            s.power = 5;
            s.GoTo(Steps.Mondo);
            return new WorldTrip(s, Map());
        }

        /// <summary>Legge un discorso come fa la scena: a ogni battuta il copione si rifà, e quello già letto non deve cambiare.</summary>
        private static List<Line> Read(PhaseOneState s, Func<List<Line>> script, params int[] picks)
        {
            var said = new List<Line>();
            var n = 0;
            for (var l = script(); s.line < l.Count; l = script())
            {
                for (var i = 0; i < said.Count; i++) Assert.That(l[i].Text, Is.EqualTo(said[i].Text));
                var line = l[s.line];
                Assert.That(line.Text, Is.Not.Empty);
                said.Add(line);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, n < picks.Length ? picks[n++] : 0), Is.True);
                else s.line++;
            }
            Assert.That(n, Is.EqualTo(picks.Length));
            return said;
        }

        private static void Dream(WorldTrip t, params int[] picks)
        {
            t.S.GoTo(Steps.SognoMondo);
            Read(t.S, t.Night, picks);
            t.EndNight();
            Ballot(t);
        }

        /// <summary>Si vota subito, senza aspettare che passi la giornata in città.</summary>
        private static void Ballot(WorldTrip t)
        {
            // Se restano a Gormash si prova a parte: qui si parte sempre.
            t.W.stay = false;
            t.S.GoTo(Steps.VotoMondo);
        }

        /// <summary>Passano le ore in un luogo finché non decidono di fare qualcosa.</summary>
        private static string StayOn(WorldTrip t)
        {
            for (var i = 0; i < 5000; i++)
                if (t.Stay(0.05f) is { } next) return next;
            Assert.Fail("Non ripartono mai");
            return null;
        }

        private static string WalkOn(WorldTrip t)
        {
            for (var i = 0; i < 100000; i++)
            {
                var next = t.Walk(0.05f);
                // Il gufo si ferma al campo e poi riprendono: ha le sue prove in BolasTests.
                if (next != null && next != Steps.Gufo) return next;
            }
            Assert.Fail("Non arrivano mai");
            return null;
        }

        private static void Play(Fight f)
        {
            f.NextTurn();
            for (var i = 0; i < 400 && !f.S.over; i++)
            {
                f.AutoTurn();
                f.NextTurn();
            }
            Assert.That(f.S.over, Is.True);
        }

        [Test]
        public void TheWorldOpensAtGormash_KnowingOnlyTheRoadFromTheRuin()
        {
            var t = New();
            Assert.That(t.W.at, Is.EqualTo("gormash"));
            Assert.That(t.W.visited, Does.Contain("resti_di_gorrok").And.Contain("picchi"));
            Assert.That(t.Known().Count, Is.LessThan(40));
        }

        private static int _split;

        /// <summary>Dal voto all'arrivo, bivi compresi e senza agguati. Rende quante volte hanno votato per strada.</summary>
        private static int Travel(WorldTrip t)
        {
            var votes = 0;
            while (true)
            {
                Assert.That(t.Depart(), Is.EqualTo(Steps.Cammino));
                t.S.GoTo(Steps.Cammino);
                string next;
                do
                {
                    next = WalkOn(t);
                    t.W.ambushAt = -1;
                } while (next == Steps.Agguato);
                if (next == Steps.Mondo)
                {
                    if (t.W.goal.Length == 0) return votes;
                    // Una città lungo la strada: ci stanno un giorno, poi riprendono la stessa strada.
                    Assert.That(WorldTrip.IsCity(t.Here), t.W.at);
                    var way = t.W.route.ToList();
                    Ballot(t);
                    Read(t.S, t.Morning);
                    Assert.That(t.FoscoVote, Is.EqualTo(t.W.goal));
                    Assert.That(way.First(), Is.EqualTo(t.W.at));
                    continue;
                }
                Assert.That((next, t.Deciding), Is.EqualTo((Steps.VotoMondo, true)));
                votes++;
                if (t.FoscoVote != t.OttaviaVote) _split++;
                Assert.That(t.W.ideas.Distinct().Count(), Is.InRange(2, 3));
                foreach (var id in t.W.ideas) Assert.That(t.About(id), Does.Contain("<color=").And.Contain(t.NameOf(t.W.goal)));
                // Al bivio di solito votano senza aver dormito: la patrona non c'entra.
                if (t.S.dice.Range(0, 3) == 0) Dream(t, 1, 0);
                Read(t.S, t.Morning);
            }
        }

        [Test]
        public void TheGoalIsAlwaysACity_AndStaysUntilTheyArrive()
        {
            var (trips, votes, days) = (0, 0, 0);
            _split = 0;
            var goals = new HashSet<string>();
            for (var seed = 1; seed <= 25; seed++)
            {
                var t = New(seed);
                t.S.threads.Add(Beast.PoacherThread);
                t.S.level = 3;
                for (var trip = 0; trip < 6; trip++)
                {
                    Assert.That(t.W.ideas.Count, Is.InRange(2, 3), t.W.at);
                    Assert.That(t.W.ideas.Distinct().Count(), Is.EqualTo(t.W.ideas.Count));
                    Assert.That(t.W.ideas, Does.Not.Contain(t.W.at));
                    foreach (var id in t.W.ideas)
                    {
                        Assert.That(WorldTrip.IsCity(t.Map.Get(id)) || id == WorldTrip.Home, id);
                        Assert.That(t.About(id), Does.Contain("<color="));
                    }
                    Dream(t, 0);
                    Read(t.S, t.Morning);
                    var goal = t.FoscoWins ? t.FoscoVote : t.OttaviaVote;
                    var day = t.S.day;
                    votes += Travel(t);
                    Assert.That((t.W.at, t.W.goal, t.W.target), Is.EqualTo((goal, "", "")));
                    goals.Add(goal);
                    trips++;
                    days += t.S.day - day;
                }
            }
            TestContext.WriteLine($"{trips} viaggi, in media {days / (float)trips:0.0} giorni e {votes / (float)trips:0.0} voti ai bivi ({_split} in disaccordo); mete: {string.Join(", ", goals)}");
            Assert.That(goals.Count, Is.GreaterThan(4));
            Assert.That(votes, Is.InRange(trips / 3, trips * 3));
            Assert.That(_split, Is.GreaterThan(votes / 5), "a volte la strada corta e quella sicura non sono la stessa");
        }

        [Test]
        public void AtAFork_FoscoWantsTheSafeRoad_OttaviaTheShortOne_AndTheChoiceCounts()
        {
            for (var seed = 1; seed <= 40; seed++)
            {
                var t = New(seed);
                Dream(t, 0);
                Read(t.S, t.Morning);
                t.Depart();
                t.S.GoTo(Steps.Cammino);
                while (true)
                {
                    var next = WalkOn(t);
                    t.W.ambushAt = -1;
                    if (next == Steps.Mondo || next == Steps.VotoMondo) break;
                }
                if (!t.Deciding) continue;
                foreach (var id in t.W.ideas) Assert.That(t.Length(t.OttaviaVote), Is.LessThanOrEqualTo(t.Length(id) + 0.01f));
                var (goal, done) = (t.W.goal, t.W.walked);
                Dream(t, 0);
                Read(t.S, t.Morning);
                var chosen = t.FoscoWins ? t.FoscoVote : t.OttaviaVote;
                t.Depart();
                Assert.That(t.Path(), Does.Contain(chosen));
                Assert.That((t.W.goal, t.W.target, t.W.walked, t.Deciding), Is.EqualTo((goal, goal, done, false)));
                Assert.That(t.Path().Distinct().Count(), Is.EqualTo(t.Path().Count), "non tornano sui loro passi");
            }
        }

        [Test]
        public void OldSaves_FinishTheirTrip_AndThenChooseACity()
        {
            var t = New();
            (t.W.target, t.W.goal) = ("urthar", "");
            t.S.GoTo(Steps.Cammino);
            var again = new WorldTrip(t.S, Map());
            Assert.That(again.Path().Last(), Is.EqualTo("urthar"));
            string next;
            do
            {
                next = WalkOn(again);
                again.W.ambushAt = -1;
            } while (next == Steps.Agguato);
            Assert.That(again.W.at, Is.EqualTo("urthar"));
            Assert.That(again.W.ideas, Has.Some.Matches<string>(id => WorldTrip.IsCity(Map().Get(id))));
        }

        [Test]
        public void Dreams_ChangeFoscosVote_AsInTheFirstNight()
        {
            // (scelte, devozione prima, Potere speso, vota la tua meta?)
            foreach (var (picks, devotion, cost, works) in new[]
                     {
                         (new[] { 0 }, 0, 0, false), (new[] { 1, 0 }, 0, 0, false), (new[] { 1, 0 }, 1, 0, true),
                         (new[] { 1, 1 }, -3, 1, true), (new[] { 1, 2 }, -3, 2, true), (new[] { 2, 2 }, 0, 2, true)
                     })
            {
                var t = New();
                t.S.devotion = devotion;
                var wanted = t.W.ideas[picks[0]];
                var day = t.S.day;
                Dream(t, picks);
                Assert.That(t.S.power, Is.EqualTo(5 - cost));
                Assert.That(t.S.day, Is.EqualTo(day + 1));
                Assert.That(t.FoscoVote, Is.EqualTo(works ? wanted : t.W.ideas[0]));
            }
        }

        [Test]
        public void OnATie_TheyDecideByThemselves()
        {
            // (legame, Nello, sconfitte di fila, vince Fosco?)
            foreach (var (bond, nello, yielded, wins) in new[] { (0, 0, 0, false), (3, 0, 0, true), (-3, 0, 2, false), (0, 0, 2, true), (1, 2, 0, true), (3, -1, -1, false) })
            {
                var t = New();
                Dream(t, 0);
                (t.S.bond, t.S.nello, t.W.yielded) = (bond, nello, yielded);
                if (nello != 0) t.S.threads.Add(Beast.PoacherThread);
                Assert.That(t.FoscoVote, Is.Not.EqualTo(t.OttaviaVote));
                Assert.That(t.FoscoWins, Is.EqualTo(wins), $"{bond} {nello} {yielded}");
                var expected = wins ? t.FoscoVote : t.OttaviaVote;
                var said = t.Morning();
                Assert.That(said.All(x => x.Choices.Length == 0));
                Assert.That(said.Last().Text, Does.Contain(t.NameOf(expected)));
                Read(t.S, t.Morning);
                t.Depart();
                Assert.That(t.W.target, Is.EqualTo(expected));
                Assert.That(t.W.yielded > yielded, Is.EqualTo(!wins));
            }
            // Una paura o una bugia nel sogno bastano, tra compagni.
            var pushed = New();
            Dream(pushed, pushed.W.ideas.Count > 2 ? 2 : 1, 1);
            Assert.That(pushed.FoscoWins, Is.True);
            // D'accordo: niente da decidere.
            var same = New();
            Dream(same, 1, 2);
            Read(same.S, same.Morning);
            var both = same.OttaviaVote;
            Assert.That(same.FoscoVote, Is.EqualTo(both));
            same.Depart();
            Assert.That(same.W.target, Is.EqualTo(both));
        }

        [Test]
        public void TheFirstTrip_HasAnAmbush_AndThenTheyArrive()
        {
            for (var seed = 1; seed <= 20; seed++)
            {
                var t = New(seed);
                Dream(t, 0);
                Read(t.S, t.Morning);
                t.Depart();
                t.S.GoTo(Steps.Cammino);
                var (target, start) = (t.W.target, Now(t.S));
                var next = WalkOn(t);
                while (next != Steps.Agguato)
                {
                    Ballot(t);
                    Read(t.S, t.Morning);
                    t.Depart();
                    t.S.GoTo(Steps.Cammino);
                    next = WalkOn(t);
                }
                Assert.That(next, Is.EqualTo(Steps.Agguato));
                Assert.That(t.W.threat, Is.LessThanOrEqualTo(15));
                var stop = t.W.walked;
                t.S.GoTo(Steps.Agguato);
                var f = t.S.OpenFight();
                foreach (var x in f.Living) Assert.That(f.Arena.Blocked(x.At), Is.False, x.name);
                Play(f);
                f.S.won = true;
                t.S.CloseFight();
                Assert.That((t.S.step, t.W.walked, t.W.ambushAt), Is.EqualTo((Steps.Cammino, stop, -1f)));
                // Riprende da metà strada: un salvataggio non deve perdere il viaggio.
                t = new WorldTrip(t.S, Map());
                t.S.GoTo(Steps.Cammino);
                while (t.W.goal.Length > 0)
                {
                    next = WalkOn(t);
                    t.W.ambushAt = -1;
                    if (t.Walking || t.W.goal.Length == 0) continue;
                    Ballot(t);
                    Read(t.S, t.Morning);
                    t.Depart();
                }
                Assert.That(t.W.at, Is.EqualTo(target));
                Assert.That(Now(t.S) - start, Is.GreaterThan(24));
                Assert.That(t.W.visited, Does.Contain(target));
            }
        }

        [Test]
        public void LosingAnAmbush_TheyLimpToTheNearestPlace_ButTheGoalStays()
        {
            var t = New();
            Dream(t, 0);
            Read(t.S, t.Morning);
            t.Depart();
            t.S.GoTo(Steps.Cammino);
            WalkOn(t);
            t.S.GoTo(Steps.Agguato);
            var f = t.S.OpenFight();
            Play(f);
            f.S.won = false;
            var (deaths, goal, from) = (t.S.deaths, t.W.goal, t.Position());
            var path = t.W.route.ToList();
            t.S.CloseFight();
            Assert.That((t.S.step, t.S.deaths, t.W.limping), Is.EqualTo((Steps.Cammino, deaths + 1, true)));
            // Si salva e si ricarica mentre zoppicano: la strada non cambia.
            t = new WorldTrip(t.S, Map());
            t.Open();
            var start = t.Position();
            Assert.That((start.x, start.y), Is.EqualTo((from.x, from.y)).Within(0.01f), "nessun salto");
            var refuge = t.W.target;
            float Far(string id) => (Map().Get(id).X - from.x) * (Map().Get(id).X - from.x) + (Map().Get(id).Y - from.y) * (Map().Get(id).Y - from.y);
            Assert.That(Far(refuge), Is.EqualTo(path.Min(Far)).Within(0.1f));
            Assert.That(WalkOn(t), Is.EqualTo(Steps.Mondo));
            Assert.That((t.W.at, t.W.target, t.W.goal, t.W.fell, t.W.limping), Is.EqualTo((refuge, "", goal, true, false)));
            t.S.GoTo(Steps.Mondo);
            Assert.That(t.W.ideas, Is.EqualTo(new[] { goal }));
            t.S.GoTo(Steps.SognoMondo);
            Read(t.S, t.Night);
            t.EndNight();
            t.W.stay = false;
            t.S.GoTo(Steps.VotoMondo);
            Assert.That(t.W.fell, Is.False);
            Read(t.S, t.Morning);
            Assert.That((t.Depart(), t.W.target), Is.EqualTo((Steps.Cammino, goal)));
        }

        [Test]
        public void WaitingForAnHour_NeverStops_JustBeforeIt()
        {
            foreach (var (hour, day) in new[] { (7.995f, 1), (8f, 1), (8.005f, 1), (8.5f, 2) })
            {
                var s = PhaseOneState.New(1);
                (s.day, s.Hour) = (1, hour);
                Clock.Until(s, 8);
                Assert.That((s.day, s.Hour >= 8), Is.EqualTo((day, true)), $"{hour}");
            }
        }

        [Test]
        public void TheGrade_TellsHowAmbushesReallyGo()
        {
            var seen = new HashSet<Danger.Grade>();
            foreach (var level in new[] { 2, 3, 4, 5 })
            foreach (var three in level < 3 ? new[] { false } : new[] { false, true })
            foreach (var threat in new[] { 5, 15, 25, 35, 50, 70 })
            {
                var wins = 0;
                const int n = 75;
                PhaseOneState s = null;
                for (var seed = 1; seed <= n; seed++)
                {
                    s = PhaseOneState.New(seed);
                    s.level = level;
                    Spells.Learn(s, Spells.Cantrips[seed % Spells.Cantrips.Length].Act, Spells.Common[seed / 5 % Spells.Common.Length].Act);
                    (s.world.ambushes, s.world.threat) = (seed % Ambush.Kinds, threat);
                    if (three) s.threads.Add(Beast.PoacherThread);
                    s.GoTo(Steps.Agguato);
                    var f = s.OpenFight();
                    Play(f);
                    if (f.S.won) wins++;
                }
                var grade = Danger.Of(s, threat);
                seen.Add(grade);
                var won = wins * 100 / n;
                TestContext.WriteLine($"Livello {level} nello {three} pericolo {threat}: {won}% rapporto {Danger.Ratio(s, threat):0.00} {Danger.Name(grade)}");
                var (least, most) = grade switch { Danger.Grade.Easy => (82, 100), Danger.Grade.Medium => (58, 93), Danger.Grade.Hard => (20, 72), _ => (0, 30) };
                Assert.That(won, Is.InRange(least, most), $"livello {level}, con Nello {three}, pericolo {threat}: {Danger.Name(grade)}");
            }
            Assert.That(seen.Count, Is.EqualTo(4));
        }

        [Test]
        public void AStrollInGormash_FindsThemWhereTheyWere_AndRepeatsNoScene()
        {
            var t = New();
            new TownDay(t.S.town, t.S.dice).Morning();
            t.S.town.scenes[0] = (int)SceneStatus.Seen;
            t.Stroll();
            var fosco = t.S.town.Find("fosco");
            (fosco.x, fosco.d) = (-9, 1.2f);
            t.Stroll();
            Assert.That(fosco.x, Is.EqualTo(-9), "lo stesso giorno sono dov’erano");
            Assert.That(t.S.town.scenes, Has.All.GreaterThan((int)SceneStatus.Active));
            Dream(t, 0);
            t.Stroll();
            Assert.That(fosco.x, Is.Not.EqualTo(-9), "un altro giorno si ricomincia");
        }

        // ---------------------------------------------------------------- i viaggi del racconto

        private static WorldTrip Story(string step)
        {
            var s = PhaseOneState.New(3);
            s.GoTo(step);
            return new WorldTrip(s, Map());
        }

        [Test]
        public void OutOfTheRuin_OnlyItsSurroundingsAreKnown()
        {
            var t = Story(Steps.Partenza);
            Assert.That(t.Walk(0), Is.Null);
            Assert.That(t.W.visited, Is.EqualTo(new[] { WorldTrip.Ruin }));
            Assert.That(t.Known(), Does.Not.Contain(WorldTrip.Home));
            var ruin = Map().Get(WorldTrip.Ruin);
            Assert.That(t.Position().x, Is.EqualTo(ruin.X).Within(0.1f));
        }

        [Test]
        public void StoryLegs_ReachTheNextChapter_AndSkippingEndsInTheSamePlace([Values(Steps.Partenza, Steps.VersoGormash, Steps.VersoBosco, Steps.DalBosco, Steps.VersoPascoli, Steps.DaiPascoli)] string step)
        {
            WorldTrip walked = Story(step), skipped = Story(step);
            string next = null;
            var seconds = 0;
            while (next == null && seconds++ < 1000) next = walked.Walk(1);
            Assert.That(next, Is.EqualTo(StoryRoad.For(step).Next));
            Assert.That(seconds, Is.GreaterThan(20), "a 1x si deve camminare piano");
            Assert.That(skipped.Skip(), Is.EqualTo(next));
            Assert.That(skipped.W.visited, Is.EqualTo(walked.W.visited));
            Assert.That(walked.W.walked, Is.Zero);
            Assert.That(Now(walked.S), Is.GreaterThan(Now(PhaseOneState.New(3))));
            Assert.That(Now(skipped.S), Is.EqualTo(Now(walked.S)).Within(0.01f), "saltare non regala tempo");
        }

        [TestCase(Steps.VersoBosco, Steps.DalBosco, "")]
        [TestCase(Steps.VersoPascoli, Steps.DaiPascoli, "")]
        [TestCase(Steps.VersoRovina, Steps.VersoCapo, "")]
        [TestCase(Steps.VersoCarro, Steps.DalLavoro, StolenCart.Name)]
        [TestCase(Steps.VersoTana, Steps.DalLavoro, MissingBoy.Name)]
        [TestCase(Steps.VersoLavoro, Steps.DalLavoro, ShrineLights.Name)]
        public void TheWayBack_StartsWhereTheyAre_AndEndsInGormash(string going, string back, string errand)
        {
            var t = Story(going);
            t.S.errand = errand;
            var there = t.Stretch();
            t.Skip();
            t.S.GoTo(back);
            var home = t.Stretch();
            Assert.That(home[0].x, Is.EqualTo(there[10].x).Within(0.01f));
            Assert.That(home[0].y, Is.EqualTo(there[10].y).Within(0.01f));
            Assert.That(t.Position().x, Is.EqualTo(there[10].x).Within(0.01f));
            var known = t.W.visited.Count;
            var start = Now(t.S);
            Assert.That(t.Skip(), Is.EqualTo(t.Leg.Next));
            Assert.That(Now(t.S), Is.GreaterThan(start));
            Assert.That(t.S.Hour, Is.InRange(t.Leg.Arrive, 20), "arrivano con la luce giusta");
            Assert.That(t.W.visited.Count, Is.EqualTo(known), "la strada la conoscono già");
            var gormash = Map().Get(WorldTrip.Home);
            Assert.That(home[10].x, Is.EqualTo(gormash.X).Within(0.01f));
        }

        [Test]
        public void ANightJob_IsReachedInTheDark_WithoutSleepingFirst([Values(9, 15, 19.5f)] float hour)
        {
            var t = Story(Steps.VersoLavoro);
            t.S.errand = ShrineLights.Name;
            t.S.Hour = hour;
            var day = t.S.day;
            Assert.That(t.Skip(), Is.EqualTo(Steps.Lavoro));
            Assert.That((t.S.day, t.S.Hour >= 21), Is.EqualTo((day, true)));
        }

        [Test]
        public void SecondLeg_StartsWhereTheFirstEnded()
        {
            var a = Story(Steps.Partenza).Stretch();
            var b = Story(Steps.VersoGormash).Stretch();
            Assert.That(b[0].x, Is.EqualTo(a[a.Count - 1].x).Within(0.01f));
            Assert.That(b[0].y, Is.EqualTo(a[a.Count - 1].y).Within(0.01f));
        }

        [Test]
        public void AfterTheStory_TheSameTripOpensTheWorldInGormash()
        {
            var t = Story(Steps.VersoPascoli);
            t.Skip();
            t.S.GoTo(Steps.Mondo);
            t.Open();
            Assert.That(t.W.at, Is.EqualTo(WorldTrip.Home));
            Assert.That(t.Walking, Is.False);
            Assert.That(t.W.ideas, Is.Not.Empty);
        }

        // ---------------------------------------------------------------- il diario

        [Test]
        public void Journal_PartyFollowsTheStory()
        {
            PhaseOneState At(string step)
            {
                var s = PhaseOneState.New(1);
                s.GoTo(step);
                return s;
            }
            Assert.That(Journal.Party(At(Steps.Partenza)), Is.EqualTo(new[] { Cast.Fosco }));
            Assert.That(Journal.Party(At(Steps.VersoGormash)), Is.EqualTo(new[] { Cast.Fosco, Cast.Ottavia }));
            Assert.That(Journal.Party(At(Steps.VersoPascoli)), Is.EqualTo(new[] { Cast.Fosco, Cast.Ottavia, Cast.Nello }));
        }

        [Test]
        public void Journal_ShowsTheBranchAndItsSpells()
        {
            var s = PhaseOneState.New(1);
            s.level = 3;
            Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
            var branch = Spells.BranchOf(Spells.Widow);
            Spells.Specialize(s, branch.Id, Spells.Common[0].Act, branch.Others[0].Act);
            var titles = Journal.Pacts(s).Select(e => e.Title).ToList();
            Assert.That(titles, Does.Contain(branch.Name));
            Assert.That(titles, Does.Contain(branch.First.Name));
            Assert.That(titles, Does.Contain(branch.Others[0].Name));
        }

        [Test]
        public void Journal_HasSomethingToReadInEveryStep()
        {
            foreach (var f in typeof(Steps).GetFields().Where(f => f.IsLiteral))
            {
                var s = PhaseOneState.New(1);
                s.GoTo((string)f.GetValue(null));
                foreach (var page in new[] { Journal.Company(s), Journal.Pacts(s), Journal.Quests(s), Journal.Chronicle(s) })
                {
                    Assert.That(page, Is.Not.Empty, f.Name);
                    foreach (var line in page.SelectMany(e => e.Lines)) Assert.That(line, Is.Not.Empty, f.Name);
                }
            }
        }

        // ---------------------------------------------------------------- saltare il tutorial

        [Test]
        public void SkippingTheTutorial_StartsRightAfterTheVote()
        {
            var s = Tutorial.After(5);
            Assert.That(s.step, Is.EqualTo(Steps.VersoBosco));
            Assert.That(Dreams.VotesForest(s), Is.True);
            Assert.That((s.day, s.level, s.power, s.bond), Is.EqualTo((7, 1, 2, 1)));
            Assert.That(Tutorial.Running(s), Is.False);
            Assert.That(new WorldTrip(s, Map()).W.visited, Does.Contain(WorldTrip.Ruin).And.Contain(WorldTrip.Home));
            Assert.That(Journal.Quests(s).First().Title, Is.EqualTo("La ricerca di Dagna"));
        }

        [Test]
        public void SkippingTheTutorial_MidFight_KeepsWhatWasEarned()
        {
            var s = PhaseOneState.New(5);
            s.power = 4;
            s.devotion = 3;
            s.GoTo(Steps.Strada);
            s.OpenFight();
            Tutorial.Skip(s);
            Assert.That((s.power, s.devotion, s.fighting), Is.EqualTo((4, 3, false)));
            s.GoTo(Steps.Capanna);
            Tutorial.Skip(s);
            Assert.That(s.step, Is.EqualTo(Steps.Capanna), "dopo il voto non c'è più niente da saltare");
        }

        // ---------------------------------------------------------------- l'orologio

        /// <summary>Ore passate dall'inizio del primo giorno.</summary>
        private static float Now(PhaseOneState s) => s.day * 24 + s.Hour;

        [Test]
        public void TheClock_OnlyGoesForward()
        {
            var s = PhaseOneState.New(1);
            var before = Now(s);
            foreach (var step in new Action[]
                     {
                         () => Clock.Pass(s, 15), () => Clock.Until(s, 9), () => Clock.Until(s, 20), () => Clock.Until(s, 8), () => Clock.Sleep(s), () => Clock.Pass(s, 16), () => Clock.Sleep(s)
                     })
            {
                step();
                Assert.That(Now(s), Is.GreaterThan(before));
                Assert.That(s.Hour, Is.InRange(0, 24));
                before = Now(s);
            }
            Clock.Until(s, s.Hour);
            Assert.That(Now(s), Is.EqualTo(before));
            Assert.That((Clock.Text(9.5f), Clock.Text(20), Clock.Text(23.2f)), Is.EqualTo(("Mattina, 9:30", "Sera, 20:00", "Notte, 23:10")));
        }

        [Test]
        public void InDreams_TalkingTakesNoTime()
        {
            var s = PhaseOneState.New(1);
            s.GoTo(Steps.Fuoco);
            Clock.Talk(s, 30);
            Assert.That(s.Hour, Is.EqualTo(11).Within(0.01f));
            s.GoTo(Steps.SognoMondo);
            Clock.Talk(s, 30);
            Assert.That(s.Hour, Is.EqualTo(11).Within(0.01f));
        }

        [Test]
        public void TheStory_ReachesGormash_WhenTheGatesOpen()
        {
            var t = Story(Steps.Partenza);
            t.S.Hour = 12.5f;
            t.Skip();
            TestContext.WriteLine($"incontro: giorno {t.S.day}, {Clock.Text(t.S.Hour)}");
            Assert.That(t.S.Hour, Is.InRange(14, 19.5f), "l'incontro con Ottavia è prima di sera");
            Clock.Until(t.S, 21.3f);
            t.S.GoTo(Steps.VersoGormash);
            t.Skip();
            Assert.That(t.S.day, Is.InRange(3, 5));
            Assert.That(t.S.Hour, Is.EqualTo(TownDay.Start).Within(0.05f));
        }

        [Test]
        public void ArrivingLate_LeavesLessToHear()
        {
            int Heard(float hour)
            {
                var t = New();
                t.S.Hour = hour;
                t.Stroll();
                Assert.That(t.S.Hour, Is.EqualTo(hour));
                return new TownDay(t.S.town, t.S.dice).StillToHear;
            }
            Assert.That((Heard(8.4f), Heard(13.5f), Heard(19), Heard(21)), Is.EqualTo((9, 6, 3, 1)));
        }

        /// <summary>A quelli in elenco le loro abitudini mancano da un mese; gli altri le hanno fatte ieri.</summary>
        private static void Longing(PhaseOneState s, params string[] who)
        {
            s.day = 40;
            foreach (var one in new[] { Cast.Fosco, Cast.Ottavia, Cast.Nello })
            {
                var h = Habits.Of(s, one, 40);
                for (var i = 0; i < h.last.Count; i++) h.last[i] = who.Contains(one) ? 10 : 39;
            }
        }

        [Test]
        public void TheyVoteToStay_OnlyIfTheyMissTheirHabits()
        {
            foreach (var (who, stay) in new[] { (new string[0], false), (new[] { Cast.Fosco }, true), (new[] { Cast.Fosco, Cast.Ottavia }, true) })
            {
                var t = New();
                Longing(t.S, who);
                t.W.jobs = 9;
                t.Toured();
                Assert.That(t.Stay(0), Is.EqualTo(Steps.VotoMondo));
                Assert.That(t.W.stay, Is.EqualTo(stay), string.Join(" ", who));
            }
        }

        [Test]
        public void Staying_LastsAWholeDay_AndThenTheyLeave()
        {
            var t = New();
            Longing(t.S, Cast.Fosco, Cast.Ottavia);
            t.W.jobs = 9;
            t.Toured();
            t.S.Hour = TownDay.MorningHour;
            t.S.GoTo(t.Stay(0));
            Read(t.S, t.Morning);
            Assert.That((t.Depart(), t.W.target, t.W.stayedOn), Is.EqualTo((Steps.Mondo, "", 40)));
            t.S.GoTo(Steps.Mondo);
            Assert.That(StayOn(t), Is.EqualTo(Steps.RiposoLungo), "un giorno intero, fino a sera");
            Assert.That((t.S.day, t.S.Hour), Is.EqualTo((40, 21f)).Within(0.1f));
            foreach (var who in new[] { Cast.Fosco, Cast.Ottavia }) Assert.That(Routine.Misses(t.S, who, 40), Is.Empty, "adesso le hanno fatte");
            Rest.WakeUp(t.S);
            t.S.GoTo(Steps.Mondo);
            Assert.That(StayOn(t), Is.EqualTo(Steps.VotoMondo));
            Assert.That((t.W.stay, t.S.day), Is.EqualTo((false, 41)), "una volta per città, e la mattina dopo si parte");
            Read(t.S, t.Morning);
            Assert.That(t.Depart(), Is.EqualTo(Steps.Cammino));
        }

        [Test]
        public void Staying_IsVoted_AndYouCanStillMakeThemLeave([Values(0, 1, 2)] int how)
        {
            var t = New();
            Longing(t.S, Cast.Fosco, Cast.Ottavia);
            Dream(t, how == 0 ? new[] { 0 } : new[] { 1, 2 });
            t.W.stay = true;
            var (his, day) = (t.FoscoVote, t.S.day);
            // Con la bugia insiste e partono; se con Ottavia va male, non gli basta.
            if (how == 2) t.S.bond = -2;
            Read(t.S, t.Morning);
            var next = t.Depart();
            Assert.That(t.W.stay, Is.False);
            if (how == 1) Assert.That((next, t.W.target), Is.EqualTo((Steps.Cammino, his)));
            else Assert.That((next, t.W.target, t.W.stayedOn), Is.EqualTo((Steps.Mondo, "", day)));
        }

        [Test]
        public void ArrivingInACity_EveryoneDoesTheirRound_ThenTheySleep_ThenTheyDecide([Values(2f, 10f, 15f, 19.5f)] float hour)
        {
            var t = New(5);
            t.S.Hour = hour;
            var day = t.S.day;
            var nights = 0;
            for (var next = StayOn(t); ; next = StayOn(t))
            {
                if (next != Steps.RiposoLungo)
                {
                    Assert.That(next, Is.EqualTo(Steps.Bacheca).Or.EqualTo(Steps.VotoMondo));
                    break;
                }
                nights++;
                Rest.WakeUp(t.S);
                t.S.GoTo(Steps.Mondo);
            }
            Assert.That(Routine.Toured(t.S.life, new[] { Cast.Fosco, Cast.Ottavia }));
            Assert.That(t.S.Hour, Is.EqualTo(TownDay.MorningHour).Within(0.2f), "si decide la mattina");
            Assert.That(nights, Is.EqualTo(hour == 2 || hour > 19 ? 2 : 1), $"arrivati alle {hour}");
            Assert.That(t.S.day - day, Is.LessThanOrEqualTo(2));
        }
    }

    internal static class Hurry
    {
        /// <summary>In città hanno già fatto il loro giro, e ci hanno dormito su: possono decidere.</summary>
        public static void Toured(this WorldTrip t)
        {
            Routine.Arrive(t.S.life, t.W.at);
            foreach (var who in new[] { Cast.Fosco, Cast.Ottavia, Cast.Nello }) t.S.life.did.AddRange(Habits.Musts.Select(h => who + ":" + h.Id));
            t.W.slept = true;
        }

        /// <summary>Cammina fino in fondo a un viaggio del racconto.</summary>
        public static string Skip(this WorldTrip trip)
        {
            string next = null;
            while (next == null) next = trip.Walk(1);
            return next;
        }
    }
}
