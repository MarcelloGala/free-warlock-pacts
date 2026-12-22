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
        public void RelicLostWithAHunterReturnsAfterSomeDays()
        {
            var (s, hero, _) = Setup();
            var sim = s.Sim;
            var rival = sim.State.Rivals.First();
            var hunt = sim.SendHunters(rival, hero, force: true);
            var hunter = sim.State.Members(hunt).First();
            var item = sim.Items.First(i => i.Kind == RelicItemKind.DaIndossare);
            var quest = sim.State.RelicQuest(item.QuestId);
            sim.GrantItem(item.Id, hunter.Id);
            sim.Disband(hunt, "caccia fallita");
            Assert.AreEqual(RelicItemState.Scomparsa, item.State);
            Assert.IsTrue(quest.Completed, "non è subito disponibile");
            Assert.IsNull(item.HolderHeroId);

            var back = sim.State.Day + Balance.Current.relicReturnDays;
            while (sim.State.Day < back - 1) sim.Tick();
            Assert.IsTrue(quest.Completed);
            while (sim.State.Day < back) sim.Tick();
            Assert.IsTrue(sim.State.Events.Any(e => e.Type == "reliquia_tornata"), "la sfida riapre");
            Assert.AreNotEqual(RelicItemState.Scomparsa, item.State);
        }

        [Test]
        public void RelicCanBeRequestedFromAnywhere()
        {
            var (s, hero, quest) = Setup();
            hero.RegionId = quest.RegionId == "altamura" ? "salici" : "altamura";
            hero.Attitude = PowerAttitude.Affamato;
            for (var i = 0; i < 10; i++) hero.Pact.AddDevotion(2);
            var c = s.Sim.RelicCandidates(s.Sim.State.Player.Id).Single(x => x.TargetId == hero.Id);
            Assert.GreaterOrEqual(c.Influence, Simulation.RequiredInfluence(quest));
            Assert.IsNull(s.Do(Command.Force(quest.Id, hero.Id)));
            if (!s.LastForce.Refused)
            {
                var p = s.Sim.State.Parties.Single(x => x.RelicQuestId == quest.Id);
                Assert.AreEqual(quest.RegionId, p.TargetRegionId);
                Assert.Greater(p.Path.Count, 1, "deve viaggiare fino alla reliquia");
            }
        }

        [Test]
        public void StrangersNeedInfluenceWhereTheyAre()
        {
            var (s, _, quest) = Setup();
            var stranger = s.Sim.State.Alive.First(h => !h.IsWarlock && h.PartyId == null);
            var p = s.Sim.CreateParty(new[] { stranger }, "picchi", MissionType.Avventura, "test");
            var player = s.Sim.State.Player.Id;
            s.Sim.State.Region(stranger.RegionId).Influence.Clear();
            Assert.IsNotNull(s.Do(Command.Force(quest.Id, p.Id)), "nessuna influenza su di loro");
            s.Sim.State.Region(stranger.RegionId).Influence[player] = 100;
            Assert.AreEqual(100, s.Sim.RelicCandidates(player).Single(x => x.TargetId == p.Id).Influence);
            Assert.IsNull(s.Do(Command.Force(quest.Id, p.Id)));
            Assert.IsEmpty(s.Sim.State.Judgments, "senza patto non c'è marchio");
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
