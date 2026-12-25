using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class TimingTests
    {
        private static Line Asking(params Choice[] choices) => new Line(Cast.Fosco, "E adesso?", choices);

        [Test]
        public void WithoutAnAnswer_TheyDecide_OrNothingIsSaid()
        {
            var dice = new SavedDice(1);
            var own = Asking(new Choice { Text = "a", Kind = "Con dolcezza" }, new Choice { Text = "b", Kind = "Lascialo scegliere", Devotion = 1 });
            Assert.That(Timing.Silence(own, dice), Is.EqualTo(1));
            Assert.That(Timing.Silence(Asking(new Choice { Text = "a" }, new Choice { Text = "Resta in silenzio." }), dice), Is.EqualTo(1));
            var picked = new HashSet<int>();
            var free = Asking(new Choice { Text = "a", Cost = 1 }, new Choice { Text = "b" }, new Choice { Text = "c", Devotion = -2 }, new Choice { Text = "d" });
            for (var i = 0; i < 50; i++) picked.Add(Timing.Silence(free, dice));
            Assert.That(picked, Is.EquivalentTo(new[] { 1, 3 }));
        }

        [Test]
        public void ASilentChoice_CountsForTheStory_NotForYou()
        {
            var s = PhaseOneState.New(1);
            s.power = 2;
            var line = Asking(new Choice { Text = "a", Cost = 1, Devotion = 3, Bond = 2, Fact = "fatto", Note = "nota" });
            Assert.That(s.Pick(line, 0, alone: true), Is.True);
            Assert.That((s.power, s.devotion, s.bond, s.notes.Count, s.line, s.picks.Single()), Is.EqualTo((2, 0, 2, 0, 1, 0)));
            Assert.That(s.Has("fatto"), Is.True);
        }

        [Test]
        public void AwakeYouSpeakOnlyWhenItIsYourBusiness()
        {
            var s = PhaseOneState.New(1);
            s.step = Steps.Capanna;
            var own = new Choice { Text = "a", Kind = "Lascialo scegliere" };
            var line = Asking(own, new Choice { Text = "b" });
            Assert.That(Timing.Offered(s, line), Is.EqualTo(new[] { 1 }));
            Assert.That(Timing.Offered(s, Asking(own, new Choice { Text = "b" }).OnTheirOwn()), Is.Empty);
            s.step = Steps.Sogno;
            Assert.That(Timing.Offered(s, line.OnTheirOwn()), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void OnlyDreamsWait()
        {
            foreach (var step in new[] { Steps.Sogno, Steps.SognoMondo, Steps.Poteri, Steps.ScontroProva }) Assert.That(Timing.Waits(step), Is.True, step);
            foreach (var step in new[] { Steps.Risveglio, Steps.Scontro, Steps.Gormash, Steps.Sera, Steps.Cammino, Steps.Mondo, Steps.Gufo }) Assert.That(Timing.Waits(step), Is.False, step);
        }

        [Test]
        public void LongerLines_StayLonger()
        {
            Assert.That(Timing.Reading("Sì."), Is.InRange(1.5f, 3));
            Assert.That(Timing.Reading(new string('a', 200)), Is.GreaterThan(10));
            Assert.That(Timing.Choosing(Dialogues.Awakening(PhaseOneState.New(1)).Last()), Is.InRange(12, 40));
        }
    }
}
