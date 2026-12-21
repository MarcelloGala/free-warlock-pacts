using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class LordTests
    {
        [Test]
        public void FourLordsWithNemesisPairs()
        {
            var lords = LordCatalog.CreateAll();
            Assert.AreEqual(4, lords.Count);
            foreach (var l in lords)
            {
                var nemesis = lords.Single(x => x.Id == l.NemesisId);
                Assert.AreEqual(l.Id, nemesis.NemesisId, $"{l.Name} e {nemesis.Name} devono essere nemesi a vicenda");
                Assert.AreEqual(5, l.Seals.Count);
            }
        }

        [Test]
        public void GripAndZonesGrowWithRenownTierAndShrinkWithScars()
        {
            var lord = LordCatalog.CreateAll()[0];
            var b = FreeWarlockPacts.Core.Simulation.Balance.Current;
            Assert.AreEqual(0, lord.RenownTier);
            Assert.AreEqual(2, lord.Grip, "nel Sandbox si parte con 2");
            lord.Earn(5000);
            Assert.AreEqual(2, lord.Grip, "il Potere da solo non dà Presa");
            lord.Renown = b.renownTiers[3];
            Assert.AreEqual(3, lord.RenownTier);
            Assert.AreEqual(b.tierWarlocks[3] + 1, lord.Grip);
            Assert.AreEqual(b.tierZones[3], lord.ZoneCap);
            lord.Scars = 10;
            Assert.AreEqual(b.tierWarlocks[3] + 1 - b.scarGripPenalty, lord.Grip, "le cicatrici pesano poco, così si risale");
        }

        [Test]
        public void SealQualifiesByTagOrLocalBirth()
        {
            var seal = new SealQuest("s", "tessitrice", "Far sognare il Re", "altamura", true, Tag.Mente);
            var local = new Hero("h1", "A", HeroClass.All[0], "q", new[] { Trait.Avido, Trait.Curioso }, "altamura") { Pact = new PactBond("tessitrice", 1) };
            var stranger = new Hero("h2", "B", HeroClass.All[0], "q", new[] { Trait.Avido, Trait.Curioso }, "salici") { Pact = new PactBond("tessitrice", 1) };
            Assert.IsTrue(seal.Qualifies(local));
            Assert.IsFalse(seal.Qualifies(stranger));
            stranger.Pact.Cards.Add(new FreeWarlockPacts.Core.Prayers.OwnedCard(FreeWarlockPacts.Core.Prayers.CardPool.Get("sussurri_ammalianti")));
            Assert.IsTrue(seal.Qualifies(stranger));
        }
    }
}
