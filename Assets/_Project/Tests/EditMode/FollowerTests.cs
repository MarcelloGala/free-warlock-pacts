using FreeWarlockPacts.Core.Followers;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class FollowerTests
    {
        private static Follower NewWarrior() => new Follower("Aldric", "Guerriero", new Stats(40, 10, 6, 4));

        [Test]
        public void PactsChangeEffectiveStats()
        {
            var follower = NewWarrior();
            follower.GrantPact(TestPacts.FiammaInterna());

            var stats = follower.EffectiveStats;
            Assert.AreEqual(21, stats.Attack); // (10 + 4) * 1.5
            Assert.AreEqual(4, stats.Defense); // 6 - 2
            Assert.AreEqual(new Stats(40, 10, 6, 4), follower.BaseStats);
        }

        [Test]
        public void CannotGrantSamePactTwice()
        {
            var follower = NewWarrior();
            Assert.IsTrue(follower.GrantPact(TestPacts.FiammaInterna()));
            Assert.IsFalse(follower.GrantPact(TestPacts.FiammaInterna()));
            Assert.AreEqual(1, follower.Pacts.Count);
        }

        [Test]
        public void CannotExceedMaxPacts()
        {
            var follower = NewWarrior();
            follower.GrantPact(TestPacts.FiammaInterna());
            follower.GrantPact(TestPacts.SangueDiFerro());
            follower.GrantPact(TestPacts.PassoDOmbra());

            Assert.IsFalse(follower.GrantPact(TestPacts.SognoLucido()));
            Assert.AreEqual(3, follower.Pacts.Count);
        }

        [Test]
        public void TributeSumsAllPacts()
        {
            var follower = NewWarrior();
            follower.GrantPact(TestPacts.FiammaInterna());
            follower.GrantPact(TestPacts.SangueDiFerro());

            Assert.AreEqual(5, follower.TributePerVictory);
        }

        [Test]
        public void RevokingRemovesThePact()
        {
            var follower = NewWarrior();
            follower.GrantPact(TestPacts.FiammaInterna());

            Assert.IsTrue(follower.RevokePact("fiamma_interna"));
            Assert.AreEqual(0, follower.Pacts.Count);
            Assert.AreEqual(follower.BaseStats, follower.EffectiveStats);
        }
    }
}
