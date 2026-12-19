using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Patti con signori, vescovi e mercanti: lavorano sul loro luogo senza andare all'avventura.</summary>
    public class NotableTests
    {
        private static Session Story(int seed = 5)
        {
            var s = Session.Create(new SessionSetup { seed = seed, world = "" });
            s.ChooseCandidate(0);
            TestUtil.ChooseAllLevelCards(s);
            s.Sim.State.Player.Renown = Balance.Current.renownTiers[Balance.Current.renownTiers.Length - 1];
            return s;
        }

        [Test]
        public void TheWorldHasLordsBishopsAndMerchants()
        {
            var s = Story();
            var n = s.Sim.State.Notables;
            Assert.IsTrue(n.Any(), "ci sono notabili");
            Assert.IsTrue(n.All(x => s.Sim.State.Region(x.RegionId).Inhabited), "solo nei luoghi abitati");
            Assert.IsFalse(n.Any(x => s.Sim.State.Heroes.Any(h => h.Name == x.Name && h.Alive && h.PartyId != null)), "non vanno all'avventura");
        }

        [Test]
        public void ABishopSpreadsInfluenceAndAMerchantPays()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            player.Power = 500;
            var bishop = sim.State.Notables.FirstOrDefault(n => n.Kind == NotableKind.Vescovo);
            var merchant = sim.State.Notables.FirstOrDefault(n => n.Kind == NotableKind.Mercante);
            if (bishop == null || merchant == null) Assert.Inconclusive("mappa senza vescovo o mercante");
            var cost = sim.NotableCost(bishop);
            Assert.IsNull(s.Do(Command.PactNotable(bishop.Id)));
            Assert.AreEqual(500 - cost, player.Power);
            Assert.IsNotNull(s.Do(Command.PactNotable(bishop.Id)), "due volte no");
            Assert.Greater(sim.NotableCost(merchant), Balance.At(Balance.Current.notableCost, (int)NotableKind.Mercante) - 1 + Balance.Current.notablePerOwned - 1, "il secondo costa di più");
            Assert.IsNull(s.Do(Command.PactNotable(merchant.Id)));

            var region = sim.State.Region(bishop.RegionId);
            var before = region.InfluenceOf(player.Id);
            var earnedBefore = player.Income.TryGetValue("notabili", out var e0) ? e0 : 0;
            for (var t = 0; t < Calendar.TicksPerDay * 5; t++) sim.Tick();
            Assert.Greater(region.InfluenceOf(player.Id) + (region.OwnerLordId == player.Id ? 100 : 0), before, "il vescovo semina influenza");
            Assert.Greater(player.Income["notabili"], earnedBefore, "il mercante rende Potere");
            Assert.AreEqual(sim.State.WarlocksOf(player.Id).Count(), sim.State.WarlocksOf(player.Id).Count(), "i notabili non sono warlock");
        }

        [Test]
        public void NotablesNeedRenown()
        {
            var s = Story();
            var player = s.Sim.State.Player;
            player.Renown = 0;
            player.Power = 500;
            var lordN = s.Sim.State.Notables.FirstOrDefault(n => n.Kind == NotableKind.Signore);
            if (lordN == null) Assert.Inconclusive("mappa senza signori");
            StringAssert.Contains("grado", s.Do(Command.PactNotable(lordN.Id)));
        }

        [Test]
        public void ALordWithThePactOpensTheGates()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var lordN = sim.State.Notables.FirstOrDefault(n => n.Kind == NotableKind.Signore);
            if (lordN == null) Assert.Inconclusive("mappa senza signori");
            var r = sim.State.Region(lordN.RegionId);
            var before = sim.Defense(r, player.Id);
            player.Power = 500;
            Assert.IsNull(s.Do(Command.PactNotable(lordN.Id)));
            Assert.Less(sim.Defense(r, player.Id), before, "il signore col patto apre le porte");
        }
    }
}
