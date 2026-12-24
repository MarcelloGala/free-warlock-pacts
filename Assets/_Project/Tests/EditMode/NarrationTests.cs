using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.Events;
using FreeWarlockPacts.Core.Narration;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class NarrationTests
    {
        /// <summary>Finto modello: risponde subito con un testo riconoscibile.</summary>
        private sealed class FakeModel : INarrator
        {
            public bool Generative => true;
            public int Calls;
            public Task<string> NarrateEventAsync(GameEvent e) { Calls++; return Task.FromResult("MODELLO: " + e.Type); }
            public Task<string> NarratePrayerAsync(Dictionary<string, object> p) { Calls++; return Task.FromResult("MODELLO: preghiera"); }
            public Task<string> NarrateSignAsync(Dictionary<string, object> p) => Task.FromResult("MODELLO: segno");
            public Task<string> DescribeAsync(Dictionary<string, object> p) { Calls++; return Task.FromResult("MODELLO: " + p["nome"]); }
            public Task<string> ChatAsync(Dictionary<string, object> p) => Task.FromResult<string>(null);
        }

        private static string Fingerprint(Simulation sim) =>
            $"{sim.State.Day}|{string.Join(",", sim.State.Lords.Select(l => l.Power))}|{string.Join(",", sim.State.Alive.Select(h => h.Id + ":" + h.Level + ":" + h.Hp))}";

        private static Session Run(INarrator narrator, int days)
        {
            var s = Session.Create(new SessionSetup { seed = 11, mode = SessionSetup.ModeStory }, narrator);
            s.ChooseCandidate(1);
            for (var t = 0; t < Calendar.TicksPerDay * days; t++)
            {
                s.Sim.Tick();
                foreach (var p in s.Sim.State.Altar.Open.ToList()) s.Do(Command.Answer(p.Id, PrayerAnswer.Taci, 0, 0));
            }
            return s;
        }

        [Test]
        public void TheModelRewritesOnlyWhatConcernsYou()
        {
            var model = new FakeModel();
            var s = Run(model, 20);
            var events = s.Sim.State.Events;
            Assert.IsTrue(events.All(e => e.Text != null), "il template c'è subito");
            Assert.IsTrue(events.Where(e => e.Text.StartsWith("MODELLO")).All(e => e.LordId == s.Sim.State.Player.Id || e.Type == "complotto" || e.Type == "furto" || e.Type == "incrocio" || e.Type == "scontro" || e.Type == "era" || e.Type == "oblio"));
            Assert.IsTrue(events.Any(e => e.Text.StartsWith("MODELLO")));
            Assert.IsTrue(events.Any(e => !e.Text.StartsWith("MODELLO")), "il resto resta ai template");
            Assert.Greater(s.Sim.TextRevision, 0);
        }

        [Test]
        public void NarratingNeverChangesTheWorld()
        {
            var a = Run(new TemplateNarrator(new Core.Util.SeededRandom(1)), 30);
            var b = Run(new FakeModel(), 30);
            Assert.AreEqual(Fingerprint(a.Sim), Fingerprint(b.Sim), "stesso seed e stessi comandi: stesso mondo, qualunque narratore");
        }

        [Test]
        public void EveryCharacterCarriesItsFixedRulesToTheNarrator()
        {
            var s = Run(new FakeModel(), 3);
            var hero = s.Sim.PlayerWarlock;
            var facts = s.Sim.Facts(hero);
            var rules = (System.Collections.Generic.List<string>)facts["regole_fisse"];
            Assert.IsTrue(rules[0].Contains(Core.Heroes.Attitudes.Label(hero.Attitude).ToLowerInvariant()));
            var e = s.Sim.State.Events.First(x => x.HeroIds.Contains(hero.Id));
            StringAssert.Contains("regole_fisse", e.ToJson());
            StringAssert.Contains("regole_fisse", Prompts.LocalSystem);
        }

        [Test]
        public void TheGuardKeepsTheGameTextWhenTheModelInventsOrContradicts()
        {
            var s = Run(new FakeModel(), 3);
            var sim = s.Sim;
            var hero = sim.PlayerWarlock;
            var stranger = sim.State.Heroes.First(h => h.FirstName != hero.FirstName && h.FirstName.Length >= 4);
            var involved = new[] { hero };
            Assert.IsNotNull(sim.Guard($"{hero.FirstName} prega nel buio.", "bozza", involved));
            Assert.IsNull(sim.Guard($"{hero.FirstName} e {stranger.FirstName} pregano.", "bozza", involved), "nomi inventati o fuori scena");
            var wrong = hero.Attitude == Core.Heroes.PowerAttitude.Tormentato ? "calcolatore" : "tormentato";
            Assert.IsNull(sim.Guard($"{hero.FirstName}, {wrong}, prega.", "bozza", involved), "indole contraddetta");
        }

        [Test]
        public void DescriptionsAreWrittenOnceAndCached()
        {
            var model = new FakeModel();
            var s = Run(model, 1);
            var before = Fingerprint(s.Sim);
            Assert.IsNull(s.Sim.Describe("carta:maledizione", "un potere", "Maledizione", null), "la prima volta la chiede");
            var calls = model.Calls;
            Assert.AreEqual("MODELLO: Maledizione", s.Sim.Describe("carta:maledizione", "un potere", "Maledizione", null));
            Assert.AreEqual(calls, model.Calls, "la seconda volta viene dalla cache");
            Assert.IsTrue(s.Sim.Texts.Dirty);
            Assert.AreEqual(before, Fingerprint(s.Sim));
            Assert.IsNull(Run(new TemplateNarrator(new Core.Util.SeededRandom(1)), 1).Sim.Describe("carta:x", "un potere", "X", null), "coi template niente righe in più");
        }
    }
}
