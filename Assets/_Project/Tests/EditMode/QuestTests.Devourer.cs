using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I segni del Divoratore: una città alla volta, sempre peggio, e nessuno che dica chi è stato finché non si arriva al pozzo.</summary>
    public partial class QuestTests
    {
        private const string First = "zuggul";

        /// <summary>Il gruppo in giro per il mondo, fermo in questo luogo.</summary>
        private static WorldTrip Abroad(int seed, string at = WorldTrip.Home, bool nello = true)
        {
            var s = At(Steps.Mondo, seed, 3, nello);
            s.world.at = at;
            if (!s.world.visited.Contains(at)) s.world.visited.Add(at);
            var t = new WorldTrip(s, Map);
            t.Open();
            return t;
        }

        /// <summary>Passano i giorni con il gruppo fermo dov'è. Rende tutte le voci sentite, con il giorno.</summary>
        private static List<(int day, string text)> Wait(PhaseOneState s, int days)
        {
            var heard = new List<(int, string)>();
            for (var i = 0; i < days; i++)
            {
                s.day++;
                Quests.Refresh(s, Map);
                if (Residents.Find(s, s.world.at) is { } t) heard.AddRange(t.news.Select(n => (s.day, n)));
            }
            return heard;
        }

        private static Quest Well(PhaseOneState s) => Quests.Here(s).FirstOrDefault(q => q.story == Trouble.Well);

        [Test]
        public void TheDevourer_StartsAfterGormash_InTheNearestBigCity_NeverAltamura()
        {
            var early = At(Steps.Bacheca);
            Devourer.Tick(early, Map);
            Assert.That((early.devourer.next, early.devourer.city), Is.EqualTo((0, "")), "prima di Gormash non c’è");
            var s = Abroad(1).S;
            Wait(s, Devourer.Before - 1);
            Assert.That(s.devourer.city, Is.Empty);
            Wait(s, 1);
            Assert.That(s.devourer.city, Is.EqualTo(First));
            // Finché Altamura è in piedi si ferma a quattro (vedi QuestTests.Ages).
            (s.siege.taken, s.siege.day) = (true, 0);
            // Il passo di uno che nessuno disturba: con le liti ci mette di più (vedi QuestTests.Clash).
            s.clash.next = 9999;
            Wait(s, 400);
            Assert.That(s.devourer.taken, Is.Unique.And.Not.Contain("altamura").And.Not.Contain(WorldTrip.Home));
            Assert.That(s.devourer.taken.Count, Is.EqualTo(5), "cinque città in circa un anno: riposa sempre di più");
            Assert.That(s.devourer.taken.Select(Map.Get).All(WorldTrip.IsCity), Is.True);
        }

        [Test]
        public void FarAway_OneRumourForEachStep_AndNobodyKnowsWho()
        {
            var s = Abroad(3).S;
            var heard = Wait(s, Devourer.Before + 45).Where(x => x.text.Contains("Zuggul")).ToList();
            foreach (var (day, text) in heard) TestContext.WriteLine(day + " " + text);
            Assert.That(heard.Count, Is.EqualTo(5), "quattro passi e la resa");
            Assert.That(heard.Any(x => x.text.Contains("Divoratore")), Is.False);
            Assert.That(Devourer.News(s), Is.Null);
        }

        [Test]
        public void TheRumour_IsRead_AtTheBoardInTheMorning()
        {
            var s = Abroad(3).S;
            Wait(s, Devourer.Before);
            s.GoTo(Steps.SognoFogli);
            Read(s, () => Errands.Night(s));
            Rest.WakeUp(s);
            s.GoTo(Steps.Bacheca);
            Assert.That(Errands.Board(s).Any(l => l.Text.StartsWith("In paese si dice: a Zuggul")), Is.True);
        }

        [Test]
        public void OnceHeardOf_TheStarvingCity_IsKnown_AndTheyThinkOfGoingThere()
        {
            var s = At(Steps.Mondo, 4);
            s.devourer = new DevourerState { city = First, since = s.day - 2, next = s.day - 2, rumour = 1 };
            var t = new WorldTrip(s, Map);
            t.Open();
            Assert.That(t.Known(), Does.Contain(First));
            Assert.That(t.W.ideas, Does.Contain(First));
        }

        [Test]
        public void InTheCity_TheSignsComeInOrder_AndTheSheetComesWithTheWells([Values(1, 2, 3)] int seed)
        {
            var s = Abroad(seed, First).S;
            Residents.Open(s, Map, First);
            Wait(s, Devourer.Before);
            var town = Residents.Find(s, First).town;
            int start = s.day, sheet = -1;
            for (var i = 0; i < 40; i++)
            {
                Assert.That(town.blight.Stage(town.day), Is.EqualTo(Devourer.StageAt(s, First)), "la città e il Divoratore contano gli stessi giorni");
                if (sheet < 0 && Well(s) != null) sheet = s.day - start;
                Wait(s, 1);
            }
            var steps = new[] { "frutta", "bestie", "pozzi", "fame" }.Select(k => town.deeds.FindIndex(d => d.kind == k)).ToList();
            Assert.That(steps, Is.Ordered.And.All.GreaterThanOrEqualTo(0));
            Assert.That(sheet, Is.InRange(18, 26), "il foglio arriva con i pozzi");
            foreach (var d in town.deeds.Where(Rules.OfBlight))
            {
                TestContext.WriteLine(d.day + " " + d.text);
                Assert.That(d.text, Does.Not.Contain("Divoratore").And.Not.Contain("  ").And.Not.Contain("—"));
            }
        }

        [Test]
        public void WhoArrivesLate_FindsWhatAlreadyHappened()
        {
            var s = Abroad(5).S;
            Wait(s, Devourer.Before + 30);
            s.world.at = First;
            Wait(s, 1);
            var town = Residents.Find(s, First).town;
            Assert.That(town.deeds.Select(d => d.kind), Does.Contain("frutta").And.Contain("pozzi").And.Contain("fame"));
            Assert.That(town.blight.Stage(town.day), Is.EqualTo(Blight.Hunger));
            Assert.That(Well(s), Is.Not.Null);

            var late = Abroad(5).S;
            Wait(late, Devourer.Before + 50);
            late.world.at = First;
            Wait(late, 1);
            Assert.That(Residents.Find(late, First).town.blight.Stage(1), Is.EqualTo(Blight.Lost));
            Assert.That(Well(late), Is.Null, "si è già arresa");
        }

        /// <summary>Al pozzo, con questo finale.</summary>
        private static (PhaseOneState s, Quest q) AtTheWell(int seed, int end, bool nello)
        {
            var s = Abroad(seed, First, nello).S;
            Residents.Open(s, Map, First);
            Wait(s, Devourer.Before + 20);
            for (var i = 0; i < 8 && Well(s) == null; i++) Wait(s, 1);
            var q = Well(s);
            Assert.That(q, Is.Not.Null);
            s.errand = q.id;
            var story = Story.Of(q);
            foreach (var text in new[] { story.Title, story.Sheet, story.TooLate, story.OnTheWay(s) }) Assert.That(text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—").And.Not.Contain("Divoratore"));
            Do(s, seed % 3, end + 1);
            Assert.That((q.done, story.End(s)), Is.EqualTo((true, end)));
            return (s, q);
        }

        [Test]
        public void AtTheWell_TheyLearnWhoItIs_AndTheEndingDecidesTheCity([Range(0, 2)] int end, [Values] bool nello, [Values(1, 2, 3)] int trace)
        {
            var (s, _) = AtTheWell(trace, end, nello);
            Assert.That(Devourer.News(s), Is.Not.Null);
            var (town, d) = (Residents.Find(s, First).town, s.devourer);
            Assert.That(town.deeds.Last(x => x.kind == "pozzo-chiuso" || x.kind == "acqua-buona" || x.kind == "sussurro").kind, Is.EqualTo(end == 0 ? "pozzo-chiuso" : end == 1 ? "acqua-buona" : "sussurro"));
            if (end == 0)
            {
                Assert.That((d.city, Devourer.StageAt(s, First), town.blight.Stage(town.day)), Is.EqualTo(("", Blight.None, Blight.None)));
                Wait(s, Devourer.Pause(1));
                Assert.That(d.city, Is.Not.Empty.And.Not.EqualTo(First), "intanto va da un’altra parte");
                return;
            }
            Assert.That(town.blight.Stage(s.day - Residents.Find(s, First).start), Is.EqualTo(Devourer.StageAt(s, First)));
            if (end == 1) Assert.That(Devourer.StageAt(s, First), Is.LessThan(Blight.Wells), "la sorgente dà tempo");
            Wait(s, 60);
            Assert.That(d.taken, Does.Contain(First), "ma lui beve ancora");
            Assert.That(town.deeds.Any(x => x.kind == "arresa"), Is.True);
        }

        [Test]
        public void ASheetNobodyTakes_ComesBack_ButNotAfterALie()
        {
            var s = Abroad(2, First).S;
            Residents.Open(s, Map, First);
            Wait(s, Devourer.Before + 19);
            var days = 0;
            for (var i = 0; i < 20; i++)
            {
                if (Well(s) != null) days++;
                Wait(s, 1);
            }
            Assert.That(days, Is.GreaterThan(13), "finché c’è sete, quasi sempre c’è anche il foglio");

            var (lied, _) = AtTheWell(2, LifeStory.Dark, true);
            Assert.That(Devourer.StageAt(lied, First), Is.EqualTo(Blight.Wells));
            Wait(lied, 2);
            Assert.That(Well(lied), Is.Null, "gli hanno detto che non c’era niente");
        }

        [Test]
        public void WhileTheyWorkAtTheWell_TheCityWaits()
        {
            var s = Abroad(2, First).S;
            Residents.Open(s, Map, First);
            Wait(s, Devourer.Before + 40);
            s.errand = Well(s).id;
            for (var i = 0; i < 5; i++)
            {
                s.day++;
                Devourer.Tick(s, Map);
                Residents.Open(s, Map, First);
            }
            Assert.That((s.devourer.city, Residents.Find(s, First).town.blight.lost), Is.EqualTo((First, false)));
            s.errand = "";
            Wait(s, 1);
            Assert.That(s.devourer.taken, Does.Contain(First));
        }

        [Test]
        public void HeRests_LongerAfterEachCity() => Assert.That(new[] { 1, 2, 3, 4, 9 }.Select(Devourer.Pause), Is.EqualTo(new[] { 15, 30, 45, 60, 60 }));

        [Test]
        public void WhereHeLost_HeTriesOnceMore_ThenNeverAgain()
        {
            var (s, _) = AtTheWell(1, 0, true);
            var d = s.devourer;
            // Senza un'altra città per le mani, così si vede il giorno esatto.
            d.next = s.day + 500;
            Wait(s, Devourer.Again - 1);
            Assert.That(d.city, Is.Empty);
            Wait(s, 1);
            Assert.That(d.city, Is.EqualTo(First));
            Assert.That(Residents.Find(s, First).town.blight.again, Is.True);
            Wait(s, 19);
            for (var i = 0; i < 8 && Well(s) == null; i++) Wait(s, 1);
            var q = Well(s);
            Assert.That(q.what, Is.EqualTo("ancora"));
            Assert.That(Story.Of(q).Sheet, Does.Contain("tornata la sete"));
            s.errand = q.id;
            Do(s, 0, 1);
            Assert.That((d.city, string.Join(",", d.shut), d.grudges.Count), Is.EqualTo(("", First, 0)));
            Assert.That(Story.Of(q).Outcome(s), Does.Contain("seconda volta"));
            s.errand = "";
            Wait(s, 700);
            Assert.That(d.taken.Append(d.city), Does.Not.Contain(First));
            Assert.That(d.taken, Is.Not.Empty);
        }

        private static Quest Bread(PhaseOneState s) => Quests.Here(s).FirstOrDefault(q => q.story == Trouble.Bread);

        /// <summary>In una città già arresa, con il foglio di chi non ha mangiato.</summary>
        private static (PhaseOneState s, Quest q) AtTheCaravan(int seed, bool nello, bool late)
        {
            var s = Abroad(seed, late ? WorldTrip.Home : First, nello).S;
            if (!late) Residents.Open(s, Map, First);
            Wait(s, Devourer.Before + 42);
            if (!late) Assert.That((s.devourer.taken.Single(), Bread(s)), Is.EqualTo((First, (Quest)null)), "i primi giorni mangiano tutti");
            s.world.at = First;
            for (var i = 0; i < 20 && Bread(s) == null; i++) Wait(s, 1);
            var q = Bread(s);
            Assert.That(q, Is.Not.Null);
            s.errand = q.id;
            return (s, q);
        }

        [Test]
        public void ASurrenderedCity_CanBeFreed([Range(0, 2)] int end, [Values] bool nello, [Values] bool late, [Values(1, 2, 3)] int trace)
        {
            var (s, q) = AtTheCaravan(trace, nello, late);
            var story = Story.Of(q);
            foreach (var text in new[] { story.Title, story.Sheet, story.TooLate, story.OnTheWay(s) }) Assert.That(text, Is.Not.Empty.And.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—").And.Not.Contain("Divoratore"));
            Do(s, trace % 3, end + 1);
            Assert.That((q.done, story.End(s)), Is.EqualTo((true, end)));
            s.errand = "";
            var (town, d) = (Residents.Find(s, First).town, s.devourer);
            Assert.That(d.taken, Does.Not.Contain(First), "non è più sua");
            Assert.That(Devourer.Threads(s, First), Is.EqualTo(end == LifeStory.Dark ? 1 : 0));
            Assert.That(d.grudges.Any(g => g.city == First), Is.EqualTo(end == 0));
            Assert.That(town.blight.Stage(s.day - Residents.Find(s, First).start), Is.EqualTo(Devourer.StageAt(s, First)).And.EqualTo(end == LifeStory.Dark ? Blight.Lost : Blight.None));
            Assert.That(town.blight.lean > 0, Is.EqualTo(end == 0), "fame solo se il pane l’hanno rovesciato");
            d.next = s.day + 500;
            var deeds = town.deeds.Count;
            Wait(s, Rules.Lean + 3);
            Assert.That(town.deeds.Skip(deeds).Any(x => x.kind == "grano"), Is.EqualTo(end == 0));
            Assert.That(Bread(s), Is.Null);
            foreach (var x in town.deeds.Where(Rules.OfBlight)) Assert.That(x.text, Does.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—"));
            var about = string.Join(" ", Devourer.News(s, Map).Lines);
            Assert.That(about.Contains("filo in mano tua"), Is.EqualTo(end == LifeStory.Dark));
            d.next = s.day;
            Wait(s, 1);
            if (end == 1) Assert.That(d.city, Is.EqualTo(First), "il pozzo è aperto");
            else Assert.That(d.city, Is.Not.EqualTo(First));
        }

        [Test]
        public void HerBread_StaysHers()
        {
            var (s, _) = AtTheCaravan(2, true, false);
            Do(s, 0, 3);
            s.errand = "";
            Wait(s, 500);
            Assert.That(s.devourer.taken.Append(s.devourer.city), Does.Not.Contain(First));
            Assert.That(s.devourer.hers, Is.EqualTo(new[] { First }));
            Assert.That(Bread(s), Is.Null);
        }

        [Test]
        public void SavedAndLoaded_NothingChanges()
        {
            var s = Abroad(6, First).S;
            Residents.Open(s, Map, First);
            Wait(s, Devourer.Before + 12);
            var other = (PhaseOneState)PhaseOneTests.Photo(s);
            foreach (var x in new[] { s, other }) Wait(x, 40);
            Assert.That(other.devourer.taken, Is.EqualTo(s.devourer.taken));
            // I fatti sono gli stessi; il modo di dirli può cambiare (Town.Say non si salva quali frasi ha già usato).
            Assert.That(Residents.Find(other, First).town.deeds.Select(d => d.day + d.kind + string.Join(",", d.cast)), Is.EqualTo(Residents.Find(s, First).town.deeds.Select(d => d.day + d.kind + string.Join(",", d.cast))));
        }

        [Test]
        public void TheSigns_YouSeeInTheStreets_FollowTheHunger()
        {
            string On(int stage) => string.Join(" ", Devourer.Signs.Where(x => Devourer.Shows(x, stage)));
            Assert.That(new[] { Blight.None, Blight.Fruit, Blight.Beasts, Blight.Wells, Blight.Hunger, Blight.Lost }.Select(On),
                Is.EqualTo(new[] { "", "fame-frutta", "fame-frutta", "fame-frutta fame-assi", "fame-assi", "fame-pane" }));
        }

        [Test]
        public void EveryCity_HasItsSigns_Drawn()
        {
            var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project"))) d = d.Parent;
            Assert.That(d, Is.Not.Null);
            var places = Path.Combine(d.FullName, "Assets", "_Project", "Resources", "Luoghi");
            foreach (var r in Map.Regions.Where(WorldTrip.IsCity))
                Assert.That(PlaceModel.Load(File.ReadAllBytes(Path.Combine(places, CityMap.SceneOf(r.Id) + ".bytes"))).Nodes.Select(n => n.Name), Is.SupersetOf(Devourer.Signs), r.Id);
        }
    }
}
