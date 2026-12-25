using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I livelli vengono solo dall'esperienza, e si prendono dormendo.</summary>
    public class LevelTests
    {
        /// <summary>Sceglie i poteri del sogno in corso, come farebbe il giocatore, e si sveglia.</summary>
        private static void Choose(PhaseOneState s, int seed = 1)
        {
            var b = Spells.BranchOf(s.branch) ?? Spells.Branches[seed % Spells.Branches.Length];
            switch (s.step)
            {
                case Steps.Notte:
                    Spells.Learn(s, Spells.Cantrips[seed % 5].Act, Spells.Common[seed % 5].Act);
                    s.GoTo(Steps.DopoProva);
                    break;
                case Steps.TerzaNotte:
                    Spells.Specialize(s, b.Id, Spells.Common[seed % 5].Act, b.Others[seed % 4].Act);
                    s.GoTo(Steps.DopoRamo);
                    break;
                case Steps.QuartaNotte:
                    Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips.First(c => !s.spells.Contains(c.Act.ToString())).Act, Spells.Choices(b).Take(3).Select(x => x.Act).ToArray());
                    s.GoTo(Steps.DopoCrescita);
                    break;
                case Steps.SognoQuinto:
                    Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
                    s.GoTo(Steps.DopoUltima);
                    break;
                default: return;
            }
            s.AfterLevel();
        }

        [Test]
        public void ALevel_WaitsForTheNight()
        {
            var s = PhaseOneState.New(1);
            s.Learn(299);
            s.Hour = 22;
            s.Sleep(Steps.Mattina);
            Assert.That((s.step, s.level, s.day), Is.EqualTo((Steps.Mattina, 1, 2)), "non basta: si dorme e basta");
            s.Learn(1);
            Assert.That((s.level, s.LevelReady, s.LevelProgress), Is.EqualTo((1, true, 1f)));
            Assert.That(s.LevelText, Does.Contain("300 / 300").And.Contain("riposo lungo"));
            s.Hour = 22;
            s.Sleep(Steps.Mattina);
            Assert.That((s.step, s.level, s.day), Is.EqualTo((Steps.Notte, 2, 2)));
            Choose(s);
            Assert.That((s.step, s.day, s.LevelReady, s.afterLevel), Is.EqualTo((Steps.Mattina, 3, false, "")));
        }

        [Test]
        public void ManyLevelsAtOnce_ComeOnePerNight_InOrder()
        {
            var s = PhaseOneState.New(1);
            s.Learn(5000);
            var nights = new List<string>();
            for (var i = 0; i < 6; i++)
            {
                s.Sleep(Steps.VotoMondo);
                nights.Add(s.step);
                Choose(s);
                Assert.That(s.step, Is.EqualTo(Steps.VotoMondo));
            }
            Assert.That(nights, Is.EqualTo(new[] { Steps.Notte, Steps.TerzaNotte, Steps.QuartaNotte, Steps.SognoQuinto, Steps.VotoMondo, Steps.VotoMondo }));
            Assert.That((s.level, s.day, s.Experience, s.LevelText), Is.EqualTo((5, 7, 5000, "Livello 5 · 5000 esperienza")));
        }

        [Test]
        public void AnotherDreamTheSameNight_DoesNotSpendADay()
        {
            var s = PhaseOneState.New(1);
            s.Learn(300);
            s.Sleep(Steps.SognoFogli);
            Choose(s);
            Assert.That((s.step, s.day), Is.EqualTo((Steps.SognoFogli, 1)));
        }

        [Test]
        public void TheAssault_WaitsForLevelFive()
        {
            var s = PhaseOneState.New(1);
            s.Learn(1000);
            var nights = 0;
            for (s.Sleep(Steps.Consiglio); s.step != Steps.Consiglio && nights < 9; nights++) Choose(s);
            Assert.That((s.step, s.level, nights, s.Experience), Is.EqualTo((Steps.Consiglio, 5, 4, 3000)));
            Assert.That(s.day, Is.EqualTo(1 + 4 + 20), "quattro notti e venti giorni di pratica");
            Assert.That(s.Has("conquista-pronta"), Is.True);
        }

        [Test]
        public void OldSaves_KeepTheirLevelAndTheirPlace()
        {
            // Livello preso con una missione, senza esperienza: resta, e la barra parte dalla sua soglia.
            var s = PhaseOneState.New(1);
            s.level = 2;
            s.GoTo(Steps.Notte);
            Assert.That((s.Experience, s.LevelProgress), Is.EqualTo((300, 0f)));
            Choose(s);
            Assert.That((s.step, s.LevelReady), Is.EqualTo((Steps.Mattina, false)));
            // Era alla quinta notte, già al livello 5 ma senza le ultime magie.
            s.level = 5;
            s.branch = Spells.Branches[0].Id;
            s.gift = Gifts.All[0].Id;
            s.Sleep(Steps.Consiglio);
            Assert.That((s.step, s.level), Is.EqualTo((Steps.SognoQuinto, 5)));
        }

        [Test]
        public void TheDreams_MakeSense_WhateverCameBefore()
        {
            foreach (var done in new[] { false, true })
            {
                var s = PhaseOneState.New(1);
                if (done) s.threads.AddRange(new[] { Dagna.MillThread, Beast.PoacherThread, MissingBoy.Name });
                if (done) s.errand = MissingBoy.Name;
                if (done) s.Remember(Relic.Ordered);
                s.gift = Gifts.All[0].Id;
                var all = new IEnumerable<Line>[] { Lesson.Night(s), Lesson.Before(s), Lesson.ThirdNight(s), Lesson.FourthNight(s), Lesson.AfterGrowth(s), Lesson.FifthNight(s), Lesson.AfterFifth(s) }
                    .SelectMany(l => l).SelectMany(l => (l.Choices ?? new Choice[0]).SelectMany(c => c.Then.Select(t => t.Text).Append(c.Text)).Append(l.Text)).ToList();
                foreach (var word in new[] { "ragazza", "mugnaio", "cuccioli", "orsa", "bracconiere", "mantice", "Gorrok", "Gormash", "capo del paese" })
                    if (!done) Assert.That(all.Any(t => t.Contains(word)), Is.False, word);
            }
        }
    }
}
