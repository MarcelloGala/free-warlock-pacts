using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class ConquestTests
    {
        private static (Session s, Hero hero) Setup(int seed = 5)
        {
            var s = Session.Create(new SessionSetup { seed = seed });
            s.ChooseCandidate(0);
            TestUtil.ChooseAllLevelCards(s);
            var hero = s.Sim.PlayerWarlock;
            var party = s.Sim.State.Party(hero.PartyId);
            if (party != null) s.Sim.Disband(party, "test");
            s.Sim.State.Player.Power = 2000;
            // Grado massimo di Rinomanza: qui si provano le regole della conquista, non il ritmo.
            s.Sim.State.Player.Renown = Balance.Current.renownTiers[Balance.Current.renownTiers.Length - 1];
            return (s, hero);
        }

        private static int Index(string name) => SummonKind.All.First(k => k.Name == name).Index;

        [Test]
        public void ZonesHaveRisingCosts()
        {
            var ruin = new Region("r", "R", RegionKind.Rovine, 0, 0) { SiteType = "rovine", Threat = 20 };
            var village = new Region("v", "V", RegionKind.Valle, 0, 0) { SiteType = "villaggio" };
            var city = new Region("c", "C", RegionKind.Citta, 0, 0) { SiteType = "citta" };
            var capital = new Region("k", "K", RegionKind.Citta, 0, 0) { SiteType = "capitale" };
            Assert.Less(Simulation.Garrison(ruin), Simulation.Garrison(village));
            Assert.Less(Simulation.Garrison(village), Simulation.Garrison(city));
            Assert.Less(Simulation.Garrison(city), Simulation.Garrison(capital));
            Assert.AreEqual(3, Simulation.Walls(capital));
            Assert.Greater(Simulation.WinChance(100, 50), 0.75);
            Assert.Less(Simulation.WinChance(50, 100), 0.25);
        }

        [Test]
        public void RuinIsClaimedOnlyWithEnoughStrength()
        {
            var (s, _) = Setup();
            var ruin = s.Sim.State.Region("rovine");
            ruin.Threat = 60;
            Assert.IsFalse(ruin.Inhabited);
            Assert.IsNotNull(s.Do(Command.Claim(ruin.Id, Index("Sciame di goblin"))), "8 di Forza non bastano");
            Assert.IsNull(ruin.OwnerLordId);
            Assert.IsNull(s.Do(Command.Claim(ruin.Id, Index("Lich"))));
            Assert.AreEqual(s.Sim.State.Player.Id, ruin.OwnerLordId);
            Assert.IsTrue(s.Sim.GuardsAt(ruin.Id).Any(m => m.LordId == s.Sim.State.Player.Id), "il mostro resta di guardia");

            var power = s.Sim.State.Player.Power;
            TestUtil.RunDays(s.Sim, 1);
            Assert.Greater(s.Sim.State.Player.Power, power, "la zona rende Potere");
        }

        [Test]
        public void InhabitedPlacesNeedASiege()
        {
            var (s, _) = Setup();
            Assert.IsNotNull(s.Do(Command.Claim("altamura", Index("Lich"))));
        }

        [Test]
        public void SiegeBuildsEquipmentThenAssaultTakesTheCity()
        {
            var (s, hero) = Setup(2);
            var city = s.Sim.State.Region("altamura");
            Assert.AreEqual(1, Simulation.Walls(city));
            Assert.IsNull(s.Do(Command.Siege(hero.Id, city.Id)));
            var siege = s.Sim.SiegeAt(city.Id);
            Assert.IsNotNull(siege);
            Assert.IsNotNull(s.Do(Command.Assault(siege.Id)), "non è ancora arrivato");

            // Qui si provano le regole dell'assedio, non il viaggio: lo si porta all'ultima tappa prima della città.
            var march = s.Sim.State.Party(hero.PartyId);
            if (march.Path.Count >= 2)
            {
                march.Segment = march.Path.Count - 2;
                var last = s.Sim.State.Region(march.Path[march.Segment]);
                march.X = last.X;
                march.Y = last.Y;
            }
            for (var t = 0; t < 4000 && !siege.Arrived; t++) s.Sim.Tick();
            Assert.IsTrue(siege.Arrived);
            // Le evocazioni arrivano subito, così i difensori non osano la sortita mentre si costruiscono le macchine.
            for (var i = 0; i < 5; i++) Assert.IsNull(s.Do(Command.Summon(Index("Lich"), SummonTask.Assedio, siege.Id)));
            for (var t = 0; t < 4000 && siege.Equipment < 1 && s.Sim.SiegeAt(city.Id) != null; t++) s.Sim.Tick();
            Assert.IsNotNull(s.Sim.SiegeAt(city.Id));
            Assert.Greater(s.Sim.AttackForce(siege), s.Sim.Defense(city, s.Sim.State.Player.Id) * 3);

            Assert.IsNull(s.Do(Command.Assault(siege.Id)));
            Assert.IsTrue(s.LastSiege.Won);
            Assert.AreEqual(s.Sim.State.Player.Id, city.OwnerLordId);
            Assert.IsNull(s.Sim.SiegeAt(city.Id));
            Assert.IsTrue(hero.Alive);
            Assert.IsNull(hero.PartyId, "a conquista finita il warlock è libero");
        }

        [Test]
        public void SuppliesRunOutAndGarrisonStarves()
        {
            var (s, hero) = Setup();
            var city = s.Sim.State.Region("altamura");
            s.Do(Command.Siege(hero.Id, city.Id));
            var siege = s.Sim.SiegeAt(city.Id);
            for (var t = 0; t < 4000 && !siege.Arrived; t++) s.Sim.Tick();
            // Niente sortite in questo test: tanti mostri.
            for (var i = 0; i < 2; i++) s.Do(Command.Summon(Index("Viverna"), SummonTask.Assedio, siege.Id));
            var before = Simulation.Garrison(city);
            TestUtil.RunDays(s.Sim, siege.Supplies + 3);
            if (s.Sim.SiegeAt(city.Id) != null) Assert.Less(Simulation.Garrison(city), before);
        }

        [Test]
        public void GuardsStopRivalPartiesFirst()
        {
            var (s, hero) = Setup();
            var rival = s.Sim.Rival;
            rival.Power = 500;
            Assert.IsNull(s.Sim.SummonMonster(rival.Id, Index("Sciame di goblin"), SummonTask.Guardia, "bosco"));
            var p = s.Sim.Order(hero, "bosco", MissionType.Avventura, "test", null);
            for (var t = 0; t < 4000 && p.Special != SpecialFight.Guardia && s.Sim.State.Party(p.Id) != null; t++) s.Sim.Tick();
            Assert.AreEqual(SpecialFight.Guardia, p.Special);
        }

        [Test]
        public void AmbushHitsATravellingParty()
        {
            var (s, hero) = Setup();
            var p = s.Sim.Order(hero, "picchi", MissionType.Avventura, "test", null);
            s.Sim.Tick();
            var rival = s.Sim.Rival;
            rival.Power = 500;
            Assert.IsNull(s.Sim.SummonMonster(rival.Id, Index("Branco di lupi"), SummonTask.Agguato, p.Id));
            Assert.AreEqual(PartyState.Battaglia, p.State);
            Assert.AreEqual(SpecialFight.Agguato, p.Special);
            Assert.IsNotNull(s.Sim.SummonMonster(s.Sim.State.Player.Id, 0, SummonTask.Agguato, p.Id), "non si tende un agguato ai propri");
        }

        [Test]
        public void FullInfluenceMakesThePlaceRevolt()
        {
            var (s, _) = Setup();
            var village = s.Sim.State.Region("salici");
            Assert.IsTrue(village.Inhabited);
            village.Influence[s.Sim.State.Player.Id] = 99;
            Assert.IsNull(s.Do(Command.Summon(0, SummonTask.Influenza, village.Id)));
            Assert.Less(s.Sim.Defense(village, s.Sim.State.Player.Id), Simulation.Garrison(village) * (1 + 0.25 * Simulation.Walls(village)));
            TestUtil.RunDays(s.Sim, 1);
            Assert.AreEqual(s.Sim.State.Player.Id, village.OwnerLordId);
        }

        [Test]
        public void DeliveredRelicUnlocksItsPower()
        {
            var (s, hero) = Setup();
            var item = s.Sim.Items.First(i => i.Kind == RelicItemKind.DaRiportare);
            s.Sim.GrantItem(item.Id, hero.Id);
            Assert.AreEqual(RelicItemState.Portata, item.State);
            var ruin = s.Sim.State.Region("rovine");
            Assert.IsNotNull(s.Do(Command.SendItem(item.Id, "altamura")), "niente influenza ad Altamura");
            s.Do(Command.Claim(ruin.Id, Index("Lich")));
            var level = s.Sim.State.Relics[item.Unlock];
            hero.RegionId = ruin.Id; // già sul posto: il viaggio non è quello che si prova qui
            Assert.IsNull(s.Do(Command.SendItem(item.Id, ruin.Id)));
            for (var t = 0; t < 6000 && item.State == RelicItemState.Portata; t++) s.Sim.Tick();
            Assert.AreEqual(RelicItemState.Consegnata, item.State, string.Join("\n", s.Sim.State.Events.Select(e => e.Type + " " + e.Text)) + " alive=" + hero.Alive);
            Assert.AreEqual(level + 1, s.Sim.State.Relics[item.Unlock]);
        }

        [Test]
        public void WornRelicMakesTheWarlockStronger()
        {
            var (s, hero) = Setup();
            var item = s.Sim.Items.First(i => i.Kind == RelicItemKind.DaIndossare);
            var attack = hero.AttackBonus;
            s.Sim.GrantItem(item.Id, hero.Id);
            Assert.AreEqual(attack + item.Attack, hero.AttackBonus);
            Assert.Greater(s.Sim.ItemTribute(hero), 1f);
        }

        [Test]
        public void GuardedRelicIsStolenWithTheRuin()
        {
            var (s, hero) = Setup();
            var ruin = s.Sim.State.Region("rovine");
            s.Do(Command.Claim(ruin.Id, Index("Lich")));
            Assert.AreEqual(s.Sim.State.Player.Id, ruin.OwnerLordId);
            var item = s.Sim.Items.First(i => i.Kind == RelicItemKind.DaCustodire);
            s.Sim.GrantItem(item.Id, hero.Id);
            hero.RegionId = ruin.Id;
            Assert.IsNull(s.Do(Command.SendItem(item.Id, ruin.Id)));
            for (var t = 0; t < 6000 && item.State == RelicItemState.Portata; t++) s.Sim.Tick();
            Assert.AreEqual(RelicItemState.Custodita, item.State);

            var rival = s.Sim.Rival;
            rival.Power = 1000;
            rival.Renown = Balance.Current.renownTiers[Balance.Current.renownTiers.Length - 1];
            foreach (var g in s.Sim.GuardsAt(ruin.Id).ToList()) s.Sim.State.Summons.Remove(g);
            Assert.IsNull(s.Sim.Claim(rival.Id, ruin.Id, Index("Lich")));
            Assert.AreEqual(rival.Id, item.LordId);
        }

    
        [Test]
        public void ConquestOffersThreeBoonsToChooseFrom()
        {
            var (s, _) = Setup();
            var player = s.Sim.State.Player;
            Assert.IsNull(s.Do(Command.Claim("rovine", Index("Lich"))));
            var offer = s.Sim.State.BoonOffers.Single();
            Assert.AreEqual(3, offer.Options.Distinct().Count());
            var chosen = offer.Options[1];
            Assert.IsNull(s.Do(Command.ChooseBoon(offer.Id, 1)));
            Assert.Contains(chosen, player.Boons.ToList());
            Assert.IsEmpty(s.Sim.State.BoonOffers);
            Assert.IsNotNull(s.Do(Command.ChooseBoon(offer.Id, 0)), "si sceglie una volta sola");
        }

        [Test]
        public void BoonsChangeTheRules()
        {
            var (s, hero) = Setup();
            var player = s.Sim.State.Player;
            var lich = SummonKind.All[Index("Lich")];
            Assert.AreEqual(lich.Cost, s.Sim.SummonCost(player.Id, lich));
            player.Boons.Add(Boon.Richiamo);
            Assert.Less(s.Sim.SummonCost(player.Id, lich), lich.Cost);

            s.Do(Command.Claim("rovine", Index("Lich")));
            var ruin = s.Sim.State.Region("rovine");
            var before = s.Sim.Defense(ruin, s.Sim.Rival.Id);
            player.Boons.Add(Boon.Mura);
            Assert.Greater(s.Sim.Defense(ruin, s.Sim.Rival.Id), before);

            player.Boons.Add(Boon.Pietra);
            TestUtil.RunDays(s.Sim, 1);
            Assert.AreEqual(1, hero.ItemAttack, "Pelle di pietra: +1 per colpire");
        }
    }
}
