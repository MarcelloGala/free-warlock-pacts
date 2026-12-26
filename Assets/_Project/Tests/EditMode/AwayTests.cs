using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Le missioni vanno avanti da sole: quali tappe, cosa si legge dalla mappa, e dove sta il gruppo intanto.</summary>
    public class AwayTests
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

        [Test]
        public void OgniCittaDellaMappa_HaLaSuaPianta_ENessunaEUgualeAUnAltra()
        {
            foreach (var r in Map().Regions.Where(r => WorldTrip.IsCity(r) && r.Inhabited && r.Id != WorldTrip.Home)) Assert.That(CityMap.Towns, Does.Contain(r.Id));
            var plans = CityMap.Towns.Select(t => string.Join(" ", CityMap.PlacesOf(t).Select(p => $"{p.Door.X:0.0},{p.Door.D:0.0}"))).ToList();
            Assert.That(plans.Distinct().Count(), Is.EqualTo(plans.Count));
            Assert.That(CityMap.Towns.Select(CityMap.SceneOf).Distinct().Count(), Is.EqualTo(plans.Count));
        }

        [Test]
        public void LeMissioniVannoDaSole_ISogniEIlBozzoloNo()
        {
            foreach (var step in new[] { Steps.Strada, Steps.ScontroStrada, Steps.Fuoco, Steps.Sera, Steps.Bosco, Steps.ScontroBosco, Steps.Capanna, Steps.Ritorno, Steps.Pascoli, Steps.Bivio, Steps.ScontroLavoro, Steps.Cripta, Steps.ScontroSalone, Steps.Agguato, Steps.Assalto, Steps.VotoMondo, Steps.Gormash, Steps.Lettera })
                Assert.That(Away.Goes(step), Is.True, step);
            foreach (var step in new[] { Steps.Risveglio, Steps.Scontro, Steps.Sogno, Steps.Poteri, Steps.SognoMondo, Steps.SognoPatto, Steps.Mondo, Steps.Cammino, Steps.VersoBosco, Steps.DalLavoro })
                Assert.That(Away.Goes(step), Is.False, step);
        }

        [Test]
        public void ArrivatiAlBosco_RestanoLì_FinchéNonTornano()
        {
            var s = PhaseOneState.New(1);
            var trip = new WorldTrip(s, Map());
            Assert.That(trip.Position().stop, Is.Zero, "anche senza una strada fatta stanno da qualche parte");
            s.GoTo(Steps.VersoBosco);
            string next = null;
            for (var i = 0; i < 5000 && next == null; i++)
            {
                trip.Walk(0);
                next = trip.Walk(0.5f);
            }
            Assert.That(next, Is.EqualTo(Steps.Bosco));
            s.GoTo(next);
            var (x, y, _) = trip.Position();
            var home = trip.Map.Get(WorldTrip.Home);
            Assert.That(System.Math.Abs(x - home.X) + System.Math.Abs(y - home.Y), Is.GreaterThan(1));
            s.GoTo(Steps.DalBosco);
            var (backX, backY, _) = trip.Position();
            Assert.That((backX, backY), Is.EqualTo((x, y)), "si riparte da dove si era");
        }

        [Test]
        public void SiEntraNelLuogoInCuiSono_EPerStradaNo()
        {
            var s = PhaseOneState.New(1);
            var trip = new WorldTrip(s, Map());
            s.GoTo(Steps.Gormash);
            Assert.That(Away.Where(trip).Id, Is.EqualTo(WorldTrip.Home));
            s.GoTo(Steps.VersoBosco);
            for (var i = 0; i < 20; i++) trip.Walk(0.5f);
            Assert.That(Away.Where(trip), Is.Null, "camminano");
            while (s.step == Steps.VersoBosco)
                if (trip.Walk(0.5f) is { } next) s.GoTo(next);
            Assert.That(Away.Where(trip), Is.Null, "il bosco non è un luogo della mappa");
            var world = new WorldTrip(PhaseOneState.New(2), Map());
            world.S.GoTo(Steps.Mondo);
            world.Open();
            Assert.That(Away.Where(world).Id, Is.EqualTo(WorldTrip.Home));
        }

        [Test]
        public void OgniLuogoHaLaSuaScena_EDiCosaParlare()
        {
            var s = PhaseOneState.New(1);
            var pair = new[] { Cast.Fosco, Cast.Ottavia };
            foreach (var r in Map().Regions)
            foreach (var hour in new[] { 3f, 12, 22 })
            {
                var place = Visits.Place(r, hour);
                Assert.That(CityMap.KindOf(place) == "locanda" || place == "gormash" || place == CityMap.SceneOf(r.Id) && WorldTrip.IsCity(r) || Arena.Of(place) != null, $"{r.Name}: {place}");
                Assert.That(place != "gormash" || r.Id == WorldTrip.Home);
                Assert.That(File.Exists(Path.Combine(Resources(), "Luoghi", CityMap.KindOf(place) + ".bytes")), place);
                var spot = Visits.Talk(r, place, hour, false);
                spot.Present = pair;
                Assert.That(new Chatter(s, new FreeWarlockPacts.Core.Util.SeededRandom(1)).Next(spot)?.Who.Count, Is.EqualTo(2), $"{r.Name}, {place}");
            }
            var band = Visits.Talk(Map().Get(WorldTrip.Home), "paesino", 12, true);
            foreach (var lead in new[] { Candidates.Isotta, Candidates.Grumo, Candidates.Pepita, Candidates.Corvino })
            {
                band.Present = new[] { lead, "zanna", "baldo" };
                Assert.That(new Chatter(s, new FreeWarlockPacts.Core.Util.SeededRandom(1)).Next(band)?.Who.Count, Is.EqualTo(2), lead);
            }
        }

        private static string Resources()
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project", "Resources"))) return Path.Combine(d.FullName, "Assets", "_Project", "Resources");
            return "";
        }

        /// <summary>A spasso nessuno finisce dentro qualcosa o addosso a un altro quando si ferma, e chi parla sta fermo.</summary>
        [TestCase("paesino")]
        [TestCase("santuario")]
        [TestCase("cripta")]
        [TestCase("bosco")]
        [TestCase("strada")]
        [TestCase("porta")]
        public void ASpasso_StannoComodi(string place)
        {
            for (var seed = 1; seed < 6; seed++)
            {
                var walk = new Visits.Walkabout(place, new[] { "a", "b", "c" }, seed);
                float moved = 0;
                for (var i = 0; i < 6000; i++)
                {
                    var before = walk.People.Select(p => p.At).ToList();
                    walk.Tick(0.05f, _ => false);
                    for (var k = 0; k < 3; k++)
                    {
                        var p = walk.People[k];
                        moved += p.At.To(before[k]);
                        Assert.That(p.At.To(before[k]), Is.LessThan(0.2f), "niente salti");
                        // Camminando si può sfiorare uno spigolo; fermi no.
                        if (p.Walking)
                        {
                            Assert.That(Enumerable.Range(0, 8).Any(a => !Standing.Inside(place, new Spot(p.At.X + 0.22f * (float)System.Math.Cos(a * 0.785), p.At.D + 0.22f * (float)System.Math.Sin(a * 0.785)))), $"{place} {p.At.X} {p.At.D}");
                            continue;
                        }
                        Assert.That(Standing.Inside(place, p.At), Is.False, $"{place} {p.At.X} {p.At.D}");
                        foreach (var o in walk.People.Where(o => o != p && !o.Walking)) Assert.That(Standing.Overlap(o.At, p.At), Is.False, place);
                    }
                }
                Assert.That(moved, Is.GreaterThan(60), "girano davvero");
                for (var i = 0; i < 400; i++) walk.Tick(0.05f, _ => true);
                var still = walk.People.Select(p => p.At).ToList();
                walk.Tick(0.05f, _ => true);
                Assert.That(walk.People.Select(p => p.At), Is.EqualTo(still), "chi parla sta fermo");
            }
        }

        [Test]
        public void DallaMappaSiLeggeSempreCosaFanno()
        {
            var s = PhaseOneState.New(1);
            foreach (var step in typeof(Steps).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()).Where(Away.Goes))
            {
                s.step = step;
                Assert.That(Away.Doing(s), Is.Not.Empty.And.Not.Contain("'"), step);
            }
        }
    }
}
