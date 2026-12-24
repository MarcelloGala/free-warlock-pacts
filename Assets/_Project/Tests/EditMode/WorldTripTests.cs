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
                Assert.That(wins * 100 / n, Is.InRange(55, 90), $"livello {level}, incontro {kind}, con Nello {three}");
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
    }
}
