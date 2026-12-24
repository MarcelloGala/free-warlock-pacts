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
            // Se restano a Gormash si prova a parte: qui si parte sempre.
            t.W.stay = false;
            t.S.GoTo(Steps.VotoMondo);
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
            Assert.That(t.CanStroll, Is.True);
        }

        [Test]
        public void Ideas_AreDifferent_Near_AndOnLand()
        {
            for (var seed = 1; seed <= 60; seed++)
            {
                var t = New(seed);
                for (var trip = 0; trip < 12; trip++)
                {
                    Assert.That(t.W.ideas.Count, Is.InRange(1, 3), t.W.at);
                    Assert.That(t.W.ideas.Distinct().Count(), Is.EqualTo(t.W.ideas.Count));
                    Assert.That(t.W.ideas, Does.Not.Contain(t.W.at));
                    foreach (var id in t.W.ideas)
                    {
                        Assert.That(t.Map.Path(t.W.at, id).Count, Is.GreaterThan(1), $"{t.W.at} -> {id}");
                        Assert.That(t.About(id), Does.Contain("<color="));
                    }
                    Dream(t);
                    Read(t.S, t.Morning);
                    t.Depart();
                    t.W.ambushAt = -1;
                    t.S.GoTo(Steps.Cammino);
                    var target = t.W.target;
                    Assert.That(WalkOn(t), Is.EqualTo(Steps.Mondo));
                    Assert.That(t.W.at, Is.EqualTo(target));
                }
            }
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
            same.Depart();
            Assert.That(same.W.target, Is.EqualTo(same.OttaviaVote));
        }

        [Test]
        public void TheFirstTrip_HasAnAmbush_AndThenTheyArrive()
        {
            for (var seed = 1; seed <= 30; seed++)
            {
                var t = New(seed);
                Dream(t, 0);
                Read(t.S, t.Morning);
                t.Depart();
                t.S.GoTo(Steps.Cammino);
                var (target, start, length) = (t.W.target, Now(t.S), t.Length(t.W.target));
                Assert.That(WalkOn(t), Is.EqualTo(Steps.Agguato));
                var stop = t.W.walked;
                t.S.GoTo(Steps.Agguato);
                var f = t.S.OpenFight();
                foreach (var x in f.Living) Assert.That(f.Arena.Blocked(x.At), Is.False, x.name);
                Play(f);
                f.S.won = true;
                t.S.CloseFight();
                Assert.That((t.S.step, t.W.walked, t.W.ambushAt), Is.EqualTo((Steps.Cammino, stop, -1f)));
                Assert.That(WalkOn(t), Is.EqualTo(Steps.Mondo));
                Assert.That((t.W.at, t.W.trips), Is.EqualTo((target, 1)));
                var hours = Now(t.S) - start - Clock.Fight;
                var walked = length / WorldTrip.DayWalk * 11;
                Assert.That(hours, Is.InRange(walked - 0.1f, walked + 12.2f * (int)(walked / 12 + 1)), "le ore di cammino, più le notti accampati");
                Assert.That(t.S.Hour, Is.InRange(WorldTrip.Wake, WorldTrip.Halt + 0.1f), "di notte non si cammina");
                Assert.That(t.W.visited, Does.Contain(target));
            }
        }

        [Test]
        public void LosingAnAmbush_BringsThemBackWhereTheyLeft()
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
            var (deaths, day) = (t.S.deaths, t.S.day);
            t.S.CloseFight();
            Assert.That((t.S.step, t.W.at, t.W.target, t.W.fell), Is.EqualTo((Steps.Mondo, "gormash", "", true)));
            Assert.That((t.S.deaths, t.S.day), Is.EqualTo((deaths + 1, day + 3)));
            Assert.That(t.W.ideas.Count, Is.GreaterThan(1));
            Dream(t, 0);
            Assert.That(t.W.fell, Is.False);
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
            foreach (var level in new[] { 2, 3, 5 })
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
                var (least, most) = grade switch { Danger.Grade.Easy => (80, 100), Danger.Grade.Medium => (60, 97), Danger.Grade.Hard => (12, 72), _ => (0, 38) };
                Assert.That(won, Is.InRange(least, most), $"livello {level}, con Nello {three}, pericolo {threat}: {Danger.Name(grade)}");
            }
            Assert.That(seen.Count, Is.EqualTo(4));
        }

        [Test]
        public void AStrollInGormash_IsOnceADay_AndRepeatsNoScene()
        {
            var t = New();
            new TownDay(t.S.town, t.S.dice).Morning();
            t.S.town.scenes[0] = (int)SceneStatus.Seen;
            t.Stroll();
            Assert.That(t.CanStroll, Is.False);
            Assert.That(t.S.town.scenes, Has.All.GreaterThan((int)SceneStatus.Active));
            Dream(t, 0);
            Assert.That(t.CanStroll, Is.True);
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
        public void StoryLegs_ReachTheNextChapter_AndSkippingEndsInTheSamePlace([Values(Steps.Partenza, Steps.VersoGormash, Steps.VersoBosco, Steps.VersoPascoli)] string step)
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
            Assert.That(t.S.day, Is.EqualTo(6));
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

        [Test]
        public void ArrivingLate_TheyOftenStayAnotherDay()
        {
            int Stays(float arrived)
            {
                var n = 0;
                for (var seed = 1; seed <= 300; seed++)
                {
                    var t = New(seed);
                    t.W.arrived = arrived;
                    t.S.GoTo(Steps.SognoMondo);
                    Read(t.S, t.Night, 0);
                    t.EndNight();
                    if (t.W.stay) n++;
                }
                return n * 100 / 300;
            }
            Assert.That(Stays(9), Is.InRange(4, 17));
            Assert.That(Stays(19.5f), Is.InRange(65, 85));
        }

        [Test]
        public void Staying_IsVoted_AndYouCanStillMakeThemLeave([Values(0, 1, 2)] int how)
        {
            var t = New();
            Dream(t, how == 0 ? new[] { 0 } : new[] { 1, 2 });
            t.W.stay = true;
            var (his, day) = (t.FoscoVote, t.S.day);
            // Con la bugia insiste e partono; se con Ottavia va male, non gli basta.
            if (how == 2) t.S.bond = -2;
            Read(t.S, t.Morning);
            var next = t.Depart();
            Assert.That(t.W.stay, Is.False);
            if (how == 1) Assert.That((next, t.W.target), Is.EqualTo((Steps.Cammino, his)));
            else
            {
                Assert.That((next, t.W.target, t.W.stayedOn), Is.EqualTo((Steps.Mondo, "", day)));
                Assert.That(t.CanStroll, Is.True);
                Assert.That(t.StayChance, Is.LessThan(0.2f), "restati un giorno, poi di solito si parte");
            }
        }
    }
}
