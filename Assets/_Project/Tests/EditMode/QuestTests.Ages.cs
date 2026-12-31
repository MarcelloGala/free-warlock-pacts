using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Quando vince un altro Lord: chi può vincere e quando, il sogno dei cento anni, e il mondo che si trova dopo.</summary>
    public partial class QuestTests
    {
        /// <summary>Una partita con Altamura presa da un pezzo, e un rivale che ha già queste città.</summary>
        private static PhaseOneState Beaten(int seed, string who, int cities = 5, bool nello = true)
        {
            var s = Abroad(seed, WorldTrip.Home, nello).S;
            s.level = 5;
            var b = Spells.Branches[seed % 3];
            Spells.Specialize(s, b.Id, b.Others[0].Act, Spells.Common[0].Act);
            Spells.Crown(s, Spells.LastChoices(b).Take(4).Select(q => q.Act).ToArray());
            s.gift = Gifts.All[0].Id;
            s.xp = 9000;
            s.Remember(Conquest.Finished);
            s.power = 30;
            (s.siege.taken, s.siege.day, s.siege.kingdom) = (true, s.day, "Regno");
            s.day += 40;
            var taken = who == Ages.Hunger ? s.devourer.taken : who == Ages.Ash ? s.ashKing.taken : s.warden.taken;
            taken.AddRange(Map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != "altamura").Select(r => r.Id).Take(cities));
            return s;
        }

        private static void Sleep(PhaseOneState s)
        {
            (s.afterRest, s.afterDream) = (Steps.Mondo, Steps.SognoRiposo);
            s.GoTo(Rest.FallAsleep(s));
        }

        [Test]
        public void NobodyWins_BeforeAltamuraFalls()
        {
            var s = Abroad(2).S;
            Wait(s, 900);
            Assert.That(Ages.All.Select(w => Ages.Held(s, w)), Is.All.LessThan(Ages.Cities));
            Assert.That(Ages.All.Any(w => Ages.Held(s, w) == Ages.Cities - 1), Is.True);
            Assert.That(Ages.Winner(s), Is.Null);
            (s.siege.taken, s.siege.day) = (true, s.day);
            var heard = Wait(s, Ages.Grace - 1);
            Assert.That(heard.Any(x => x.text.Contains("quattro") || x.text.Contains("Quattro")), Is.True, "qualcuno li conta");
            Assert.That(Ages.Winner(s), Is.Null, "c'è il tempo di accorgersene");
            heard = Wait(s, 90);
            Assert.That(Ages.Winner(s), Is.Not.Null);
        }

        [Test]
        public void TheDream_ComesOnlyWhenTheyHaveArrived([ValueSource(typeof(Ages), nameof(Ages.All))] string who, [Values] bool known, [Range(0, 2)] int pick)
        {
            var s = Beaten(3, who, nello: pick != 1);
            if (known) foreach (var fact in new[] { Devourer.Known, AshKing.Known, Warden.Known }) s.Remember(fact);
            s.afterRest = Steps.VersoLavoro;
            Assert.That(Rest.FallAsleep(s), Is.Not.EqualTo(Steps.CentoAnni));
            Sleep(s);
            Assert.That((s.step, Clock.Dreams(s.step)), Is.EqualTo((Steps.CentoAnni, true)));
            Read(s, () => Ages.Dream(s), pick);
            Assert.That(string.Concat(Ages.Dream(s).Select(l => l.Text)).Contains(Ages.Name(who).Split(' ').Last()), Is.EqualTo(known));
            Assert.That(Beaten(3, who, 4) is var four && Ages.Winner(four) == null, Is.True);
        }

        [Test]
        public void AfterAHundredYears_OnlyGormashIsLeft([ValueSource(typeof(Ages), nameof(Ages.All))] string who, [Values(1, 2, 3)] int seed)
        {
            var s = Beaten(seed, who);
            Residents.Open(s, Map, WorldTrip.Home);
            Residents.Open(s, Map, "zuggul");
            var zuggul = Residents.Find(s, "zuggul").town;
            var mates = new[] { Cast.Ottavia, Cast.Nello }.Select(x => Partings.Holder(s, x)).ToList();
            foreach (var c in Candidates.All) s.pacted.Add(new PactedState { who = c.Id, city = "zuggul", cityName = "Zuggul", level = 4 });
            s.army.Add(new TroopState());
            (s.hunt.phase, s.hunt.town, s.hunt.prey, s.hunt.at) = (Hunt.March, "zuggul", Cast.Fosco, "zuggul");
            s.upkeep.town = s.villages.Count > 0 ? s.villages[0].id : "";
            foreach (var v in s.villages) v.taken = true;
            var day = s.day;
            var first = (who == Ages.Hunger ? s.devourer.taken : who == Ages.Ash ? s.ashKing.taken : s.warden.taken)[0];
            Sleep(s);
            Read(s, () => Ages.Dream(s), 0);
            Ages.Pass(s, Map);
            s.GoTo(Steps.Mondo);
            Assert.That((s.age.count, s.age.winner, Ages.Winner(s), s.day - day), Is.EqualTo((1, who, (string)null, 1)));
            Assert.That((s.level, s.spells.Count, s.gift, s.LevelReady, s.power), Is.EqualTo((3, 5, "", false, Ages.Left)));
            Assert.That((s.siege.taken, s.army.Count, s.world.at, City.Open(s)), Is.EqualTo((false, 0, WorldTrip.Home, true)));
            Assert.That((s.hunt.phase, s.upkeep.town, s.upkeep.owed), Is.EqualTo(("", "", 0)), "gli eroi e i ribelli di allora non ci sono più");
            Assert.That(s.pacted.Select(p => (p.who, p.level)), Is.EqualTo(new[] { (Candidates.Pepita, 2) }), "gli halfling durano, gli altri no");
            Assert.That(new[] { Cast.Ottavia, Cast.Nello }.Select(x => Partings.Holder(s, x)).Intersect(mates), Is.Empty);
            Assert.That(Ages.All.Select(w => Ages.Held(s, w)).Sum(), Is.EqualTo(1));
            Assert.That(who == Ages.Hunger ? s.devourer.taken : who == Ages.Ash ? s.ashKing.taken : s.warden.taken, Is.EqualTo(new[] { first }));

            var now = Residents.Find(s, "zuggul").town;
            Assert.That(now, Is.Not.SameAs(zuggul));
            foreach (var t in s.towns)
            {
                Assert.That(t.town.people.Select(p => p.name), Is.Unique);
                foreach (var p in t.town.people)
                {
                    Assert.That(p.past, Does.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—"));
                    foreach (var b in p.bonds) Assert.That(t.town.Get(b.who)?.With(p.id), Is.Not.Null, "i legami sono di tutti e due");
                }
            }
            TestContext.WriteLine(string.Join("\n", Residents.Find(s, WorldTrip.Home).town.people.Take(16).Select(p => $"{p.name}, {p.race}, {p.age}, {p.job}: {p.past}")));
            var old = zuggul.people.Where(p => zuggul.Here(p) && !p.guest && Settlers.Outlives(p.race, p.age, 100)).ToList();
            TestContext.WriteLine($"zuggul: {old.Count} sopravvissuti, {now.people.Count(p => p.past.StartsWith("Discende") || p.past.Contains("ritratto") || p.past.Contains("sua famiglia"))} discendenti");
            Assert.That(old.Count(p => now.people.Any(q => q.name == p.name && q.race == p.race && q.age >= p.age + 100)), Is.EqualTo(old.Count));
            Assert.That(s.notes.Concat(Ages.News(s).Lines), Is.All.Not.Contain("{").And.All.Not.Contain("  "));

            // E la partita va avanti: si gira, si lavora, i paesini tornano liberi, e i rivali ricominciano.
            Assert.That(s.world.ideas, Is.Not.Empty, "al primo voto c'è qualcosa da votare");
            new WorldTrip(s, Map).Open();
            Assert.That(s.villages.Count > 0 && s.villages.All(v => !v.taken), Is.True);
            Wait(s, 60);
            Assert.That(Quests.Here(s), Is.Not.Empty);
            Assert.That((s.devourer.city.Length + s.devourer.taken.Count > 0, s.ashKing.since > 0, s.warden.since > 0), Is.EqualTo((true, true, true)));
        }
    }
}
