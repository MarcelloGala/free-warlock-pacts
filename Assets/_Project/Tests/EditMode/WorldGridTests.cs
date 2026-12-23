using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class WorldGridTests
    {
        [Test]
        public void RleRoundTrips()
        {
            var values = new byte[] { 0, 0, 0, 5, 63, 63, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 1 };
            var text = WorldGrid.Encode(values);
            Assert.AreEqual("A3F/2M11B", text);
            CollectionAssert.AreEqual(values, WorldGrid.Decode(text, values.Length));
            Assert.Throws<System.FormatException>(() => WorldGrid.Decode(text, values.Length + 1));
        }

        /// <summary>Due isole: a sinistra pianura e bosco divisi da una catena montuosa, a destra un'isola senza luoghi.</summary>
        private static WorldGrid TwoIslands()
        {
            var g = new WorldGrid(30, 10);
            g.Biomes.Add(new BiomeDef { Id = "mare", Habitat = RegionKind.Porto });
            g.Biomes.Add(new BiomeDef { Id = "prateria", Habitat = RegionKind.Valle });
            g.Biomes.Add(new BiomeDef { Id = "bosco", Trees = "latifoglia", Habitat = RegionKind.Bosco });
            for (var y = 1; y < 9; y++)
            for (var x = 1; x < 30; x++)
            {
                if (x >= 20 && x <= 22) continue; // stretto di mare
                var i = y * 30 + x;
                g.Height[i] = 20;
                g.Biome[i] = (byte)(x < 10 ? 1 : 2);
                if (x == 10) g.Height[i] = 45; // montagne
            }
            return g;
        }

        [Test]
        public void ProvincesFollowTheLandAndStopAtTheSea()
        {
            var g = TwoIslands();
            g.ComputeProvinces(new List<(string, int, int)> { ("ovest", 3, 4), ("est", 16, 4) });
            Assert.AreEqual(0, g.Province[4 * 30 + 5]);
            Assert.AreEqual(1, g.Province[4 * 30 + 15]);
            Assert.AreEqual(-1, g.Province[4 * 30 + 25], "l'isola senza luoghi non è di nessuno");
            Assert.AreEqual(-1, g.Province[0], "il mare non è una provincia");
            Assert.AreEqual(0, g.SeaProvince[0], "ma la nebbia sa a chi è vicino");
            // Le montagne costano: il confine sta dietro di loro, non a metà strada.
            Assert.AreEqual(1, g.Province[4 * 30 + 10]);
            var (biome, rugged, cells) = g.ProvinceSummary(1);
            Assert.AreEqual(2, biome);
            Assert.Greater(cells, 0);
            Assert.Greater(rugged, 0f);
        }

        [Test]
        public void VillagesTakeTheirMonstersFromTheLandscape()
        {
            Assert.AreEqual(RegionKind.Bosco, WorldMap.HabitatFor(RegionKind.Valle, RegionKind.Bosco, 0.1f));
            Assert.AreEqual(RegionKind.Monti, WorldMap.HabitatFor(RegionKind.Valle, RegionKind.Valle, 0.5f));
            Assert.AreEqual(RegionKind.Cripta, WorldMap.HabitatFor(RegionKind.Cripta, RegionKind.Bosco, 0.9f));
            Assert.AreEqual(RegionKind.Citta, WorldMap.HabitatFor(RegionKind.Citta, RegionKind.Palude, 0f));
        }

        private static string WorldJson()
        {
            var dir = TestContext.CurrentContext.TestDirectory;
            for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "Assets", "_Project", "Resources", "Map", "world.json");
                if (File.Exists(p)) return File.ReadAllText(p);
            }
            return null;
        }

        [Test]
        public void TheWorldMapHasAGridAndEverySiteAProvince()
        {
            var json = WorldJson();
            if (json == null) Assert.Ignore("world.json non trovato");
            var map = WorldMap.FromJson(json, 1f);
            var g = map.Grid;
            Assert.IsNotNull(g);
            Assert.AreEqual(14, g.Biomes.Count);
            foreach (var r in map.Regions)
                Assert.IsNotEmpty(r.Biome, $"{r.Name} senza provincia");
            var terrain = TerrainPainter.Paint(g);
            Assert.AreEqual(g.W * g.H, terrain.Length);
            Assert.IsTrue(terrain.All(c => c >> 24 == 0xff));
            var forest = TerrainPainter.ForestMask(g);
            Assert.Greater(forest.Count(v => v > 0), 1000);
            var kingdoms = TerrainPainter.PaintKingdoms(g, terrain, map.Kingdoms.Select(k => WorldGrid.ParseColor(k.ColorHex)).ToList());
            Assert.AreEqual(terrain.Length, kingdoms.Length);
        }

        [Test]
        public void HdPainterDrawsACropOfTheRealMap()
        {
            var json = WorldJson();
            if (json == null) Assert.Ignore("world.json non trovato");
            var g = WorldMap.FromJson(json, 1f).Grid;
            var img = HdTerrainPainter.Paint(g, new Dictionary<string, PixelImage>(), 100, 100, 40, 30);
            Assert.AreEqual(40 * HdTerrainPainter.Scale, img.W);
            Assert.AreEqual(30 * HdTerrainPainter.Scale, img.H);
            Assert.IsTrue(img.Px.All(c => c >> 24 == 0xff));
            Assert.Greater(img.Px.Distinct().Count(), 50, "texture troppo piatta");
        }

        [Test]
        public void DetailTilesMatchAcrossTheirBorders()
        {
            var json = WorldJson();
            if (json == null) Assert.Ignore("world.json non trovato");
            var g = WorldMap.FromJson(json, 1f).Grid;
            const int S = 24, pad = 4;
            // Due riquadri vicini dipinti con la loro cornice e uno grande che li contiene: dentro devono essere uguali.
            var big = HdTerrainPainter.Paint(g, null, 200 - pad, 150 - pad, 16 + 2 * pad, 8 + 2 * pad, S);
            foreach (var x0 in new[] { 200, 208 })
            {
                var tile = HdTerrainPainter.Paint(g, null, x0 - pad, 150 - pad, 8 + 2 * pad, 8 + 2 * pad, S);
                for (var y = 0; y < 8 * S; y += 7)
                for (var x = 0; x < 8 * S; x += 5)
                    Assert.AreEqual(big.Px[(y + pad * S) * big.W + x + (x0 - 200 + pad) * S], tile.Px[(y + pad * S) * tile.W + x + pad * S], $"pixel {x},{y} del riquadro {x0}");
            }
            Assert.Greater(big.Px.Distinct().Count(), 40, "la mappa dettagliata deve avere più toni");
        }

        [Test]
        public void DetailMapDrawsPathsAndObjectsTheSameInEveryTile()
        {
            var json = WorldJson();
            if (json == null) Assert.Ignore("world.json non trovato");
            var map = WorldMap.FromJson(json, 1f);
            var g = map.Grid;
            // Un albero finto: un quadrato pieno 20x30.
            var tree = new PixelImage(20, 30);
            for (var i = 0; i < tree.Px.Length; i++) tree.Px[i] = 0xff10a010;
            var w = new DetailWorld(g, new Dictionary<string, PixelImage> { ["latifoglia_1"] = tree, ["conifera_1"] = tree });
            foreach (var r in map.Regions) w.Sites.Add(((int)r.X, (int)r.Y, r.SiteType));
            foreach (var (a, b) in map.Roads)
                if (!map.IsSeaRoad(a, b)) w.Paths.Add((map.Get(a).X, map.Get(a).Y, map.Get(b).X, map.Get(b).Y));
            w.Build();
            Assert.Greater(w.PathCell.Count(v => v == 0), 500, "i sentieri occupano celle");
            const int S = DetailPainter.Scale, pad = 4;
            var big = DetailPainter.Paint(w, null, 180 - pad, 80 - pad, 16 + 2 * pad, 8 + 2 * pad);
            Assert.Greater(big.Px.Count(c => c == 0xff10a010), 100, "nel bosco ci sono alberi");
            foreach (var x0 in new[] { 180, 188 })
            {
                var tile = DetailPainter.Paint(w, null, x0 - pad, 80 - pad, 8 + 2 * pad, 8 + 2 * pad);
                for (var y = 0; y < 8 * S; y += 7)
                for (var x = 0; x < 8 * S; x += 5)
                    Assert.AreEqual(big.Px[(y + pad * S) * big.W + x + (x0 - 180 + pad) * S], tile.Px[(y + pad * S) * tile.W + x + pad * S], $"pixel {x},{y} del riquadro {x0}");
            }
        }

        [Test]
        public void PassoCortoAllIncrocioNonFermaLaScena()
        {
            // Un tick intero, un incrocio (resta solo un pezzetto), due tick insieme con una curva in mezzo, nessun movimento.
            Assert.AreEqual(1.8f, SmoothWalk.WholeSteps(1.8f, 1.8f), 1e-4f);
            Assert.AreEqual(1.8f, SmoothWalk.WholeSteps(0.05f, 1.8f), 1e-4f);
            Assert.AreEqual(3.6f, SmoothWalk.WholeSteps(3.1f, 1.8f), 1e-4f);
            Assert.AreEqual(3.6f, SmoothWalk.WholeSteps(3.6004f, 1.8f), 1e-4f);
            Assert.AreEqual(0f, SmoothWalk.WholeSteps(0f, 1.8f));
        }

        [Test]
        public void TravelSceneryChunksMatchAndPutLowObjectsInFront()
        {
            var json = WorldJson();
            if (json == null) Assert.Ignore("world.json non trovato");
            var map = WorldMap.FromJson(json, 1f);
            var tree = new PixelImage(20, 30);
            for (var i = 0; i < tree.Px.Length; i++) tree.Px[i] = 0xff10a010;
            var objs = new Dictionary<string, PixelImage>();
            foreach (var n in new[] { "latifoglia_1", "latifoglia_2", "latifoglia_3", "latifoglia_4", "betulla_1", "betulla_2", "quercia_1", "quercia_2", "conifera_1", "conifera_2", "conifera_3", "conifera_4" }) objs[n] = tree;
            var w = new DetailWorld(map.Grid, objs).Build();
            var forest = map.Regions.First(r => r.Biome == "bosco");
            var scenery = TravelScenery.For(w, (int)forest.X, (int)forest.Y);
            Assert.AreEqual(TravelScenery.KeyFor(map.Grid, (int)forest.X, (int)forest.Y), scenery.Key);
            const int S = DetailPainter.Scale;
            // Due pezzi uno accanto all'altro sono uguali al pezzo doppio: niente cuciture.
            var a = scenery.Paint(3);
            var b = scenery.Paint(4);
            var both = scenery.PaintRange(TravelScenery.Pad + 3 * TravelScenery.Chunk, 2 * TravelScenery.Chunk);
            var cw = TravelScenery.Chunk * S;
            for (var y = 0; y < both.back.H; y += 3)
                for (var x = 0; x < cw; x += 2)
                {
                    Assert.AreEqual(both.back.Px[y * both.back.W + x], a.back.Px[y * cw + x], $"pezzo 3, {x},{y}");
                    Assert.AreEqual(both.back.Px[y * both.back.W + cw + x], b.back.Px[y * cw + x], $"pezzo 4, {x},{y}");
                    Assert.AreEqual(both.front.Px[y * both.front.W + cw + x], b.front.Px[y * cw + x], $"davanti, pezzo 4, {x},{y}");
                }
            // Nel bosco ci sono alberi dietro e davanti; davanti solo sotto il sentiero.
            var backTrees = 0; var frontTrees = 0;
            for (var k = 0; k < 6; k++)
            {
                var (back, front) = scenery.Paint(k);
                backTrees += back.Px.Count(c => c == 0xff10a010);
                frontTrees += front.Px.Count(c => c == 0xff10a010);
                var top = (int)(TravelScenery.PathRow * S) - 30;
                for (var y = 0; y < top; y++)
                    for (var x = 0; x < front.W; x += 3)
                        Assert.AreEqual(0u, front.Px[y * front.W + x] >> 24, $"sopra il sentiero niente davanti ({k}: {x},{y})");
            }
            Assert.Greater(backTrees, 0);
            Assert.Greater(frontTrees, 0);
            // Pezzi fuori dal giro: si ricomincia.
            Assert.IsTrue(scenery.Paint(-1).back.Px.SequenceEqual(scenery.Paint(TravelScenery.Chunks - 1).back.Px));
        }

        [TestCase(1f)]
        [TestCase(0.5f)]
        [TestCase(0.25f)]
        public void SmoothWalkKeepsASteadyPace(float tick)
        {
            // La simulazione avanza a scalini, uno per tick; i frame e l'arrivo degli scalini non sono mai del tutto regolari.
            var walk = new SmoothWalk();
            var rng = new System.Random(5);
            const float step = 1.8f;
            float target = 0f, clock = 0f, time = 0f, last = walk.Advance(0f, 0f), min = float.MaxValue, max = 0f;
            while (time < 20f)
            {
                var dt = 1f / 60f * (0.8f + 0.4f * (float)rng.NextDouble());
                time += dt;
                clock += dt;
                if (clock >= tick) { clock -= tick; target += step; }
                var now = walk.Advance(target, dt);
                Assert.That(now, Is.InRange(last, target));
                if (time > 6f)
                {
                    min = Math.Min(min, (now - last) / dt);
                    max = Math.Max(max, (now - last) / dt);
                }
                last = now;
            }
            Assert.That(min, Is.GreaterThan(step / tick * 0.9f));
            Assert.That(max, Is.LessThan(step / tick * 1.1f));

            // Il mondo si ferma: la compagnia arriva dove deve e resta lì.
            for (var i = 0; i < 600; i++) last = walk.Advance(target, 1f / 60f);
            Assert.That(last, Is.EqualTo(target).Within(0.02f));
        }

        [Test]
        public void DioramaChunksMatchAndKeepThePathFree()
        {
            var json = WorldJson();
            if (json == null) Assert.Ignore("world.json non trovato");
            var map = WorldMap.FromJson(json, 1f);
            foreach (var region in map.Regions.GroupBy(r => r.Biome).Select(g => g.First()))
            {
                var dio = Diorama.For(map.Grid, (int)region.X, (int)region.Y);
                Assert.AreEqual(TravelScenery.KeyFor(map.Grid, (int)region.X, (int)region.Y), dio.Key);
                for (var k = -2; k < 3; k++)
                {
                    var c = dio.Build(k);
                    float x0 = k * Diorama.ChunkWidth, x1 = x0 + Diorama.ChunkWidth;
                    Assert.AreEqual(Diorama.ChunkWidth * Diorama.Texels, c.Ground.W);
                    Assert.AreEqual(c.Top.Pos.Count, c.Top.Normal.Count);
                    Assert.AreEqual(c.Top.Pos.Count / 3, c.Top.Uv.Count / 2);
                    Assert.AreEqual(c.Sides.Pos.Count, c.Sides.Normal.Count);
                    Assert.AreEqual(c.Water.Pos.Count / 3, c.Water.Uv.Count / 2);
                    // Ogni pezzo tiene le sue cose: niente doppioni tra vicini.
                    Assert.IsTrue(c.Props.All(p => p.X >= x0 && p.X < x1), $"{dio.Key} {k}");
                    // Nessun oggetto dove cammina la compagnia, e tutti appoggiati a terra e fuori dall'acqua.
                    Assert.IsTrue(c.Props.All(p => System.Math.Abs(p.D - Diorama.PathD(p.X)) > 1f), $"{dio.Key} {k}");
                    Assert.IsTrue(c.Props.All(p => System.Math.Abs(p.Y - dio.Height(p.X, p.D)) < 0.001f && !dio.IsWater(p.X, p.D)), $"{dio.Key} {k}");
                    // Davanti alla compagnia solo cose basse.
                    Assert.IsFalse(c.Props.Any(p => p.D > Diorama.PathD(p.X) && (p.Name.StartsWith("latifoglia") || p.Name.StartsWith("conifera") || p.Name.StartsWith("quercia"))));
                    // Il sentiero è in piano e i ponti ci sono dove passa l'acqua.
                    for (var x = x0; x < x1; x += 0.25f)
                    {
                        Assert.IsTrue(dio.IsWater(x, Diorama.PathD(x)) == dio.Height(x, Diorama.PathD(x)) < 0f);
                        if (dio.IsWater(x, Diorama.PathD(x))) Assert.Greater(dio.WalkHeight(x), 0.1f, $"{dio.Key} ponte a {x}");
                    }
                    // Stesso posto, stesso paesaggio.
                    var again = dio.Build(k);
                    Assert.IsTrue(again.Ground.Px.SequenceEqual(c.Ground.Px));
                    Assert.AreEqual(c.Props.Count, again.Props.Count);
                }
            }
        }

        [Test]
        public void BattleBackdropKeepsTheFieldFreeAndPutsLowObjectsInFront()
        {
            var json = WorldJson();
            if (json == null) Assert.Ignore("world.json non trovato");
            var map = WorldMap.FromJson(json, 1f);
            var tree = new PixelImage(20, 30);
            for (var i = 0; i < tree.Px.Length; i++) tree.Px[i] = 0xff10a010;
            var objs = new Dictionary<string, PixelImage>();
            foreach (var n in new[] { "latifoglia_1", "latifoglia_2", "latifoglia_3", "latifoglia_4", "betulla_1", "betulla_2", "quercia_1", "quercia_2", "conifera_1", "conifera_2", "conifera_3", "conifera_4" }) objs[n] = tree;
            var w = new DetailWorld(map.Grid, objs).Build();
            var forest = map.Regions.First(r => r.Biome == "bosco");
            var b = BattleBackdrop.Build(w, (int)forest.X, (int)forest.Y, 2f);
            Assert.AreEqual(24, b.Cols);
            Assert.AreEqual(b.Image.W, b.Front.W);
            Assert.IsTrue(b.Image.Px.Any(c => c == 0xff10a010), "alberi dietro");
            Assert.IsTrue(b.Front.Px.Any(c => c == 0xff10a010), "alberi davanti");
            // Il centro del campo è libero da oggetti, davanti e dietro.
            for (var y = (int)(b.Image.H * 0.5f); y < (int)(b.Image.H * 0.62f); y++)
                for (var x = (int)(b.Image.W * 0.4f); x < (int)(b.Image.W * 0.6f); x++)
                {
                    Assert.AreNotEqual(0xff10a010u, b.Image.Px[y * b.Image.W + x]);
                    Assert.AreEqual(0u, b.Front.Px[y * b.Front.W + x] >> 24);
                }
        }

        [Test]
        public void FogLiftsWhereThePlayersWarlocksGo()
        {
            var json = WorldJson();
            if (json == null) Assert.Ignore("world.json non trovato");
            var map = WorldMap.FromJson(json, 1600f / 480f);
            var s = Session.Create(new SessionSetup { seed = 3, world = "mondo" }, null, map);
            s.ChooseCandidate(0);
            s.Sim.Tick();
            var known = s.Sim.State.Discovered.Count;
            Assert.Greater(known, 0);
            Assert.Less(known, map.Regions.Count, "all'inizio non si vede tutto");
            Assert.IsTrue(s.Sim.IsDiscovered(s.Sim.PlayerWarlock.RegionId));
            for (var t = 0; t < 12 * 120; t++) s.Sim.Tick();
            Assert.GreaterOrEqual(s.Sim.State.Discovered.Count, known);
        }
    }
}

