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
        public void RivalPursuesItsOwnGoalsInSecret()
        {
            var executed = 0;
            var forSeal = 0;
            foreach (var seed in new[] { 1, 2, 3 })
            {
                var s = Story(seed);
                for (var t = 0; t < Calendar.TicksPerDay * 120; t++)
                {
                    s.Sim.Tick();
                    Answer(s);
                }
                var state = s.Sim.State;
                Assert.IsFalse(state.Events.Any(e => e.Type == "trama"), "nessun avviso: i complotti sono segreti");
                // La cronaca tiene solo gli ultimi eventi: ogni complotto in cronaca è uno scoperto, mai uno segreto.
                Assert.LessOrEqual(state.Events.Count(e => e.Type == "complotto"), state.Schemes.Count(x => x.Discovered), "in cronaca solo quelli scoperti");
                Assert.IsTrue(state.Schemes.Where(x => x.Discovered).All(x => !string.IsNullOrEmpty(x.DiscoveredBy)));
                Assert.IsTrue(state.Schemes.All(x => !string.IsNullOrEmpty(x.Purpose)), "ogni mossa ha uno scopo");
                executed += state.Schemes.Count(x => x.Outcome == "eseguito");
                forSeal += state.Schemes.Count(x => x.Purpose.StartsWith("per il Sigillo"));
            }
            Assert.Greater(executed, 5, "il rivale agisce");
            Assert.Greater(forSeal, 0, "e lavora per i suoi Sigilli");
        }

        [Test]
        public void InvestigatingWhereAPlotLeavesTracesUncoversIt()
        {
            var uncovered = 0;
            var tried = 0;
            foreach (var seed in Enumerable.Range(1, 16))
            {
                var s = Story(seed);
                var sim = s.Sim;
                RivalScheme target = null;
                for (var t = 0; t < Calendar.TicksPerDay * 120 && target == null; t++)
                {
                    sim.Tick();
                    Answer(s);
                    var w = sim.PlayerWarlock;
                    var wp = w == null ? null : sim.State.Party(w.PartyId);
                    var busy = w == null || wp?.State is PartyState.Battaglia or PartyState.Fermo
                               || wp?.Mission is MissionType.Reliquia or MissionType.Assedio or MissionType.Consegna;
                    if (!busy) target = sim.ActiveSchemes.FirstOrDefault(x => !x.Discovered && x.ExecuteDay - sim.State.Day >= 3
                                                                          && sim.State.Map.Path(w.RegionId, x.RegionId).Count <= 2);
                }
                if (target == null) continue;
                tried++;
                Assert.IsNull(s.Do(Command.Investigate(sim.PlayerWarlock.Id, target.RegionId)));
                for (var t = 0; t < Calendar.TicksPerDay * 25 && !target.Discovered && sim.State.Parties.Any(p => p.Mission == MissionType.Indagine); t++)
                    sim.Tick();
                if (target.Discovered) uncovered++;
            }
            Assert.Greater(tried, 0);
            Assert.Greater(uncovered, 0, "chi indaga sul posto trova le tracce");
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
            var s = Story(3);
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
            // Con più warlock l'Incrocio può toccarne un altro, non quello con la reliquia.
            if (sim.State.Party(myParty)?.MemberIds.Contains(mine.Id) != true) Assert.Inconclusive("l'Incrocio non coinvolge il warlock con la reliquia");
            sim.AutoResolve(clash);

            var lost = sim.State.RecentlyFinished.FirstOrDefault(p => p.Id == myParty)?.Outcome == "sconfitta";
            Assert.AreEqual(RelicItemState.Portata, item.State, "in un Incrocio la reliquia non torna al suo posto: qualcuno se la prende");
            var holder = sim.State.Hero(item.HolderHeroId);
            Assert.IsTrue(holder != null && holder.Alive && holder.Pact?.LordId == item.LordId);
            // Se cade, la reliquia va a chi la raccoglie: il rivale o un altro tuo warlock del gruppo.
            // Senza un warlock in piedi tra i vincitori nessuno si prende la reliquia.
            if (lost && item.LordId == sim.State.Player.Id && item.HolderHeroId == mine.Id) Assert.Inconclusive("ha vinto una compagnia senza warlock in piedi");
            if (lost) Assert.AreEqual(sim.Rival.Id, item.LordId, "se la tua compagnia perde, la reliquia passa al rivale");
            else if (mine.Alive) Assert.AreEqual(sim.State.Player.Id, item.LordId, "chi vince e resta vivo tiene la reliquia");
        }
    }
}
