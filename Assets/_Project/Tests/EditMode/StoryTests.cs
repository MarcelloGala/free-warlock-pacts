using System.Linq;
using System.Text;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.Heroes;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class StoryTests
    {
        private static Session NewStory(int seed = 42) => Session.Create(new SessionSetup { seed = seed, mode = SessionSetup.ModeStory });

        [Test]
        public void StoryStartsWithAllLordsAndCandidatesButNoPacts()
        {
            var s = NewStory();
            var state = s.Sim.State;
            Assert.AreEqual(1 + Balance.Current.storyRivals, state.Lords.Count, "il tuo Lord e i rivali");
            Assert.AreEqual(Simulation.StoryCandidates, s.Sim.Candidates.Count);
            Assert.IsTrue(s.Sim.Candidates.All(h => h.RegionId == Simulation.StoryStartRegion));
            Assert.IsTrue(s.Sim.Candidates.All(h => h.IsCommoner && h.ClassName == "Senza classe"), "i candidati non hanno classe");
            Assert.IsFalse(state.Alive.Any(h => h.IsWarlock));
            Assert.IsFalse(s.Started);
        }

        [Test]
        public void FirstPactBindsChosenHeroRivalPicksAndFirstPrayerArrives()
        {
            var s = NewStory();
            var chosen = s.Sim.Candidates[2];
            var prayer = s.ChooseCandidate(2);
            var state = s.Sim.State;

            Assert.AreEqual(chosen, s.Sim.PlayerWarlock);
            Assert.AreEqual(1, state.WarlocksOf(state.Player.Id).Count());
            Assert.AreEqual(1, state.WarlocksOf(s.Sim.Rival.Id).Count());
            Assert.IsNotNull(prayer);
            Assert.AreEqual(PrayerType.Crescita, prayer.Type);
            Assert.AreEqual(CardKind.Pacchetto, prayer.ChoiceKind);
            Assert.IsNotNull(state.Altar.Find(prayer.Id));
            Assert.AreEqual(1 + Balance.Current.storyRivals, state.Parties.Count, "la tua compagnia e quelle dei rivali");
            Assert.IsTrue(state.Parties.All(p => state.Members(p).Any(h => h.IsWarlock)));
            var pure = s.Sim.PlayerWarlock;
            Assert.AreEqual(HeroClass.Warlock, pure.Class, "il prescelto diventa un warlock puro");
            Assert.AreEqual("Warlock", pure.ClassName);
            var rivalWarlock = state.WarlocksOf(s.Sim.Rival.Id).Single();
            Assert.AreEqual(HeroClass.Warlock, rivalWarlock.Class, "anche il warlock del rivale è senza classe");
            Assert.IsFalse(state.Parties.SelectMany(p => state.Members(p)).Any(h => h.IsCommoner), "chi resta senza patto non parte");
        }

        [Test]
        public void StoryKeepsWarlocksWithinGripAndOnlyWarlockParties()
        {
            var s = NewStory(7);
            s.ChooseCandidate(0);
            var sim = s.Sim;
            var maxGrip = sim.State.Lords.ToDictionary(l => l.Id, l => 1);
            for (var t = 0; t < Calendar.TicksPerDay * 200; t++)
            {
                sim.Tick();
                foreach (var p in sim.State.Altar.Open.ToList()) s.Do(Command.Answer(p.Id, PrayerAnswer.Taci, 0, 0));
                // Dopo la fine di un'Era la Presa riparte bassa: i patti in più si sfilacciano (FrayCheck).
                if (sim.State.Era == 1)
                    foreach (var lord in sim.State.Lords)
                    {
                        // Se la Presa cala (un Sigillo perso), i patti in più si sfilacciano ma restano.
                        maxGrip[lord.Id] = System.Math.Max(maxGrip[lord.Id], lord.Grip);
                        Assert.LessOrEqual(sim.State.WarlocksOf(lord.Id).Count(), maxGrip[lord.Id], lord.Name);
                    }
                foreach (var p in sim.State.Parties.Where(p => p.Mission == MissionType.Avventura))
                    Assert.IsTrue(sim.State.Members(p).Any(h => h.IsWarlock) || sim.State.Members(p).Count() == 0 || p.State == PartyState.Battaglia,
                        "in Racconto partono solo compagnie con un warlock");
            }
        }

        [Test]
        public void SavedCommandsRebuildTheSameWorld()
        {
            var live = NewStory(1234);
            live.ChooseCandidate(1);
            var sim = live.Sim;
            var rnd = new System.Random(5);
            for (var t = 0; t < Calendar.TicksPerDay * 120; t++)
            {
                sim.Tick();
                foreach (var p in sim.State.Altar.Open.ToList())
                {
                    var answers = p.AllowedAnswers.ToList();
                    live.Do(Command.Answer(p.Id, answers[rnd.Next(answers.Count)], 0, rnd.Next(2)));
                }
                if (t % 97 == 0 && sim.State.Parties.Count > 0) live.Do(Command.Focus(sim.State.Parties[0].Id));
                if (t % 97 == 30) live.Do(Command.BattleStep());
                if (t % 97 == 60) live.Do(Command.Unfocus());
                if (t % 500 == 0) live.Do(Command.Bless(sim.PlayerWarlock?.Id, Blessing.Cura));
            }

            var restored = Session.Restore(live.Setup, live.Log.ToList(), sim.Steps);
            if (sim.State.FocusPartyId != null) live.Do(Command.Unfocus());
            Assert.AreEqual(Fingerprint(live.Sim), Fingerprint(restored.Sim));
        }

        private static string Fingerprint(Simulation sim)
        {
            var s = sim.State;
            var b = new StringBuilder();
            b.Append($"{s.Day}/{s.Calendar.Tick}/{sim.Steps}|");
            foreach (var l in s.Lords) b.Append($"{l.Id}:{l.Power}:{l.Scars}|");
            foreach (var h in s.Heroes.OrderBy(h => h.Id)) b.Append($"{h.Id}:{h.Level}:{h.Hp}:{h.Xp}:{h.RegionId}:{h.Pact?.Devotion}:{h.Pact?.Distrust}|");
            foreach (var p in s.Parties) b.Append($"{p.Id}:{p.State}:{p.X:0.0}:{p.Y:0.0}|");
            b.Append(s.Dead.Count).Append('|').Append(s.Altar.Open.Count);
            return b.ToString();
        }
    }
}
