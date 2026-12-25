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
        public void LeMissioniVannoDaSole_ISogniEIlBozzoloNo()
        {
            foreach (var step in new[] { Steps.Strada, Steps.ScontroStrada, Steps.Fuoco, Steps.Sera, Steps.Bosco, Steps.ScontroBosco, Steps.Capanna, Steps.Ritorno, Steps.Pascoli, Steps.Bivio, Steps.ScontroLavoro, Steps.Cripta, Steps.ScontroSalone, Steps.Agguato, Steps.Assalto, Steps.VotoMondo })
                Assert.That(Away.Goes(step), Is.True, step);
            foreach (var step in new[] { Steps.Risveglio, Steps.Scontro, Steps.Gormash, Steps.Sogno, Steps.Poteri, Steps.SognoMondo, Steps.SognoPatto, Steps.Mondo, Steps.Cammino, Steps.VersoBosco, Steps.DalLavoro })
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
