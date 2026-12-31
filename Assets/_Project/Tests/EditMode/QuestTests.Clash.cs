using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I Lord rivali tra loro: quando vogliono la stessa città, e quando ce li manda la patrona.</summary>
    public partial class QuestTests
    {
        private static int Since(PhaseOneState s, string who) => who == Rivals.Hunger ? s.devourer.since : who == Rivals.Ash ? s.ashKing.since : s.warden.since;

        /// <summary>I due orologi, quello della partita e quello della città, segnano lo stesso giorno.</summary>
        private static void SameClock(PhaseOneState s, string who)
        {
            if (Residents.Find(s, Where(s, who)) == null) return;
            var t = Residents.Open(s, Map, Where(s, who));
            var since = who == Rivals.Hunger ? t.town.blight.since : who == Rivals.Ash ? t.town.play.since : t.town.still.since;
            Assert.That(t.start + since, Is.EqualTo(Since(s, who)), who);
        }

        [Test]
        public void PushedAgainstEachOther_BothStop_AndOneLoses([ValueSource(typeof(Rivals), nameof(Rivals.All))] string who, [Values] bool seen, [Values(1, 2, 3)] int seed)
        {
            var s = Dealing(who, seen, seed);
            s.clash.next = 0;
            Assert.That(Clashes.Target(s, who), Is.Null, "degli altri non si sa niente");
            foreach (var o in Rivals.All) s.Remember(Fact(o));
            // Se ne presenta uno solo per volta: gli altri aspettano.
            foreach (var t in s.truces.Where(t => t.who != who)) t.next = s.day + 200;
            if (seen) foreach (var o in Rivals.All) Residents.Open(s, Map, Where(s, o));
            var other = Clashes.Target(s, who);
            var (mine, his) = (Where(s, who), Where(s, other));
            var (a, b) = (Stage(s, who, mine), Stage(s, other, his));
            Answer(s, 2);
            Assert.That((s.clash.raider, s.clash.holder, s.clash.city, s.clash.left, s.power), Is.EqualTo((who, other, his, mine, 9 - Clashes.Cost)));
            Assert.That((Clashes.On(s, mine), Clashes.On(s, his), Truces.Offers(s)), Is.EqualTo((true, true, (string)null)));
            Assert.That(Clashes.News(s).Lines.Concat(s.notes), Is.All.Not.Contain("{").And.All.Not.Contain("  ").And.All.Not.Contain("—"));
            var until = s.clash.until;
            Assert.That(until - s.day, Is.InRange(Clashes.Shortest, Clashes.Longest));
            while (s.day < until - 1)
            {
                Wait(s, 1);
                Assert.That((Stage(s, who, mine), Stage(s, other, his)), Is.EqualTo((a, b)), $"giorno {s.day}");
                SameClock(s, who);
                SameClock(s, other);
            }
            Wait(s, 1);
            var c = s.clash;
            Assert.That((c.holder, new[] { who, other }.Contains(c.winner), c.next), Is.EqualTo(("", true, s.day + Clashes.Peace)));
            if (c.winner == who)
            {
                Assert.That((Where(s, who), Where(s, other), Stage(s, other, his)), Is.EqualTo((mine, "", 0)));
                if (seen) Assert.That(Rules.Troubles(Residents.Find(s, his).town).Any(x => (other == Rivals.Hunger ? Trouble.OfHim(x.Kind) : x.Kind == (other == Rivals.Ash ? Trouble.Lines : Trouble.Stone))), Is.False, "nessuno appende più fogli contro di lui");
            }
            else Assert.That((Where(s, who), Where(s, other)), Is.EqualTo((mine, his)));
            SameClock(s, who);
            SameClock(s, other);
            Wait(s, 5);
            Assert.That(s.clash.told, Is.True);
            foreach (var t in s.towns) Assert.That(t.town.quiet, Is.EqualTo(""));
        }

        [Test]
        public void ARivalWantsWhatAnotherIsTaking_AndSomeoneLeaves()
        {
            var (clashes, moved, kept, said) = (0, 0, 0, 0);
            for (var seed = 1; seed <= 6; seed++)
            {
                var s = Abroad(seed, WorldTrip.Home).S;
                s.Remember(Conquest.Finished);
                var was = new ClashState();
                for (var day = 0; day < 300; day++)
                {
                    said += Wait(s, 1).Count(x => x.text.Contains("Chi è rimasto"));
                    if (s.clash.holder.Length > 0 && was.holder.Length == 0)
                    {
                        clashes++;
                        Assert.That((s.clash.left, s.clash.pushed, Where(s, s.clash.raider)), Is.EqualTo(("", false, "")));
                    }
                    else if (s.clash.holder.Length == 0 && was.holder.Length > 0 && !s.clash.told | s.clash.winner.Length > 0)
                    {
                        if (s.clash.winner == was.raider)
                        {
                            moved++;
                            Assert.That((Where(s, was.raider), Where(s, was.holder)), Is.EqualTo((was.city, "")));
                        }
                        else kept++;
                    }
                    was = new ClashState { holder = s.clash.holder, raider = s.clash.raider, city = s.clash.city };
                    var active = Rivals.All.Select(w => Where(s, w)).Where(x => x.Length > 0).ToList();
                    Assert.That(active, Is.Unique, "in una città ce n'è uno solo");
                    Assert.That(s.devourer.taken.Concat(s.ashKing.taken).Concat(s.warden.taken), Is.Unique);
                }
            }
            TestContext.WriteLine($"liti {clashes}, cambiate {moved}, tenute {kept}, raccontate {said}");
            Assert.That(clashes, Is.InRange(4, 24));
            Assert.That(moved > 0 && kept > 0 && said > 0, Is.True);
        }

        [Test]
        public void TheThirdOne_WaitsHisTurn([Values(1, 2, 3, 4, 5, 6, 7, 8)] int seed)
        {
            var s = Dealing(Rivals.Hunger, false, seed);
            foreach (var o in new[] { Rivals.Hunger, Rivals.Ash }) s.Remember(Fact(o));
            s.clash.next = 0;
            Answer(s, 2);
            var (holder, raider) = (s.clash.holder, s.clash.raider);
            while (s.day < s.clash.until - 1 && s.clash.holder.Length > 0)
            {
                // Ogni giorno è quello in cui sceglie.
                (s.warden.city, s.warden.next) = ("", s.day);
                Wait(s, 1);
                Assert.That((s.clash.holder, s.clash.raider), Is.EqualTo((holder, raider)));
            }
        }

        [Test]
        public void WhileTheyFight_TheirSheetsAreEasier_AndLosingTheCityEndsIt()
        {
            var s = Dealing(Rivals.Ash, true);
            s.clash.next = 0;
            foreach (var o in Rivals.All) s.Remember(Fact(o));
            foreach (var t in s.truces.Where(t => t.who != Rivals.Ash)) t.next = s.day + 200;
            Residents.Open(s, Map, First);
            Answer(s, 2);
            Assert.That(s.clash.holder, Is.EqualTo(Rivals.Hunger));
            Wait(s, 3);
            // I tuoi gli chiudono il pozzo mentre guarda dall'altra parte: la lite finisce lì, e chi era venuto torna a casa sua.
            (s.devourer.city, s.devourer.next) = ("", s.day + 30);
            Residents.Find(s, First).town.blight = new Blight();
            Wait(s, 1);
            Assert.That((s.clash.holder, s.clash.winner, Where(s, Rivals.Ash)), Is.EqualTo(("", "", Last)));
            SameClock(s, Rivals.Ash);
            Assert.That(Residents.Find(s, Last).town.quiet, Is.EqualTo(""));
        }

        [Test]
        public void ACityOfThePatron_IsNotWorthAFight([Values] bool pushed)
        {
            var s = Dealing(Rivals.Ash, false);
            foreach (var o in new[] { Rivals.Hunger, Rivals.Ash }) s.Remember(Fact(o));
            s.clash.next = 0;
            if (pushed) Answer(s, 2);
            Assert.That(s.clash.holder, Is.EqualTo(pushed ? Rivals.Ash : ""));
            // La patrona se la prende mentre qualcuno ci lavora: se la litigavano, non c'è più niente da litigare.
            s.siege.taken = true;
            s.world.order = First;
            Crowns.Order(s, First);
            Crowns.Take(s);
            Assert.That(Crowns.Taken(s, First), Is.True);
            Wait(s, 1);
            Assert.That((s.clash.holder, s.clash.winner, Clashes.On(s, First), Where(s, Rivals.Ash)), Is.EqualTo(("", "", false, Last)));
            for (var day = 0; day < 200; day++)
            {
                Wait(s, 1);
                Assert.That(Rivals.All.Select(w => Where(s, w)).Append(s.clash.city), Has.None.EqualTo(First));
            }
        }
    }
}
