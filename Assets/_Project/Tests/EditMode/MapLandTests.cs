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
        private static MapLand Land => _land ??= new MapLand(WorldMap.FromJson(File.ReadAllText(WorldJson()), 2));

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
            var bad = new List<string>();
            foreach (var r in Land.Roads.Where(r => !r.Sea))
            {
                var way = Land.Walk(r.A.Id, r.B.Id);
                for (var i = 0; i < way.X.Length; i++)
                    if (Land.Cost(way.X[i], way.D[i]) >= MapLand.Blocked)
                    {
                        bad.Add($"{r.A.Id} > {r.B.Id} a {way.Run[i]:0.0} di {way.Length:0.0}");
                        break;
                    }
            }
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
            foreach (var s in Land.Sites)
            {
                var spots = Land.Spots(s);
                Assert.GreaterOrEqual(spots.Count, 4, s.Id);
                foreach (var p in spots) Assert.Less(Land.Cost(p.X, p.D), MapLand.Blocked, s.Id);
            }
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
