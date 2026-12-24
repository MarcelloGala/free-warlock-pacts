using System;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class TownTests
    {
        private static TownDay NewDay(int seed = 1) => new TownDay(new TownState(), new SavedDice(seed));

        private static string Pass(TownDay day, float seconds, float kx = 0, float kd = 0)
        {
            for (var t = 0f; t < seconds; t += 0.05f)
            {
                var arrived = day.Tick(0.05f, kx, kd);
                if (arrived != null) return arrived;
            }
            return null;
        }

        [Test]
        public void EveryPlace_CanBeReached_FromTheSquare()
        {
            foreach (var p in TownMap.Places) Assert.That(End(TownMap.Town, new Spot(1, 5.4f), p.Door), Is.LessThan(0.6f), p.Name);
            foreach (var r in TownRooms.All)
            foreach (var s in r.Spots) Assert.That(End(r.Map, r.Enter, s.Door), Is.LessThan(0.6f), $"{r.Id}: {s.Name}");
        }

        private static float End(TownMap map, Spot from, Spot to)
        {
            var path = map.Path(from, to);
            return path.Count == 0 ? 99 : path.Last().To(to);
        }

        [Test]
        public void LeftAlone_TheDayPassesByItself_AndTheEveningTellsIt()
        {
            var day = NewDay();
            Pass(day, (TownDay.End - TownDay.Start) * 18 + 1);
            Assert.That(day.Over, Is.True);
            day.Evening();
            Assert.That(TownStories.Scenes.All(s => day.S.Status(s.Id) == SceneStatus.Missed), Is.True);
            var told = day.EveningLines();
            foreach (var s in TownStories.Scenes) Assert.That(told, Has.Member(s.Gossip[0]));
            Assert.That(told.Any(l => l.Text.Contains("strano")), Is.False);
        }

        [Test]
        public void ActorsAreAtTheDoor_WhenTheirSceneStarts()
        {
            var day = NewDay(5);
            var first = TownStories.Scenes.OrderBy(s => s.From).First();
            Pass(day, (first.From - TownDay.Start) * 18 + 6);
            Assert.That(day.ActiveAt(first.Place), Is.SameAs(first));
            foreach (var id in first.Cast) Assert.That(day.S.Find(id).At.To(TownMap.Find(first.Place).Door), Is.LessThan(2.5f), id);
        }

        [Test]
        public void WatchingAScene_CostsTime_AndIsNotToldAgain()
        {
            var day = NewDay();
            var s = TownStories.Scenes.First(x => x.Place != "locanda" && x.With != null);
            day.S.hour = s.From + 0.1f;
            Pass(day, 0.1f);
            day.Watch(day.ActiveAt(s.Place));
            Assert.That(day.TalkLines()[0], Is.SameAs(s.Lines[0]));
            var before = day.S.hour;
            Assert.That(day.Tick(1), Is.Null);
            Assert.That(day.S.hour, Is.EqualTo(before), "durante la scena il tempo sta fermo");
            day.EndTalk();
            Pass(day, 4);
            Assert.That(day.S.hour, Is.EqualTo(before + 1.5f).Within(0.2f));
            day.Evening();
            Assert.That(day.EveningLines(), Has.No.Member(s.Gossip[0]));
        }

        [Test]
        public void HeldFosco_WalksWhereYouSay_AndHisScenesWaitForHim()
        {
            var day = NewDay();
            day.Take(true);
            Assert.That(day.SendToPlace("bacheca"), Is.False);
            Assert.That(Pass(day, 30), Is.EqualTo("bacheca"));
            Assert.That(day.Near, Is.EqualTo("bacheca"));
            day.Visit("bacheca");
            Assert.That(day.TalkLines(), Is.Not.Empty);
            day.EndTalk();
            var his = TownStories.Scenes.Where(s => s.Cast.Contains("fosco") && s.Place != "bacheca").ToList();
            day.SendTo(new Spot(15, 1.5f));
            Pass(day, 12);
            day.S.hour = TownDay.End;
            Pass(day, 0.1f);
            day.Evening();
            Assert.That(his.Where(s => TownMap.Find(s.Place).Door.To(new Spot(15, 1.5f)) > 5).All(s => day.S.Status(s.Id) == SceneStatus.Never), Is.True);
            Assert.That(day.EveningLines().Any(l => l.Text.Contains("strano")), Is.True);
        }

        [Test]
        public void Arrows_StopAtWalls_AndTheInnHasItsOwnRoom()
        {
            var day = NewDay();
            day.Take(true);
            Pass(day, 10, 0, 1);
            Assert.That(day.Fosco.d, Is.LessThan(9.3f));
            day.Enter("locanda");
            Pass(day, 10, 1);
            Assert.That(day.Fosco.x, Is.LessThan(6.2f));
            Assert.That(day.Fosco.inside, Is.True);
            day.Take(false);
            Assert.That(day.Fosco.inside, Is.False);
        }

        [Test]
        public void EveryHouse_IsEntered_HasItsHostInside_AndSomethingToSay()
        {
            var day = NewDay();
            day.Take(true);
            foreach (var room in TownRooms.All)
            {
                Assert.That(TownMap.Places.Any(p => p.Id == room.Id), Is.True, room.Id);
                day.Enter(room.Id);
                Assert.That(day.S.Find(room.Host).room, Is.EqualTo(room.Id));
                foreach (var spot in room.Spots.Where(s => s.Id != TownRooms.Exit))
                {
                    Assert.That(day.SendToPlace(spot.Id) || Pass(day, 20) == spot.Id, Is.True, $"{room.Id}: {spot.Name}");
                    day.Visit(spot.Id);
                    Assert.That(day.TalkPlace, Is.Null);
                    Assert.That(day.TalkInside, Is.SameAs(spot));
                    Assert.That(day.TalkLines(), Is.Not.Empty, spot.Id);
                    day.EndTalk();
                    Assert.That(day.Fosco.room, Is.EqualTo(room.Id));
                }
                Assert.That(day.Near, Is.Not.Null);
                day.Leave();
                Assert.That(day.Fosco.At.To(TownMap.Find(room.Id).Door), Is.LessThan(1), room.Id);
                Assert.That(day.S.Find(room.Host).inside, Is.EqualTo(room.Host == "oste" || room.Host == "ortolana"), room.Host);
            }
        }

        [Test]
        public void RoomSpots_HaveTheirOwnNames()
        {
            var ids = TownRooms.All.SelectMany(r => r.Spots).Select(s => s.Id).Where(id => id != TownRooms.Exit).Concat(TownMap.Places.Select(p => p.Id)).ToList();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count));
            foreach (var r in TownRooms.All) Assert.That(r.Spots.Last().Id, Is.EqualTo(TownRooms.Exit), r.Id);
        }

        [Test]
        public void ASceneAtTheDoor_IsOverheardFromInside()
        {
            var day = NewDay();
            var s = TownStories.Scenes.First(x => x.Id == "spada");
            day.Take(true);
            day.Enter("fabbro");
            day.S.hour = s.From + 0.1f;
            Pass(day, 0.1f);
            day.Watch(day.ActiveAt("fabbro"));
            Assert.That(day.S.overheard, Is.True);
            Assert.That(day.S.Find("fabbro").inside, Is.False);
            day.EndTalk();
            Assert.That(day.Fosco.room, Is.EqualTo("fabbro"));
            Assert.That(day.S.Find("fabbro").room, Is.EqualTo("fabbro"));
        }

        [Test]
        public void OldSaves_WithOnlyTheInn_StillOpen()
        {
            var old = NewDay().S;
            old.people.RemoveAll(p => p.id == "ortolana");
            foreach (var p in old.people) p.room = "";
            old.mine = true;
            old.Find("fosco").inside = true;
            old.talk = "visita:fabbro";
            var day = new TownDay(old, new SavedDice(1));
            Assert.That(day.Room.Id, Is.EqualTo("locanda"));
            Assert.That(day.S.Find("oste").room, Is.EqualTo("locanda"));
            Assert.That(day.S.Find("ortolana").room, Is.EqualTo("ortolana"));
            Assert.That(day.S.talk, Is.Empty);
        }

        [Test]
        public void WithNobodyTalking_NobodyIsInTheWay()
        {
            var day = new TownDay(new TownState(), new SavedDice(3));
            Assert.That(day.TalkPlace, Is.Null);
            Assert.That(day.S.people.Any(day.InTheWay), Is.False);
        }

        [Test]
        public void EveryPlace_HasItsMood([Values("cripta", "strada", "bosco", "pascoli", "santuario", "sogno", "gormash", "locanda", "fabbro", "erborista", "capo", "mulino", "ortolana")] string place, [Values(8.4f, 12f, 18f, 20.2f)] float hour)
        {
            var m = PlaceMood.For(place, hour, hour > 18);
            Assert.That(m.Night, Is.InRange(0, 1));
            foreach (var c in new[] { m.SunColor, m.Sky, m.Soil, m.Fog, m.Background }) Assert.That(c.All(v => v >= 0 && v < 20), Is.True);
        }

        [Test]
        public void EveryVisit_HasLines()
        {
            foreach (var p in TownMap.Places.Where(p => TownRooms.Find(p.Id) == null)) Assert.That(TownStories.Visits[p.Id], Is.Not.Empty, p.Id);
        }

        /// <summary>I luoghi preparati da tools/luoghi si leggono fino in fondo e hanno le parti che la scena cerca per nome.</summary>
        [TestCase("cripta", "bozzolo,lampadario,catena")]
        [TestCase("strada", "lampadario,catena,fuoco,carro")]
        [TestCase("bosco", "lampadario,catena")]
        [TestCase("pascoli", "lampadario,catena,refurtiva")]
        [TestCase("santuario", "lampadario,catena")]
        [TestCase("sogno", "tela,ragno,zampa0,zampa7,cosa1")]
        [TestCase("gormash", "pale,stendardo0,stendardo2")]
        [TestCase("locanda", "stendardo0")]
        [TestCase("fabbro", "")]
        [TestCase("erborista", "")]
        [TestCase("capo", "stendardo0,stendardo1")]
        [TestCase("mulino", "macina")]
        [TestCase("ortolana", "")]
        public void BakedPlaces_AreComplete(string place, string nodes)
        {
            var m = PlaceModel.Load(File.ReadAllBytes(Path.Combine(Places(), place + ".bytes")));
            foreach (var n in nodes.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) Assert.That(m.Nodes.Any(x => x.Name == n), Is.True, n);
            foreach (var p in m.Pieces)
            {
                Assert.That(p.Node, Is.InRange(-1, m.Nodes.Count - 1));
                Assert.That(p.Material, Is.InRange(0, m.Materials.Count - 1));
                Assert.That(p.Count % 3, Is.Zero);
                Assert.That(p.Uvs.Length, Is.EqualTo(p.Count * 2));
                Assert.That(p.Positions.All(v => v > -200 && v < 200), Is.True);
            }
            foreach (var x in m.Materials) Assert.That(x.Texture, Is.InRange(-1, m.Textures.Count - 1));
            foreach (var t in m.Textures) Assert.That(t.Png[1], Is.EqualTo((byte)'P'), t.Name);
            foreach (var p in m.Plants) Assert.That(p.Texture, Is.InRange(0, m.Textures.Count - 1));
            TestContext.WriteLine($"{place}: {m.Pieces.Sum(p => p.Count) / 3} triangoli, {m.Plants.Count} piante, {m.Lights.Count} luci, {m.Materials.Count} materiali");
        }

        /// <summary>In Unity la cartella di lavoro è il progetto, con dotnet è quella dei test: si risale finché si trova.</summary>
        private static string Places()
        {
            for (var d = new DirectoryInfo(Environment.CurrentDirectory); d != null; d = d.Parent)
            {
                var at = Path.Combine(d.FullName, "Assets", "_Project", "Resources", "Luoghi");
                if (Directory.Exists(at)) return at;
            }
            throw new DirectoryNotFoundException("Resources/Luoghi");
        }

        [Test]
        public void LaterScenes_CanAllHappen_AndEverySpeakerHasAName()
        {
            foreach (var s in TownStories.Later)
            {
                var day = NewDay();
                day.S.hour = s.From - 0.3f;
                day.Again();
                Pass(day, 0.4f * 18);
                Assert.That(day.ActiveAt(s.Place), Is.SameAs(s), s.Id);
                day.Watch(s);
                foreach (var l in day.TalkLines().Where(l => l.Who.Length > 0)) Assert.That(Cast.Name(l.Who), Is.Not.Empty, l.Who);
                day.EndTalk();
                Assert.That(day.S.Status("spada"), Is.EqualTo(SceneStatus.Missed), "il primo giorno resta com'era");
                day.Again();
                Assert.That(day.ActiveAt(s.Place), Is.Null, "già vista");
            }
        }
    }
}
