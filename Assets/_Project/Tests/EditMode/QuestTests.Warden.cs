using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>La città che il Custode Immoto sta fermando: come si ferma, come la si sveglia, e chi ci rimette.</summary>
    public partial class QuestTests
    {
        private static string Quiet => Map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != "altamura" && r.Id != First && r.Id != Last).OrderBy(r => r.Threat).ThenBy(r => r.Id, StringComparer.Ordinal).First().Id;

        private static (PhaseOneState s, Town town) Slowing(int seed, int days, bool nello = true)
        {
            var s = Abroad(seed, Quiet, nello).S;
            s.Remember(Conquest.Finished);
            s.power = 9;
            Residents.Open(s, Map, Quiet);
            Wait(s, Devourer.Before + days);
            return (s, Residents.Find(s, Quiet).town);
        }

        private static void NeatStill(Town t)
        {
            foreach (var d in t.deeds.Where(Rules.OfStill))
                Assert.That(d.text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—").And.Not.Contain("Custode"));
        }

        /// <summary>Una lite per conto della patrona, come quelle che nascono nei sogni.</summary>
        private static void Noise(PhaseOneState s, Town t)
        {
            var two = t.people.Where(p => t.Here(p) && p.Adult && !t.still.Holds(p.id)).Skip(s.day % 5).Take(2).ToList();
            s.plots.Add(new Plot { dreamt = true, town = Quiet, dreamer = two[0].id, target = two[1].id, act = "affronta", risk = 0, title = "prova", aim = LifeStory.Dark, day = s.day, due = s.day + 1 });
        }

        [Test]
        public void TheWarden_StartsWithTheOthers_FromTheQuietestCity()
        {
            var s = Abroad(1).S;
            Wait(s, Devourer.Before);
            Assert.That((s.devourer.city, s.ashKing.city, s.warden.city), Is.EqualTo((First, Last, Quiet)));
            Wait(s, 500);
            var w = s.warden;
            Assert.That(w.taken.Count, Is.InRange(4, 6));
            Assert.That(w.taken, Is.Unique.And.Not.Contain("altamura"));
            Assert.That(w.taken.Intersect(s.devourer.taken.Concat(s.ashKing.taken).Concat(s.ashKing.lost)), Is.Empty, "una città è di uno solo");
        }

        [Test]
        public void FarAway_TheStatue_IsHeard_ButNotWhose()
        {
            var name = Map.Get(Quiet).Name;
            var heard = Wait(Abroad(3).S, Devourer.Before + 75).Where(x => x.text.Contains(name)).ToList();
            foreach (var (day, text) in heard) TestContext.WriteLine(day + " " + text);
            Assert.That(heard.Count, Is.EqualTo(5));
            Assert.That(heard.Any(x => x.text.Contains("Custode")), Is.False);
        }

        [Test]
        public void LeftAlone_TheCityStops_InSixtyDays([Values(1, 2, 3, 4)] int seed)
        {
            var (s, t) = Slowing(seed, 58);
            Assert.That(t.still.stopped, Is.False);
            Assert.That(t.still.shocks, Is.Empty, "quello che succede da solo non basta");
            TestContext.WriteLine($"fermi prima della fine: {t.still.stone.Count}");
            Assert.That(t.still.stone.Count, Is.InRange(4, 20));
            Wait(s, 4);
            Assert.That((t.still.stopped, t.still.hers, Warden.StageAt(s, Quiet)), Is.EqualTo((true, false, Still.Stopped)));
            Assert.That(s.warden.taken, Does.Contain(Quiet));
            Assert.That(t.people.Count(p => t.Here(p) && !t.still.Holds(p.id)), Is.LessThanOrEqualTo(1), "uno ha il singhiozzo");
            var deeds = t.deeds.Count;
            Wait(s, 20);
            Assert.That(t.deeds.Count, Is.LessThanOrEqualTo(deeds + 3), "non succede più niente");
            NeatStill(t);
        }

        [Test]
        public void ThreeShocks_InTenDays_BreakTheStatue([Values(5, 30, 50)] int day, [Values(1, 2)] int seed)
        {
            var (s, t) = Slowing(seed, day);
            for (var i = 0; i < 15 && !t.still.cracked; i++)
            {
                if (i % 3 == 0) Noise(s, t);
                Quests.Refresh(s, Map);
                s.GoTo(s.step);
                Wait(s, 1);
                s.GoTo(s.step);
            }
            Wait(s, 2);
            TestContext.WriteLine(t.deeds.Last(Rules.OfStill).text + " | " + string.Join(" / ", s.plots.Select(p => p.begun + p.told)) + " | " + string.Join(",", t.still.shocks));
            Assert.That((t.still.cracked, t.still.stone.Count), Is.EqualTo((true, 0)));
            Assert.That(s.warden.lost, Does.Contain(Quiet));
            Assert.That(Warden.StageAt(s, Quiet), Is.EqualTo(Still.None));
            NeatStill(t);
        }

        [Test]
        public void TooSlow_TheCrackCloses_AndTheStatueComesForWhoMadeNoise()
        {
            var (s, t) = Slowing(5, 5);
            Noise(s, t);
            var who = s.plots.Last().dreamer;
            Wait(s, 1);
            s.GoTo(s.step);
            Wait(s, 2);
            Assert.That((t.still.shocks.Count, t.still.noisy), Is.EqualTo((1, who)));
            Wait(s, Rules.Reaches + 1);
            Assert.That(t.still.stone, Does.Contain(who));
            Assert.That(Sleepers.Asleep(s, Quiet).Any(x => x.Id == who), Is.False, "nel suo sogno non c'è più niente");
            Wait(s, Rules.Within + 2);
            Noise(s, t);
            Wait(s, 1);
            s.GoTo(s.step);
            Wait(s, 2);
            Assert.That(t.still.cracked, Is.False);
            NeatStill(t);
        }

        [Test]
        public void OneStaysAwake_AndTheCityIsHers([Values(1, 2, 3)] int seed)
        {
            var (s, t) = Slowing(seed, 30);
            var id = Sleepers.Asleep(s, Quiet).First(x => x.Can).Id;
            s.Hour = 23;
            var k = Sleepers.Enter(s, Quiet, id);
            var word = Sleepers.Words(s, k, "").Single(b => b.Kind == Bubble.Tale).Text;
            Assert.That(Sleepers.CostOf(s, k, word), Is.EqualTo(1));
            Assert.That(Sleepers.Speak(s, k, word), Is.True);
            Assert.That((k.over, t.still.awake), Is.EqualTo((false, -1)), "prima si deve fidare");
            Sleepers.Speak(s, k, "Che cosa desideri?");
            Sleepers.Speak(s, k, "Di che cosa hai paura?");
            Assert.That((k.over, t.still.awake, s.power), Is.EqualTo((true, id, 8)));
            s.Hour = 10;
            Wait(s, 34);
            Assert.That((t.still.stopped, t.still.hers, t.still.witness), Is.EqualTo((true, true, id)));
            Assert.That((Warden.Threads(s, Quiet), s.warden.taken.Contains(Quiet)), Is.EqualTo((1, false)));
            s.Remember(Warden.Known);
            Assert.That(string.Join(" ", Warden.News(s, Map).Lines), Does.Contain("il filo lo tieni tu"));
            Wait(s, 5);
            Assert.That(Quests.Here(s).Any(q => q.story == Trouble.Stone), Is.False);
        }

        private static Quest Statue(PhaseOneState s) => Quests.Here(s).FirstOrDefault(q => q.story == Trouble.Stone);

        private static Quest Hang(PhaseOneState s)
        {
            for (var i = 0; i < 15 && Statue(s) == null; i++) Wait(s, 1);
            return Statue(s);
        }

        [Test]
        public void TheStatue_CanBeBroken([Range(0, 2)] int end, [Values] bool nello, [Values(30, 66)] int day)
        {
            var (s, t) = Slowing(2, day, nello);
            var q = Hang(s);
            Assert.That(q, Is.Not.Null);
            var stopped = t.still.stopped;
            s.errand = q.id;
            var story = Story.Of(q);
            foreach (var text in new[] { story.Title, story.Sheet, story.TooLate, story.OnTheWay(s) }) Assert.That(text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—").And.Not.Contain("Custode"));
            Do(s, 1, end + 1);
            s.errand = "";
            Assert.That((q.done, story.End(s), s.Has(Warden.Known)), Is.EqualTo((true, end, true)));
            Assert.That(t.still.Holds(q.other.id), Is.False);
            Wait(s, 2);
            if (end == 0) Assert.That((t.still.cracked, t.still.shocks.Count), Is.EqualTo((stopped, stopped ? 0 : 1)));
            if (end == 1) Assert.That((t.still.cracked, t.still.shocks.Count), Is.EqualTo((false, 0)));
            if (end == 2) Assert.That((t.still.awake, t.still.hers), Is.EqualTo((q.other.id, stopped)));
            if (stopped) Assert.That((s.warden.taken.Contains(Quiet), s.warden.lost.Contains(Quiet), s.warden.hers.Contains(Quiet)), Is.EqualTo((end == 1, end == 0, end == 2)));
            NeatStill(t);
        }

        [Test]
        public void TheParty_MakesNoise_AndFoscoStopsForADay([Values] bool shaken)
        {
            var (s, t) = Slowing(2, 30);
            var q = Hang(s);
            s.errand = q.id;
            Do(s, 1, 1);
            s.errand = "";
            Assert.That(Warden.Stiff(s), Is.True);
            var trip = new WorldTrip(s, Map);
            s.GoTo(Steps.VotoMondo);
            s.world.stay = true;
            var power = s.power;
            Read(s, trip.Morning, shaken ? 0 : 1);
            Assert.That(trip.Depart(), Is.EqualTo(Steps.Mondo));
            Assert.That((Warden.Stiff(s), s.world.stay, s.power, s.life.extra), Is.EqualTo((false, false, power - (shaken ? 1 : 0), !shaken)));
        }

        [Test]
        public void ACityStoppedBeforeAnyoneSawIt_IsFoundLikeThat()
        {
            var s = Abroad(4).S;
            Wait(s, Devourer.Before + 70);
            Assert.That(s.warden.taken, Does.Contain(Quiet));
            s.world.at = Quiet;
            var t = Residents.Open(s, Map, Quiet).town;
            Assert.That(t.still.stopped, Is.True);
            Assert.That(Hang(s), Is.Not.Null);
        }

        [Test]
        public void TheStatue_SavedAndLoaded_GoesOnTheSame()
        {
            var (s, t) = Slowing(6, 35);
            Noise(s, t);
            var other = (PhaseOneState)PhaseOneTests.Photo(s);
            foreach (var x in new[] { s, other })
                for (var i = 0; i < 30; i++)
                {
                    x.GoTo(x.step);
                    Wait(x, 1);
                }
            var (a, b) = (t.still, Residents.Find(other, Quiet).town.still);
            Assert.That((b.stopped, b.told, string.Join(",", b.stone), string.Join(",", b.shocks)), Is.EqualTo((a.stopped, a.told, string.Join(",", a.stone), string.Join(",", a.shocks))));
        }
    }
}
