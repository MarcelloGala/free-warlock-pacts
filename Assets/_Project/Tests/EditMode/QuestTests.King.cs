using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>La storia del Re di Cenere: come cresce, come finisce, e come le si cambia il finale nei sogni.</summary>
    public partial class QuestTests
    {
        private static string Last => Map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != "altamura").OrderByDescending(r => WorldMap.Distance(Map.Get(WorldTrip.Home), r)).ThenBy(r => r.Id, StringComparer.Ordinal).First().Id;

        /// <summary>Il gruppo è nella città in cui si recita, da questi giorni.</summary>
        private static (PhaseOneState s, Town town) Onstage(int seed, int days, bool nello = true)
        {
            var s = Abroad(seed, Last, nello).S;
            s.Remember(Conquest.Finished);
            s.power = 9;
            Residents.Open(s, Map, Last);
            Wait(s, Devourer.Before + days);
            return (s, Residents.Find(s, Last).town);
        }

        private static void Neat(Town t)
        {
            foreach (var d in t.deeds.Where(Rules.OfTale))
                Assert.That(d.text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—").And.Not.Contain("Re di Cenere"));
        }

        /// <summary>Entra nel sogno di chi recita, lo fa fidare, e gli dice questa frase.</summary>
        private static SleepTalk Dream(PhaseOneState s, Person p, string text)
        {
            var hour = s.Hour;
            s.Hour = 23;
            var k = Sleepers.Enter(s, Last, p.id);
            Assert.That(k, Is.Not.Null);
            Assert.That(k.answer, Does.Contain("come finisce").Or.Contain("il finale che dicevi"));
            foreach (var x in new[] { "Che cosa desideri?", "Di che cosa hai paura?", text }) if (!k.over) Assert.That(Sleepers.Speak(s, k, x), Is.True, x);
            s.Hour = hour;
            return k;
        }

        private static Person Actor(PhaseOneState s, Town t) => Sleepers.Asleep(s, Last).Where(x => x.Can && x.Note == "Recita nel sonno.").Select(x => t.Get(x.Id)).First();

        private const string Good = "Il re posa la corona, chiede scusa e torna a casa.";

        [Test]
        public void TheKing_StartsWithTheDevourer_FromTheFarthestCity()
        {
            var s = Abroad(1).S;
            Wait(s, Devourer.Before - 1);
            Assert.That(s.ashKing.city, Is.Empty);
            Wait(s, 1);
            Assert.That((s.devourer.city, s.ashKing.city), Is.EqualTo((First, Last)));
            Wait(s, 500);
            var (d, k) = (s.devourer, s.ashKing);
            Assert.That(k.taken.Count + k.lost.Count, Is.InRange(4, 6));
            Assert.That(k.taken.Concat(k.lost), Is.Unique.And.Not.Contain("altamura").And.Not.Contain(WorldTrip.Home));
            Assert.That(k.taken.Intersect(d.taken), Is.Empty, "una città è di uno solo");
        }

        [Test]
        public void FarAway_TheStory_IsHeard_ButNotWhoWroteIt()
        {
            var name = Map.Get(Last).Name;
            var heard = Wait(Abroad(3).S, Devourer.Before + 60).Where(x => x.text.Contains(name)).ToList();
            foreach (var (day, text) in heard) TestContext.WriteLine(day + " " + text);
            Assert.That(heard.Count, Is.EqualTo(5));
            Assert.That(heard.Any(x => x.text.Contains("Cenere")), Is.False);
        }

        [Test]
        public void LeftAlone_TheStory_EndsInARevolt_AndOftenInACrown()
        {
            int crowned = 0, failed = 0, days = 0;
            for (var seed = 1; seed <= 60; seed++)
            {
                var (s, t) = Onstage(seed, 34);
                Assert.That(t.deeds.Select(d => d.kind), Does.Contain("simbolo").And.Contain("battute").And.Contain("incendio"));
                Assert.That(t.play.reciting.Count, Is.InRange(5, Rules.Reciting));
                for (var i = 0; i < 90 && s.ashKing.city == Last; i++, days++) Wait(s, 1);
                Neat(t);
                Assert.That(s.ashKing.city, Is.Not.EqualTo(Last), "prima o poi finisce");
                Assert.That(t.deeds.Any(d => d.kind == "rivolta"), Is.True);
                if (t.play.crowned) crowned++;
                else failed++;
                Assert.That((s.ashKing.taken.Contains(Last), s.ashKing.lost.Contains(Last)), Is.EqualTo((t.play.crowned, t.play.failed)));
                Assert.That(AshKing.StageAt(s, Last), Is.EqualTo(t.play.crowned ? Play.Crowned : Play.None));
            }
            TestContext.WriteLine($"incoronati {crowned}, falliti {failed}, in media {34 + days / 60f:0} giorni");
            Assert.That(crowned, Is.InRange(32, 46), "vince spesso, non sempre: lo stesso di dove nessuno guarda");
            Assert.That(34 + days / 60f, Is.InRange(42, 60));
        }

        [Test]
        public void ThreeOtherEndings_OnThreeNights_StopTheStory([Values(1, 2, 3)] int seed, [Values(12, 25, 60)] int day)
        {
            var (s, t) = Onstage(seed, day);
            // Dove la rivolta è già fallita da sola non c'è più niente da cambiare: se ne prova un'altra.
            for (var other = seed + 10; !t.play.On; other += 10) (s, t) = Onstage(other, day);
            for (var night = 1; night <= 3; night++)
            {
                var p = Actor(s, t);
                var k = Dream(s, p, Good);
                TestContext.WriteLine(k.answer);
                Assert.That((k.over, t.play.changed.Count), Is.EqualTo((true, night)));
                Assert.That(Rules.Recites(t, p), Is.False);
                if (night < 3)
                {
                    var other = Dream(s, Actor(s, t), Good);
                    Assert.That((other.over, t.play.changed.Count), Is.EqualTo((false, night)), "una persona per notte");
                }
                Wait(s, 1);
            }
            Assert.That((t.play.ended, t.play.reciting.Count), Is.EqualTo((true, 0)));
            Wait(s, 1);
            Assert.That(s.ashKing.lost, Does.Contain(Last));
            Assert.That(s.ashKing.taken.Append(s.ashKing.city), Does.Not.Contain(Last));
            Assert.That(t.great.on && t.great.deed == t.play.revolt, Is.False, "la rivolta si spegne");
            Neat(t);
        }

        [Test]
        public void WhoDoesNotTrustYou_KeepsTheOldLine_ButRemembersYours()
        {
            var (s, t) = Onstage(4, 15);
            var p = Actor(s, t);
            s.Hour = 23;
            var k = Sleepers.Enter(s, Last, p.id);
            Assert.That(Sleepers.Words(s, k, "").Count(b => b.Kind == Bubble.Tale), Is.EqualTo(4));
            Assert.That(Sleepers.Speak(s, k, Good), Is.True);
            Assert.That((k.over, k.fear, t.play.changed.Count), Is.EqualTo((false, 0, 0)));
            Sleepers.Speak(s, k, "Che cosa desideri?");
            Assert.That(k.over, Is.False);
            Sleepers.Speak(s, k, "Di che cosa hai paura?");
            Assert.That((k.over, t.play.changed.Count), Is.EqualTo((true, 1)), "quando si fida, cambia battuta da sé");
        }

        [Test]
        public void WhoDoesNotRecite_KnowsNothingOfTheStory()
        {
            var (s, t) = Onstage(4, 15);
            var p = Sleepers.Asleep(s, Last).Where(x => x.Can && !t.play.reciting.Contains(x.Id)).Select(x => x.Id).First();
            s.Hour = 23;
            var k = Sleepers.Enter(s, Last, p);
            Assert.That(Sleepers.Words(s, k, "").Any(b => b.Kind == Bubble.Tale), Is.False);
            Sleepers.Speak(s, k, Good);
            Assert.That((k.over, t.play.changed.Count), Is.EqualTo((false, 0)));
        }

        [Test]
        public void TheKing_CanHaveTheNameYouChoose()
        {
            int hers = 0, his = 0;
            for (var seed = 1; seed <= 12; seed++)
            {
                var (s, t) = Onstage(seed, 24);
                var p = Actor(s, t);
                s.Hour = 23;
                var k = Sleepers.Enter(s, Last, p.id);
                var heir = Sleepers.Names(s, k).First(b => b.Kind == Bubble.Person && b.Id != "p" + t.chief);
                var text = Sleepers.Drop(s, k, "Il re si chiama", heir);
                Assert.That(Sleepers.CostOf(s, k, text), Is.EqualTo(1));
                var power = s.power;
                Sleepers.Speak(s, k, text);
                Sleepers.Speak(s, k, "Che cosa desideri?");
                Sleepers.Speak(s, k, "Di che cosa hai paura?");
                Assert.That((k.over, t.play.heir, power - s.power), Is.EqualTo((true, int.Parse(heir.Id.Substring(1)), 1)));
                s.Hour = 10;
                for (var i = 0; i < 90 && s.ashKing.city == Last; i++) Wait(s, 1);
                if (!t.play.crowned) continue;
                if (t.play.hers)
                {
                    hers++;
                    Assert.That(t.chief, Is.EqualTo(int.Parse(heir.Id.Substring(1))));
                    Assert.That((AshKing.Threads(s, Last), s.ashKing.taken.Contains(Last)), Is.EqualTo((1, false)));
                    s.Remember(AshKing.Known);
                    Assert.That(string.Join(" ", AshKing.News(s, Map).Lines), Does.Contain("filo in mano tua"));
                }
                else his++;
            }
            TestContext.WriteLine($"suoi {hers}, del Re {his}");
            Assert.That(hers, Is.GreaterThan(4).And.GreaterThan(his * 2));
        }

        private static Quest Masks(PhaseOneState s) => Quests.Here(s).FirstOrDefault(q => q.story == Trouble.Lines);

        [Test]
        public void WhoChangedTheEnding_IsHunted_AndSilencedIfNobodyComes()
        {
            var (s, t) = Onstage(2, 14);
            var p = Actor(s, t);
            Dream(s, p, Good);
            Wait(s, 1);
            Assert.That(t.play.hunted, Is.EqualTo(p.id));
            Wait(s, Rules.Hunt);
            Assert.That((t.play.changed.Contains(p.id), t.play.mute.Contains(p.id)), Is.EqualTo((false, true)));
            Assert.That(Masks(s), Is.Null);
            Wait(s, 3);
            Assert.That(t.play.reciting, Does.Not.Contain(p.id));
            Neat(t);
        }

        [Test]
        public void WhoIsHunted_FindsRoomOnTheBoard_TheSameDay()
        {
            for (var seed = 1; seed <= 12; seed++)
            {
                var (s, t) = Onstage(seed, 14);
                Dream(s, Actor(s, t), Good);
                Wait(s, 1);
                Assert.That(Masks(s)?.asks.id, Is.EqualTo(t.play.hunted), "seme " + seed);
                Assert.That(Quests.Here(s).Count(), Is.EqualTo(Quests.Sheets), "nessuno resta senza bacheca, e nessuno ne appende un quarto");
            }
        }

        [Test]
        public void TheMasks_CanBeStopped([Range(0, 2)] int end, [Values] bool nello, [Values(1, 2, 3)] int trace)
        {
            var (s, t) = Onstage(trace, 16, nello);
            var p = Actor(s, t);
            Dream(s, p, Good);
            for (var i = 0; i < 4 && Masks(s) == null; i++) Wait(s, 1);
            var q = Masks(s);
            Assert.That(q, Is.Not.Null);
            s.errand = q.id;
            var story = Story.Of(q);
            foreach (var text in new[] { story.Title, story.Sheet, story.TooLate, story.OnTheWay(s) }) Assert.That(text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—").And.Not.Contain("Re di Cenere"));
            // Mentre ci lavorano, chi lo cerca aspetta.
            Wait(s, 7);
            Assert.That((t.play.changed.Contains(p.id), q.Open), Is.EqualTo((true, true)), q.after + " | " + p.gone + p.dead + p.awayUntil + " giorno " + t.day + " " + string.Join(" / ", t.deeds.Where(d => d.cast.Contains(p.id)).Skip(3).Select(d => d.day + d.kind)) );
            var stage = t.play.Stage(t.day);
            Do(s, trace % 3, end + 1);
            s.errand = "";
            Assert.That((q.done, story.End(s)), Is.EqualTo((true, end)));
            Assert.That(AshKing.News(s), Is.Not.Null);
            Assert.That(t.play.changed.Contains(p.id), Is.EqualTo(end != LifeStory.Dark));
            Assert.That(t.play.heir, Is.EqualTo(end == LifeStory.Dark ? p.id : -1));
            if (end == 0)
            {
                Assert.That(t.play.Stage(t.day), Is.LessThan(stage), "guadagnano dieci giorni");
                Assert.That(s.ashKing.since - Residents.Find(s, Last).start, Is.EqualTo(t.play.since), "la città e il Re contano gli stessi giorni");
            }
            Wait(s, 8);
            Assert.That(t.play.mute, Is.Empty, "non ci riprovano con la stessa persona");
            Neat(t);
        }

        [Test]
        public void IfTheJobFails_NobodyIsProtectedAnyMore()
        {
            var failed = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                var (s, t) = Onstage(seed, 14);
                Dream(s, Actor(s, t), Good);
                Wait(s, 1);
                var q = Masks(s);
                s.errand = q.id;
                Do(s, 0, 1, false);
                s.errand = "";
                if (!q.failed) continue;
                failed++;
                Assert.That((t.play.hunted, t.play.safe.Count), Is.EqualTo((q.asks.id, 0)));
                Wait(s, Rules.Hunt + 3);
                Assert.That(t.play.mute, Does.Contain(q.asks.id));
            }
            Assert.That(failed, Is.InRange(1, 19));
        }

        [Test]
        public void TheStory_SavedAndLoaded_GoesOnTheSame()
        {
            var (s, t) = Onstage(6, 15);
            Dream(s, Actor(s, t), Good);
            var other = (PhaseOneState)PhaseOneTests.Photo(s);
            foreach (var x in new[] { s, other }) Wait(x, 50);
            var (a, b) = (t.play, Residents.Find(other, Last).town.play);
            Assert.That((b.crowned, b.failed, b.told, b.hunted, string.Join(",", b.reciting)), Is.EqualTo((a.crowned, a.failed, a.told, a.hunted, string.Join(",", a.reciting))));
            Assert.That(string.Join(",", other.ashKing.taken.Concat(other.ashKing.lost)), Is.EqualTo(string.Join(",", s.ashKing.taken.Concat(s.ashKing.lost))));
        }
    }
}
