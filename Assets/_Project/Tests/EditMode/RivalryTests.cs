using System.Linq;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class RivalryTests
    {
        private static Session Story(int seed)
        {
            var s = Session.Create(new SessionSetup { seed = seed, mode = SessionSetup.ModeStory });
            s.ChooseCandidate(0);
            return s;
        }

        private static void Answer(Session s)
        {
            foreach (var p in s.Sim.State.Altar.Open.ToList())
            {
                var grant = p.AllowedAnswers.Contains(PrayerAnswer.Concedi) && s.Sim.State.Player.Power >= PrayerRules.Cost(p, PrayerAnswer.Concedi, 0);
                s.Do(Command.Answer(p.Id, grant ? PrayerAnswer.Concedi : PrayerAnswer.Taci, 0, 0));
            }
        }

        [Test]
        public void RivalAnnouncesSchemesAgainstYouAndCarriesThemOut()
        {
            var executed = 0;
            foreach (var seed in new[] { 1, 2, 3 })
            {
                var s = Story(seed);
                for (var t = 0; t < Calendar.TicksPerDay * 120; t++)
                {
                    s.Sim.Tick();
                    Answer(s);
                }
                var state = s.Sim.State;
                Assert.IsTrue(state.Schemes.All(x => x.StartDay >= Simulation.SchemeGraceDays), "nei primi giorni il rivale osserva e basta");
                Assert.IsTrue(state.Schemes.All(x => x.ExecuteDay - x.StartDay >= 2), "ogni trama è annunciata con almeno 2 giorni di anticipo");
                Assert.AreEqual(state.Schemes.Count, state.Events.Count(e => e.Type == "trama"), "ogni trama finisce nella cronaca");
                executed += state.Schemes.Count(x => x.Outcome == "eseguita");
            }
            Assert.Greater(executed, 3, "il rivale si fa sentire");
        }

        [Test]
        public void GrudgeGrowsWithYourSuccesses()
        {
            var s = Story(4);
            var rival = s.Sim.Rival;
            var before = rival.Grudge;
            for (var t = 0; t < Calendar.TicksPerDay * 30; t++)
            {
                s.Sim.Tick();
                Answer(s);
            }
            Assert.Greater(rival.Grudge, before);
            Assert.LessOrEqual(rival.Grudge, 100);
        }

        [Test]
        public void ClashWinnerTakesTheRelicsOfTheLosers()
        {
            var s = Story(1);
            var sim = s.Sim;
            var mine = sim.PlayerWarlock;
            sim.GrantItem("ri3", mine.Id);
            var item = sim.Item("ri3");
            Assert.AreEqual(sim.State.Player.Id, item.LordId);

            Crossing clash = null;
            for (var t = 0; t < Calendar.TicksPerDay * 150 && clash == null; t++)
            {
                sim.Tick();
                Answer(s);
                clash = sim.State.Crossings.FirstOrDefault(c => !c.Resolved && c.Involves(sim.State.Player.Id));
            }
            if (clash == null) Assert.Inconclusive("nessun Incrocio in questo seed");
            var myParty = clash.LordAId == sim.State.Player.Id ? clash.PartyAId : clash.PartyBId;
            sim.AutoResolve(clash);

            var lost = sim.State.RecentlyFinished.FirstOrDefault(p => p.Id == myParty)?.Outcome == "sconfitta";
            Assert.AreEqual(RelicItemState.Portata, item.State, "in un Incrocio la reliquia non torna al suo posto: qualcuno se la prende");
            var holder = sim.State.Hero(item.HolderHeroId);
            Assert.IsTrue(holder != null && holder.Alive && holder.Pact?.LordId == item.LordId);
            if (!mine.Alive || lost) Assert.AreEqual(sim.Rival.Id, item.LordId, "se il tuo warlock cade, la reliquia passa al rivale");
            else Assert.AreEqual(sim.State.Player.Id, item.LordId);
        }
    }
}
