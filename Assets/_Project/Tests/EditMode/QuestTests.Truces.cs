using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Le tregue con i Lord rivali: chi le propone, cosa fermano, e chi le rompe.</summary>
    public partial class QuestTests
    {
        private static string Fact(string who) => who == Rivals.Hunger ? Devourer.Known : who == Rivals.Ash ? AshKing.Known : Warden.Known;
        private static string Where(PhaseOneState s, string who) => who == Rivals.Hunger ? s.devourer.city : who == Rivals.Ash ? s.ashKing.city : s.warden.city;
        private static int Stage(PhaseOneState s, string who, string city) => who == Rivals.Hunger ? Devourer.StageAt(s, city) : who == Rivals.Ash ? AshKing.StageAt(s, city) : Warden.StageAt(s, city);

        /// <summary>Un rivale scoperto, a venti giorni dall'inizio; con la sua città già vista o no.</summary>
        private static PhaseOneState Dealing(string who, bool seen, int seed = 4)
        {
            var at = who == Rivals.Hunger ? First : who == Rivals.Ash ? Last : Quiet;
            var s = Abroad(seed, seen ? at : WorldTrip.Home).S;
            s.Remember(Conquest.Finished);
            s.power = 9;
            // Qui si guarda uno solo: gli altri due non vengono a litigargli la città.
            s.clash.next = 9999;
            if (seen) Residents.Open(s, Map, at);
            Wait(s, Devourer.Before + 20);
            Assert.That(Truces.Offers(s), Is.Null, "nessuno tratta con chi non lo conosce");
            s.Remember(Fact(who));
            return s;
        }

        private static void Answer(PhaseOneState s, int pick)
        {
            (s.afterRest, s.afterDream) = (Steps.Mondo, Steps.SognoRiposo);
            s.GoTo(Steps.SognoRiposo);
            Read(s, () => Rest.Dream(s), pick);
            Rest.WakeUp(s);
            s.GoTo(s.afterRest);
            Quests.Refresh(s, Map);
        }

        [Test]
        public void ATruce_StopsEverything_UntilHeBreaksIt([ValueSource(typeof(Rivals), nameof(Rivals.All))] string who, [Values] bool seen)
        {
            var s = Dealing(who, seen);
            var city = Where(s, who);
            var stage = Stage(s, who, city);
            var people = seen ? Residents.Find(s, city).town.still.stone.Count : 0;
            Assert.That(Truces.Offers(s), Is.EqualTo(who));
            Answer(s, 0);
            Assert.That((Truces.On(s, city), s.power, Truces.Offers(s)), Is.EqualTo((true, 9 - Truces.Cost, (string)null)));
            Assert.That(string.Join(" ", Truces.News(s).Lines), Does.Contain(Map.Get(city).Name));
            var t = s.truces.Find(x => x.on);
            Assert.That(t.breaks - t.since, Is.InRange(Truces.Soonest, Truces.Latest).And.LessThan(Truces.Lasts));
            for (var day = s.day + 1; day < t.breaks; day++)
            {
                Wait(s, 1);
                Assert.That((Truces.On(s, city), Stage(s, who, city)), Is.EqualTo((true, stage)), $"giorno {s.day}");
            }
            if (seen) Assert.That(Residents.Find(s, city).town.still.stone.Count, Is.EqualTo(people));
            var heard = Wait(s, 1);
            Assert.That((Truces.On(s, city), t.next), Is.EqualTo((false, s.day + Truces.HisFault)));
            Assert.That(heard.Concat(Wait(s, 1)).Count(x => x.text.Contains("Fosco")), Is.GreaterThan(0));
            // Riparte sette giorni più avanti di dove l'avevano fermato, e arriva in fondo come sempre.
            Wait(s, 20);
            Assert.That(Stage(s, who, city), Is.GreaterThan(stage));
            Wait(s, 25);
            Assert.That(Where(s, who), Is.Not.EqualTo(city));
            Assert.That(s.notes, Is.All.Not.Contain("{").And.All.Not.Contain("  "));
        }

        [Test]
        public void SayingNo_ChangesNothing_AndHeAsksAgain([Values(1, 2)] int pick)
        {
            var s = Dealing(Rivals.Hunger, false);
            Answer(s, pick);
            Assert.That((s.truces.Any(t => t.on), s.power, Truces.Offers(s), Truces.News(s)), Is.EqualTo((false, 9, (string)null, (JournalEntry)null)));
            Wait(s, 14);
            Assert.That(s.devourer.taken.Count + (s.devourer.city.Length > 0 ? 1 : 0), Is.EqualTo(1), "va avanti come prima");
        }

        [Test]
        public void ChangingAnEnding_BreaksTheTruce()
        {
            var s = Dealing(Rivals.Ash, true);
            var town = Residents.Find(s, Last).town;
            Answer(s, 0);
            Wait(s, 5);
            var was = AshKing.StageAt(s, Last);
            Rules.Rewrite(town, town.Get(town.play.reciting[0]), 1);
            Truces.Break(s, Rivals.Ash, Last);
            Assert.That((Truces.On(s, Last), town.quiet, s.truces.Find(t => t.who == Rivals.Ash).next), Is.EqualTo((false, "", s.day + Truces.YourFault)));
            Assert.That(town.day - town.play.since, Is.EqualTo(s.day - s.ashKing.since), "i due orologi vanno d'accordo");
            Assert.That(AshKing.StageAt(s, Last), Is.GreaterThanOrEqualTo(was));
        }

        [Test]
        public void AShock_BreaksTheTruce_AndCountsAllTheSame()
        {
            var s = Dealing(Rivals.Stone, true);
            var town = Residents.Find(s, Quiet).town;
            Answer(s, 0);
            Wait(s, 3);
            for (var i = 0; i < 15 && town.still.shocks.Count == 0; i++)
            {
                Noise(s, town);
                Wait(s, 1);
                s.GoTo(s.step);
            }
            Wait(s, 1);
            Assert.That((Truces.On(s, Quiet), town.still.shocks.Count > 0), Is.EqualTo((false, true)));
            Assert.That(s.notes.Any(n => n.StartsWith("Hai rotto la tregua")), Is.True);
        }

        [Test]
        public void TheSheetAgainstHim_IsEasierDuringATruce_AndBreaksIt()
        {
            var (s, _) = Slowing(2, 30);
            s.Remember(Warden.Known);
            var q = Hang(s);
            var force = q.force;
            Answer(s, 0);
            Assert.That((q.force < force, Truces.On(s, Quiet)), Is.EqualTo((true, true)));
            s.errand = q.id;
            Do(s, 1, 1);
            s.errand = "";
            Assert.That(Truces.On(s, Quiet), Is.False);
        }
    }
}
