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
    }
}
