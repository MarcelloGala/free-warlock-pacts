using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class BattleDndTests
    {
        private static Hero Make(string id, int cls, int level)
        {
            var h = new Hero(id, "Eroe " + id, HeroClass.All[cls], "q", new[] { Trait.Avido, Trait.Curioso }, "salici");
            TestUtil.LevelTo(h, level);
            h.HealFull();
            return h;
        }

        [Test]
        public void HeroesHaveDndStats()
        {
            var fighter = Make("f", 0, 1); // Guerriero: For 15, cotta di maglia CA 16
            Assert.AreEqual(2, fighter.Mod(Ability.For));
            Assert.AreEqual(16, fighter.ArmorClass);
            Assert.AreEqual(4, fighter.AttackBonus, "competenza 2 + Forza 2");
            var wizard = Make("w", 6, 5);
            Assert.AreEqual(3, wizard.Mod(Ability.Int), "15 + 2 al livello 4 = 17");
            Assert.AreEqual(2, DndRules.CantripDice(5));
        }

        [Test]
        public void SidesStartOnOppositeCornersOfTheGrid()
        {
            var r = new SeededRandom(3);
            var party = new[] { Make("a", 0, 3), Make("b", 6, 3) }.Select(h => Combatant.ForHero(h, BattleSide.Party)).ToList();
            var b = new Battle(r, party, Battle.GenerateMonsters(r, 3), 3);
            Assert.IsTrue(b.PartySide.All(c => c.X >= 4 && c.Y >= 4));
            Assert.IsTrue(b.FoeSide.All(c => c.X <= 3 && c.Y <= 3));
            Assert.AreEqual(b.All.Count(), b.All.Select(c => (c.X, c.Y)).Distinct().Count(), "una creatura per casella");
        }

        [Test]
        public void BattleLogShowsDiceAndMovesHappen()
        {
            var r = new SeededRandom(8);
            var party = new[] { Make("a", 0, 3), Make("b", 4, 3), Make("c", 5, 3) }.Select(h => Combatant.ForHero(h, BattleSide.Party)).ToList();
            var b = new Battle(r, party, Battle.GenerateMonsters(r, 3), 3);
            var moved = false;
            var rolled = false;
            for (var i = 0; i < 200 && b.Outcome == BattleOutcome.Ongoing && !b.WaitingOnPleas; i++)
            {
                var a = b.Step();
                if (a == null) continue;
                moved |= a.Moves.Count > 0;
                rolled |= a.Text.Contains("contro CA");
            }
            Assert.IsTrue(moved, "ci si muove sulla griglia");
            Assert.IsTrue(rolled, "la cronaca mostra i tiri per colpire");
            Assert.AreNotEqual(BattleOutcome.Ongoing, b.Outcome);
        }

        [Test]
        public void UnconsciousHeroesRollDeathSaves()
        {
            var r = new SeededRandom(2);
            var hero = Make("x", 6, 1);
            hero.Hp = 1;
            var dragon = Combatant.ForMonster("d", "Drago", MonsterTemplate.All.Last(), 1);
            var b = new Battle(r, new[] { Combatant.ForHero(hero, BattleSide.Party), Combatant.ForHero(Make("y", 0, 20), BattleSide.Party) }, new[] { dragon }, 1);
            var sawSave = false;
            for (var i = 0; i < 300 && b.Outcome == BattleOutcome.Ongoing; i++)
                sawSave |= b.Step()?.Text.Contains("contro la morte") == true;
            Assert.IsTrue(sawSave || !hero.Alive, "a 0 PF chi non ha un patto sviene e tira contro la morte (o muore di colpo)");
        }
    }
}
