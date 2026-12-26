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
        private Label _clock, _townVoice, _townName, _trailTitle;
        private VisualElement _townChips, _trail, _trailRows;
        private Button _enter, _roofs, _toNight;
        private readonly Dictionary<string, (Button button, Label who)> _places = new Dictionary<string, (Button, Label)>();
        private readonly Dictionary<string, (Button button, Label where)> _party = new Dictionary<string, (Button, Label)>();

        /// <summary>Toccato il nome di un luogo, o di qualcosa in una stanza.</summary>
        public event Action<string> PlaceClicked;
        /// <summary>Toccato un compagno: lo si segue con la telecamera.</summary>
        public event Action<string> PartyClicked;
        public event Action RoofsClicked, EveningClicked;

        private void BuildTown()
        {
            _labels = Ignored(Ui.El("f1-fill f1-clip", Root));
            // I fumetti stanno sopra i nomi dei luoghi.
            _labels.PlaceBehind(_signs);
            foreach (var (id, name) in TownMap.Places.Concat(CityMap.Places).Select(p => (p.Id, p.Name)).Concat(TownRooms.All.SelectMany(r => r.Spots).Select(p => (p.Id, p.Name)).Distinct()))
            {
                var b = Ui.Btn("", () => PlaceClicked?.Invoke(id), "f1-btn f1-place", _labels);
                Ignored(Ui.Text(name, "f1-place-name", b));
                _places[id] = (b, Ignored(Ui.Text("", "f1-small", b)));
            }

            _town = Ignored(Ui.El("f1-fill", Root));
            var title = Ignored(Ui.El("f1-town-title", _town));
            _townName = Ui.Text("Gormash", "f1-title", title);
            _clock = Ui.Text("", "f1-clock", title);
            _sun = Ui.El("f1-sun-fill", Ui.El("f1-sun", title));

            var bottom = Ignored(Ui.El("f1-town-bottom", _town));
            _townChips = Ignored(Ui.El("f1-row f1-third", bottom));
            Chips(new[] { Cast.Fosco, Cast.Ottavia });
            var middle = Ignored(Ui.El("f1-town-middle", bottom));
            _enter = Ui.Btn("", () => UsePressed?.Invoke(), "f1-btn f1-enter", middle);
            _townVoice = Ignored(Ui.Text("", "f1-voice", middle));
            // Tiene il resto al centro.
            Ignored(Ui.El("f1-third", bottom));

            _trail = Ignored(Ui.El("f1-trail", _town));
            _trailTitle = Ignored(Ui.Text("", "f1-trail-title", _trail));
            _trailRows = Ignored(Ui.El(null, _trail));
            Ui.SetVisible(_trail, false);
        }

        /// <summary>I bottoni di chi si può seguire, uno per persona.</summary>
        private void Chips(IReadOnlyList<string> who)
        {
            if (_party.Count == who.Count && who.All(_party.ContainsKey)) return;
            _townChips.Clear();
            _party.Clear();
            foreach (var id in who)
            {
                var b = Ui.Btn("", () => PartyClicked?.Invoke(id), "f1-btn f1-chip", _townChips);
                Portraits.Face(new PixelCrop("f1-chip-face", b), id);
                var texts = Ignored(Ui.El("f1-chip-texts", b));
                Ignored(Ui.Text(Cast.Name(id), "f1-btn-name", texts));
                _party[id] = (b, Ignored(Ui.Text("", "f1-small", texts)));
            }
        }

        /// <summary>In che città siamo, e chi ci gira.</summary>
        public void TownName(string name, IReadOnlyList<string> who)
        {
            _townName.text = name;
            _roofs.text = name == "Gormash" ? "Tutto il paese" : "Tutta la città";
            Chips(who);
        }

        /// <summary>Il giro di oggi di uno: una riga per tappa, con quelle già fatte più chiare. Null lo toglie.</summary>
        public void Trail(string title, IReadOnlyList<(string text, bool done, bool now)> stops)
        {
            Ui.SetVisible(_trail, title != null);
            if (title == null) return;
            SetText(_trailTitle, title);
            while (_trailRows.childCount > stops.Count) _trailRows.RemoveAt(_trailRows.childCount - 1);
            while (_trailRows.childCount < stops.Count) Ignored(Ui.Text("", "f1-small f1-trail-row", _trailRows));
            for (var i = 0; i < stops.Count; i++)
            {
                var row = (Label)_trailRows[i];
                if (row.text != stops[i].text) row.text = stops[i].text;
                row.EnableInClassList("f1-trail-row--done", stops[i].done);
                row.EnableInClassList("f1-trail-row--now", stops[i].now);
            }
        }

        private void BuildTownCorner(VisualElement corner)
        {
            _townCorner = Ignored(Ui.El("f1-row", corner));
            _roofs = Ui.Btn("Tutto il paese", () => RoofsClicked?.Invoke(), "f1-btn", _townCorner);
            _toNight = Ui.Btn("Salta alla sera", () => EveningClicked?.Invoke(), "f1-btn", _townCorner);
        }

        private void ResetTown()
        {
            ShowTown(false, false);
            TownVoice(null);
            foreach (var p in _places.Values) Ui.SetVisible(p.button, false);
        }

        /// <param name="title">L'ora in alto a sinistra (resta anche la sera).</param>
        /// <param name="commands">I comandi della giornata.</param>
        /// <param name="evening">Si può saltare alla sera: solo il primo giorno.</param>
        public void ShowTown(bool title, bool commands, bool evening = true)
        {
            Ui.SetVisible(_toNight, evening);
            Ui.SetVisible(_town, title);
            Ui.SetVisible(_town[1], commands);
            Ui.SetVisible(_townCorner, commands);
            Ui.SetVisible(_labels, commands);
            _power.EnableInClassList("f1-power--town", title);
        }

        public void TownVoice(string text) => SetText(_townVoice, text);

        /// <summary>Aggiorna la barra della giornata. Tocca solo quello che cambia.</summary>
        /// <param name="join">Il bottone per partecipare a quello che si sta guardando, o null.</param>
        /// <param name="where">Cosa sta facendo ognuno, se ha un giro da seguire; null = dov'è.</param>
        public void Day(TownDay day, string followed, bool atHome, string join, Func<string, string> where = null) => Day(day.TimeText, day.Progress, where ?? day.Where, followed, atHome, join);

        /// <param name="progress">Quanta giornata è passata, da 0 a 1.</param>
        public void Day(string time, float progress, Func<string, string> where, string followed, bool atHome, string join)
        {
            void Write(Label l, string t)
            {
                if (l.text != t) l.text = t;
            }
            Write(_clock, time);
            _sun.style.width = Length.Percent(Mathf.Round(progress * 200) / 2);
            Ui.SetVisible(_roofs, !atHome);
            foreach (var p in _party)
            {
                Write(p.Value.where, where(p.Key));
                p.Value.button.EnableInClassList("f1-btn--on", followed == p.Key);
            }
            if (join != null && _enter.text != join) _enter.text = join;
            Ui.SetVisible(_enter, join != null);
        }

        /// <summary>
        /// I nomi sui luoghi: dove stanno (0..1 dello schermo) e chi c'è, se lì il filo vibra. Quelli che si coprirebbero scendono un po'.
        /// </summary>
        /// <param name="still">Qui non c'è nessun filo che vibra.</param>
        public void Labels(IReadOnlyList<(string id, Vector2 at, string who)> shown, bool still = false)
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
                b.style.left = x + (who != null && !still ? Mathf.Sin(Time.time * 40) * 0.8f : 0);
                b.style.top = y;
            }
        }
    }
}
