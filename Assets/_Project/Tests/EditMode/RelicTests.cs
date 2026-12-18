using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class RelicTests
    {
        private static (Session s, Hero hero, RelicQuest quest) Setup(int seed = 11)
        {
            var s = Session.Create(new SessionSetup { seed = seed });
            s.ChooseCandidate(0);
            var hero = s.Sim.PlayerWarlock;
            var quest = s.Sim.State.RelicQuests.First();
            // Lo portiamo sul posto, libero.
            var party = s.Sim.State.Party(hero.PartyId);
            if (party != null) s.Sim.Disband(party, "test");
            hero.RegionId = quest.RegionId;
            s.Sim.State.Player.Power = 500;
            return (s, hero, quest);
        }

        [Test]
        public void EveryWorldHasRelicQuestsWithRecommendedLevel()
        {
            var s = Session.Create(new SessionSetup { seed = 3 });
            Assert.GreaterOrEqual(s.Sim.State.RelicQuests.Count, 5);
            Assert.AreEqual(2, Simulation.RecommendedLevel(3));
            Assert.AreEqual(1, Simulation.RecommendedLevel(1));
        }

        [Test]
        public void CannotForceFromAnotherRegion()
        {
            var (s, hero, quest) = Setup();
            hero.RegionId = quest.RegionId == "altamura" ? "salici" : "altamura";
            Assert.IsNotNull(s.Do(Command.Force(quest.Id, hero.Id)));
        }

        [Test]
        public void BrokenByStressRefusesAndCanBePunished()
        {
            var (s, hero, quest) = Setup();
            hero.AddStress(20);
            Assert.AreEqual(1.0, s.Sim.RefusalChance(hero, quest));
            var power = s.Sim.State.Player.Power;
            Assert.IsNull(s.Do(Command.Force(quest.Id, hero.Id)));
            Assert.IsTrue(s.LastForce.Refused);
            Assert.Less(s.Sim.State.Player.Power, power, "il Potere è speso anche se rifiuta");
            Assert.AreEqual(2, hero.Pact.Dominion);
            var j = s.Sim.State.Judgments.Single();
            Assert.AreEqual(2, j.Options.Count);

            var attack = hero.AttackBonus + 0;
            var mark = j.Options[0];
            Assert.IsNull(s.Do(Command.Judge(j.Id, 0)));
            Assert.Contains(mark, hero.Pact.Marks);
            Assert.IsEmpty(s.Sim.State.Judgments);
            Assert.GreaterOrEqual(hero.Pact.Dominion, 3);
            if (mark.Effect.Attack > 0) Assert.Greater(hero.AttackBonus, attack);
        }

        [Test]
        public void ForgivingRemovesTheJudgmentWithoutMarks()
        {
            var (s, hero, quest) = Setup();
            hero.AddStress(20);
            s.Do(Command.Force(quest.Id, hero.Id));
            var j = s.Sim.State.Judgments.Single();
            s.Do(Command.Judge(j.Id, -1));
            Assert.IsEmpty(hero.Pact.Marks);
            Assert.AreEqual(1, hero.Pact.Dominion);
        }

        [Test]
        public void AcceptedChallengeStartsARelicMissionThatCanBeWon()
        {
            for (var seed = 1; seed < 40; seed++)
            {
                var (s, hero, quest) = Setup(seed);
                hero.Attitude = PowerAttitude.Affamato;
                for (var i = 0; i < 10; i++) hero.Pact.AddDevotion(2);
                s.Do(Command.Force(quest.Id, hero.Id));
                if (s.LastForce.Refused) continue;
                var p = s.Sim.State.Parties.Single(x => x.RelicQuestId == quest.Id);
                Assert.AreEqual(MissionType.Reliquia, p.Mission);
                Assert.AreEqual(quest.Difficulty, p.Danger);
                Assert.Greater(hero.Stress, 0);
                for (var t = 0; t < 2000 && s.Sim.State.Party(p.Id) != null; t++)
                {
                    s.Sim.Tick();
                    foreach (var pr in s.Sim.State.Altar.Open.ToList()) s.Do(Command.Answer(pr.Id, FreeWarlockPacts.Core.Prayers.PrayerAnswer.Concedi, 0, 0));
                }
                if (quest.Completed) Assert.AreEqual(s.Sim.State.Player.Id, quest.CompletedByLordId);
                return;
            }
            Assert.Fail("nessuna sfida accettata in 40 tentativi");
        }
    }
}
