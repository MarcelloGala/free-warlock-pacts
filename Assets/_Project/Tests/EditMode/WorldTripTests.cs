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
            t.S.GoTo(Steps.VotoMondo);
        }

        private static string WalkOn(WorldTrip t)
        {
            for (var i = 0; i < 100000; i++)
            {
                var next = t.Walk(0.05f);
                if (next != null) return next;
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
                        Assert.That(t.About(id), Does.Contain("pericolo"));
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
        public void OnATie_ThePlayerDropsTheCoin()
        {
            foreach (var side in new[] { 0, 1 })
            {
                var t = New();
                Dream(t, 0);
                Assert.That(t.FoscoVote, Is.Not.EqualTo(t.OttaviaVote));
                var expected = side == 0 ? t.FoscoVote : t.OttaviaVote;
                Read(t.S, t.Morning, side);
                t.Depart();
                Assert.That(t.W.target, Is.EqualTo(expected));
            }
            // D'accordo: nessuna moneta.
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
                Read(t.S, t.Morning, seed % 2);
                t.Depart();
                t.S.GoTo(Steps.Cammino);
                var (target, day, days) = (t.W.target, t.S.day, t.Days(t.W.target));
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
                Assert.That(t.S.day, Is.EqualTo(day + days - 1), "l'ultimo giorno finisce con la notte");
                Assert.That(t.W.visited, Does.Contain(target));
            }
        }

        [Test]
        public void LosingAnAmbush_BringsThemBackWhereTheyLeft()
        {
            var t = New();
            Dream(t, 0);
            Read(t.S, t.Morning, 0);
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
        public void Ambushes_AreFair_AtEveryLevel()
        {
            for (var level = 2; level <= 5; level++)
            for (var kind = 0; kind < 3; kind++)
            foreach (var three in level < 3 ? new[] { false } : new[] { false, true })
            {
                var wins = 0;
                const int n = 200;
                for (var seed = 1; seed <= n; seed++)
                {
                    var s = PhaseOneState.New(seed);
                    s.level = level;
                    Spells.Learn(s, Spells.Cantrips[seed % Spells.Cantrips.Length].Act, Spells.Common[seed / 5 % Spells.Common.Length].Act);
                    s.world.ambushes = kind;
                    if (three) s.threads.Add(Beast.PoacherThread);
                    s.GoTo(Steps.Agguato);
                    var f = s.OpenFight();
                    Play(f);
                    if (f.S.won) wins++;
                }
                TestContext.WriteLine($"Livello {level}, incontro {kind}, con Nello {three}: {wins * 100 / n}%");
                Assert.That(wins * 100 / n, Is.InRange(55, 92), $"livello {level}, incontro {kind}, con Nello {three}");
            }
        }

        [Test]
        public void AStrollInGormash_IsOnceADay_AndRepeatsNoScene()
        {
            var t = New();
            new TownDay(t.S.town, t.S.dice).Morning();
            t.S.town.scenes[0] = (int)SceneStatus.Seen;
            t.Stroll();
            Assert.That(t.CanStroll, Is.False);
            Assert.That(t.S.town.hour, Is.EqualTo(TownDay.Start));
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
            Assert.That(walked.S.day, Is.EqualTo(PhaseOneState.New(3).day));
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
            Assert.That((s.day, s.level, s.power, s.bond), Is.EqualTo((2, 1, 2, 1)));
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
    }
}
