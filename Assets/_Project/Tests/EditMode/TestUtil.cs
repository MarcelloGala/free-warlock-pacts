using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;

namespace FreeWarlockPacts.Tests
{
    internal static class TestUtil
    {
        public static Simulation NewSim(int seed = 7) => Simulation.NewGame(seed);

        public static Hero PlayerWarlock(Simulation sim) => sim.State.WarlocksOf(sim.State.Player.Id).First();

        public static void LevelTo(Hero h, int level)
        {
            while (h.Level < level)
            {
                h.Xp = Hero.XpForNextLevel(h.Level);
                h.TryLevelUp();
            }
        }

        public static void RunDays(Simulation sim, int days)
        {
            for (var i = 0; i < days * FreeWarlockPacts.Core.World.Calendar.TicksPerDay; i++) sim.Tick();
        }
    }
}
