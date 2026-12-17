using System.Linq;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>In basso a destra: il tuo Lord, la Minaccia dei 4 Lord e l'Altare con le preghiere.</summary>
    public sealed class LordPanel
    {
        public VisualElement Root { get; }
        private readonly VisualElement _eye;
        private readonly Label _name;
        private readonly Label _stats;
        private readonly VisualElement _threats;
        private readonly ScrollView _altar;
        private GameController _game;

        public LordPanel()
        {
            Root = Ui.El("panel lord");
            var head = Ui.El("lord-head", Root);
            _eye = Ui.El("lord-eye", head);
            var col = Ui.El("grow", head);
            _name = Ui.Text("", "lord-name", col);
            _stats = Ui.Text("", "k", col);
            _threats = Ui.El(null, Root);
            _threats.style.marginTop = 6;
            Ui.Text("L'Altare", "panel-title", Root).style.marginTop = 6;
            _altar = new ScrollView();
            _altar.AddToClassList("altar");
            Root.Add(_altar);
        }

        public void Bind(GameController game) => _game = game;

        public void Refresh()
        {
            if (_game == null) return;
            var s = _game.S;
            var me = s.Player;
            var mine = s.WarlocksOf(me.Id).ToList();
            var avgDistrust = mine.Count > 0 ? mine.Average(h => h.Pact.Distrust) : 0;
            _name.text = me.Name;
            _name.style.color = Ui.Hex(me.ColorHex);
            _stats.text = $"{me.Power} Potere · Presa {mine.Count}/{me.Grip} · Sigilli {me.SealsCompleted}/5 · Diffidenza media {avgDistrust:0.#} · caduti {s.Dead.Count(d => d.LordId == me.Id)}";

            // Minaccia: chi è in testa diventa il bersaglio di tutti.
            _threats.Clear();
            var max = Mathf.Max(1, s.Lords.Max(l => _game.Sim.ThreatScore(l)));
            foreach (var lord in s.Lords)
            {
                var row = Ui.El("threat-row", _threats);
                var name = Ui.Text(lord.Name + (lord.IsPlayer ? " ★" : ""), "threat-name", row);
                name.style.color = Ui.Hex(lord.ColorHex);
                var bar = Ui.Bar((float)_game.Sim.ThreatScore(lord) / max, Ui.Hex(lord.ColorHex), "threat-bar", row);
                bar.style.flexGrow = 1;
                Ui.Text(lord.InOblivion ? "oblio" : NewsPanel.LevelText(_game.Sim.ThreatLevelOf(lord)), "threat-level k", row);
            }

            var c = _altar.contentContainer;
            c.Clear();
            var open = s.Altar.Open.OrderByDescending(p => p.Urgent).ThenBy(p => p.CandleLeft).ToList();
            if (open.Count == 0) Ui.Text("Nessuno ti prega. Per ora.", "k", c);
            foreach (var p in open)
            {
                var hero = s.Hero(p.HeroId);
                if (hero == null) continue;
                var box = Ui.El("plea" + (p.Urgent ? " plea--urgent" : ""), c);
                box.name = p.Urgent ? "urgent" : "";
                Ui.Text($"{Simulation.PrayerTitle(p)} · {hero.Name}", "plea-title", box);
                Ui.Text(p.Text != null ? Shorten(p.Text, 110) : "…", "k", box);
                var days = p.CandleLeft / (float)Core.World.Calendar.TicksPerDay;
                Ui.Bar(p.CandleFraction, p.Urgent ? Ui.Blood : Ui.Gold, null, box);
                Ui.Text(s.WorldFrozen ? "Il tempo è fermo: decidi con calma." : $"La candela dura ancora {days:0.#} giorni.", "k", box);
                var id = p.Id;
                Ui.Btn("Ascolta", () => _game.OpenPrayer(id), p.Urgent ? "btn--bad btn--small" : "btn--pri btn--small", box);
            }

            var anyUrgent = open.Any(p => p.Urgent);
            _eye.style.backgroundColor = anyUrgent ? Ui.Blood : avgDistrust > 10 ? Ui.Gold : Ui.Accent;
        }

        private static string Shorten(string t, int max) => t.Length <= max ? t : t.Substring(0, max) + "…";

        /// <summary>Le Suppliche lampeggiano.</summary>
        public void Animate()
        {
            var on = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
            foreach (var e in _altar.contentContainer.Children())
                if (e.name == "urgent") e.EnableInClassList("plea--flash", on);
        }
    }
}
