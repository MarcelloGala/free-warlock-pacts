using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Le cose che si consumano, le trappole, le pergamene e i pezzi magici.</summary>
    public class ItemTests
    {
        private static Fighter Put(Fighter f, float x)
        {
            f.MoveTo(new Spot(x, 0.6f));
            return f;
        }

        private static Fighter Hero(params string[] supplies)
        {
            var f = Put(Bestiary.Fosco(20, 40, 0), 4);
            f.initiative = 99;
            f.supplies.AddRange(supplies);
            return f;
        }

        private static Fighter Goblin(float x, string id = "goblin", int hp = 200) => Put(Bestiary.Goblin(id, id, hp), x);

        private static Fight Begin(int seed, params Fighter[] fighters)
        {
            var f = Fight.Start(Arena.Road, new SavedDice(seed), fighters, "fosco");
            f.NextTurn();
            return f;
        }

        [Test]
        public void EverythingYouCanUse_IsSpent_AndOnlyOnce()
        {
            foreach (var (item, act) in new[] { (Items.Fire, Act.Fuoco), (Items.Oil, Act.Olio) })
            {
                var a = Hero(item);
                var f = Begin(1, a, Goblin(6));
                Assert.That(f.Use(act, "goblin"), Is.Not.Empty, item);
                Assert.That((a.supplies.Count, a.spent.Single()), Is.EqualTo((0, item)));
                Assert.That(f.WhyNot(act), Is.Not.Null);
            }
        }

        [Test]
        public void TheGreaterPotion_HealsFourDicePlusFour_AndTheAntidoteStopsPoison()
        {
            for (var seed = 1; seed <= 30; seed++)
            {
                var a = Hero(Items.Greater);
                a.hp = 5;
                Begin(seed, a, Goblin(9)).Use(Act.PozioneMaggiore, a.id);
                Assert.That(a.hp - 5, Is.InRange(8, 20));
            }
            var ill = Hero(Items.Antidote);
            var f = Begin(1, ill, Goblin(9));
            ill.poison = 3;
            f.Use(Act.Antitossina, ill.id);
            Assert.That(ill.poison, Is.EqualTo(0));
        }

        [Test]
        public void HolyWater_WorksOnlyOnTheDead()
        {
            var f = Begin(1, Hero(Items.HolyWater), Goblin(6));
            Assert.That(f.WhyNot(Act.AcquaSanta), Is.Not.Null);
            var bones = Put(Bestiary.Skeleton("ossa", "Scheletro", 200), 6);
            f = Begin(1, Hero(Items.HolyWater), bones);
            f.Use(Act.AcquaSanta, "ossa");
            Assert.That(bones.hp, Is.LessThan(200));
        }

        [Test]
        public void Oil_MakesFireWorse()
        {
            int plain = 0, oiled = 0;
            for (var seed = 1; seed <= 60; seed++)
                foreach (var oil in new[] { false, true })
                {
                    var g = Goblin(6);
                    g.oiled = oil;
                    var f = Begin(seed, Hero(Items.Fire), g);
                    f.Use(Act.Fuoco, "goblin");
                    if (oil) oiled += 200 - g.hp;
                    else plain += 200 - g.hp;
                }
            Assert.That(plain, Is.GreaterThan(0));
            Assert.That(oiled, Is.GreaterThan(plain * 1.5f));
        }

        [Test]
        public void Scrolls_AreOnlyForWhoHasAPact()
        {
            var a = Hero(Items.WebScroll);
            Assert.That(a.Scrolls.Any(), Is.True);
            a.pacted = false;
            Assert.That(a.Scrolls.Any(), Is.False);
        }

        /// <summary>Con le scorte in tasca, in automatico, gli scontri finiscono e qualcosa si consuma.</summary>
        [Test]
        public void OnTheirOwn_TheyUseWhatTheyCarry_WhenItIsHard()
        {
            var used = new HashSet<string>();
            for (var seed = 1; seed <= 80; seed++)
            {
                var a = Hero(Supplies.All.Select(x => x.Item).ToArray());
                var f = Fight.Start(Arena.Road, new SavedDice(seed), new[] { a, Goblin(8, "g1", 25), Goblin(9, "g2", 25), Put(Bestiary.Skeleton("ossa", "Scheletro", 20), 10) }, "fosco");
                var turns = 0;
                for (f.NextTurn(); !f.S.over && turns < 400; f.NextTurn(), turns++) f.AutoTurn();
                Assert.That(f.S.over, Is.True);
                Assert.That(a.spent.Count + a.supplies.Count, Is.EqualTo(Supplies.All.Length), "niente si perde e niente si inventa");
                used.UnionWith(a.spent);
            }
            TestContext.WriteLine(string.Join(", ", used));
            Assert.That(used, Does.Contain(Items.Fire).And.Contain(Items.Snare).And.Contain(Items.Greater));
        }

        [Test]
        public void Fosco_BuysSupplies_ButKeepsTheMoneyForAPotion()
        {
            var bought = 0;
            for (var seed = 1; seed <= 30; seed++)
            {
                var s = PhaseOneState.New(seed);
                s.level = 3;
                s.Hour = 12;
                s.KitOf(Cast.Fosco).coins = 300;
                Market.Visit(s);
                bought += Supplies.All.Sum(x => s.Count(x.Item));
                Assert.That(Supplies.All.Sum(x => s.Count(x.Item)), Is.LessThanOrEqualTo(2));
                Assert.That(s.KitOf(Cast.Fosco).coins, Is.GreaterThanOrEqualTo(0));

                s = PhaseOneState.New(seed);
                s.level = 3;
                s.Hour = 12;
                s.KitOf(Cast.Fosco).coins = 26;
                Market.Visit(s);
                Assert.That(Supplies.All.Sum(x => s.Count(x.Item)), Is.EqualTo(0));
            }
            Assert.That(bought, Is.GreaterThan(20));
        }

        [Test]
        public void Prizes_AreNeverFoundOrSold_AndEverythingHasItsWords()
        {
            var prizes = Items.All.Where(i => i.Earned).ToList();
            Assert.That(prizes.Count, Is.GreaterThanOrEqualTo(15));
            foreach (var i in Items.All) Assert.That((i.Name.Length > 0, i.Quote == null || !i.Quote.Contains("  ")), Is.EqualTo((true, true)), i.Id);
            for (var seed = 1; seed <= 300; seed++)
            {
                var s = PhaseOneState.New(seed);
                s.level = 5;
                s.Hour = 12;
                s.KitOf(Cast.Fosco).coins = 2000;
                Market.Visit(s);
                var foe = Bestiary.Thug("capo", "Sgherro", 30, "sgherro");
                foe.hp = 0;
                var hero = Bestiary.Fosco(20, 20, 0);
                Loot.Collect(s, new FightState { fighters = new List<Fighter> { hero, foe } });
                foreach (var p in prizes) Assert.That(s.Count(p.Id) + s.KitOf(Cast.Fosco).worn.Count(w => w == p.Id), Is.EqualTo(0), p.Id);
            }
        }

        /// <summary>Un raro si trova una volta sola in tutto il mondo.</summary>
        [Test]
        public void ARare_IsFoundOnlyOnce()
        {
            var s = PhaseOneState.New(4);
            s.level = 5;
            for (var i = 0; i < 400; i++)
            {
                s.dice.NextDouble();
                var foe = Bestiary.Thug("capo", "Sgherro", 30, "sgherro");
                foe.hp = 0;
                Loot.Collect(s, new FightState { fighters = new List<Fighter> { Bestiary.Fosco(20, 20, 0), foe } });
                s.bag.Clear();
            }
            Assert.That(s.found, Is.Not.Empty);
            Assert.That(s.found.Distinct().Count(), Is.EqualTo(s.found.Count));
        }
    }
}
