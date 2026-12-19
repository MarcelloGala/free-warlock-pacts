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
        public void UpkeepGrowsWithZonesAndUnpaidZonesRevolt()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var zones = sim.State.Map.Regions.Where(x => x.OwnerLordId == null).Take(7).ToList();
            Assume.That(zones.Count, Is.EqualTo(7));
            foreach (var z in zones.Take(3)) z.OwnerLordId = player.Id;
            var three = sim.ZoneUpkeep(player);
            foreach (var z in zones.Skip(3)) z.OwnerLordId = player.Id;
            Assert.Greater(sim.ZoneUpkeep(player) - three, 4 * Balance.Current.zoneUpkeep, "ogni zona in più costa più della precedente");

            // Mantenimento più alto delle rendite delle zone, così non basta mai.
            var saved = Balance.Current;
            Balance.Current = new Balance { zoneUpkeep = 20 };
            var owned = sim.State.Map.Regions.Count(x => x.OwnerLordId == player.Id);
            for (var d = 0; d < Balance.Current.zoneUnpaidRevolt + 1; d++)
            {
                player.Power = 0;
                for (var t = 0; t < Calendar.TicksPerDay; t++) sim.Tick();
            }
            Assert.Less(sim.State.Map.Regions.Count(x => x.OwnerLordId == player.Id), owned, "senza paga una zona si ribella");
            Balance.Current = saved;
            Assert.IsTrue(sim.State.Events.Any(e => e.Type == "rivolta"));
        }

        [Test]
        public void TheFinalRiteWaitsForItsPrice()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            foreach (var seal in player.Seals) seal.Completed = true;
            player.Renown = Balance.Current.renownTiers[Balance.Current.ritualMinTier];
            player.Power = 0;
            foreach (var p in sim.State.Parties.ToList()) sim.Disband(p, "test");
            for (var t = 0; t < Calendar.TicksPerDay * 2; t++) sim.Tick();
            Assert.IsFalse(sim.State.Ritual.HasValue && sim.State.Ritual.Value.lordId == player.Id, "senza il Potere il Rito non parte");

            player.Power = sim.RitualCost(player) + 50;
            for (var t = 0; t < Calendar.TicksPerDay * 3 && !sim.State.Ritual.HasValue; t++)
            {
                // Il celebrante dev'essere libero o in viaggio: niente scontri in mezzo.
                foreach (var p in sim.State.Parties.Where(p => p.Mission != MissionType.Rito && p.MemberIds.Contains(sim.PlayerWarlock?.Id)).ToList()) sim.Disband(p, "test");
                sim.Tick();
            }
            Assert.IsTrue(sim.State.Ritual.HasValue && sim.State.Ritual.Value.lordId == player.Id);
            Assert.Less(player.Power, sim.RitualCost(player), "il Rito si paga");
        }

        [Test]
        public void StoryGripGrowsBeyondOneWarlock()
        {
            var s = Story();
            var player = s.Sim.State.Player;
            Assert.AreEqual(Balance.Current.storyGripBase, player.Grip);
            s.Sim.GainRenown(player, Balance.Current.renownTiers[1], "test");
            Assert.AreEqual(Balance.Current.storyGripBase + 1, player.Grip);
            var first = s.Sim.OfferCost(null);
            Assert.Greater(first, Balance.Current.offerBase + Balance.Current.offerPerLevel, "ogni warlock in più rende caro il patto successivo");
        }
    }
}
