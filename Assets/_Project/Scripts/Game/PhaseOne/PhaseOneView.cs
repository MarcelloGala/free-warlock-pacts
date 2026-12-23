using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// L'interfaccia della Fase 1: la scena a tutto schermo e sopra solo quello che serve in quel momento
    /// (segni sulle teste, comandi del turno, dialogo a due personaggi). Non decide niente: avvisa <see cref="PhaseOneGame"/>.
    /// </summary>
    public sealed class PhaseOneView
    {
        /// <summary>Nome, vita e probabilità sopra la testa di qualcuno.</summary>
        public sealed class HeadSign
        {
            public VisualElement Root, Fill;
            public Label Odds, Why, Name, Bubble;
        }

        public readonly VisualElement Root;
        /// <summary>L'immagine della telecamera 3D: riceve anche i clic sul pavimento.</summary>
        public readonly VisualElement Stage;
        private readonly VisualElement _signs, _order, _menu, _bottom, _bar, _dark, _talk, _whispers, _end, _slots;
        private readonly Label _voice, _darkText, _talkName, _talkText, _talkNext, _toast;
        private readonly SpriteElement _fosco;
        private readonly VisualElement _spider;
        private readonly Button _thread, _speed, _view;
        private RenderTexture _shown;
        private Action _onNext;
        private string _fullText;
        private float _typed;
        private float _toastUntil;

        public event Action ThreadClicked, SpeedClicked, ViewClicked, SaveClicked, ReloadClicked, QuitClicked;

        public PhaseOneView(VisualElement parent)
        {
            Root = Ui.El("f1", parent);
            Stage = Ui.El("f1-stage", Root);
            _signs = Ui.El("f1-signs", Root);
            _signs.pickingMode = PickingMode.Ignore;

            _order = Ui.El("f1-order", Root);
            _order.pickingMode = PickingMode.Ignore;

            _bottom = Ui.El("f1-bottom", Root);
            _bottom.pickingMode = PickingMode.Ignore;
            _voice = Ui.Text("", "f1-voice", _bottom);
            _voice.pickingMode = PickingMode.Ignore;
            _bar = Ui.El("f1-bar", _bottom);
            var row = Ui.El("row", _bottom);
            _thread = Ui.Btn("", () => ThreadClicked?.Invoke(), "f1-thread", row);
            _speed = Ui.Btn("2x", () => SpeedClicked?.Invoke(), "f1-thread", row);

            _talk = Ui.El("f1-talk", Root);
            _fosco = new SpriteElement();
            _fosco.AddToClassList("f1-left");
            _fosco.pickingMode = PickingMode.Ignore;
            _talk.Add(_fosco);
            _spider = Ui.El("f1-right", _talk);
            _spider.pickingMode = PickingMode.Ignore;
            var box = Ui.El("f1-box", _talk);
            box.pickingMode = PickingMode.Ignore;
            _talkName = Ui.Text("", "f1-name", box);
            _talkText = Ui.Text("", "f1-line", box);
            _talkNext = Ui.Text("continua", "f1-next", box);
            _whispers = Ui.El("f1-whispers", box);
            _talk.RegisterCallback<ClickEvent>(_ => Next());

            _dark = Ui.El("f1-dark", Root);
            _darkText = Ui.Text("", "f1-dark-text", _dark);
            Ui.Text("clicca per continuare", "k", _dark);
            _dark.RegisterCallback<ClickEvent>(_ => Next());

            _menu = Ui.El("f1-menu", Root);
            _view = Ui.Btn("Vista dall'alto", () => ViewClicked?.Invoke(), "btn--small", _menu);
            Ui.Btn("Salva", () => SaveClicked?.Invoke(), "btn--small", _menu);
            Ui.Btn("Carica", () => ReloadClicked?.Invoke(), "btn--small", _menu);
            Ui.Btn("Titolo", () => QuitClicked?.Invoke(), "btn--small", _menu);

            _end = Ui.El("f1-end", Root);
            _slots = Ui.El("f1-end", Root);
            _toast = Ui.Text("", "f1-toast", Root);
            _toast.pickingMode = PickingMode.Ignore;
            Reset();
            Show(false);
        }

        public void Show(bool on) => Ui.SetVisible(Root, on);

        /// <summary>Tutto nascosto tranne la scena.</summary>
        public void Reset()
        {
            _onNext = null;
            _signs.Clear();
            ShowFight(false);
            Ui.SetVisible(_talk, false);
            Ui.SetVisible(_dark, false);
            Ui.SetVisible(_end, false);
            HideSlots();
            Ui.SetVisible(_toast, false);
            Voice("");
            Bar();
        }

        /// <summary>L'immagine 3D di questo frame.</summary>
        public void SetImage(RenderTexture image)
        {
            if (_shown == image) return;
            _shown = image;
            Stage.style.backgroundImage = image != null ? new StyleBackground(Background.FromRenderTexture(image)) : new StyleBackground(StyleKeyword.None);
        }

        public void SetSpider(Texture2D texture) => _spider.style.backgroundImage = new StyleBackground(texture);

        /// <summary>Da chiamare ogni frame: battute che si scrivono, ritratti, avvisi.</summary>
        public void Tick()
        {
            if (_fullText != null)
            {
                _typed += Time.deltaTime * 55f;
                var n = Mathf.Min(_fullText.Length, (int)_typed);
                if (_talkText.text.Length != n) _talkText.text = _fullText.Substring(0, n);
                if (n == _fullText.Length)
                {
                    _fullText = null;
                    Ui.SetVisible(_whispers, _whispers.childCount > 0);
                    Ui.SetVisible(_talkNext, _whispers.childCount == 0);
                }
            }
            if (_talk.style.display == DisplayStyle.Flex) _fosco.Animate();
            if (_toastUntil > 0 && Time.unscaledTime > _toastUntil)
            {
                _toastUntil = 0;
                Ui.SetVisible(_toast, false);
            }
        }

        private void Next()
        {
            if (_fullText != null)
            {
                _typed = _fullText.Length; // il primo clic finisce la battuta
                return;
            }
            var go = _onNext;
            _onNext = null;
            go?.Invoke();
        }

        // ---------------------------------------------------------------- racconto

        public void ShowDark(string text, Action next)
        {
            _darkText.text = text;
            _onNext = next;
            Ui.SetVisible(_dark, true);
        }

        public void HideDark() => Ui.SetVisible(_dark, false);

        /// <summary>Una battuta: chi parla è illuminato, l'altro resta in ombra. Coi sussurri si va avanti solo scegliendo.</summary>
        public void Say(string who, string text, string foscoSprite, Action next, IReadOnlyList<Whisper> whispers = null, Action<Whisper> chosen = null)
        {
            Ui.SetVisible(_talk, true);
            var fosco = who == Dialogues.Fosco;
            var shade = new Color(0.32f, 0.3f, 0.4f);
            _fosco.Set(foscoSprite, "idle", false, fosco ? Color.white : shade, Color.gray);
            _spider.style.unityBackgroundImageTintColor = fosco ? new Color(0.45f, 0.42f, 0.55f) : Color.white;
            _talkName.text = who;
            _talkName.EnableInClassList("f1-name--right", !fosco);
            _talkText.text = "";
            _fullText = text;
            _typed = 0;
            _onNext = next;
            _whispers.Clear();
            Ui.SetVisible(_whispers, false);
            Ui.SetVisible(_talkNext, false);
            if (whispers == null) return;
            _onNext = null;
            foreach (var w in whispers)
            {
                var pick = w;
                Ui.Btn(w.Text, () => chosen(pick), "f1-whisper", _whispers);
            }
        }

        public void HideTalk()
        {
            _fullText = null;
            _onNext = null;
            Ui.SetVisible(_talk, false);
        }

        public void ShowEnd(string title, string text, params (string label, Action go)[] buttons)
        {
            _end.Clear();
            var box = Ui.El("modal", _end);
            Ui.Text(title, "modal-title", box);
            Ui.Text(text, "wrap f1-end-text", box);
            var row = Ui.El("row", box);
            foreach (var (label, go) in buttons) Ui.Btn(label, go, null, row);
            Ui.SetVisible(_end, true);
        }

        public void ShowSlots(string title, IReadOnlyList<(string label, string info, bool enabled, Action go)> slots)
        {
            _slots.Clear();
            var box = Ui.El("modal", _slots);
            Ui.Text(title, "modal-title", box);
            foreach (var (label, info, enabled, go) in slots)
            {
                var b = Ui.Btn("", go, "f1-act", box);
                Ui.Text(label, "f1-act-name", b).pickingMode = PickingMode.Ignore;
                Ui.Text(info, "f1-act-info", b).pickingMode = PickingMode.Ignore;
                b.SetEnabled(enabled);
            }
            Ui.Btn("Annulla", HideSlots, null, box);
            Ui.SetVisible(_slots, true);
        }

        public void HideSlots() => Ui.SetVisible(_slots, false);

        public void Toast(string text)
        {
            _toast.text = text;
            _toastUntil = Time.unscaledTime + 2.5f;
            Ui.SetVisible(_toast, true);
        }

        // ---------------------------------------------------------------- scontro

        public void ShowFight(bool on)
        {
            Ui.SetVisible(_order, on);
            Ui.SetVisible(_thread, on);
            Ui.SetVisible(_speed, on);
            if (!on) _order.Clear();
        }

        public void Voice(string text)
        {
            _voice.text = text ?? "";
            Ui.SetVisible(_voice, !string.IsNullOrEmpty(text));
        }

        public void SetThread(bool taut)
        {
            _thread.text = taut ? "Filo teso: giochi tu Fosco" : "Filo molle: Fosco fa da solo";
            _thread.EnableInClassList("btn--on", taut);
        }

        public void SetSpeed(bool fast) => _speed.EnableInClassList("btn--on", fast);
        public void SetView(bool above) => _view.EnableInClassList("btn--on", above);

        /// <summary>I comandi del turno; vuoto = barra nascosta.</summary>
        public void Bar(params (string label, string info, bool enabled, bool on, Action go)[] items)
        {
            _bar.Clear();
            Ui.SetVisible(_bar, items.Length > 0);
            foreach (var (label, info, enabled, on, go) in items)
            {
                var b = Ui.Btn("", go, "f1-act" + (on ? " btn--on" : ""), _bar);
                Ui.Text(label, "f1-act-name", b).pickingMode = PickingMode.Ignore;
                Ui.Text(info, "f1-act-info", b).pickingMode = PickingMode.Ignore;
                b.SetEnabled(enabled);
            }
        }

        public void Order(IEnumerable<(string sprite, bool mine, bool now)> turns)
        {
            _order.Clear();
            foreach (var (sprite, mine, now) in turns)
            {
                var chip = Ui.El("f1-turn" + (mine ? "" : " f1-turn--foe") + (now ? " f1-turn--now" : ""), _order);
                var face = new SpriteElement();
                face.AddToClassList("f1-turn-face");
                face.Set(sprite, "idle", false, Color.white, Color.gray);
                chip.Add(face);
            }
        }

        public HeadSign AddSign(string name, bool mine)
        {
            var s = new HeadSign { Root = Ui.El("f1-sign", _signs) };
            s.Bubble = Ui.Text("", "f1-bubble", s.Root);
            s.Odds = Ui.Text("", "f1-odds", s.Root);
            s.Why = Ui.Text("", "f1-why", s.Root);
            s.Name = Ui.Text(name, "f1-who", s.Root);
            var bar = Ui.Bar(1, mine ? Ui.Hp : Ui.Blood, "f1-life", s.Root);
            s.Fill = bar[0];
            foreach (var e in s.Root.Query<VisualElement>().ToList()) e.pickingMode = PickingMode.Ignore;
            Ui.SetVisible(s.Bubble, false);
            SetOdds(s, null, null);
            return s;
        }

        public static void SetOdds(HeadSign s, string odds, string why)
        {
            s.Odds.text = odds ?? "";
            s.Why.text = why ?? "";
            Ui.SetVisible(s.Odds, !string.IsNullOrEmpty(odds));
            Ui.SetVisible(s.Why, !string.IsNullOrEmpty(why));
        }

        /// <summary>Mette un elemento con il centro in basso nel punto dato (0..1 da sinistra e dall'alto).</summary>
        public void Pin(VisualElement e, Vector2 at)
        {
            var size = Root.contentRect.size;
            if (float.IsNaN(size.x) || size.x <= 0) return;
            e.style.left = Mathf.Clamp(at.x * size.x, 60, size.x - 60);
            e.style.top = at.y * size.y;
        }

        /// <summary>Un numero o una parola che sale e svanisce. Chi chiama lo sposta e lo toglie.</summary>
        public Label Number(string text, Color color)
        {
            var l = Ui.Text(text, "f1-number", _signs);
            l.pickingMode = PickingMode.Ignore;
            l.style.color = color;
            return l;
        }
    }
}