namespace FreeWarlockPacts.Tests
{
    public class RestStopTests
    {
        [Test]
        public void RestStopsAreNotPlacesToConquerOrAdventure()
        {
            var r = new Region("l", "Locanda «Gallo Nero»", RegionKind.Valle, 0, 0) { SiteType = "locanda" };
            Assert.IsTrue(r.IsRestStop);
            Assert.IsTrue(r.CanRestHere);
            Assert.IsFalse(r.Inhabited);
            var ruin = new Region("r", "Rovine", RegionKind.Rovine, 0, 0) { SiteType = "rovine" };
            Assert.IsFalse(ruin.CanRestHere);
            var map = new WorldMap();
            map.AddRegion(r);
            map.AddRegion(ruin);
            CollectionAssert.AreEqual(new[] { ruin }, map.Places.ToList());
        }

        [Test]
        public void PathsFollowDistanceNotStops()
        {
            // a-b diretta è lunga; a-s1-s2-b passa per due soste ma è più corta.
            var map = new WorldMap();
            map.AddRegion(new Region("a", "A", RegionKind.Valle, 0, 0));
            map.AddRegion(new Region("b", "B", RegionKind.Valle, 100, 0));
            map.AddRegion(new Region("c", "C", RegionKind.Valle, 50, 200));
            map.AddRegion(new Region("s1", "S1", RegionKind.Valle, 33, 1) { SiteType = "capanna" });
            map.AddRegion(new Region("s2", "S2", RegionKind.Valle, 66, 1) { SiteType = "locanda" });
            map.AddRoad("a", "c");
            map.AddRoad("c", "b");
            map.AddRoad("a", "s1");
            map.AddRoad("s1", "s2");
            map.AddRoad("s2", "b");
            CollectionAssert.AreEqual(new[] { "a", "s1", "s2", "b" }, map.Path("a", "b"));
        }
    }
}
