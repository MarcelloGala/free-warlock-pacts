using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Gormash governata dopo la conquista: opere, giorni di lavoro, nido e carovana, sulla mappa vera.</summary>
    public class CityTests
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

        private static PhaseOneState Mine(int seed = 1, int power = 50)
        {
            var s = PhaseOneState.New(seed);
            s.level = 5;
            s.power = power;
            Conquest.Plant(s);
            s.Remember(Conquest.Finished);
            return s;
        }

        private static List<string> Pass(PhaseOneState s, float hours, float step = 1)
        {
            var told = new List<string>();
            for (var h = 0f; h < hours; h += step)
            {
                Clock.Pass(s, Math.Min(step, hours - h));
                told.AddRange(City.Tick(s, Map()));
            }
            return told;
        }

        private static void Build(PhaseOneState s, string id)
        {
            Assert.That(City.Order(s, id), Is.True, id);
            Pass(s, City.Find(id).Days * 24 + 1);
            Assert.That(City.Has(s, id), Is.True, id);
        }

        [Test]
        public void BeforeTheConquest_NothingCanBeBuilt()
        {
            var s = PhaseOneState.New(1);
            s.power = 50;
            foreach (var w in City.Works) Assert.That(City.Order(s, w.Id), Is.False);
            Assert.That(s.power, Is.EqualTo(50));
            Assert.That(Pass(s, 500, 20), Is.Empty);
        }

        [Test]
        public void AWork_CostsPower_TakesDays_AndOneAtATime()
        {
            var s = Mine();
            Assert.That(City.Order(s, City.Tower), Is.False, "prima serve la stalla");
            Assert.That(City.Order(s, City.Stable), Is.True);
            Assert.That(s.power, Is.EqualTo(50 - City.Find(City.Stable).Cost));
            Assert.That(City.Order(s, City.Mill), Is.False, "uno alla volta");
            Pass(s, City.Find(City.Stable).Days * 24 - 2);
            Assert.That(City.Has(s, City.Stable), Is.False);
            Assert.That(City.Progress(s), Is.InRange(0.9f, 1f));
            Assert.That(Pass(s, 3).Count, Is.EqualTo(1));
            Assert.That(City.Has(s, City.Stable), Is.True);
            Assert.That(City.Order(s, City.Stable), Is.False, "c'è già");
            s.power = City.Find(City.Mill).Cost - 1;
            Assert.That(City.Order(s, City.Mill), Is.False, "non basta il Potere");
        }

        [Test]
        public void TheNest_GivesMore_OnlyFromWhenTheMillIsDone()
        {
            var s = Mine();
            var before = s.power - City.Find(City.Mill).Cost;
            Assert.That(City.Order(s, City.Mill), Is.True);
            var day = s.day;
            // Tutto il tempo in un colpo solo, come dopo un lungo scontro: conta lo stesso.
            Clock.Pass(s, City.Find(City.Mill).Days * 24);
            City.Tick(s, Map());
            Assert.That(s.power, Is.EqualTo(before + s.day - day));
            Assert.That(Nest.PerDay(s), Is.EqualTo(2));
            (before, day) = (s.power, s.day);
            Pass(s, 72);
            Assert.That(s.power, Is.EqualTo(before + 2 * (s.day - day)));
        }

        [Test]
        public void TheCaravan_WalksOnTheMap_ArrivesAndComesHome()
        {
            var s = Mine(2);
            Build(s, City.Stable);
            Build(s, City.Tower);
            s.city.reached.Clear();
            Pass(s, 24 * 20);
            var near = City.Targets(Map());
            Assert.That(near.Count, Is.EqualTo(City.Reachable));
            Assert.That(near.All(WorldTrip.IsCity), Is.True);
            City.Send(s, Map(), near[2].Id);
            while (!City.Travelling(s) || s.city.caravan.back || s.city.caravan.route.Last() != near[2].Id) Pass(s, 1);
            Region home = Map().Get(WorldTrip.Home);
            var (x, y, _) = City.Position(s, Map());
            Assert.That(Math.Abs(x - home.X) + Math.Abs(y - home.Y), Is.LessThan(12), "parte da casa");
            var steps = 0;
            for (var last = (x, y); !City.Resting(s); steps++)
            {
                Pass(s, 1);
                var (nx, ny, stop) = City.Position(s, Map());
                Assert.That(Math.Abs(nx - last.x) + Math.Abs(ny - last.y), Is.LessThan(3 * WorldTrip.UnitsPerHour), "niente salti");
                Assert.That(stop, Is.InRange(0, s.city.caravan.route.Count - 1));
                Assert.That(City.Caravan(s, Map()), Is.Not.Empty);
                last = (nx, ny);
            }
            Assert.That(steps, Is.GreaterThan(24 * 3), "ci vogliono giorni");
            Assert.That(s.city.reached.Last(), Is.EqualTo(near[2].Id));
            while (City.Travelling(s)) Pass(s, 1);
            Assert.That(s.city.caravan.robbed, Is.False);
        }

        [Test]
        public void OneBigStep_GivesTheSameAsManySmallOnes()
        {
            PhaseOneState Run(float step)
            {
                var s = Mine(5);
                Assert.That(City.Order(s, City.Stable), Is.True);
                Pass(s, 24 * 40, step);
                return s;
            }
            PhaseOneState a = Run(1), b = Run(24 * 40);
            Assert.That(b.power, Is.EqualTo(a.power));
            Assert.That(b.city.reached, Is.EqualTo(a.city.reached));
            Assert.That(b.city.caravan.trips, Is.EqualTo(a.city.caravan.trips));
        }

        [Test]
        public void Robbers_ComeSometimes_AndNeverWithTheTower()
        {
            int robbed = 0, trips = 0;
            for (var seed = 1; seed <= 30; seed++)
            {
                var s = Mine(seed);
                Build(s, City.Stable);
                robbed += Pass(s, 24 * 60, 12).Count(t => t.StartsWith("Hanno derubato"));
                trips += s.city.caravan.trips;
                var safe = Mine(seed);
                Build(safe, City.Stable);
                Build(safe, City.Tower);
                // Il viaggio già cominciato era senza scorta.
                while (City.Travelling(safe)) Pass(safe, 6);
                Assert.That(Pass(safe, 24 * 60, 12).Any(t => t.StartsWith("Hanno derubato")), Is.False);
            }
            Assert.That(robbed / (float)trips, Is.InRange(0.12f, 0.4f));
        }

        [Test]
        public void WithTheGarden_APackageWaitsForTheParty()
        {
            var s = Mine(3);
            Build(s, City.Stable);
            Build(s, City.Tower);
            Build(s, City.Garden);
            s.city.parcels.Clear();
            while (s.city.parcels.Count == 0) Pass(s, 6);
            s.GoTo(Steps.Mondo);
            var trip = new WorldTrip(s, Map());
            Assert.That(trip.Known(), Does.Contain(s.city.reached[0]), "la città si conosce");
            var had = s.Count(Items.Potion);
            var where = s.city.parcels[0];
            s.world.at = where;
            City.Tick(s, Map());
            Assert.That(s.Count(Items.Potion), Is.EqualTo(had + City.Potions));
            Assert.That(s.city.parcels, Does.Not.Contain(where));
        }

        [Test]
        public void InTown_EveryDoorIsStillReached_AroundTheNewBuildings()
        {
            foreach (var a in TownMap.Places)
            foreach (var b in TownMap.Places)
            {
                var path = TownMap.Town.Path(a.Door, b.Door);
                Assert.That(path, Is.Not.Empty);
                Assert.That(path.Last().To(b.Door), Is.LessThan(0.8f), $"{a.Id} -> {b.Id}");
            }
        }
    }
}
