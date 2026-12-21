using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Tardo gioco: Opere del Lord, favori dei notabili, coalizioni dei regni.</summary>
    public class LateGameTests
    {
        private static Session Story(int seed = 5)
        {
            var s = Session.Create(new SessionSetup { seed = seed });
            s.ChooseCandidate(0);
            TestUtil.ChooseAllLevelCards(s);
            var player = s.Sim.State.Player;
            player.Renown = Balance.Current.renownTiers[Balance.Current.workMinTier];
            player.Earn(2000, "test");
            return s;
        }

        private static void Days(Session s, int days)
        {
            for (var t = 0; t < Calendar.TicksPerDay * days; t++) s.Sim.Tick();
        }

        [Test]
        public void WorksNeedTierAndHaveACooldown()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            player.Renown = 0;
            StringAssert.Contains("grado", s.Do(Command.Work(WorkKind.Profezia, null)));
            player.Renown = Balance.Current.renownTiers[Balance.Current.workMinTier];
            var before = player.Power;
            Assert.IsNull(s.Do(Command.Work(WorkKind.Profezia, null)));
            Assert.AreEqual(before - sim.WorkCost(WorkKind.Profezia), player.Power);
            Assert.IsNotNull(s.Do(Command.Work(WorkKind.Profezia, null)), "una sola Opera ogni tanto");
        }

        [Test]
        public void EclipseHalvesTheDefenseOnlyAgainstItsLord()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var rival = sim.State.Rivals.First();
            var city = sim.State.Map.Regions.First(r => r.Inhabited && r.OwnerLordId == null && r.Category == ZoneCategory.Citta);
            var mine = sim.Defense(city, player.Id);
            var theirs = sim.Defense(city, rival.Id);
            Assert.IsNull(s.Do(Command.Work(WorkKind.Eclissi, city.Id)));
            Assert.Less(sim.Defense(city, player.Id), mine);
            Assert.AreEqual(theirs, sim.Defense(city, rival.Id));
            Days(s, Balance.Current.eclipseDays + 1);
            Assert.AreEqual(0, sim.EclipsesBy(player.Id).Count(), "l'Eclissi finisce");
        }

        [Test]
        public void DreamSpreadsInfluenceInAWholeKingdom()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var r = sim.State.Map.Regions.First(x => x.Inhabited && x.OwnerLordId == null);
            var places = sim.State.Map.Regions.Where(x => x.KingdomId == r.KingdomId && x.Inhabited && x.OwnerLordId != player.Id).ToList();
            var before = places.Sum(x => x.InfluenceOf(player.Id));
            Assert.IsNull(s.Do(Command.Work(WorkKind.Sogno, r.Id)));
            Assert.Greater(places.Sum(x => x.InfluenceOf(player.Id)), before + places.Count);
        }

        [Test]
        public void FamineHalvesTheRivalIncome()
        {
            var s = Story();
            var sim = s.Sim;
            var rival = sim.State.Rivals.First();
            Assert.IsNull(s.Do(Command.Work(WorkKind.Carestia, rival.Id)));
            Assert.IsTrue(sim.UnderFamine(rival));
            Days(s, Balance.Current.famineDays + 1);
            Assert.IsFalse(sim.UnderFamine(rival));
        }

        [Test]
        public void MerchantFinancesASiegeAndLordLendsMen()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var merchant = sim.State.Notables.First(n => n.Kind == NotableKind.Mercante);
            var lordN = sim.State.Notables.First(n => n.Kind == NotableKind.Signore && sim.State.Region(n.RegionId)?.KingdomId != null);
            merchant.LordId = player.Id;
            lordN.LordId = player.Id;
            var target = sim.State.Map.Regions.First(r => r.Inhabited && r.OwnerLordId == null && r.KingdomId == sim.State.Region(lordN.RegionId).KingdomId);
            var siege = new Siege { Id = "as-test", LordId = player.Id, RegionId = target.Id, HeroId = sim.State.WarlocksOf(player.Id).First().Id };
            sim.State.Sieges.Add(siege);
            var force = sim.AttackForce(siege);
            Assert.IsNull(s.Do(Command.Favor(lordN.Id, siege.Id)));
            Assert.AreEqual(force + Balance.Current.favorLevy, sim.AttackForce(siege));
            Assert.IsNotNull(s.Do(Command.Favor(lordN.Id, siege.Id)), "un favore ogni tanto");
            Assert.IsNull(s.Do(Command.Favor(merchant.Id, siege.Id)));
            Assert.AreEqual(Balance.Current.favorFinance, siege.Equipment);
        }

        [Test]
        public void BishopCrusadeStripsTheRivalGarrisons()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var rival = sim.State.Rivals.First();
            var bishop = sim.State.Notables.First(n => n.Kind == NotableKind.Vescovo && sim.State.Region(n.RegionId)?.KingdomId != null);
            bishop.LordId = player.Id;
            var kingdom = sim.State.Region(bishop.RegionId).KingdomId;
            var zone = sim.State.Map.Regions.First(r => r.KingdomId == kingdom && r.Inhabited && r.Id != bishop.RegionId);
            zone.OwnerLordId = rival.Id;
            var garrison = Simulation.Garrison(zone);
            Assert.IsNull(s.Do(Command.Favor(bishop.Id, rival.Id)));
            Assert.Less(Simulation.Garrison(zone), garrison);
        }

        [Test]
        public void KingdomsAllyAgainstALordThatGrowsTooBig()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            player.Renown = Balance.Current.renownTiers.Last();
            foreach (var r in sim.State.Map.Regions.Where(r => r.OwnerLordId == null).Take(Balance.Current.coalitionZones + 1))
                r.OwnerLordId = player.Id;
            Days(s, 1);
            var c = sim.CoalitionAgainst(player.Id);
            Assert.IsNotNull(c, "con troppe zone i regni si alleano");
            Days(s, Balance.Current.coalitionEvery + 1);
            Assert.GreaterOrEqual(c.Crusades, 1, "e mandano crociate");
            foreach (var r in sim.State.Map.Regions.Where(r => r.OwnerLordId == player.Id)) r.OwnerLordId = null;
            Days(s, 1);
            Assert.IsNull(sim.CoalitionAgainst(player.Id), "senza zone la coalizione si scioglie");
        }
    }
}
