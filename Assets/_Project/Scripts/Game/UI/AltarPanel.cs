using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// L'Altare: le preghiere aperte con la loro candela. Sta in basso a destra sopra la finestra principale
    /// (mappa e compagnia seguita), così si vede mentre guardi il mondo. Sparisce quando nessuno prega.
    /// </summary>
    public sealed class AltarPanel
    {
        public VisualElement Root { get; }
        private readonly Label _title;
        private readonly ScrollView _list;
        private GameController _game;

        public AltarPanel()
        {
            Root = Ui.El("altar-overlay");
            _title = Ui.Text("L'Altare", "panel-title", Root);
            _list = new ScrollView();
            _list.AddToClassList("altar");
            Root.Add(_list);
            Ui.SetVisible(Root, false);
        }

        public void Bind(GameController game) => _game = game;

        public void Refresh(bool show)
        {
            if (_game == null) return;
            var s = _game.S;
            var open = s.Altar.Open.OrderByDescending(p => p.Urgent).ThenBy(p => p.CandleLeft).ToList();
            Ui.SetVisible(Root, show && open.Count > 0);
            if (!show || open.Count == 0) return;
            _title.text = $"L'Altare · {open.Count} {(open.Count == 1 ? "preghiera" : "preghiere")}";

            var c = _list.contentContainer;
            c.Clear();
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
        }

        private static string Shorten(string t, int max) => t.Length <= max ? t : t.Substring(0, max) + "…";

        /// <summary>Le Suppliche lampeggiano.</summary>
        public void Animate()
        {
            var on = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
            foreach (var e in _list.contentContainer.Children())
                if (e.name == "urgent") e.EnableInClassList("plea--flash", on);
        }
    }
}
