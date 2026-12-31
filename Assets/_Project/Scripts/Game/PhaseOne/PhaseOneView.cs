using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// L'interfaccia della Fase 1: la scena a tutto schermo e sopra solo quello che serve in quel momento. Non decide niente: avvisa
    /// <see cref="PhaseOneGame"/>. Qui stanno racconto, dialoghi, sipario e menu; scontro e paese hanno il loro file.
    /// </summary>
    public sealed partial class PhaseOneView
    {
        public readonly VisualElement Root;
        /// <summary>L'immagine della telecamera 3D: riceve anche i clic sul pavimento.</summary>
        public readonly VisualElement Stage;
        private readonly VisualElement _talk, _choices, _curtain, _dark, _end, _powers, _menu, _slots, _start;
        private readonly Label _hint, _darkText, _talkName, _talkText, _toast, _power, _startHint, _startLine;
        private readonly PixelCrop _left, _right;
        private readonly Button _next, _skip, _leave, _toMap, _quality, _skipTutorial, _startButton, _narrator;
        private readonly HashSet<KeyCode> _held = new HashSet<KeyCode>();
        private RenderTexture _shown;
        private Action _onNext, _onSkip, _onStart, _onLeave;
        /// <summary>Le linee che si accorciano: nello scontro, nel dialogo e quando lo si guarda da lontano. Se ne vede una alla volta.</summary>
        private VisualElement _menuCorner;
        private readonly List<VisualElement> _times = new List<VisualElement>();
        private Action<int> _onPick;
        private float _toastUntil, _powerGlow, _darkSince;
        private int _powerShown = -1;

        public event Action SaveClicked, ReloadClicked, TitleClicked, QuitClicked, QualityClicked, SkipTutorialClicked, NarratorClicked;
        /// <summary>Si torna alla mappa, e loro vanno avanti da soli.</summary>
        public event Action AwayAsked;
        /// <summary>Il menu si apre o si chiude.</summary>
        public event Action<bool> MenuToggled;
        /// <summary>Premuto E fuori dai dialoghi.</summary>
        public event Action UsePressed;

        public PhaseOneView(VisualElement parent)
        {
            Root = Ui.El("f1", parent);
            Root.focusable = true;
            Stage = Ui.El("f1-fill", Root);
            BuildFight();
            BuildTown();
            BuildWorld();
            BuildPeek();

            _hint = Ignored(Ui.Text("", "f1-voice f1-hint", Root));

            _talk = Ui.El("f1-fill f1-talk", Root);
            var figures = Ignored(Ui.El("f1-figures", _talk));
            _left = new PixelCrop("f1-figure", figures);
            _right = new PixelCrop("f1-figure", figures);
            var box = Ui.El("f1-box", _talk);
            Ignored(Ui.El("f1-box-rim", box));
            _talkName = Ui.Text("", "f1-name", box);
            _talkText = Ui.Text("", "f1-line", box);
            _times.Add(AddTime(box));
            _choices = Ui.El("f1-choices", box);
            _next = Ui.Btn("", null, "f1-next", box);
            _next.generateVisualContent += DrawArrow;
            Ignored(_next);
            _talk.RegisterCallback<ClickEvent>(_ => Next());

            _curtain = Ignored(Ui.El("f1-fill f1-black", Root));

            _dark = Ui.El("f1-fill f1-black f1-center", Root);
            _darkText = Ui.Text("", "f1-dark-text", _dark);
            Ui.Text("Tocca per andare avanti", "f1-dark-next", _dark);
            _dark.RegisterCallback<ClickEvent>(_ => Next());

            _end = Ui.El("f1-fill f1-veil f1-center", Root);
            _powers = Ui.El("f1-fill f1-center", Root);
            _start = Ignored(Ui.El("f1-start", Root));
            _startLine = Ignored(Ui.Text("", "f1-voice f1-overheard", _start));
            _startHint = Ignored(Ui.Text("", "f1-voice f1-gold", _start));
            _times.Add(AddTime(_start));
            _startButton = Ui.Btn("", Begin, "f1-btn f1-strong f1-join", _start);
            _power = Ignored(Ui.Text("", "f1-power", Root));

            var corner = _menuCorner = Ui.El("f1-corner", Root);
            corner.pickingMode = PickingMode.Ignore;
            BuildFightCorner(corner);
            BuildTownCorner(corner);
            BuildPeekCorner(corner);
            BuildNightCorner(corner);
            _leave = Ui.Btn("Torna a guardare", () => _onLeave?.Invoke(), "f1-btn", corner);
            _skip = Ui.Btn("Salta", () => _onSkip?.Invoke(), "f1-btn", corner);
            _toMap = Ui.Btn("Mappa", () => AwayAsked?.Invoke(), "f1-btn", corner);
            _sceneSpeed = Ui.Btn("1x", () => RoadSpeedClicked?.Invoke(), "f1-btn", corner);
            _bagButton = Ui.Btn("Inventario", AskBag, "f1-btn", corner);
            _diary = Ui.Btn("Diario", () => BookAsked?.Invoke("compagnia"), "f1-btn", corner);
            Ui.Btn("Menu", () => ShowMenu(true), "f1-btn", corner);

            BuildWatch();
            BuildBook();
            BuildShop();
            BuildBag();
            BuildLetters();
            BuildNaming();
            BuildNight();
            _menu = Ui.El("f1-fill f1-veil f1-center", Root);
            var panel = Ui.El("f1-panel", _menu);
            Ui.Text("Menu", "f1-title", panel);
            Ui.Btn("Torna al gioco", () => ShowMenu(false), "f1-btn f1-strong", panel);
            Ui.Btn("Salva", () => SaveClicked?.Invoke(), "f1-btn", panel);
            Ui.Btn("Carica", () => ReloadClicked?.Invoke(), "f1-btn", panel);
            _skipTutorial = Ui.Btn("", () =>
            {
                // Non si torna indietro: serve un secondo clic.
                if (_skipTutorial.text == SkipTutorial) _skipTutorial.text = "Sicuro? Vai al primo viaggio";
                else SkipTutorialClicked?.Invoke();
            }, "f1-btn", panel);
            _quality = Ui.Btn("", () => QualityClicked?.Invoke(), "f1-btn", panel);
            _narrator = Ui.Btn("", () => NarratorClicked?.Invoke(), "f1-btn", panel);
            _dreams = Ui.Btn("", () => DreamsClicked?.Invoke(), "f1-btn", panel);
            Ui.Btn("Torna al titolo", () => TitleClicked?.Invoke(), "f1-btn", panel);
            Ui.Btn("Salva ed esci", () => QuitClicked?.Invoke(), "f1-btn", panel);

            _slots = Ui.El("f1-fill f1-veil f1-center", Root);
            _toast = Ignored(Ui.Text("", "f1-toast", Root));

            // Le frecce e lo spazio sono del gioco: nessun bottone deve prendersi i tasti.
            Root.Query<Button>().ForEach(b => b.focusable = false);
            Root.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Root.RegisterCallback<KeyUpEvent>(e => _held.Remove(e.keyCode), TrickleDown.TrickleDown);
            Root.RegisterCallback<BlurEvent>(_ => _held.Clear());
            Reset();
            Show(false);
        }

        private static T Ignored<T>(T e) where T : VisualElement
        {
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        public void Show(bool on)
        {
            Ui.SetVisible(Root, on);
            _held.Clear();
            if (on) Root.schedule.Execute(() => Root.Focus());
        }

        /// <summary>Tutto nascosto tranne la scena, con il sipario chiuso.</summary>
        public void Reset()
        {
            ResetFight();
            ResetTown();
            ShowWorld(false);
            HideTalk();
            HideStart();
            HideDark();
            Hint(null);
            HideBook();
            HideNight();
            Shop(null);
            ResetBag();
            ShowMenu(false);
            HideSlots();
            Ui.SetVisible(_end, false);
            HidePowers();
            Ui.SetVisible(_toast, false);
            Watching(null);
            Curtain = 1;
            _powerShown = -1;
            Power(0, false);
        }

        /// <summary>L'immagine 3D di questo frame.</summary>
        public void SetImage(RenderTexture image)
        {
            if (_shown == image) return;
            _shown = image;
            Stage.style.backgroundImage = image != null ? new StyleBackground(Background.FromRenderTexture(image)) : new StyleBackground(StyleKeyword.None);
        }

        /// <summary>Da chiamare ogni frame.</summary>
        public void Tick()
        {
            NightTick();
            _right.Tick();
            if (_dark.style.display == DisplayStyle.Flex) _darkText.style.opacity = Mathf.Clamp01(Time.unscaledTime - _darkSince);
            if (_toastUntil > 0 && Time.unscaledTime > _toastUntil)
            {
                _toastUntil = 0;
                Ui.SetVisible(_toast, false);
            }
            if (_powerGlow > 0)
            {
                _powerGlow = Mathf.Max(0, _powerGlow - Time.deltaTime / 1.4f);
                _power.style.backgroundColor = Color.Lerp(new Color32(43, 26, 77, 242), new Color32(106, 63, 192, 255), Mathf.Sin(_powerGlow * Mathf.PI));
            }
        }

        // ---------------------------------------------------------------- tasti

        /// <summary>Le frecce (o WASD) premute adesso: x a destra, y verso chi guarda.</summary>
        public Vector2 Arrows
        {
            get
            {
                float Axis(KeyCode a, KeyCode b, KeyCode c, KeyCode d) => (_held.Contains(a) || _held.Contains(b) ? 1 : 0) - (_held.Contains(c) || _held.Contains(d) ? 1 : 0);
                return new Vector2(Axis(KeyCode.RightArrow, KeyCode.D, KeyCode.LeftArrow, KeyCode.A), Axis(KeyCode.DownArrow, KeyCode.S, KeyCode.UpArrow, KeyCode.W));
            }
        }

        private static bool On(VisualElement e) => e.style.display == DisplayStyle.Flex;

        private void OnKey(KeyDownEvent e)
        {
            if (Naming)
            {
                if (e.keyCode == KeyCode.Escape) HideNaming();
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) GiveName();
                return;
            }
            if (Dreaming)
            {
                if (e.keyCode == KeyCode.Escape) LeaveDream();
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) SayIt();
                return;
            }
            // Tenendo premuto Unity ripete il tasto: conta solo la prima volta.
            if (e.keyCode == KeyCode.None || !_held.Add(e.keyCode)) return;
            if (e.keyCode == KeyCode.Escape)
            {
                if (On(_slots)) HideSlots();
                else if (On(_bag)) HideBag();
                else if (On(_book)) HideBook();
                else if (On(_letters)) HideLetters();
                else if (On(_sleepers)) HideSleepers();
                else ShowMenu(!On(_menu));
                return;
            }
            if (e.keyCode == KeyCode.I && !On(_menu) && !On(_book) && !On(_slots) && !On(_end) && On(_bagButton))
            {
                if (On(_bag)) HideBag();
                else AskBag();
                return;
            }
            if (On(_menu) || On(_book) || On(_bag) || On(_slots) || On(_end) || On(_letters) || On(_sleepers)) return;
            if (On(_spoils))
            {
                if (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.E) _closeSpoils?.Invoke();
                return;
            }
            if (_onPick != null)
            {
                var n = e.keyCode >= KeyCode.Alpha1 && e.keyCode <= KeyCode.Alpha9 ? e.keyCode - KeyCode.Alpha1 : e.keyCode - KeyCode.Keypad1;
                if (n >= 0 && n < _choices.childCount && _choices[n].enabledSelf) Pick(n);
                return;
            }
            if (_onNext != null)
            {
                if (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.E || e.keyCode == KeyCode.RightArrow) Next();
            }
            else if (_onStart != null)
            {
                if (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.E) Begin();
            }
            else if (e.keyCode == KeyCode.E) UsePressed?.Invoke();
        }

        private void Next()
        {
            var go = _onNext;
            _onNext = null;
            go?.Invoke();
        }

        private void Begin()
        {
            var go = _onStart;
            _onStart = null;
            go?.Invoke();
        }

        private void Pick(int index)
        {
            var go = _onPick;
            _onPick = null;
            go?.Invoke(index);
        }

        // ---------------------------------------------------------------- racconto

        private float _closed;

        /// <summary>Quanto è chiuso il sipario nero: 0 si vede la scena, 1 buio.</summary>
        public float Curtain
        {
            get => _closed;
            set
            {
                _closed = Mathf.Clamp01(value);
                _curtain.style.opacity = _closed;
                Ui.SetVisible(_curtain, _closed > 0);
            }
        }

        public void ShowDark(string text, Action next)
        {
            _darkText.text = text;
            _darkText.style.opacity = 0;
            _darkSince = Time.unscaledTime;
            _onNext = next;
            Ui.SetVisible(_dark, true);
        }

        public void HideDark() => Ui.SetVisible(_dark, false);

        /// <summary>Un consiglio in basso; null lo toglie.</summary>
        public void Hint(string text) => SetText(_hint, text);

        private static void SetText(Label l, string text)
        {
            if (l.text != (text ?? "")) l.text = text ?? "";
            Ui.SetVisible(l, !string.IsNullOrEmpty(text));
        }

        /// <summary>Il Potere in alto; quando sale si illumina.</summary>
        public void Power(int amount, bool visible)
        {
            if (_powerShown >= 0 && amount > _powerShown) _powerGlow = 1;
            if (amount != _powerShown) _power.text = $"Potere <color=#ffd890><b>{amount}</b></color>";
            _powerShown = amount;
            Ui.SetVisible(_power, visible && !_onWorld);
        }

        // ---------------------------------------------------------------- dialogo

        /// <summary>
        /// Una battuta: chi parla è illuminato, l'altro resta in ombra; il racconto (senza nome) li spegne tutti e due.
        /// Se la battuta ha delle scelte si va avanti scegliendo, o quando finisce il tempo.
        /// </summary>
        /// <param name="left">Chi sta a sinistra, o null.</param>
        /// <param name="right">Chi sta a destra, o null.</param>
        /// <param name="dream">Se la scena è un sogno.</param>
        /// <param name="offered">Le scelte da mostrare, tra quelle della battuta.</param>
        public void Say(Line line, string left, string right, bool dream, int power, int[] offered, Action next, Action skip, Action<int> pick)
        {
            Talking(true);
            void Figure(PixelCrop e, string who, bool flip)
            {
                if (who == null) e.Unhang();
                e.style.visibility = who == null ? Visibility.Hidden : Visibility.Visible;
                // Il ragno deve incombere: più grande di chiunque.
                e.EnableInClassList("f1-figure--huge", who == Cast.Tessitrice && dream);
                if (who != null) Portraits.Bust(e, who, flip, line.Who == who, dream);
            }
            Figure(_left, left, false);
            Figure(_right, right, true);
            SetText(_talkName, Cast.Name(line.Who));
            _talkName.EnableInClassList("f1-name--right", line.Who != left);
            _talkText.text = line.Text;
            _talkText.EnableInClassList("f1-line--tale", line.Who.Length == 0);
            _choices.Clear();
            var choosing = offered.Length > 0;
            for (var i = 0; i < offered.Length; i++)
            {
                var c = line.Choices[offered[i]];
                var n = i;
                var b = Ui.Btn("", () => Pick(n), "f1-btn f1-choice", _choices);
                b.focusable = false;
                Ignored(Ui.Text(c.Text, "f1-choice-text", b));
                if (!string.IsNullOrEmpty(c.Kind)) Ignored(Ui.Text(c.Cost > 0 ? $"{c.Kind} · {c.Cost} Potere" : c.Kind, "f1-small" + (c.Cost > 0 ? " f1-gold" : ""), b));
                b.SetEnabled(c.Cost <= power);
            }
            _onPick = choosing ? i => pick(offered[i]) : (Action<int>)null;
            _onNext = choosing ? null : next;
            _onSkip = skip;
            Ui.SetVisible(_choices, choosing);
            Ui.SetVisible(_next, !choosing);
            Ui.SetVisible(_skip, !choosing);
        }

        /// <summary>Si può smettere di partecipare e tornare a guardare; null toglie il bottone.</summary>
        public void CanLeave(Action leave)
        {
            _onLeave = leave;
            Ui.SetVisible(_leave, leave != null);
        }

        public void CanMap(bool can) => Ui.SetVisible(_toMap, can);

        public void CanSkip(Action skip)
        {
            _onSkip = skip;
            Ui.SetVisible(_skip, skip != null);
        }

        /// <summary>Il giocatore si guarda intorno: il bottone (o spazio, invio, E) lo fa partecipare, o fa quello che dice.</summary>
        /// <param name="hint">Un avviso sopra il bottone, o null.</param>
        /// <param name="line">Quello che dice chi non si vede, o null.</param>
        public void ShowStart(string label, Action start, string hint, string line)
        {
            _onStart = start;
            _startButton.text = label;
            SetText(_startHint, hint);
            SetText(_startLine, line);
            Ui.SetVisible(_start, true);
        }

        public void HideStart()
        {
            _onStart = null;
            Ui.SetVisible(_start, false);
        }

        private static VisualElement AddTime(VisualElement parent)
        {
            var bar = Ignored(Ui.El("f1-time", parent));
            Ignored(Ui.El("f1-time-fill", bar));
            Ui.SetVisible(bar, false);
            return bar;
        }

        /// <summary>Quanto tempo resta per scegliere, da 1 a 0: la linea si accorcia, e alla fine diventa rossa. Negativo = non c'è fretta.</summary>
        public void TimeLeft(float left)
        {
            foreach (var bar in _times)
            {
                Ui.SetVisible(bar, left >= 0);
                if (left < 0) continue;
                bar[0].style.width = Length.Percent(Mathf.Clamp01(left) * 100);
                bar.EnableInClassList("f1-time--last", left < 0.25f);
            }
        }

        public void HideTalk()
        {
            _onNext = _onSkip = null;
            _onPick = null;
            _right.Unhang();
            Ui.SetVisible(_skip, false);
            CanLeave(null);
            TimeLeft(-1);
            Talking(false);
        }

        /// <summary>Mentre si parla il resto dell'interfaccia sparisce.</summary>
        private void Talking(bool on)
        {
            Ui.SetVisible(_talk, on);
            foreach (var e in new[] { _signs, _fight, _labels, _town, _fightCorner, _townCorner }) e.style.visibility = on ? Visibility.Hidden : Visibility.Visible;
        }

        private void DrawArrow(MeshGenerationContext c)
        {
            var at = _next.contentRect.center;
            SpriteElement.Shape(c, new Color32(255, 216, 144, 255), at + new Vector2(-10, -6), at + new Vector2(10, -6), at + new Vector2(0, 7));
        }

        // ---------------------------------------------------------------- menu, slot, fine

        public void ShowMenu(bool on)
        {
            Ui.SetVisible(_menu, on);
            TellPause();
        }

        private const string SkipTutorial = "Salta il tutorial";

        public void CanSkipTutorial(bool can)
        {
            _skipTutorial.text = SkipTutorial;
            Ui.SetVisible(_skipTutorial, can);
        }

        public void Quality(string name) => _quality.text = "Qualità delle scene: " + name;

        /// <summary>I sogni degli abitanti si accendono e si spengono: sono in prova.</summary>
        public void Dreams(bool on) => _dreams.text = "Sogni degli abitanti (in prova): " + (on ? "accesi" : "spenti");

        /// <summary>Lo stato del narratore, sulla mappa e nel menu di pausa.</summary>
        public void Narrator(string label)
        {
            foreach (var b in new[] { _narrator, _worldNarrator })
                if (b.text != label) b.text = label;
        }

        public void ShowSlots(string title, IReadOnlyList<(string label, string info, bool enabled, Action go)> slots)
        {
            _slots.Clear();
            var box = Ui.El("f1-panel", _slots);
            Ui.Text(title, "f1-title", box);
            foreach (var (label, info, enabled, go) in slots) TwoLines(box, label, info, go, "f1-slot").SetEnabled(enabled);
            Ui.Btn("Annulla", HideSlots, "f1-btn", box).focusable = false;
            Ui.SetVisible(_slots, true);
        }

        public void HideSlots() => Ui.SetVisible(_slots, false);

        /// <summary>Un bottone con una riga piccola sotto.</summary>
        private static Button TwoLines(VisualElement parent, string label, string info, Action go, string classes)
        {
            var b = Ui.Btn("", go, "f1-btn " + classes, parent);
            b.focusable = false;
            Ignored(Ui.Text(label, "f1-btn-name", b));
            Ignored(Ui.Text(info, "f1-small", b));
            return b;
        }

        public void ShowEnd(string outcome, IEnumerable<(string what, string value)> facts, IReadOnlyList<string> done, IReadOnlyList<string> missed, params (string label, Action go)[] buttons)
        {
            _end.Clear();
            var box = Ui.El("f1-panel f1-panel--wide", _end);
            Ui.Text("Gormash è tua", "f1-title f1-title--big", box);
            Ui.Text(outcome, "f1-outcome", box);
            var scroll = new ScrollView();
            box.Add(scroll);
            var columns = Ui.El("f1-columns", scroll);
            var left = Ui.El("f1-column", columns);
            foreach (var (what, value) in facts)
            {
                var row = Ui.El("f1-fact", left);
                Ui.Text(what, "f1-dim", row);
                Ui.Text(value, "f1-fact-value", row);
            }
            var right = Ui.El("f1-column", columns);
            void List(string title, IReadOnlyList<string> items)
            {
                if (items.Count == 0) return;
                Ui.Text(title, "f1-subtitle", right);
                foreach (var i in items) Ui.Text("• " + i, "f1-item", right);
            }
            List("Cosa hai fatto", done);
            List("Cosa ti sei perso a Gormash", missed);
            var last = Ui.El("f1-row", box);
            foreach (var (label, go) in buttons) Ui.Btn(label, go, "f1-btn", last).focusable = false;
            Ui.SetVisible(_end, true);
        }

        public void HideEnd() => Ui.SetVisible(_end, false);

        /// <summary>Un potere che si può scegliere.</summary>
        public sealed class PowerCard
        {
            public string Name, Cost, Text;
            public bool On;
            public Action Go;
        }

        /// <summary>I poteri da insegnare, in due o tre colonne; quando la scelta è completa si conferma.</summary>
        public void ShowPowers(string title, string always, string confirm, bool ready, Action go, params (string name, IEnumerable<PowerCard> cards)[] columnsOf)
        {
            _powers.Clear();
            var three = columnsOf.Length > 2;
            var box = Ui.El("f1-panel f1-panel--wide" + (three ? " f1-panel--three" : ""), _powers);
            Ui.Text(title, "f1-title", box);
            Ui.Text(always, "f1-always", box);
            var scroll = new ScrollView();
            box.Add(scroll);
            var columns = Ui.El("f1-columns", scroll);
            foreach (var (name, cards) in columnsOf)
            {
                var column = Ui.El("f1-column", columns);
                Ui.Text(name, "f1-subtitle", column);
                foreach (var c in cards)
                {
                    var b = Ui.Btn("", c.Go, "f1-btn f1-card" + (c.On ? " f1-btn--on" : ""), column);
                    b.focusable = false;
                    var top = Ignored(Ui.El("f1-card-top", b));
                    Ignored(Ui.Text(c.Name, "f1-btn-name", top));
                    Ignored(Ui.Text(c.Cost, "f1-small f1-gold", top));
                    Ignored(Ui.Text(c.Text, "f1-card-text", b));
                }
            }
            var last = Ui.Btn(confirm, go, "f1-btn f1-strong", box);
            last.focusable = false;
            last.SetEnabled(ready);
            Ui.SetVisible(_powers, true);
        }

        /// <summary>Quando usare ogni magia in automatico: ogni bottone passa alla scelta dopo.</summary>
        public void ShowHabits(IEnumerable<(string name, string habit, Action next)> rows, Action close)
        {
            _powers.Clear();
            var box = Ui.El("f1-panel", _powers);
            Ui.Text("Magie in automatico", "f1-title", box);
            Ui.Text("Quando il filo è molle, Fosco le usa così. I trucchetti sono gratis e li usa sempre.", "f1-always", box);
            foreach (var (name, habit, next) in rows) TwoLines(box, name, habit, next, "").focusable = false;
            Ui.Btn("Fatto", close, "f1-btn f1-strong", box).focusable = false;
            Ui.SetVisible(_powers, true);
        }

        public void HidePowers() => Ui.SetVisible(_powers, false);

        public void Toast(string text, float seconds = 2.5f)
        {
            _toast.text = text;
            _toastUntil = Time.unscaledTime + seconds;
            Ui.SetVisible(_toast, true);
        }

        /// <summary>Mette un elemento nel punto dato (0..1 da sinistra e dall'alto) senza farlo uscire di lato.</summary>
        public void Pin(VisualElement e, Vector2 at)
        {
            var size = Root.contentRect.size;
            if (float.IsNaN(size.x) || size.x <= 0) return;
            var half = float.IsNaN(e.layout.width) ? 60 : e.layout.width / 2 + 6;
            e.style.left = Mathf.Clamp(at.x * size.x, half, Mathf.Max(half, size.x - half));
            e.style.top = at.y * size.y;
        }
    }
}
