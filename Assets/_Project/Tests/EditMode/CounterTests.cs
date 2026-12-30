using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Il banco delle botteghe e il confronto tra due oggetti: quello che si legge è quello che succede.</summary>
    public class CounterTests
    {
        private static (PhaseOneState, Kit) With(int seed, string who, int coins)
        {
            var s = PhaseOneState.New(seed);
            var kit = s.KitOf(who);
            kit.coins = coins;
            return (s, kit);
        }

        [Test]
        public void ComprareUnPoAllaVolta_FaLoStesso_CheTuttoInsieme([Values(Cast.Fosco, Cast.Ottavia)] string who, [Values(20, 45, 70, 300)] int coins)
        {
            for (var seed = 1; seed < 25; seed++)
            {
                var (a, whole) = With(seed, who, coins);
                Market.Buy(a, who, new List<string>());
                var (b, slow) = With(seed, who, coins);
                Market.Lay(b, who);
                var told = new List<string>();
                for (var part = 0f; part < 1; part += 0.05f) Market.Shop(b, who, part, told);
                Market.Shop(b, who, 1, told);
                Assert.That(slow.worn, Is.EqualTo(whole.worn));
                Assert.That((slow.coins, Market.Potions(b, who)), Is.EqualTo((whole.coins, Market.Potions(a, who))));
                Assert.That(told.Count, Is.LessThanOrEqualTo(3), "le notizie non si ripetono");
            }
        }

        [Test]
        public void QuelloCheGuardaPerUltimo_EQuelloCheCompra_ELeScritteTornano([Values(Cast.Fosco, Cast.Ottavia)] string who)
        {
            var bought = 0;
            for (var seed = 1; seed < 40; seed++)
            {
                var (s, kit) = With(seed, who, 40 + seed);
                Market.Lay(s, who);
                Market.Shop(s, who, 0, new List<string>());
                var offers = Market.Offers(s, who);
                Assert.That(offers, Has.Count.EqualTo(kit.counter.wares.Count));
                foreach (var o in offers.Where(o => o.Verdict == Verdict.TooDear)) Assert.That(kit.coins + o.Missing, Is.EqualTo(o.Price + Market.PotionPrice));
                var last = offers[Market.Eyes(offers, Market.Decides - 0.01f)];
                var (coins, before) = (kit.coins, kit.worn.ToList());
                Market.Shop(s, who, Market.Decides, new List<string>());
                if (last.Verdict != Verdict.Wants)
                {
                    Assert.That(kit.counter.bought, Is.Empty);
                    continue;
                }
                bought++;
                Assert.That(kit.counter.bought, Is.EqualTo(last.Item.Id));
                Assert.That(kit.counter.before, Is.EqualTo(before));
                Assert.That(kit.coins, Is.LessThanOrEqualTo(coins - last.Price));
                offers = Market.Offers(s, who);
                Assert.That(offers.Count(o => o.Verdict == Verdict.Bought), Is.EqualTo(1));
                Assert.That(offers[Market.Eyes(offers, 1)].Verdict, Is.EqualTo(Verdict.Bought));
            }
            Assert.That(bought, Is.GreaterThan(5));
        }

        [Test]
        public void InCitta_CompranoDuranteLaSosta_NonAllaFine()
        {
            var s = PhaseOneState.New(4);
            s.day = 5;
            Clock.Until(s, 9);
            foreach (var who in Journal.Party(s)) s.KitOf(who).coins = 200;
            Routine.Arrive(s.life, "altamura");
            Routine.Plan(s, s.life, Journal.Party(s), Clock.Now(s));
            var x = s.life.plan.First(p => p.habit == Habits.Buy);
            Assert.That(Routine.Shopping(s, s.life, x.from - 0.01f), Is.Empty);
            Routine.Shopping(s, s.life, x.from + (x.until - x.from) * 0.7f);
            Assert.That(s.KitOf(x.who).counter.step, Is.EqualTo(Counter.Done));
            var coins = s.KitOf(x.who).coins;
            Assert.That(Routine.Settle(s, x), Is.Empty, "ha già comprato");
            Assert.That(s.KitOf(x.who).coins, Is.EqualTo(coins));
        }

        [Test]
        public void IlConfronto_VaPerOgniOggettoCheSiIndossa()
        {
            var s = PhaseOneState.New(4);
            foreach (var who in new[] { Cast.Fosco, Cast.Ottavia })
            foreach (var i in Items.All.Where(i => i.Wearable))
            {
                var (kit, body) = (s.KitOf(who), Wardrobe.BodyOf(s, who));
                var then = ItemText.With(kit, i);
                Assert.That(then[i.Slot], Is.EqualTo(i.Id));
                var rows = ItemText.Rows(kit, then, body, i.Slot);
                Assert.That(rows.Select(r => r.What), Is.Unique);
                var defense = Wardrobe.Defense(then, body) - Wardrobe.Defense(kit, body);
                if (defense != 0) Assert.That(rows.Single(r => r.What == "Difesa").Sign, Is.EqualTo(System.Math.Sign(defense)), i.Name);
                Assert.That(ItemText.Words(i), Is.Not.Empty);
            }
        }
    }
}
