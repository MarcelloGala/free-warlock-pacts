using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Gli ordini: il rifiuto dipende da chi è, cosa gli chiedi e cosa sta facendo; il gruppo può seguirlo.</summary>
    public class OrderTests
    {
        private Balance _saved;

        [SetUp] public void Save() => _saved = Balance.Current;
        [TearDown] public void Restore() => Balance.Current = _saved;

        private static (Session s, Hero hero) Story(int seed = 5)
        {
            var s = Session.Create(new SessionSetup { seed = seed });
            s.ChooseCandidate(0);
            TestUtil.ChooseAllLevelCards(s);
            return (s, s.Sim.PlayerWarlock);
        }

        private static void Free(Session s, Hero hero)
        {
            var p = s.Sim.State.Party(hero.PartyId);
            if (p != null) s.Sim.Disband(p, "test");
        }

        [Test]
        public void PersonalityAndRequestDecideTheRefusal()
        {
            var (s, hero) = Story();
            Free(s, hero);
            hero.Pact.AddDevotion(-hero.Pact.Devotion);
            hero.Attitude = PowerAttitude.Devoto;
            var devotoSiege = s.Sim.OrderRefusalChance(hero, MissionType.Assedio);
            hero.Attitude = PowerAttitude.Tormentato;
            var tormentedSiege = s.Sim.OrderRefusalChance(hero, MissionType.Assedio);
            var tormentedInvestigate = s.Sim.OrderRefusalChance(hero, MissionType.Indagine);
            Assert.Less(devotoSiege, 0.1, "un Devoto rifiuta di rado");
            Assert.Greater(tormentedSiege, devotoSiege + 0.3, "il Tormentato odia gli assedi");
            Assert.Less(tormentedInvestigate, tormentedSiege, "ma indagare gli va bene");
        }

        [Test]
        public void LeavingAnAdventureIsHarder()
        {
            var (s, hero) = Story();
            hero.Attitude = PowerAttitude.Calcolatore;
            Assert.AreEqual(MissionType.Avventura, s.Sim.State.Party(hero.PartyId)?.Mission, "nel Racconto parte con un gruppo");
            var busy = s.Sim.OrderRefusalChance(hero, MissionType.Sigillo);
            Free(s, hero);
            var free = s.Sim.OrderRefusalChance(hero, MissionType.Sigillo);
            Assert.AreEqual(Balance.Current.refuseOnAdventure, busy - free, 1e-9);
        }

        [Test]
        public void ConvincedPartyGoesTogetherAndFightsBetter()
        {
            Balance.Current = new Balance { baseRefusal = new[] { -1.0, -1.0, -1.0, -1.0 }, followChance = new[] { 2.0, 2.0, 2.0, 2.0 } };
            var (s, hero) = Story();
            hero.Attitude = PowerAttitude.Tormentato;
            var companions = s.Sim.Companions(hero);
            Assert.Greater(companions.Count, 0, "ha dei compagni");
            var ac = companions[0].ArmorClass;
            var o = s.Sim.Ask(hero, MissionType.Indagine, hero.RegionId, "indagare");
            Assert.IsFalse(o.Refused);
            Assert.IsTrue(o.Followed);
            Assert.AreEqual(companions.Count + 1, o.Party.MemberIds.Count);
            Assert.AreEqual(2, companions[0].Resolve, "il Tormentato trascina di più");
            Assert.AreEqual(ac + 2, companions[0].ArmorClass);
            s.Sim.Disband(o.Party, "test");
            Assert.AreEqual(0, companions[0].Resolve, "finita la missione, finito l'entusiasmo");
        }

        [Test]
        public void UnconvincedPartyStaysBehind()
        {
            Balance.Current = new Balance { baseRefusal = new[] { -1.0, -1.0, -1.0, -1.0 }, followChance = new[] { -1.0, -1.0, -1.0, -1.0 }, followPerCharisma = 0 };
            var (s, hero) = Story();
            var o = s.Sim.Ask(hero, MissionType.Indagine, hero.RegionId, "indagare");
            Assert.IsFalse(o.Followed);
            Assert.AreEqual(1, o.Party.MemberIds.Count, "parte da solo");
        }

        [Test]
        public void AnyOrderCanBeRefusedAndJudged()
        {
            Balance.Current = new Balance { baseRefusal = new[] { 2.0, 2.0, 2.0, 2.0 } };
            var (s, hero) = Story();
            var region = s.Sim.State.Map.Regions.First(r => r.Id != hero.RegionId);
            var dominion = hero.Pact.Dominion;
            hero.AddStress(20); // al crollo rifiuta di sicuro
            Assert.IsNull(s.Do(Command.Investigate(hero.Id, region.Id)));
            Assert.IsTrue(s.Sim.LastOrder.Refused);
            var j = s.Sim.State.Judgments.Single();
            StringAssert.Contains(region.Name, j.What);
            Assert.Greater(hero.Pact.Dominion, dominion);
        }
    }
}
