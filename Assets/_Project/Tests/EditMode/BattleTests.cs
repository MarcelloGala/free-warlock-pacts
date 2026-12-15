using System.Linq;
using FreeWarlockPacts.Core.Battle;
using FreeWarlockPacts.Core.Followers;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class BattleTests
    {
        private static Party StrongParty() => new Party(new[]
        {
            new Follower("Aldric", "Guerriero", new Stats(200, 30, 10, 5)),
            new Follower("Brisa", "Ladro", new Stats(150, 25, 5, 9)),
        });

        private static Combatant Rat(int i) => new Combatant($"Ratto {i}", Side.Enemies, new Stats(5, 2, 0, 1));

        [Test]
        public void StrongPartyBeatsWeakEnemies()
        {
            var sim = new BattleSimulator(new SeededRandom(1));
            var encounter = new Encounter(0, new[] { Rat(1), Rat(2) });

            var result = sim.Simulate(StrongParty(), encounter);

            Assert.IsTrue(result.HeroesWon);
            Assert.IsTrue(result.Enemies.All(e => !e.IsAlive));
            Assert.AreEqual(2, result.SurvivingHeroes.Count());
        }

        [Test]
        public void WeakPartyLosesToStrongEnemies()
        {
            var party = new Party(new[] { new Follower("Corvo", "Bardo", new Stats(5, 1, 0, 1)) });
            var ogre = new Combatant("Orco", Side.Enemies, new Stats(500, 50, 20, 10));
            var sim = new BattleSimulator(new SeededRandom(1));

            var result = sim.Simulate(party, new Encounter(0, new[] { ogre }));

            Assert.AreEqual(Side.Enemies, result.Winner);
        }

        [Test]
        public void SameSeedGivesSameBattle()
        {
            string[] Run(int seed)
            {
                var random = new SeededRandom(seed);
                var party = new FollowerGenerator(random).GenerateParty(3);
                var encounter = new EncounterGenerator(random).Generate(2);
                return new BattleSimulator(random).Simulate(party, encounter).Log.ToArray();
            }

            CollectionAssert.AreEqual(Run(42), Run(42));
        }

        [Test]
        public void BattleEndsInStalemateWhenNobodyCanWin()
        {
            // Entrambi i lati hanno vita enorme: si deve fermare al limite di round.
            var heroes = new[] { new Combatant("Muro A", Side.Heroes, new Stats(100000, 1, 0, 1)) };
            var enemies = new[] { new Combatant("Muro B", Side.Enemies, new Stats(100000, 1, 0, 1)) };
            var sim = new BattleSimulator(new SeededRandom(3)) { MaxRounds = 10 };

            var result = sim.Simulate(heroes, enemies);

            Assert.IsNull(result.Winner);
            Assert.AreEqual(10, result.Rounds);
        }

        [Test]
        public void EncountersScaleWithDepth()
        {
            var gen = new EncounterGenerator(new SeededRandom(7));

            Assert.Greater(gen.ScaleFor(10), gen.ScaleFor(0));
            Assert.GreaterOrEqual(gen.EnemyCountFor(10), gen.EnemyCountFor(0));
            Assert.AreEqual(gen.EnemyCountFor(5), gen.Generate(5).Enemies.Count);
        }
    }
}
