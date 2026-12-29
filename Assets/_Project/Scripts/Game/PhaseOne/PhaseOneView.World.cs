using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// La schermata della mappa, disposta come nel gioco vecchio (<see cref="MainLayout"/>): barra in alto, mappa al centro, menu in basso, a destra le
    /// notizie e, sotto, la Tessitrice. Quello che la Fase 1 non ha ancora si vede con il lucchetto.
    /// </summary>
    public sealed partial class PhaseOneView
    {
        /// <summary>"Evocazioni" e "Opere" si aprono quando c'è una città da governare: prima c'è il lucchetto.</summary>
        private readonly List<(Button open, Button locked)> _cityMenus = new List<(Button, Button)>();
        private VisualElement _world, _worldNear, _worldNight, _worldButtons, _placeCard;
        private Label _worldTitle, _worldInfo, _worldVoice, _worldPower, _lordStats;
        private Label _roadBubble;
        private Button _tip, _roadSpeed, _sceneSpeed, _worldNarrator;
        private readonly List<Button> _newsTabs = new List<Button>();
        private ScrollView _news;
        private bool _chronicle;
        private IReadOnlyList<JournalEntry> _briefing = new JournalEntry[0], _past = new JournalEntry[0];
        private RenderTexture _nearShown;

        public MapView WorldMap { get; private set; }

        public event Action WarlockClicked, MapClicked, TipClicked, RoadSpeedClicked;
        /// <summary>Aperto un menu: "compagnia", "patti", "missioni" o "cronaca".</summary>
        public event Action<string> BookAsked;

        private void BuildWorld()
        {
            _world = Ui.El("f1-fill f1-clip root", Root);
            var left = Ui.El("col-left", _world);
            var right = Ui.El("col-right f1-news", _world);

            var top = Ui.El("panel topbar", left);
            _worldTitle = Ui.Text("", "f1-place-title", top);
            _worldInfo = Ui.Text("", "clock", top);
            Ui.El("spacer", top);
            Ui.Btn("Il mio warlock", () => WarlockClicked?.Invoke(), "btn--gold", top);
            Ui.Btn("Inventario", AskBag, null, top);
            Ui.Btn("Mappa", () => MapClicked?.Invoke(), null, top);
            _roadSpeed = Ui.Btn("1x", () => RoadSpeedClicked?.Invoke(), null, top);
            _worldNarrator = Ui.Btn("", () => NarratorClicked?.Invoke(), null, top);
            Ui.Btn("Salva ed esci", () => QuitClicked?.Invoke(), "btn--bad", top);

            var main = Ui.El("panel main", left);
            WorldMap = new MapView("Clicca il luogo in cui sono per entrarci, o un altro per sapere cos’è. Trascina per spostarti, rotella per lo zoom.");
            WorldMap.Root.AddToClassList("view");
            main.Add(WorldMap.Root);
            _worldNear = Ignored(Ui.El("f1-fill", main));
            _worldNight = Ignored(Ui.El("f1-fill", main));
            _roadBubble = Ignored(Ui.Text("", "f1-bubble f1-road-bubble", main));
            _placeCard = Ui.El("f1-place-card", main);
            BuildCity(main);
            var bottom = Ignored(Ui.El("f1-bottom", main));
            _worldVoice = Ignored(Ui.Text("", "f1-voice", bottom));
            _worldButtons = Ignored(Ui.El("f1-row f1-world-buttons", bottom));

            _tip = Ui.Btn("", () => TipClicked?.Invoke(), "f1-btn f1-tip-note", main);
            Portraits.Face(new PixelCrop("f1-chip-face", _tip), Cast.Fosco);
            var says = Ignored(Ui.El("f1-shrink", _tip));
            Ignored(Ui.Text("Guardali camminare", "f1-btn-name f1-gold", says));
            Ignored(Ui.Text("Clicca su Fosco, sulla mappa, per vederlo in viaggio da vicino.", "f1-small f1-tip-text", says));

            var bar = Ui.El("panel shopbar", left);
            foreach (var (id, label, open) in new[]
                     {
                         ("patti", "Patti", true), ("benedizioni", "Benedizioni", false), ("missioni", "Missioni", true), ("sigilli", "Sigilli", false)
                     })
                (open ? Ui.Btn(label, () => BookAsked?.Invoke(id), "shop-ico", bar) : Locked(label, "shop-ico", bar)).name = "shop-" + id;
            foreach (var (id, label, go) in new (string, string, Action)[] { ("evocazioni", "Evocazioni", () => SummonsAsked?.Invoke()), ("opere", "Opere", () => WorksAsked?.Invoke()) })
            {
                var menu = (open: Ui.Btn(label, go, "shop-ico", bar), locked: Locked(label, "shop-ico", bar));
                menu.open.name = menu.locked.name = "shop-" + id;
                _cityMenus.Add(menu);
            }
            Works(false);
            Ui.El("spacer", bar);
            _worldPower = Ui.Text("", "power", bar);

            var news = Ui.El("panel grow", right);
            var tabs = Ui.El("tabs", news);
            foreach (var (label, chronicle) in new[] { ("Briefing", false), ("Cronaca", true) })
                _newsTabs.Add(Ui.Btn(label, () =>
                {
                    _chronicle = chronicle;
                    ShowNews();
                }, null, tabs));
            Locked("Lord", null, tabs);
            _news = new ScrollView();
            _news.AddToClassList("feed");
            news.Add(_news);

            var lord = Ui.El("panel lord f1-lord", right);
            var head = Ui.El("lord-head", lord);
            Portraits.Bust(new PixelCrop("lord-portrait", head), Cast.Tessitrice, false, true);
            var who = Ui.El("grow f1-shrink", head);
            Ui.Text("La Tessitrice di Sogni", "lord-name", who);
            _lordStats = Ui.Text("", "f1-lord-stats", who);
            var later = Ui.El("f1-lord-later", lord);
            foreach (var label in new[] { "Minaccia dei Lord", "Reliquie", "Altare" }) Locked(label, null, later);
        }

        /// <summary>Un menu del gioco vecchio che qui non c'è ancora: si vede, con il lucchetto, e toccandolo lo dice.</summary>
        private Button Locked(string label, string classes, VisualElement parent)
        {
            var b = Ui.Btn(label, () => Toast(label + ": per ora è chiuso, si aprirà più avanti."), "f1-locked " + classes, parent);
            var icon = Ignored(Ui.El("f1-lock", b));
            Ignored(Ui.El("f1-lock-arch", icon));
            Ignored(Ui.El("f1-lock-body", icon));
            return b;
        }

        public void Works(bool open)
        {
            foreach (var menu in _cityMenus)
            {
                Ui.SetVisible(menu.open, open);
                Ui.SetVisible(menu.locked, !open);
            }
        }

        public void ShowWorld(bool on)
        {
            Ui.SetVisible(_world, on);
            // Sulla mappa la velocità è nella barra in alto.
            Ui.SetVisible(_sceneSpeed, !on);
            Ui.SetVisible(_peek, false);
            Ui.SetVisible(_peekAct, false);
            // Sotto la mappa la scena può andare avanti, ma i fumetti si leggono solo guardandola.
            Ui.SetVisible(_signs, !on);
            _onWorld = on;
            _toast?.EnableInClassList("f1-toast--map", on);
            PlaceWatch(on);
            WorldNear(null);
            WorldVoice(null);
            Tip(false);
            PlaceCard(null, null);
            HideCity();
            HideLetters();
            HideNaming();
        }

        /// <summary>Sulla mappa il Potere sta nella barra in basso.</summary>
        private bool _onWorld;

        public void WorldTitle(string place, string info)
        {
            if (_worldTitle.text != place) _worldTitle.text = place;
            if (_worldInfo.text != info) _worldInfo.text = info;
        }

        public void WorldTime(int speed)
        {
            _roadSpeed.text = _sceneSpeed.text = speed + "x";
            _sceneSpeed.EnableInClassList("f1-btn--on", speed > 1);
        }

        /// <summary>Il fumetto di chi parla in cammino: <paramref name="at"/> è la punta, in pixel della mappa. Null lo toglie.</summary>
        public void RoadBubble(string text, Vector2 at)
        {
            SetText(_roadBubble, text);
            if (string.IsNullOrEmpty(text)) return;
            var half = float.IsNaN(_roadBubble.layout.width) ? 90 : _roadBubble.layout.width / 2 + 6;
            _roadBubble.style.left = Mathf.Clamp(at.x, half, Mathf.Max(half, NearSize.x - half));
            _roadBubble.style.top = Mathf.Max(at.y, 80);
        }

        /// <summary>La notte scende sulla mappa: 0 giorno, 1 notte.</summary>
        public void WorldDark(float dark) => _worldNight.style.backgroundColor = new Color(0.03f, 0.04f, 0.16f, 0.55f * dark);

        /// <summary>L'avviso in basso a destra della mappa: si possono guardare da vicino. Anche toccarlo porta lì.</summary>
        public void Tip(bool on)
        {
            Ui.SetVisible(_tip, on);
            _watch.EnableInClassList("f1-watch--up", on);
        }

        /// <param name="note">È una notizia: si mette in risalto.</param>
        /// <param name="hint">Come si fa a vederli, sotto.</param>
        public void WorldVoice(string text, bool note = false, string hint = null)
        {
            SetText(_worldVoice, string.IsNullOrEmpty(hint) ? text : $"{text}\n<size=15><color=#ffd890>{hint}</color></size>");
            _worldVoice.EnableInClassList("f1-note", note);
        }

        /// <summary>Le notizie a destra e quello che sa di sé la Tessitrice.</summary>
        public void WorldNews(IReadOnlyList<JournalEntry> briefing, IReadOnlyList<JournalEntry> chronicle, string lord, int power)
        {
            (_briefing, _past) = (briefing, chronicle);
            _lordStats.text = lord;
            WorldPower(power);
            ShowNews();
        }

        public void WorldPower(int power)
        {
            var text = $"Potere {power}";
            if (_worldPower.text != text) _worldPower.text = text;
        }

        private void ShowNews()
        {
            for (var i = 0; i < _newsTabs.Count; i++) _newsTabs[i].EnableInClassList("btn--on", i == 1 == _chronicle);
            _news.Clear();
            foreach (var e in _chronicle ? _past : _briefing)
            {
                var box = Ui.El(e.State == JournalEntry.Mark.Open ? "ev ev--gold" : "ev", _news);
                if (e.Title != null) Ui.Text(e.Title, "brief-title", box);
                foreach (var l in e.Lines) Ui.Text(l, "ev-text", box);
            }
        }

        /// <summary>Chiusa dal giocatore la scheda di un luogo.</summary>
        public event Action PlaceClosed;

        /// <summary>Cosa si sa di un luogo, e cosa ci si può fare (i bottoni senza scritta non ci sono); null la chiude.</summary>
        public void PlaceCard(string name, string about, params (string label, bool on, bool strong, Action go)[] buttons)
        {
            _placeCard.Clear();
            Ui.SetVisible(_placeCard, name != null);
            if (name == null) return;
            Ui.Text(name, "f1-subtitle", _placeCard);
            Ui.Text(about, "f1-card-text", _placeCard);
            foreach (var (label, on, strong, go) in buttons)
            {
                if (label == null) continue;
                var b = Ui.Btn(label, go, strong ? "btn--small btn--gold" : "btn--small", _placeCard);
                b.focusable = false;
                b.SetEnabled(on);
            }
            Ui.Btn("Chiudi", () =>
            {
                PlaceCard(null, null);
                PlaceClosed?.Invoke();
            }, "btn--small", _placeCard).focusable = false;
        }

        public void WorldButtons(params (string label, bool strong, Action go)[] buttons)
        {
            _worldButtons.Clear();
            foreach (var (label, strong, go) in buttons) Ui.Btn(label, go, strong ? "f1-btn f1-strong" : "f1-btn", _worldButtons).focusable = false;
        }

        /// <summary>Quanto è grande la finestra della strada vista da vicino.</summary>
        public Vector2 NearSize => _world.style.display == DisplayStyle.None ? Vector2.zero : WorldMap.Root.contentRect.size;

        /// <summary>La strada in 3D sopra la mappa; null torna alla mappa.</summary>
        public void WorldNear(RenderTexture image)
        {
            Ui.SetVisible(_worldNear, image != null);
            if (_nearShown == image) return;
            _nearShown = image;
            _worldNear.style.backgroundImage = image != null ? new StyleBackground(Background.FromRenderTexture(image)) : new StyleBackground(StyleKeyword.None);
        }
    }
}
