using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Core.Simulation;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Scorte: il Potere diventa mostri che seguono un warlock, combattono con lui e costano ogni giorno.</summary>
    public class EscortTests
    {
        private static Session Story(int seed = 5)
        {
            var s = Session.Create(new SessionSetup { seed = seed });
            s.ChooseCandidate(0);
            TestUtil.ChooseAllLevelCards(s);
            return s;
        }

        [Test]
        public void HiringAnEscortCostsPowerAndRespectsTheCap()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var hero = sim.State.WarlocksOf(player.Id).First();
            player.Power = 1000;
            var cap = sim.EscortCap(player);
            for (var i = 0; i < cap; i++) Assert.IsNull(s.Do(Command.Escort(hero.Id, 0)));
            Assert.AreEqual(1000 - cap * sim.SummonCost(player.Id, SummonKind.Get(0)), player.Power);
            Assert.IsNotNull(s.Do(Command.Escort(hero.Id, 0)), "oltre il limite del grado non si va");

            player.Renown = Balance.Current.renownTiers[Balance.Current.renownTiers.Length - 1];
            Assert.Greater(sim.EscortCap(player), cap, "salendo di grado le scorte crescono");
            Assert.IsNull(s.Do(Command.Escort(hero.Id, 0)));

            var m = sim.EscortsOf(hero.Id).First();
            Assert.IsNull(s.Do(Command.Dismiss(m.Id)));
            Assert.IsFalse(sim.EscortsOf(hero.Id).Contains(m));
        }

        [Test]
        public void EscortsCostUpkeepAndLeaveWhenUnpaid()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var hero = sim.State.WarlocksOf(player.Id).First();
            player.Renown = Balance.Current.renownTiers[Balance.Current.renownTiers.Length - 1];
            player.Power = 1000;
            Assert.IsNull(s.Do(Command.Escort(hero.Id, 3)));
            Assert.IsNull(s.Do(Command.Escort(hero.Id, 0)));
            Assert.AreEqual(Balance.At(Balance.Current.escortUpkeep, 3) + Balance.At(Balance.Current.escortUpkeep, 0), sim.EscortUpkeep(player));

            player.Power = 0;
            var day = sim.State.Day;
            while (sim.State.Day < day + 2) sim.Tick();
            Assert.AreEqual(1, sim.EscortsOf(hero.Id).Count(), "senza Potere se ne va la scorta più cara");
            Assert.AreEqual(0, sim.EscortsOf(hero.Id).First().Kind);
        }

        [Test]
        public void EscortsFightOnThePartySide()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var hero = sim.State.WarlocksOf(player.Id).First();
            player.Power = 1000;
            Assert.IsNull(s.Do(Command.Escort(hero.Id, 1)));
            Battle battle = null;
            for (var t = 0; t < Calendar.TicksPerDay * 120 && battle == null; t++)
            {
                sim.Tick();
                foreach (var p in sim.State.Altar.Open.ToList()) s.Do(Command.Answer(p.Id, PrayerAnswer.Concedi, 0, 0));
                var party = hero.PartyId == null ? null : sim.State.Party(hero.PartyId);
                if (party?.Battle != null) battle = party.Battle;
            }
            Assume.That(battle, Is.Not.Null, "il warlock non ha combattuto");
            Assert.IsTrue(battle.PartySide.Any(c => !c.IsHero), "la scorta combatte dalla parte del warlock");
        }
    }
}
