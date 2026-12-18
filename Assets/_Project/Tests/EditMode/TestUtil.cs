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
                h.LevelLocked = false;
                h.Xp = Hero.XpForNextLevel(h.Level);
                h.TryLevelUp();
            }
        }

        /// <summary>Risponde a tutte le scelte di livello aperte del giocatore con la prima carta.</summary>
        public static void ChooseAllLevelCards(Session s)
        {
            for (var guard = 0; guard < 50; guard++)
            {
                var p = s.Sim.State.Altar.Open.FirstOrDefault(x => x.Type == FreeWarlockPacts.Core.Prayers.PrayerType.Crescita);
                if (p == null) return;
                s.Do(Command.Answer(p.Id, FreeWarlockPacts.Core.Prayers.PrayerAnswer.Concedi, 0, 0));
            }
        }

        public static void RunDays(Simulation sim, int days)
        {
            for (var i = 0; i < days * FreeWarlockPacts.Core.World.Calendar.TicksPerDay; i++) sim.Tick();
        }
    }
}
