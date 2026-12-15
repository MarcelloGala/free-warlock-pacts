using FreeWarlockPacts.Core.Followers;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class StatsTests
    {
        [Test]
        public void FlatIsAppliedBeforePercent()
        {
            var baseStats = new Stats(10, 10, 10, 10);
            var result = StatModifier.Apply(baseStats, new[]
            {
                new StatModifier(StatType.Attack, flat: 10),
                new StatModifier(StatType.Attack, percent: 0.5)
            });

            Assert.AreEqual(30, result.Attack); // (10 + 10) * 1.5
            Assert.AreEqual(10, result.Defense);
        }

        [Test]
        public void StatsAreClampedToSaneMinimums()
        {
            var result = StatModifier.Apply(new Stats(5, 2, 2, 2), new[]
            {
                new StatModifier(StatType.MaxHp, flat: -100),
                new StatModifier(StatType.Attack, flat: -100)
            });

            Assert.AreEqual(1, result.MaxHp);
            Assert.AreEqual(0, result.Attack);
        }
    }
}
