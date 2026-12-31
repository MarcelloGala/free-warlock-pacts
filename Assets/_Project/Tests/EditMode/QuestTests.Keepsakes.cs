using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Gli oggetti delle missioni: chi se li tiene, cosa raccontano, e la gente che li riconosce.</summary>
    public partial class QuestTests
    {
        /// <summary>Un gruppo che ha appena finito quella missione; il finale è quello che è venuto.</summary>
        private static (PhaseOneState s, Quest q, int end) Finished(string story, int seed, int aim, bool full = false)
        {
            var s = At(Steps.Bacheca, seed);
            Residents.Open(s, Map, WorldTrip.Home);
            var t = Story.All.First(x => x.Truth == story);
            var givers = Folk.Of(WorldTrip.Home).Where(t.Suits).ToList();
            var q = new Quest { id = "foglio-90", story = story, town = WorldTrip.Home, giver = givers[seed % givers.Count].Id, place = t.Places[0], blame = t.Blames[0], born = s.day };
            s.quests.Add(q);
            s.errand = q.id;
            if (full)
                for (var i = 0; s.Give("spada-corta"); i++) Assert.That(i, Is.LessThan(200));
            Do(s, seed % 3, aim + 1);
            return (s, q, Story.Of(q).End(s));
        }

        private static Keepsake Fake(PhaseOneState s, string item, int kind)
        {
            var k = new Keepsake { item = item, kind = kind, owner = "di uno", how = "L’hanno avuto così.", town = WorldTrip.Home, townName = "Gormash", giver = "mugnaio", day = s.day, fresh = s.day };
            s.keepsakes.Add(k);
            Assert.That(s.Give(item), Is.True);
            return k;
        }

        /// <summary>Una partita dopo la conquista, con la gente di Gormash in piedi.</summary>
        private static PhaseOneState Settled(int seed)
        {
            var s = At(Steps.Bacheca, seed);
            s.bag.Clear();
            Residents.Open(s, Map, WorldTrip.Home);
            return s;
        }

        [Test]
        public void EveryQuest_HasItsObject_AndEveryEndingSaysWhereItWent()
        {
            foreach (var story in Story.All.Select(t => t.Truth))
            {
                var kept = 0;
                for (var aim = 0; aim < 3; aim++)
                {
                    var (s, q, end) = Finished(story, 3 + aim, aim);
                    Assert.That(Keepsakes.NameOf(q), Is.Not.Empty, story);
                    for (var e = 0; e < 3; e++) Assert.That(Keepsakes.Fate(q, e), Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  "), story + e);
                    foreach (var k in s.keepsakes)
                    {
                        kept++;
                        Assert.That(s.Count(k.item), Is.EqualTo(1), k.item);
                        var about = Keepsakes.About(s, k.item);
                        Assert.That(about.Count, Is.EqualTo(3), "di chi era, com’è andata, chi lo sa");
                        foreach (var text in about) Assert.That(text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—"));
                    }
                    Assert.That(s.keepsakes.Count, Is.LessThanOrEqualTo(1), story + end);
                }
                TestContext.WriteLine($"{story}: {kept} ricordi in 3 finali");
            }
        }

        [Test]
        public void AFullBag_DoesNotLoseTheKeepsake()
        {
            for (var seed = 1; seed < 30; seed++)
            {
                var (s, _, end) = Finished("cuccioli", seed, seed % 3, true);
                Assert.That(end, Is.InRange(0, 2));
                Assert.That((s.keepsakes.Count, s.Count(s.keepsakes[0].item)), Is.EqualTo((1, 1)));
            }
        }

        [Test]
        public void AKeepsakeWithAStory_CannotBeThrownAway_UntilItFades()
        {
            var s = Settled(1);
            var k = Fake(s, "ricordo-chiave", Keepsake.Found);
            s.Drop(s.Bag.FindIndex(x => x.item == k.item));
            Assert.That(s.Count(k.item), Is.EqualTo(1));
            s.day += Keepsakes.Memory;
            Quests.Refresh(s, Map);
            Assert.That((k.faded, Keepsakes.Tells(s, k.item), Keepsakes.About(s, k.item).Count), Is.EqualTo((true, false, 1)));
            s.Drop(s.Bag.FindIndex(x => x.item == k.item));
            Assert.That((s.Count(k.item), s.keepsakes.Count), Is.EqualTo((0, 0)));
        }

        [Test]
        public void InItsTown_AStolenThingRaisesSuspicion_AndAGiftMakesFriends()
        {
            int stolen = 0, gifts = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                foreach (var kind in new[] { Keepsake.Found, Keepsake.Gift, Keepsake.Taken })
                {
                    var s = Settled(seed);
                    var without = Settled(seed);
                    var k = Fake(s, "ricordo-lettera", kind);
                    foreach (var x in new[] { s, without })
                    {
                        x.day += Keepsakes.Notice;
                        Quests.Refresh(x, Map);
                    }
                    var suspicion = Residents.Find(s, WorldTrip.Home).suspicion - Residents.Find(without, WorldTrip.Home).suspicion;
                    var regard = Quests.RegardOf(s, "mugnaio") - Quests.RegardOf(without, "mugnaio");
                    Assert.That(suspicion, Is.EqualTo(k.seen && kind == Keepsake.Taken ? Keepsakes.Recognised : 0));
                    Assert.That(regard, Is.EqualTo(k.seen && kind == Keepsake.Gift ? 1 : 0));
                    if (kind == Keepsake.Found) Assert.That(k.seen, Is.False);
                    else if (k.seen && kind == Keepsake.Gift) gifts++;
                    else if (k.seen) stolen++;
                    Assert.That(s.dice.state, Is.EqualTo(without.dice.state), "guardare le tasche di Fosco non cambia il resto");
                }
            }
            Assert.That((stolen, gifts), Is.GreaterThan((4, 4)));
            Assert.That(stolen, Is.LessThan(20));
        }

        [Test]
        public void SellingAStolenThing_InItsOwnTown_IsLikeShowingItToEveryone()
        {
            var s = Settled(2);
            var k = Fake(s, "ricordo-lettera", Keepsake.Taken);
            var gift = Fake(s, "ricordo-fazzoletto", Keepsake.Gift);
            s.Hour = 12;
            var before = Residents.Find(s, WorldTrip.Home).suspicion;
            Market.Visit(s);
            Assert.That(s.Count(k.item), Is.EqualTo(1), "appena presa scotta ancora");
            s.day += Keepsakes.Hot;
            s.Hour = 12;
            var told = Market.Visit(s);
            Assert.That((s.Count(k.item), s.Count(gift.item)), Is.EqualTo((0, 1)), "i regali si tengono");
            Assert.That(Residents.Find(s, WorldTrip.Home).suspicion, Is.EqualTo(before + Keepsakes.Displayed));
            Assert.That(told.Any(t => t.Contains("riconosciuto")), Is.True);
        }

        [Test]
        public void EveryThreadMission_LeavesOneThing_ByItsEnding()
        {
            var prizes = new HashSet<string>();
            foreach (var errand in Errands.All)
                for (var end = 0; end < 3; end++)
                    for (var seed = 1; seed <= 4; seed++)
                    {
                        var s = At(Steps.Bacheca, seed);
                        s.errand = errand.Id;
                        Do(s, seed % 3, end + 1);
                        var got = s.found.Where(i => Items.Find(i).Earned).ToList();
                        Assert.That(got.Count, Is.EqualTo(1), errand.Id);
                        Assert.That(s.Count(got[0]) + s.KitOf(Cast.Fosco).worn.Count(i => i == got[0]), Is.EqualTo(1), got[0]);
                        errand.Finish(s);
                        Assert.That(s.found.Count(i => Items.Find(i).Earned), Is.EqualTo(1), "una volta sola");
                        prizes.Add(got[0]);
                    }
            TestContext.WriteLine(string.Join(", ", prizes));
            Assert.That(prizes.Count, Is.GreaterThanOrEqualTo(7));
        }
    }
}
