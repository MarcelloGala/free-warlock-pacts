using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// L'Altare come notifiche: ogni preghiera arriva come popup in basso a destra sopra la finestra principale,
    /// entra scivolando da destra, si impila sulle altre. Clic = ascolta e rispondi; ✕ = nascondi (resta sull'Altare,
    /// e la pillola "Altare" la fa ricomparire). La candela continua a consumarsi.
    /// </summary>
    public sealed class AltarPanel
    {
        private const int MaxVisible = 4;

        public VisualElement Root { get; }
        private readonly VisualElement _stack;
        private readonly Button _pill;
        private readonly Dictionary<string, Notification> _shown = new Dictionary<string, Notification>();
        private readonly HashSet<string> _dismissed = new HashSet<string>();
        private GameController _game;

        private sealed class Notification
        {
            public VisualElement Root;
            public Label Text;
            public VisualElement BarFill;
            public Label Candle;
        }

        public AltarPanel()
        {
            Root = Ui.El("notif-area");
            Root.pickingMode = PickingMode.Ignore;
            _stack = Ui.El("notif-stack", Root);
            _stack.pickingMode = PickingMode.Ignore;
            _pill = Ui.Btn("", () =>
            {
                _dismissed.Clear();
                _game.MarkDirty();
            }, "btn--small notif-pill", Root);
        }

        public void Bind(GameController game)
        {
            _game = game;
            _stack.Clear();
            _shown.Clear();
            _dismissed.Clear();
        }

        public void Refresh(bool show)
        {
            if (_game == null) return;
            Ui.SetVisible(Root, show);
            if (!show) return;
            var s = _game.S;
            var open = s.Altar.Open.OrderByDescending(p => p.Urgent).ThenBy(p => p.CandleLeft).ToList();
            _dismissed.RemoveWhere(id => open.All(p => p.Id != id));

            // Le Suppliche nuove tornano sempre in vista: qualcuno sta morendo.
            var visible = open.Where(p => !_dismissed.Contains(p.Id) || p.Urgent).Take(MaxVisible).ToList();
            var hidden = open.Count - visible.Count;
            _pill.text = hidden > 0 ? $"Altare: altre {hidden} {(hidden == 1 ? "preghiera" : "preghiere")}" : "";
            Ui.SetVisible(_pill, hidden > 0);

            // Via quelle risposte, spente o nascoste.
            foreach (var id in _shown.Keys.Where(id => visible.All(p => p.Id != id)).ToList())
            {
                _shown[id].Root.RemoveFromHierarchy();
                _shown.Remove(id);
            }

            for (var i = 0; i < visible.Count; i++)
            {
                var p = visible[i];
                var hero = s.Hero(p.HeroId);
                if (hero == null) continue;
                if (!_shown.TryGetValue(p.Id, out var n))
                {
                    n = Create(p.Id, $"{Simulation.PrayerTitle(p)} · {hero.Name}", p.Urgent);
                    _shown[p.Id] = n;
                }
                // L'ordine della pila: la più urgente in basso, vicino all'occhio.
                if (_stack.IndexOf(n.Root) != i)
                {
                    n.Root.RemoveFromHierarchy();
                    _stack.Insert(i, n.Root);
                }
                n.Text.text = p.Text != null ? Shorten(p.Text, 90) : "…sta pregando…";
                n.BarFill.style.width = Length.Percent(Mathf.Clamp01(p.CandleFraction) * 100f);
                var days = p.CandleLeft / (float)Core.World.Calendar.TicksPerDay;
                n.Candle.text = s.WorldFrozen ? "tempo fermo" : $"candela: {days:0.#} giorni";
            }
        }

        private Notification Create(string prayerId, string title, bool urgent)
        {
            var root = Ui.El("notif notif--enter" + (urgent ? " notif--urgent" : ""));
            root.name = urgent ? "urgent" : "";
            root.RegisterCallback<ClickEvent>(_ => _game.OpenPrayer(prayerId));

            var head = Ui.El("row", root);
            Ui.Text(urgent ? "⚠" : "🕯", "notif-icon", head);
            Ui.Text(title, "notif-title grow", head);
            var close = Ui.Btn("✕", () =>
            {
                _dismissed.Add(prayerId);
                _game.MarkDirty();
            }, "btn--small notif-close", head);
            close.RegisterCallback<ClickEvent>(e => e.StopPropagation());

            var text = Ui.Text("", "notif-text", root);
            var bar = Ui.El("bar", root);
            var fill = Ui.El("bar-fill", bar);
            fill.style.backgroundColor = urgent ? Ui.Blood : Ui.Gold;
            var foot = Ui.El("row", root);
            var candle = Ui.Text("", "k grow", foot);
            Ui.Text("clic per rispondere", "k notif-cta", foot);

            _stack.Add(root);
            // Entra scivolando: tolta la classe al frame dopo, parte la transizione.
            root.schedule.Execute(() => root.RemoveFromClassList("notif--enter")).StartingIn(30);
            return new Notification { Root = root, Text = text, BarFill = fill, Candle = candle };
        }

        private static string Shorten(string t, int max) => t.Length <= max ? t : t.Substring(0, max) + "…";

        /// <summary>Le Suppliche lampeggiano.</summary>
        public void Animate()
        {
            var on = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
            foreach (var e in _stack.Children())
                if (e.name == "urgent") e.EnableInClassList("notif--flash", on);
        }
    }
}
