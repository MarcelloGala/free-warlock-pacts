using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class BattleTests
    {
        private static Hero Strong(string id) =>
            new Hero(id, "Aldo " + id, HeroClass.All[0], "q", new[] { Trait.Avido, Trait.Curioso }, "salici");

        private static Battle Run(Battle b)
        {
            for (var i = 0; i < 500 && b.Outcome == BattleOutcome.Ongoing && !b.WaitingOnPleas; i++) b.Step();
            return b;
        }

        [Test]
        public void HighLevelPartyBeatsGoblins()
        {
            var random = new SeededRandom(4);
            var heroes = Enumerable.Range(0, 3).Select(i => Strong("h" + i)).ToList();
            foreach (var h in heroes) { TestUtil.LevelTo(h, 8); h.HealFull(); }
            var b = Run(new Battle(random, heroes.Select(h => Combatant.ForHero(h, BattleSide.Party)), Battle.GenerateMonsters(random, 1), 1));
            Assert.AreEqual(BattleOutcome.PartyWon, b.Outcome);
        }

        [Test]
        public void DownedWarlockWaitsForAPleaInsteadOfDying()
        {
            var random = new SeededRandom(9);
            var hero = Strong("w");
            hero.Pact = new PactBond("tessitrice", 1);
            hero.Hp = 1;
            var dragon = Combatant.ForMonster("d", "Drago", MonsterTemplate.All.Last(), 10);
            Hero downed = null;
            var b = new Battle(random, new[] { Combatant.ForHero(hero, BattleSide.Party) }, new[] { dragon }, 10);
            b.HeroDowned += (h, _) => downed = h;
            Run(b);
            Assert.AreSame(hero, downed);
            Assert.IsTrue(hero.Alive);
            Assert.IsTrue(hero.Dying);
            Assert.IsTrue(b.WaitingOnPleas);
            Assert.AreEqual(BattleOutcome.Ongoing, b.Outcome);

            hero.Die();
            b.Recheck();
            Assert.AreEqual(BattleOutcome.FoesWon, b.Outcome);
        }

        [Test]
        public void HeroWithoutPactSimplyDies()
        {
            var random = new SeededRandom(9);
            var hero = Strong("n");
            hero.Hp = 1;
            var dragon = Combatant.ForMonster("d", "Drago", MonsterTemplate.All.Last(), 10);
            var b = Run(new Battle(random, new[] { Combatant.ForHero(hero, BattleSide.Party) }, new[] { dragon }, 10));
            Assert.IsFalse(hero.Alive);
            Assert.AreEqual(BattleOutcome.FoesWon, b.Outcome);
        }

        [Test]
        public void SameSeedSameBattle()
        {
            string[] Log(int seed)
            {
                var r = new SeededRandom(seed);
                var f = new HeroFactory(r);
                var hs = Enumerable.Range(0, 3).Select(_ => f.Create("salici")).ToList();
                var b = new Battle(r, hs.Select(h => Combatant.ForHero(h, BattleSide.Party)), Battle.GenerateMonsters(r, 3), 3);
                var lines = new System.Collections.Generic.List<string>();
                for (var i = 0; i < 200 && b.Outcome == BattleOutcome.Ongoing && !b.WaitingOnPleas; i++) lines.Add(b.Step()?.Text);
                return lines.ToArray();
            }
            CollectionAssert.AreEqual(Log(42), Log(42));
        }
    }
}
