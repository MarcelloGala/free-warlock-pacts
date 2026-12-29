using System;
using System.Collections.Generic;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Lo scontro a schermo: segni sulle teste, ordine dei turni, comandi.</summary>
    public sealed partial class PhaseOneView
    {
        /// <summary>Nome, vita e probabilità sopra la testa di qualcuno.</summary>
        public sealed class HeadSign
        {
            public VisualElement Root, Fill, Bar;
            public Label Odds, Why, Name, Bubble, States;

            /// <summary>Il fumetto si può toccare, per entrare nella conversazione.</summary>
            public bool Touchable
            {
                set => Bubble.pickingMode = value ? PickingMode.Position : PickingMode.Ignore;
            }

            /// <summary>Nome e vita si vedono solo negli scontri; i fumetti sempre.</summary>
            public void ShowLife(bool on)
            {
                Ui.SetVisible(Name, on);
                if (!on) SetText(States, null);
                Ui.SetVisible(Bar, on);
            }
        }

        private VisualElement _signs, _fight, _order, _bar, _fightCorner;
        private Label _voice, _barInfo, _advice, _threadName, _threadInfo, _dropNote;
        private Button _thread, _view, _habits;

        public event Action ThreadClicked, ViewClicked, HabitsClicked;
        public event Action<HeadSign> BubbleClicked;

        private void BuildFight()
        {
            _signs = Ignored(Ui.El("f1-fill f1-clip", Root));
            _fight = Ignored(Ui.El("f1-fill", Root));
            _dropNote = Ignored(Ui.Text("", "f1-drop", _fight));
            _order = Ignored(Ui.El("f1-order", _fight));
            var bottom = Ignored(Ui.El("f1-bottom", _fight));
            _advice = Ignored(Ui.Text("", "f1-advice", bottom));
            _voice = Ignored(Ui.Text("", "f1-voice", bottom));
            _thread = TwoLines(bottom, "", "", () => ThreadClicked?.Invoke(), "f1-thread");
            _threadName = (Label)_thread[0];
            _threadInfo = (Label)_thread[1];
            _barInfo = Ignored(Ui.Text("", "f1-bar-info", bottom));
            _bar = Ui.El("f1-bar", bottom);
            _times.Add(AddTime(bottom));
        }

        private void BuildFightCorner(VisualElement corner)
        {
            _fightCorner = Ignored(Ui.El("f1-row", corner));
            _habits = Ui.Btn("Automatico", () => HabitsClicked?.Invoke(), "f1-btn", _fightCorner);
            _view = Ui.Btn("Dall'alto", () => ViewClicked?.Invoke(), "f1-btn", _fightCorner);
        }

        private void ResetFight()
        {
            _signs.Clear();
            ShowFight(false);
            Voice(null);
            DropNote(null);
            Advice(null);
            Bar();
        }

        /// <param name="habits">Fosco conosce delle magie: si può dire quando usarle da solo.</param>
        public void ShowFight(bool on, bool habits = false, bool thread = true)
        {
            Ui.SetVisible(_thread, thread);
            Ui.SetVisible(_habits, habits);
            Ui.SetVisible(_fight, on);
            Ui.SetVisible(_fightCorner, on);
            if (!on) _order.Clear();
        }

        /// <summary>Cosa è appena successo, o cosa si può fare.</summary>
        public void Voice(string text) => SetText(_voice, text);

        /// <summary>Il consiglio dei primi turni.</summary>
        public void Advice(string text) => SetText(_advice, text);
        public bool Advising => _advice.text.Length > 0;

        private string _leader = "Fosco";
        /// <summary>Come si chiama chi ha il filo in questo scontro.</summary>
        public void Leader(string name) => _leader = name;

        public void SetThread(bool taut)
        {
            _threadName.text = taut ? "Filo teso: controlli " + _leader : $"Filo molle: {_leader} fa da solo";
            _threadInfo.text = taut ? "tocca per lasciarlo andare" : "tocca per riprenderlo";
            _thread.EnableInClassList("f1-btn--on", taut);
        }

        public void SetView(bool above) => _view.EnableInClassList("f1-btn--on", above);

        /// <summary>Un comando del turno: l'icona, e quello che si legge quando ci si passa sopra.</summary>
        public sealed class Command
        {
            public string Label, Info, Icon, Badge;
            /// <summary>Per il riquadro: quanto costa, cosa fa per intero, e perché adesso non si può.</summary>
            public string Cost, Why;
            public IReadOnlyList<string> Lines = Array.Empty<string>();
            public bool Enabled = true, On, Bonus, Spell;
            /// <summary>Se va detto col colore che spende l'azione o l'azione bonus.</summary>
            public bool Kind = true;
            public Action Go;
        }

        private const float MostAct = 100;

        /// <summary>I comandi del turno, una fila di icone; vuoto = barra nascosta.</summary>
        public void Bar(params Command[] items)
        {
            _bar.Clear();
            Ui.SetVisible(_bar, items.Length > 0);
            Ui.SetVisible(_barInfo, items.Length > 0);
            if (items.Length == 0) return;
            var side = PixelIcon.Snap(Root, CellPixels, MostAct);
            var now = Array.Find(items, i => i.On);
            _barInfo.text = now == null ? "Passa col mouse su un’icona per leggere cosa fa" : $"<color=#ffd890><b>{now.Label}</b></color>   {now.Info}";
            foreach (var c in items)
            {
                // Il riquadro lo apre il posto e non il pulsante: i pulsanti spenti non sentono il mouse, e anche quelli si devono poter leggere.
                var place = Ui.El("f1-act-place", _bar);
                var b = Ui.Btn("", c.Go, "f1-btn f1-act" + (c.Enabled ? "" : " f1-act--off"), place);
                b.focusable = false;
                b.style.width = side + 32;
                AddCell(new Cell { Icon = c.Icon, Frame = c.Spell ? "casella-magia" : "casella", On = c.On, Badge = c.Badge }, side, b).pickingMode = PickingMode.Ignore;
                if (c.Kind) Ignored(Ui.El("f1-act-kind" + (c.Bonus ? " f1-act-kind--bonus" : ""), b));
                Ignored(Ui.Text(c.Label, "f1-act-name", b));
                b.SetEnabled(c.Enabled);
                VisualElement tip = null;
                place.RegisterCallback<PointerEnterEvent>(_ => tip = tip ?? Tip(c, place));
                place.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    tip?.RemoveFromHierarchy();
                    tip = null;
                });
            }
        }

        /// <summary>Il riquadro sopra l'icona, con la spiegazione intera e, se adesso non si può usare, il perché.</summary>
        private static VisualElement Tip(Command c, VisualElement place)
        {
            var tip = new PixelFrame("scheda", 2, "f1-tip", place);
            Ui.Text(c.Label, "f1-tip-name", tip);
            if (c.Cost != null) Ui.Text(c.Cost, "f1-small", tip);
            foreach (var line in c.Lines) Ui.Text(line, "f1-item f1-bag-line", tip);
            if (c.Why != null) Ui.Text("Adesso no: " + c.Why + ".", "f1-item f1-bag-line f1-bag-bad", tip);
            tip.pickingMode = PickingMode.Ignore;
            tip.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            return tip;
        }

        public void Order(IEnumerable<(string who, bool mine, bool now)> turns)
        {
            _order.Clear();
            foreach (var (who, mine, now) in turns)
            {
                var chip = Ignored(Ui.El("f1-turn" + (mine ? "" : " f1-turn--foe") + (now ? " f1-turn--now" : ""), _order));
                Portraits.Face(new PixelCrop("f1-turn-face", chip), who);
            }
            // In tanti si parte da sinistra: al centro finirebbero sotto ai pulsanti.
            _order.EnableInClassList("f1-order--many", _order.childCount > 5);
        }

        public HeadSign AddSign(string name, bool mine)
        {
            var s = new HeadSign { Root = Ui.El("f1-sign", _signs) };
            s.Bubble = Ui.Text("", "f1-bubble", s.Root);
            s.Odds = Ui.Text("", "f1-odds", s.Root);
            s.Why = Ui.Text("", "f1-why", s.Root);
            s.Name = Ui.Text(name, "f1-who", s.Root);
            s.Bar = Ui.Bar(1, mine ? Ui.Hex("#8fe0a8") : Ui.Hex("#e0604f"), "f1-life", s.Root);
            s.Fill = s.Bar[0];
            s.States = Ui.Text("", "f1-states", s.Root);
            s.Root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            s.Bubble.RegisterCallback<ClickEvent>(_ => BubbleClicked?.Invoke(s));
            Ui.SetVisible(s.Bubble, false);
            SetOdds(s, null, null);
            SetStates(s, null);
            return s;
        }

        public static void SetStates(HeadSign s, string states) => SetText(s.States, string.IsNullOrEmpty(states) ? null : states);

        public static void SetOdds(HeadSign s, string odds, string why)
        {
            SetText(s.Odds, odds);
            SetText(s.Why, why);
        }

        /// <summary>Cosa cade nel cerchio arancione; null la nasconde.</summary>
        public void DropNote(string text) => SetText(_dropNote, text);

        public void PinDropNote(Vector2 at) => Pin(_dropNote, at);

        /// <summary>Un numero o una parola che sale e svanisce. Chi chiama lo sposta e lo toglie.</summary>
        public Label Number(string text, Color color)
        {
            var l = Ignored(Ui.Text(text, "f1-number", _signs));
            l.style.color = color;
            return l;
        }
    }
}
