using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Bolas, il gufo dell'alba: quando arriva, cosa scambia, e che non torni mai più di quattro volte.</summary>
    public class BolasTests
    {
        private static PhaseOneState New(int seed, int met = 0)
        {
            var s = PhaseOneState.New(seed);
            s.bolas.met = met;
            return s;
        }

        /// <summary>Una notte al campo, dalle 20 alle 8, a passi di <paramref name="step"/> ore. Rende quante volte è arrivato, e a che ora.</summary>
        private static List<float> Night(PhaseOneState s, float step)
        {
            var seen = new List<float>();
            s.Hour = 20;
            while (s.Hour >= 20 || s.Hour < 8)
            {
                var before = s.Hour;
                Clock.Pass(s, step);
                if (Bolas.Comes(s, before)) seen.Add(s.Hour);
            }
            return seen;
        }

        private static void Meet(PhaseOneState s, int pick = 0)
        {
            s.GoTo(Steps.Gufo);
            var said = new List<string>();
            for (var l = Bolas.Talk(s); s.line < l.Count; l = Bolas.Talk(s))
            {
                for (var i = 0; i < said.Count; i++) Assert.That(l[i].Text, Is.EqualTo(said[i]));
                var line = l[s.line];
                said.Add(line.Text);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, pick), Is.True);
                else s.line++;
            }
            Bolas.Close(s);
        }

        [Test]
        public void HeComesOnlyBetween420And8_OnceANight([Values(0.05f, 0.4f, 1.7f, 4f)] float step)
        {
            var nights = 0;
            for (var seed = 1; seed <= 300; seed++)
            {
                var seen = Night(New(seed), step);
                Assert.That(seen.Count, Is.LessThanOrEqualTo(1));
                nights += seen.Count;
                foreach (var hour in seen) Assert.That(hour, Is.InRange(4.33f, 8f));
            }
            Assert.That(nights, Is.InRange(80, 160));
        }

        [Test]
        public void EachTrade_GivesBackWhatHeGotTheTimeBefore([Values(0, 1, 2)] int trinket)
        {
            var s = New(1);
            var potions = Market.PotionsWanted(s, Cast.Fosco);
            Meet(s, trinket);
            Assert.That(s.bolas.trinket, Is.EqualTo(trinket));
            Assert.That(s.bolas.things, Is.EquivalentTo(new[] { Bolas.Flask }));
            Assert.That(Market.PotionsWanted(s, Cast.Fosco), Is.EqualTo(potions + 1));

            Assert.That(Bolas.CanCome(s), Is.False, "senza lampada non torna");
            Bolas.Arrive(s);
            Meet(s);
            Assert.That(s.bolas.things, Is.EquivalentTo(new[] { Bolas.Flask, Bolas.Trinket }));

            Assert.That(Bolas.CanCome(s), Is.False, "senza pietra non torna");
            Bolas.Arrive(s);
            Meet(s);
            Assert.That(s.bolas.things, Is.EquivalentTo(new[] { Bolas.Flask, Bolas.Trinket, Bolas.Lamp }));

            Meet(s);
            Assert.That(s.bolas.things, Is.EquivalentTo(new[] { Bolas.Flask, Bolas.Trinket, Bolas.Lamp, Bolas.Holding }));
            Assert.That(Bolas.EndlessInventory(s), Is.True);
            Assert.That(s.bolas.gone, Is.True);
            Bolas.Bury(s);
            Assert.That(Bolas.Pockets(s).Count(), Is.EqualTo(4));
        }

        [Test]
        public void AfterTheFourthTime_HeNeverComesBack()
        {
            for (var seed = 1; seed <= 100; seed++)
            {
                var s = New(seed, Bolas.Meetings);
                Assert.That(Night(s, 0.3f), Is.Empty);
                Bolas.Arrive(s);
                Assert.That(s.bolas.things, Is.Empty);
            }
        }
    }
}
