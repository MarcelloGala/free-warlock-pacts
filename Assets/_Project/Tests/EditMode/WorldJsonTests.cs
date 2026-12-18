using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class WorldJsonTests
    {
        private const string Json = @"{
 ""size"": [480, 335],
 ""kingdoms"": [ { ""id"": ""salici"", ""name"": ""Regno dei Salici"", ""race"": ""elfi"", ""color"": ""#66c2a5"" } ],
 ""sites"": [
  { ""id"": ""valcorna"", ""name"": ""Valcorna"", ""type"": ""capitale"", ""kind"": ""Citta"", ""kingdom"": ""salici"", ""race"": ""elfi"", ""x"": 100, ""y"": 50.5, ""danger"": 12 },
  { ""id"": ""cripte"", ""name"": ""Cripte"", ""type"": ""dungeon"", ""kingdom"": ""selvagge"", ""race"": ""nessuna"", ""x"": 120, ""y"": 60 },
  { ""id"": ""isola"", ""name"": ""Isola d'\u00e8"", ""type"": ""porto"", ""kind"": ""Porto"", ""kingdom"": ""salici"", ""race"": ""elfi"", ""x"": 300, ""y"": 200 }
 ],
 ""roads"": [ [""valcorna"", ""cripte""], [""valcorna"", ""isola"", true], [""valcorna"", ""nessuno""] ]
}";

        [Test]
        public void LoadsSitesKingdomsAndRoads()
        {
            var map = WorldMap.FromJson(Json, 2f);
            Assert.AreEqual(3, map.Regions.Count);
            Assert.AreEqual(960, map.Width);
            var v = map.Get("valcorna");
            Assert.AreEqual(200, v.X);
            Assert.AreEqual(101, v.Y);
            Assert.IsTrue(v.IsCapital);
            Assert.AreEqual("elfi", v.Race);
            Assert.AreEqual(RegionKind.Cripta, map.Get("cripte").Kind, "senza kind si deduce dal tipo");
            Assert.AreEqual("Isola d'è", map.Get("isola").Name);
            Assert.IsTrue(map.IsSeaRoad("isola", "valcorna"));
            Assert.IsFalse(map.IsSeaRoad("valcorna", "cripte"));
            Assert.AreEqual(2, map.Roads.Count, "le strade verso luoghi sconosciuti si scartano");
            Assert.IsTrue(map.IsConnected());
            Assert.AreEqual("elfi", map.Kingdom("salici").Race);
        }

        [Test]
        public void StoryRunsOnALoadedMapAndHeroesTakeTheRace()
        {
            var full = WorldMap.CreateDefault();
            // Stessa mappa di prova, ma passata dal JSON con le razze.
            var sites = string.Join(",", full.Regions.Select(r => $"{{\"id\":\"{r.Id}\",\"name\":\"{r.Name}\",\"kind\":\"{r.Kind}\",\"type\":\"citta\",\"race\":\"nani\",\"kingdom\":\"k\",\"x\":{r.X / 2},\"y\":{r.Y / 2}}}"));
            var roads = string.Join(",", full.Roads.Select(r => $"[\"{r.a}\",\"{r.b}\"]"));
            var map = WorldMap.FromJson($"{{\"size\":[800,500],\"sites\":[{sites}],\"roads\":[{roads}]}}", 2f);
            var s = Session.Create(new SessionSetup { seed = 9, world = "mondo" }, null, map);
            s.ChooseCandidate(0);
            Assert.AreEqual("nani", s.Sim.PlayerWarlock.Race);
            for (var t = 0; t < 12 * 60; t++) s.Sim.Tick();
            Assert.IsTrue(s.Sim.State.Alive.Where(h => !h.IsHunter).All(h => h.Race == "nani"));
        }
    }
}
