using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class RaiseTests
    {
        private static Fighter Put(Fighter f, float x, float d)
        {
            f.MoveTo(new Spot(x, d));
            return f;
        }

        /// <summary>Tocca a Fosco, con Ottavia a terra e un bandito lontano.</summary>
        private static Fight WithOttaviaDown(float x = -2, params Fighter[] more)
        {
            var ottavia = Put(Bestiary.Ottavia(), x, 1.2f);
            ottavia.hp = 0;
            ottavia.poison = 3;
            ottavia.stuck = true;
            var f = Fight.Start(Arena.Road, new SavedDice(3), new[] { Put(Bestiary.Fosco(14, 14, 1), -3, 1.2f), ottavia, Put(Bestiary.Bandit("b", "Bandito", 60), 8, 1) }.Concat(more), Cast.Fosco);
            f.NextTurn();
            return f;
        }

        [Test]
        public void Raising_CostsTheAction_AndBringsThemBack()
        {
            var f = WithOttaviaDown();
            var o = f.Find(Cast.Ottavia);
            Assert.That(f.TargetsOf(Act.Rialza), Is.EqualTo(new[] { o }));
            Assert.That(f.StatesOf(o), Is.EqualTo(new[] { "a terra" }));
            var events = f.Use(Act.Rialza, o.id);
            Assert.That(events[0].Kind, Is.EqualTo(FightEventKind.Rialza));
            Assert.That(o.hp, Is.EqualTo((o.maxHp + 3) / 4));
            Assert.That((o.poison, o.stuck, f.S.action, f.S.bonus), Is.EqualTo((0, false, false, true)));
            Assert.That(f.WhyNot(Act.Rialza), Is.Not.Null);
        }

        [Test]
        public void Raising_NeedsToBeClose_AndSomeoneToRaise()
        {
            var f = WithOttaviaDown(2);
            Assert.That(f.WhyNot(Act.Rialza), Is.EqualTo("nessuno vicino"));
            Assert.That(f.Use(Act.Rialza, Cast.Ottavia), Is.Empty);
            var near = WithOttaviaDown();
            near.Find(Cast.Ottavia).lost = true;
            Assert.That(near.TargetsOf(Act.Rialza), Is.Empty, "dalla fossa non si torna");
        }

        [Test]
        public void Raised_DoesNotStandOnSomeoneElse()
        {
            var f = WithOttaviaDown(-2, Put(Bestiary.Nello(), -2, 1.2f));
            f.Use(Act.Rialza, Cast.Ottavia);
            Assert.That(f.Find(Cast.Ottavia).At.To(f.Find(Cast.Nello).At), Is.GreaterThan(0.5f));
        }

        [Test]
        public void Alone_TheyRaiseEachOther()
        {
            // Fosco in automatico, senza nemici attorno; poi Nello, che ci arriva camminando.
            var f = WithOttaviaDown(-1);
            Assert.That(f.AutoTurn().Any(e => e.Kind == FightEventKind.Rialza && e.Who == Cast.Fosco), Is.True);
            var g = WithOttaviaDown(0, Put(Bestiary.Nello(), -4, 2.4f));
            for (var i = 0; i < 4 && g.Current.id != Cast.Nello; i++) g.NextTurn();
            Assert.That(g.AutoTurn().Any(e => e.Kind == FightEventKind.Rialza && e.Who == Cast.Nello), Is.True);
        }

        [Test]
        public void WhenFoscoFalls_ItIsStillOver()
        {
            for (var seed = 1; seed < 40; seed++)
            {
                var f = Fight.Start(Arena.Road, new SavedDice(seed), new[] { Put(Bestiary.Fosco(1, 14, 0), -3, 1.2f), Put(Bestiary.Ottavia(), 6, -2), Put(Bestiary.Bandit("b", "Bandito", 60), -2, 1.2f) }, Cast.Fosco);
                f.NextTurn();
                while (f.Current.id != "b") f.NextTurn();
                f.AutoTurn();
                if (f.Find(Cast.Fosco).Alive) continue;
                Assert.That((f.S.over, f.S.won), Is.EqualTo((true, false)));
                return;
            }
            Assert.Fail("mai caduto");
        }

        [Test]
        public void SpareBlows_GoToWhoeverIsLeft()
        {
            var both = 0;
            for (var seed = 1; seed < 40; seed++)
            {
                var ottavia = Put(Bestiary.Ottavia(), 5, 1);
                ottavia.hp = 1;
                var f = Fight.Start(Arena.Road, new SavedDice(seed), new[] { Put(Bestiary.Bear(40), 4, 1), ottavia, Put(Bestiary.Nello(), 3, 1.4f), Put(Bestiary.Fosco(14, 14, 0), -8, 1) }, "orsa");
                f.NextTurn();
                var blows = f.AutoTurn().Where(e => e.Kind == FightEventKind.Colpo && e.Who == "orsa").Select(e => e.Target).Distinct();
                if (blows.Count() == 2) both++;
            }
            Assert.That(both, Is.GreaterThan(0));
        }
    }
}
