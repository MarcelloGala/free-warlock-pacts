using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>La mappa "Plastico e tela": si cammina senza finire dentro niente, e la rete è una sola e sta sulle zone conquistate.</summary>
    public class MapLandTests
    {
        private static MapLand _land;
        private static MapLand Land => _land ??= new MapLand(WorldMap.FromJson(File.ReadAllText(WorldJson()), 1600f / 480f));

        private static string WorldJson()
        {
            for (var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); dir != null; dir = dir.Parent)
            {
                var file = Path.Combine(dir.FullName, "Assets", "_Project", "Resources", "Map", "world.json");
                if (File.Exists(file)) return file;
            }
            return Path.Combine("Assets", "_Project", "Resources", "Map", "world.json");
        }

        [Test]
        public void Nobody_walks_through_things()
        {
            var land = Land;
            var bad = land.Roads.Where(r => !r.Sea).AsParallel().Select(r =>
            {
                var way = land.Walk(r.A.Id, r.B.Id);
                var i = Enumerable.Range(0, way.X.Length).FirstOrDefault(k => land.Cost(way.X[k], way.D[k]) >= MapLand.Blocked);
                return i == 0 ? null : $"{r.A.Id} > {r.B.Id} a {way.Run[i]:0.0} di {way.Length:0.0}";
            }).Where(b => b != null).ToList();
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void Ways_start_and_end_where_people_stop()
        {
            foreach (var r in Land.Roads)
            {
                MapLand.Way go = Land.Walk(r.A.Id, r.B.Id), back = Land.Walk(r.B.Id, r.A.Id);
                var a = Land.Spots(r.A)[0];
                Assert.Less(a.To(new MapLand.Point(go.X[0], go.D[0])), 0.1f);
                Assert.Less(a.To(new MapLand.Point(back.X[back.X.Length - 1], back.D[back.D.Length - 1])), 0.1f);
                Assert.AreEqual(go.Length, back.Length, 0.01f);
            }
        }

        [Test]
        public void Everyone_who_stops_has_a_free_spot()
        {
            foreach (var s in Land.Sites.Concat(Land.Halts))
            {
                var spots = Land.Spots(s);
                Assert.GreaterOrEqual(spots.Count, 4, s.Id);
                foreach (var p in spots) Assert.Less(Land.Cost(p.X, p.D), MapLand.Blocked, s.Id);
            }
        }

        [Test]
        public void Whoever_rests_by_the_road_is_at_the_halt()
        {
            Assert.Greater(Land.Halts.Count, 300);
            foreach (var r in Land.Roads)
            foreach (var h in Land.Map.Halts(r.A.Id, r.B.Id))
            {
                MapLand.Way go = Land.Walk(r.A.Id, r.B.Id), back = Land.Walk(r.B.Id, r.A.Id);
                var s = Land.Find(h.Id);
                var (x, _, d, _) = go.At(go.RunAt(h.At));
                Assert.Less(MapLand.Dist(x - s.X, d - s.D), 5, h.Id);
                Assert.AreEqual(go.Length, go.RunAt(h.At) + back.RunAt(1 - h.At), 0.05f, h.Id);
            }
        }

        [Test]
        public void The_middle_distance_joins_without_steps()
        {
            var home = Land.Find("gormash");
            int i = (int)(home.X / MapExpanse.Size), j = (int)(home.D / MapExpanse.Size), n = MapExpanse.Side;
            MapExpanse a = Land.Expanse(i, j), b = Land.Expanse(i + 1, j);
            for (var k = 0; k < n; k++) Assert.AreEqual(a.Height[k * n + n - 1], b.Height[k * n], 0.02f);
            foreach (var t in a.Trees) Assert.Greater(Land.ToRoad(t.X, t.D), 1, "un albero sulla strada");
        }

        [Test]
        public void Tiles_join_without_steps()
        {
            var home = Land.Find("gormash");
            int i = (int)(home.X / MapLand.Tile), j = (int)(home.D / MapLand.Tile), n = MapChunk.Side;
            MapChunk a = Land.Chunk(i, j), b = Land.Chunk(i + 1, j);
            Assert.AreEqual(MapChunk.Pixels * MapChunk.Pixels, a.Colors.Length);
            for (var k = 0; k < n; k++) Assert.AreEqual(a.Height[k * n + n - 1], b.Height[k * n], 0.02f);
        }

        [Test]
        public void The_web_is_one_and_stays_on_conquered_land()
        {
            var web = new MapWeb(Land);
            var owned = new List<string> { "gormash" };
            web.Update(0, owned);
            Assert.Greater(web.StrandCount, 100);
            var near = Land.Sites.Where(s => s.Id != "gormash").OrderBy(s => MapLand.Dist(s.X - Land.Find("gormash").X, s.D - Land.Find("gormash").D)).Take(9).ToList();
            var t = 1f;
            foreach (var s in near)
            {
                owned.Add(s.Id);
                web.Update(t += 60, owned);
                Assert.IsTrue(web.Single, "la rete si è spezzata prendendo " + s.Id);
                Assert.AreEqual(0, web.Outside, "fili fuori dalle zone prendendo " + s.Id);
                Assert.AreEqual("gormash", web.Cores[0]);
            }
            foreach (var s in near.Where(s => s.Town)) CollectionAssert.Contains(web.Cores, s.Id);
        }

        [Test]
        public void The_web_grows_from_the_nearest_town()
        {
            var web = new MapWeb(Land);
            web.Update(0, new[] { "gormash" });
            Assert.AreEqual(1, web.Grown("gormash"));
            web.Update(1, new[] { "gormash", "urthar" });
            Assert.AreEqual(0, web.Grown("urthar"));
            for (var t = 1f; t < 20; t += 0.1f) web.Update(t, new[] { "gormash", "urthar" });
            Assert.AreEqual(1, web.Grown("urthar"));
            for (var t = 20f; t < 30; t += 0.1f) web.Update(t, new[] { "gormash" });
            Assert.AreEqual(0, web.Grown("urthar"));
        }

        [Test]
        public void Without_conquests_there_is_no_web()
        {
            var web = new MapWeb(Land);
            web.Update(0, Array.Empty<string>());
            var strands = new MapStrands();
            web.Draw(0.1f, Array.Empty<MapWeb.Walker>(), strands);
            Assert.AreEqual(0, strands.Count);
        }

        [Test]
        public void The_thread_shows_the_road_walked()
        {
            var way = Land.Walk("gormash", "urthar");
            var trail = new MapTrail();
            trail.Follow(new[] { way }, way.Length / 2);
            Assert.AreEqual(way.Length / 2 / MapTrail.Gap, trail.Count, 3);
            for (var i = 0; i < trail.Count; i++) Assert.Less(Enumerable.Range(0, way.X.Length).Min(k => MapLand.Dist(way.X[k] - trail[i].x, way.D[k] - trail[i].d)), 0.3f);
            trail.Reach(way.X[0] + 200, 0, way.D[0]);
            Assert.AreEqual(1, trail.Count);
        }
    }
}
