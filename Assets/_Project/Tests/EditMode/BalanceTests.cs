using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Simulation;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I numeri del bilanciamento vengono da Balance.Current (Resources/balance.json in Unity).</summary>
    public class BalanceTests
    {
        private Balance _saved;

        [SetUp] public void Save() => _saved = Balance.Current;
        [TearDown] public void Restore() => Balance.Current = _saved;

        [Test]
        public void ChangingBalanceChangesTheRules()
        {
            Balance.Current = new Balance { xpPerLevel = 20, sealReward = 99 };
            Assert.AreEqual(60, Hero.XpForNextLevel(3));
            Assert.AreEqual(99, Balance.Current.sealReward);
            Balance.Current = new Balance();
            Assert.AreEqual(3 * new Balance().xpPerLevel, Hero.XpForNextLevel(3));
        }

        [Test]
        public void SealsCostByRenownTierAndArePaidOnce()
        {
            Balance.Current = new Balance { sealCostByTier = new[] { 30, 70, 100 } };
            var lord = new Lord("x", "X", "", "", null, "#fff", default);
            var a = new SealQuest("a", "x", "A", "r1", false);
            var b = new SealQuest("b", "x", "B", "r2", false);
            lord.Seals.Add(a);
            lord.Seals.Add(b);
            Assert.AreEqual(30, Simulation.SealCost(lord, b));
            a.Completed = true;
            Assert.AreEqual(30, Simulation.SealCost(lord, b), "i Sigilli compiuti non alzano il prezzo");
            lord.Renown = Balance.Current.renownTiers[1];
            Assert.AreEqual(70, Simulation.SealCost(lord, b), "sale con il grado");
            b.Paid = true;
            Assert.AreEqual(0, Simulation.SealCost(lord, b), "un Sigillo già aperto non si ripaga");
            lord.ResetEra();
            Assert.IsFalse(b.Paid);
        }

        [Test]
        public void LedgerSplitsIncomeAndSpendingBySource()
        {
            var lord = new Lord("x", "X", "", "", null, "#fff", default);
            lord.Earn(10, "zone");
            lord.Earn(5, "zone");
            Assert.IsTrue(lord.Spend(4, "evocazioni"));
            Assert.IsFalse(lord.Spend(100, "conquista"));
            Assert.AreEqual(15, lord.Income["zone"]);
            Assert.AreEqual(4, lord.Spending["evocazioni"]);
            Assert.IsFalse(lord.Spending.ContainsKey("conquista"));
            Assert.AreEqual(11, lord.Power);
        }
    }
}
