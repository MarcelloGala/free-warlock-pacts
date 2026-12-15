using System.Linq;
using FreeWarlockPacts.Core.Followers;
using FreeWarlockPacts.Core.Run;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class RunTests
    {
        [Test]
        public void RunEventuallyEndsBecauseDifficultyScales()
        {
            var random = new SeededRandom(11);
            var run = new RunState(new FollowerGenerator(random).GenerateParty(3), random);

            run.PlayUntilDefeat(maxEncounters: 200);

            Assert.IsTrue(run.IsOver);
            Assert.IsNull(run.PlayNextEncounter());
        }

        [Test]
        public void VictoriesPayTributeFromPacts()
        {
            var random = new SeededRandom(5);
            var hero = new Follower("Aldric", "Guerriero", new Stats(500, 60, 20, 10));
            hero.GrantPact(TestPacts.FiammaInterna()); // tributo 3
            var run = new RunState(new Party(new[] { hero }), random);

            var result = run.PlayNextEncounter();

            Assert.IsTrue(result.HeroesWon);
            Assert.AreEqual(1, run.Depth);
            Assert.AreEqual(3, run.Faith);
        }

        [Test]
        public void PactsMakeRunsGoDeeper()
        {
            // Sullo stesso seed, il party con patti offensivi deve arrivare almeno altrettanto in profondità.
            int DepthReached(bool withPacts)
            {
                var random = new SeededRandom(99);
                var party = new FollowerGenerator(random).GenerateParty(3);
                if (withPacts)
                    foreach (var m in party.Members)
                    {
                        m.GrantPact(TestPacts.FiammaInterna());
                        m.GrantPact(TestPacts.SangueDiFerro());
                    }
                var run = new RunState(party, random);
                run.PlayUntilDefeat();
                return run.Depth;
            }

            Assert.GreaterOrEqual(DepthReached(true), DepthReached(false));
        }
    }
}
