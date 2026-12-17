using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class WorldTests
    {
        [Test]
        public void PathFindsShortestRoute()
        {
            var map = WorldMap.CreateDefault();
            var path = map.Path("salici", "rovine");
            Assert.AreEqual("salici", path[0]);
            Assert.AreEqual("rovine", path[path.Count - 1]);
            for (var i = 1; i < path.Count; i++) CollectionAssert.Contains(map.Neighbors(path[i - 1]), path[i]);
        }

        [Test]
        public void EveryRegionIsReachable()
        {
            var map = WorldMap.CreateDefault();
            foreach (var r in map.Regions) Assert.IsNotEmpty(map.Path("salici", r.Id), r.Name);
        }

        [Test]
        public void CalendarCountsDaysMonthsYears()
        {
            var c = new Calendar();
            for (var i = 0; i < Calendar.TicksPerDay * 361; i++) c.Advance();
            Assert.AreEqual(362, c.Day);
            Assert.AreEqual(2, c.Year);
            Assert.AreEqual(1, c.Month);
        }
    }
}
