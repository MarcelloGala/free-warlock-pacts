using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Il paese a schermo: ora, nomi dei luoghi, compagni e comandi della giornata.</summary>
    public sealed partial class PhaseOneView
    {
        private VisualElement _labels, _town, _sun, _townCorner;
        private Label _clock, _townVoice, _holdName, _holdInfo;
        private Button _hold, _enter, _roofs, _stop;
        private readonly Dictionary<string, (Button button, Label who)> _places = new Dictionary<string, (Button, Label)>();
        private readonly Dictionary<string, (Button button, Label where)> _party = new Dictionary<string, (Button, Label)>();

        /// <summary>Toccato il nome di un luogo, o di qualcosa in una stanza.</summary>
        public event Action<string> PlaceClicked;
        /// <summary>Toccato un compagno: lo si segue con la telecamera.</summary>
        public event Action<string> PartyClicked;
        public event Action HoldClicked, RoofsClicked, StopClicked, EveningClicked;

        private void BuildTown()
        {
            _labels = Ignored(Ui.El("f1-fill f1-clip", Root));
            // I fumetti stanno sopra i nomi dei luoghi.
            _labels.PlaceBehind(_signs);
            foreach (var (id, name) in TownMap.Places.Select(p => (p.Id, p.Name)).Concat(TownRooms.All.SelectMany(r => r.Spots).Select(p => (p.Id, p.Name)).Distinct()))
            {
                var b = Ui.Btn("", () => PlaceClicked?.Invoke(id), "f1-btn f1-place", _labels);
                Ignored(Ui.Text(name, "f1-place-name", b));
                _places[id] = (b, Ignored(Ui.Text("", "f1-small", b)));
            }

            _town = Ignored(Ui.El("f1-fill", Root));
            var title = Ignored(Ui.El("f1-town-title", _town));
            Ui.Text("Gormash", "f1-title", title);
            _clock = Ui.Text("", "f1-clock", title);
            _sun = Ui.El("f1-sun-fill", Ui.El("f1-sun", title));

            var bottom = Ignored(Ui.El("f1-town-bottom", _town));
            var party = Ignored(Ui.El("f1-row f1-third", bottom));
            foreach (var id in new[] { Cast.Fosco, Cast.Ottavia })
            {
                var b = Ui.Btn("", () => PartyClicked?.Invoke(id), "f1-btn f1-chip", party);
                Portraits.Face(new PixelCrop("f1-chip-face", b), id);
                var texts = Ignored(Ui.El(null, b));
                Ignored(Ui.Text(Cast.Name(id), "f1-btn-name", texts));
                _party[id] = (b, Ignored(Ui.Text("", "f1-small", texts)));
            }
            var middle = Ignored(Ui.El("f1-town-middle", bottom));
            _enter = Ui.Btn("", () => UsePressed?.Invoke(), "f1-btn f1-enter", middle);
            _townVoice = Ignored(Ui.Text("", "f1-voice", middle));
            var right = Ignored(Ui.El("f1-row f1-third f1-third--right", bottom));
            _hold = TwoLines(right, "", "", () => HoldClicked?.Invoke(), "f1-thread");
            _holdName = (Label)_hold[0];
            _holdInfo = (Label)_hold[1];
        }

        private void BuildTownCorner(VisualElement corner)
        {
            _townCorner = Ignored(Ui.El("f1-row", corner));
            _roofs = Ui.Btn("Tutto il paese", () => RoofsClicked?.Invoke(), "f1-btn", _townCorner);
            _stop = Ui.Btn("Ferma il tempo", () => StopClicked?.Invoke(), "f1-btn", _townCorner);
            Ui.Btn("Salta alla sera", () => EveningClicked?.Invoke(), "f1-btn", _townCorner);
        }

        private void ResetTown()
        {
            ShowTown(false, false);
            TownVoice(null);
            foreach (var p in _places.Values) Ui.SetVisible(p.button, false);
        }

        /// <param name="title">L'ora in alto a sinistra (resta anche la sera).</param>
        /// <param name="commands">I comandi della giornata.</param>
        public void ShowTown(bool title, bool commands)
        {
            Ui.SetVisible(_town, title);
            Ui.SetVisible(_town[1], commands);
            Ui.SetVisible(_townCorner, commands);
            Ui.SetVisible(_labels, commands);
            _power.EnableInClassList("f1-power--town", title);
        }

        public void TownVoice(string text) => SetText(_townVoice, text);

        /// <summary>Aggiorna la barra della giornata. Tocca solo quello che cambia.</summary>
        public void Day(TownDay day, string followed, bool atHome, string enter)
        {
            void Write(Label l, string t)
            {
                if (l.text != t) l.text = t;
            }
            var held = day.S.mine;
            Write(_clock, day.TimeText);
            _sun.style.width = Length.Percent(Mathf.Round(day.Progress * 200) / 2);
            Write(_holdName, held ? "Lascia Fosco" : "Prendi Fosco");
            Write(_holdInfo, held ? "torna a fare di testa sua" : "lo muovi tu per il paese");
            _hold.EnableInClassList("f1-btn--on", held);
            if (_stop.text != (day.S.stopped ? "Riparti" : "Ferma il tempo")) _stop.text = day.S.stopped ? "Riparti" : "Ferma il tempo";
            _stop.EnableInClassList("f1-btn--on", day.S.stopped);
            Ui.SetVisible(_roofs, !atHome);
            foreach (var p in _party)
            {
                Write(p.Value.where, day.Where(p.Key));
                p.Value.button.EnableInClassList("f1-btn--on", followed == p.Key);
            }
            if (enter != null && _enter.text != enter) _enter.text = enter;
            Ui.SetVisible(_enter, enter != null);
        }

        /// <summary>
        /// I nomi sui luoghi: dove stanno (0..1 dello schermo) e chi c'è, se lì il filo vibra. Quelli che si coprirebbero scendono un po'.
        /// </summary>
        public void Labels(IReadOnlyList<(string id, Vector2 at, string who)> shown)
        {
            var size = Root.contentRect.size;
            if (float.IsNaN(size.x) || size.x <= 0) return;
            foreach (var p in _places)
                if (!shown.Any(s => s.id == p.Key)) Ui.SetVisible(p.Value.button, false);
            var placed = new List<Rect>();
            foreach (var (id, at, who) in shown.OrderBy(s => s.who == null))
            {
                var (b, small) = _places[id];
                Ui.SetVisible(b, true);
                SetText(small, who);
                b.EnableInClassList("f1-place--alive", who != null);
                float w = b.layout.width, h = b.layout.height;
                if (float.IsNaN(w) || w <= 0) (w, h) = (110, 34);
                var x = Mathf.Clamp(at.x * size.x, w / 2 + 6, Mathf.Max(w / 2 + 6, size.x - w / 2 - 6));
                var y = Mathf.Clamp(at.y * size.y, 118, size.y - 170);
                foreach (var r in placed)
                    if (Mathf.Abs(x - r.center.x) < (w + r.width) / 2 && Mathf.Abs(y - r.center.y) < (h + r.height) / 2 + 2) y = r.center.y + (h + r.height) / 2 + 4;
                placed.Add(new Rect(x - w / 2, y - h / 2, w, h));
                // Il filo vibra, e il cartello con lui.
                b.style.left = x + (who != null ? Mathf.Sin(Time.time * 40) * 0.8f : 0);
                b.style.top = y;
            }
        }
    }
}
