using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Spese del tardo gioco: avamposti potenziati, prezzo del Rito Finale, più warlock nel Racconto.</summary>
    public class OutpostTests
    {
        private static Session Story(int seed = 5)
        {
            var s = Session.Create(new SessionSetup { seed = seed });
            s.ChooseCandidate(0);
            TestUtil.ChooseAllLevelCards(s);
            return s;
        }

        [Test]
        public void FortifyingAnOutpostRaisesWallsAndGarrisonForAPrice()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var r = sim.State.Map.Regions.First(x => x.Category == ZoneCategory.Villaggio);
            Assert.IsNotNull(s.Do(Command.Fortify(r.Id)), "non si potenzia una zona non tua");

            r.OwnerLordId = player.Id;
            var walls = Simulation.Walls(r);
            var garrison = Simulation.BaseGarrison(r);
            player.Power = 1000;
            var cost = sim.OutpostCost(r);
            Assert.IsNull(s.Do(Command.Fortify(r.Id)));
            Assert.AreEqual(1000 - cost, player.Power);
            Assert.AreEqual(walls + 1, Simulation.Walls(r));
            Assert.Greater(Simulation.BaseGarrison(r), garrison);
            Assert.Greater(sim.OutpostCost(r), cost, "il livello dopo costa di più");

            while (sim.OutpostCost(r) > 0) Assert.IsNull(s.Do(Command.Fortify(r.Id)));
            Assert.AreEqual(Balance.Current.outpostMaxLevel, r.Fortification);
            Assert.IsNotNull(s.Do(Command.Fortify(r.Id)), "oltre il massimo non si va");
        }

        [Test]
        public void TheFinalRiteWaitsForItsPrice()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            foreach (var seal in player.Seals) seal.Completed = true;
            player.Power = 0;
            foreach (var p in sim.State.Parties.ToList()) sim.Disband(p, "test");
            for (var t = 0; t < Calendar.TicksPerDay * 2; t++) sim.Tick();
            Assert.IsFalse(sim.State.Ritual.HasValue && sim.State.Ritual.Value.lordId == player.Id, "senza il Potere il Rito non parte");

            player.Power = sim.RitualCost(player) + 50;
            for (var t = 0; t < Calendar.TicksPerDay * 3 && !sim.State.Ritual.HasValue; t++) sim.Tick();
            Assert.IsTrue(sim.State.Ritual.HasValue && sim.State.Ritual.Value.lordId == player.Id);
            Assert.Less(player.Power, 60 + 20, "il Rito si paga");
        }

        [Test]
        public void StoryGripGrowsBeyondOneWarlock()
        {
            var s = Story();
            var player = s.Sim.State.Player;
            Assert.AreEqual(Balance.Current.storyGripBase, player.Grip);
            player.Earn(Core.Lords.Lord.GripThresholds[0], "test");
            Assert.AreEqual(Balance.Current.storyGripBase + 1, player.Grip);
            var first = s.Sim.OfferCost(null);
            Assert.Greater(first, Balance.Current.offerBase + Balance.Current.offerPerLevel, "ogni warlock in più rende caro il patto successivo");
        }
    }
}
