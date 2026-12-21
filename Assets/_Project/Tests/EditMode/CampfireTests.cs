using System.Linq;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Legami, bivacchi, sussurri del Lord e il secondo patto che nasce dal party.</summary>
    public class CampfireTests
    {
        private static Session Story(int seed = 5)
        {
            var s = Session.Create(new SessionSetup { seed = seed });
            s.ChooseCandidate(0);
            TestUtil.ChooseAllLevelCards(s);
            return s;
        }

        /// <summary>Fa girare il mondo finché non si accende un bivacco (rispondendo alle preghiere).</summary>
        private static Campfire RunToCampfire(Session s, int days = 200)
        {
            var sim = s.Sim;
            for (var t = 0; t < Calendar.TicksPerDay * days; t++)
            {
                sim.Tick();
                foreach (var p in sim.State.Altar.Open.ToList()) s.Do(Command.Answer(p.Id, PrayerAnswer.Concedi, 0, 0));
                TestUtil.ChooseAllLevelCards(s);
                if (sim.OpenCampfire != null) return sim.OpenCampfire;
            }
            return null;
        }

        [Test]
        public void CampfiresHappenWithLinesAndWhispers()
        {
            // I bivacchi sono rari e legati agli eventi: almeno uno dei primi semi deve averne uno.
            Session s = null;
            Campfire fire = null;
            for (var seed = 5; seed < 10 && fire == null; seed++)
            {
                s = Story(seed);
                fire = RunToCampfire(s);
            }
            Assert.IsNotNull(fire, "nel primo periodo ci deve essere almeno un bivacco");
            Assert.GreaterOrEqual(fire.Lines.Count, 2);
            Assert.IsTrue(fire.Lines.All(l => !string.IsNullOrWhiteSpace(l.Text) && !l.Text.Contains("{")));
            Assert.GreaterOrEqual(fire.Options.Count, 2);
            Assert.AreEqual(WhisperKind.Silenzio, fire.Options.Last().Kind);
            var silence = fire.Options.Count - 1;
            Assert.IsNull(s.Do(Command.Whisper(fire.Id, silence)));
            Assert.IsNull(s.Sim.OpenCampfire);
        }

        [Test]
        public void SupportingRaisesTheBond()
        {
            var s = Story();
            var sim = s.Sim;
            Campfire fire = null;
            for (var i = 0; i < 20 && fire == null; i++)
            {
                var f = RunToCampfire(s, 60);
                if (f == null) break;
                var support = f.Options.FindIndex(o => o.Kind == WhisperKind.Sostieni);
                if (support >= 0 && f.Topic != CampfireTopic.Lite) fire = f;
                else s.Do(Command.Whisper(f.Id, f.Options.Count - 1));
            }
            Assume.That(fire, Is.Not.Null, "nessun bivacco con «sostieni»");
            var w = sim.State.Hero(fire.WarlockId);
            var o = sim.State.Hero(fire.OtherId);
            var before = sim.Affinity(w, o);
            Assert.IsNull(s.Do(Command.Whisper(fire.Id, fire.Options.FindIndex(x => x.Kind == WhisperKind.Sostieni))));
            Assert.AreEqual(System.Math.Min(Simulation.BondMax, before + 2), sim.Affinity(w, o));
        }

        [Test]
        public void ACloseCompanionCostsLessAndCanAskForThePact()
        {
            var s = Story();
            var sim = s.Sim;
            var player = sim.State.Player;
            var w = sim.State.WarlocksOf(player.Id).First();
            // Aspetta che il warlock parta con dei compagni.
            for (var t = 0; t < Calendar.TicksPerDay * 120; t++)
            {
                sim.Tick();
                foreach (var p in sim.State.Altar.Open.ToList()) s.Do(Command.Answer(p.Id, PrayerAnswer.Concedi, 0, 0));
                TestUtil.ChooseAllLevelCards(s);
                if (sim.Companions(w).Any(c => !c.IsWarlock)) break;
            }
            var c = sim.Companions(w).FirstOrDefault(x => !x.IsWarlock);
            Assume.That(c, Is.Not.Null, "il warlock non ha trovato compagni");
            var full = sim.OfferCost(c, player);
            sim.State.Bonds.Add(new Bond { A = w.Id, B = c.Id, Affinity = Balance.Current.bondPactThreshold });
            Assert.IsTrue(sim.IsCompanionCandidate(player, c));
            Assert.Less(sim.OfferCost(c, player), full, "il compagno legato costa meno");
        }

        [Test]
        public void DeathOfALoverHurts()
        {
            var s = Story();
            var sim = s.Sim;
            var a = sim.State.Alive.First(h => !h.IsWarlock);
            var b = sim.State.Alive.First(h => !h.IsWarlock && h != a);
            sim.State.Bonds.Add(new Bond { A = a.Id, B = b.Id, Affinity = 8, Lovers = true });
            var stress = b.Stress;
            sim.KillHero(a);
            Assert.Greater(b.Stress, stress);
            Assert.IsTrue(b.Memories.Any(m => m.Text.Contains(a.FirstName)));
            Assert.IsNull(sim.FindBond(a.Id, b.Id), "i legami dei morti si chiudono");
        }
    }
}
