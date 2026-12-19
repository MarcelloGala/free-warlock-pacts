using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class SimulationTests
    {
        [Test]
        public void NewGameGivesEveryLordTwoWarlocks()
        {
            var sim = TestUtil.NewSim();
            foreach (var lord in sim.State.Lords) Assert.AreEqual(2, sim.State.WarlocksOf(lord.Id).Count(), lord.Name);
            Assert.AreEqual(1, sim.State.Lords.Count(l => l.IsPlayer));
        }

        [Test]
        public void FocusFreezesTheRestOfTheWorld()
        {
            var sim = TestUtil.NewSim();
            TestUtil.RunDays(sim, 20);
            var party = sim.State.Parties.FirstOrDefault();
            Assume.That(party, Is.Not.Null, "serve almeno una compagnia in giro");
            sim.Focus(party.Id);
            var day = sim.State.Day;
            for (var i = 0; i < 100; i++) sim.Tick();
            Assert.AreEqual(day, sim.State.Day, "in focus il calendario non avanza");
        }

        [Test]
        public void PauseStopsEverything()
        {
            var sim = TestUtil.NewSim();
            sim.State.Paused = true;
            for (var i = 0; i < 100; i++) sim.Tick();
            Assert.AreEqual(0, sim.State.Calendar.Tick);
        }

        [Test]
        public void LevelUpCreatesAPrayerOnTheAltarAndVotoLocksTheLevel()
        {
            var sim = TestUtil.NewSim();
            var hero = TestUtil.PlayerWarlock(sim);
            TestUtil.LevelTo(hero, 3);
            hero.Xp = Hero.XpForNextLevel(3) + 1; // abbastanza per arrivare al 4
            var prayer = sim.CreatePrayer(hero, PrayerType.Voto, 3, "test");
            Assert.IsNotNull(sim.State.Altar.Find(prayer.Id));
            hero.LevelLocked = true;
            Assert.IsFalse(hero.TryLevelUp(), "bloccato finché il Voto non ha risposta");

            sim.State.Player.Power = 100;
            var result = sim.Answer(prayer.Id, PrayerAnswer.Concedi);
            Assert.IsTrue(result.Ok, result.Error);
            Assert.IsTrue(hero.Pact.Has(prayer.Requested.Id));
            Assert.AreEqual(4, hero.Level, "risposto il Voto, sale subito");
        }

        [Test]
        public void DraftGivesTheChosenCardWithoutPenalty()
        {
            var sim = TestUtil.NewSim();
            var hero = TestUtil.PlayerWarlock(sim);
            TestUtil.LevelTo(hero, 5);
            hero.Attitude = PowerAttitude.Devoto;
            var prayer = sim.CreatePrayer(hero, PrayerType.Sussurro, 5, "test");
            sim.State.Player.Power = 100;
            Assert.AreEqual(3, prayer.Choices.Count, "3 carte tra cui scegliere");
            var dis = hero.Pact.Distrust;
            Assert.IsTrue(sim.Answer(prayer.Id, PrayerAnswer.Concedi, alternativeIndex: 2).Ok);
            Assert.IsTrue(hero.Pact.Has(prayer.Alternatives[1].Id));
            Assert.IsFalse(hero.Pact.Has(prayer.Requested.Id));
            Assert.LessOrEqual(hero.Pact.Distrust, dis, "scegliere un'altra carta non pesa");
        }

        [Test]
        public void CannotAnswerWithoutPower()
        {
            var sim = TestUtil.NewSim();
            var hero = TestUtil.PlayerWarlock(sim);
            TestUtil.LevelTo(hero, 5);
            var prayer = sim.CreatePrayer(hero, PrayerType.Sussurro, 5, "test");
            sim.State.Player.Power = 0;
            var r = sim.Answer(prayer.Id, PrayerAnswer.Rilancia);
            Assert.IsFalse(r.Ok);
            Assert.IsNotNull(sim.State.Altar.Find(prayer.Id), "la preghiera resta aperta");
        }

        [Test]
        public void ExpiredCandleCountsAsSilence()
        {
            var sim = TestUtil.NewSim();
            var hero = TestUtil.PlayerWarlock(sim);
            TestUtil.LevelTo(hero, 5);
            var prayer = sim.CreatePrayer(hero, PrayerType.Sussurro, 5, "test");
            var distrust = hero.Pact.Distrust;
            prayer.CandleLeft = 1;
            sim.State.FocusPartyId = null;
            sim.Tick();
            Assert.IsNull(sim.State.Altar.Find(prayer.Id));
            Assert.AreEqual(distrust + 2, hero.Pact.Distrust);
        }

        [Test]
        public void OfferPactNeedsFreeGrip()
        {
            var sim = TestUtil.NewSim();
            var lord = sim.State.Player;
            lord.Power = 1000;
            var free = sim.State.Alive.Where(h => !h.IsWarlock).ToList();
            Assert.AreEqual(0, sim.FreeGrip(lord), "parte con 2 warlock e Presa 2");
            Assert.IsNotNull(sim.OfferPact(free[0].Id));
            sim.GainRenown(lord, FreeWarlockPacts.Core.Simulation.Balance.Current.renownTiers[1], "test"); // grado 1: +1 Presa
            Assert.IsNull(sim.OfferPact(free[0].Id));
            Assert.IsTrue(free[0].IsWarlock);
        }

        [Test]
        public void TemptationIgnoredAtHighDistrustMeansApostasy()
        {
            var sim = TestUtil.NewSim();
            var hero = TestUtil.PlayerWarlock(sim);
            hero.Pact.AddDistrust(18);
            var tempter = sim.State.Rivals.First();
            tempter.Renown = 1000; // Presa libera per accoglierlo
            sim.StartTemptation(hero, tempter);
            var prayer = sim.State.Altar.Open.Single(p => p.Type == PrayerType.Tentazione);
            Assert.IsTrue(sim.Answer(prayer.Id, PrayerAnswer.Taci).Ok);
            Assert.AreEqual(tempter.Id, hero.Pact.LordId);
            Assert.AreEqual(sim.State.Player.Id, hero.RenouncedLordId);
        }

        [Test]
        public void EventsAreNarratedAndSerializable()
        {
            var sim = TestUtil.NewSim();
            TestUtil.RunDays(sim, 15);
            Assert.IsNotEmpty(sim.State.Events);
            foreach (var e in sim.State.Events)
            {
                Assert.IsFalse(string.IsNullOrEmpty(e.Text), e.Type);
                StringAssert.StartsWith("{", e.ToJson());
            }
        }

        [Test]
        public void ThreeYearsWithoutCrashing()
        {
            var sim = TestUtil.NewSim(3);
            var rnd = new System.Random(3);
            for (var t = 0; t < 12 * 360 * 3; t++)
            {
                sim.Tick();
                foreach (var p in sim.State.Altar.Open.ToList())
                    if (rnd.NextDouble() < 0.02) sim.Answer(p.Id, p.AllowedAnswers[rnd.Next(p.AllowedAnswers.Count)]);
                if (t % 12 == 0 && sim.FreeGrip(sim.State.Player) > 0)
                {
                    var free = sim.State.Alive.FirstOrDefault(h => !h.IsWarlock && !h.IsHunter);
                    if (free != null) sim.OfferPact(free.Id);
                }
            }
            Assert.Greater(sim.State.Alive.Count(), 0);
            Assert.Greater(sim.State.Alive.Max(h => h.Level), 3, "in tre anni qualcuno deve crescere");
        }
    }
}
