using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Quello che si legge nel sogno di un abitante.</summary>
    public sealed class DreamPage
    {
        public string Name, Bed, Said, Answer;
        /// <summary>Quante volte non ha capito; alla quinta è sveglio, e si è fuori.</summary>
        public int Fear;
        public bool Awake;
        public int Power;
        /// <summary>È convinto: resta da svegliarlo. <see cref="Wait"/> dice perché non si può ancora.</summary>
        public bool Ready;
        public string Wait;
        public List<Bubble> Names;
        public List<(string what, string value, string missing)> Threads;
        public List<string> Offers;
    }

    /// <summary>
    /// IN PROVA. La notte: l'elenco di chi dorme in un luogo, e il sogno di un abitante. Le parole si trascinano nella frase, o si toccano; scrivere è
    /// facoltativo. La paura non ha una barra: si vede da come si muove, dai colori e dai nomi che svaniscono.
    /// </summary>
    public sealed partial class PhaseOneView
    {
        private VisualElement _sleepers, _dream, _dreamScene, _dreamNames, _dreamBox, _dreamWords, _dreamSide, _dreamGhost;
        private DreamRoom _dreamRoom;
        private DreamThreads _dreamThreads;
        private SleeperBed _dreamBed;
        private Label _dreamWho, _dreamSaid, _dreamAnswer;
        private TextField _dreamText;
        private Button _dreamSay, _nightButton, _dreams;
        private readonly Dictionary<string, (VisualElement at, VisualElement bubble, int slot)> _floating = new Dictionary<string, (VisualElement, VisualElement, int)>();
        private Bubble _heldBubble;
        private Vector2 _bubbleFrom;
        private int _dreamFear;

        public event Action DreamsClicked, NightAsked, DreamSent, DreamLeft;
        public event Action<int> SleeperPicked;
        /// <summary>Una frase detta a chi dorme.</summary>
        public event Action<string> DreamSaid;
        /// <summary>La frase è cambiata: le parole da offrire anche.</summary>
        public event Action<string> DreamTyped;
        /// <summary>Un fumetto è finito nella frase, che adesso è questa.</summary>
        public event Action<Bubble, string> BubbleDropped;

        private void BuildNightCorner(VisualElement corner)
        {
            _nightButton = Ui.Btn("Chi dorme", () => NightAsked?.Invoke(), "f1-btn", corner);
            _nightButton.name = "chi-dorme";
        }

        private void BuildNight()
        {
            _sleepers = Ui.El("f1-fill f1-veil f1-center", Root);

            _dream = Ui.El("f1-fill f1-dream", Root);
            _dreamRoom = Ignored(new DreamRoom());
            _dreamRoom.AddToClassList("f1-fill");
            _dream.Add(_dreamRoom);
            var left = Ui.El("f1-dream-left", _dream);
            _dreamScene = Ui.El("f1-dream-scene", left);
            // I fili stanno dietro a chi dorme.
            _dreamThreads = Ignored(new DreamThreads());
            _dreamThreads.AddToClassList("f1-fill");
            _dreamScene.Add(_dreamThreads);
            _dreamBed = Ignored(new SleeperBed());
            _dreamBed.AddToClassList("f1-dream-bed");
            _dreamScene.Add(_dreamBed);
            _dreamNames = Ignored(Ui.El("f1-fill", _dreamScene));

            _dreamBox = Ui.El("f1-dream-box", left);
            _dreamBox.name = "frase";
            var head = Ui.El("f1-row", _dreamBox);
            _dreamWho = Ui.Text("", "f1-subtitle", head);
            _dreamSaid = Ui.Text("", "f1-dream-said", _dreamBox);
            _dreamAnswer = Ui.Text("", "f1-dream-answer", _dreamBox);
            _dreamWords = Ui.El("f1-dream-words", _dreamBox);
            var write = Ui.El("f1-dream-write", _dreamBox);
            _dreamText = new TextField { maxLength = Sleepers.Longest, name = "sogno-frase" };
            _dreamText.AddToClassList("f1-name-field");
            _dreamText.RegisterValueChangedCallback(_ => DreamTyped?.Invoke(_dreamText.value));
            write.Add(_dreamText);
            _dreamSay = Ui.Btn("Dillo", SayIt, "f1-btn f1-strong", write);
            _dreamSay.name = "sogno-dillo";

            _dreamSide = Ui.El("f1-dream-side", _dream);
            _dream.RegisterCallback<PointerMoveEvent>(e => DragBubble(e.position));
            _dream.RegisterCallback<PointerUpEvent>(e => ReleaseBubble(e.position));
            HideNight();
        }

        /// <summary>Nel luogo che si guarda è notte, e qualcuno dorme.</summary>
        public void NightReady(bool on) => Ui.SetVisible(_nightButton, on);

        public void HideNight()
        {
            NightReady(false);
            HideSleepers();
            HideDream();
        }

        // ---------------------------------------------------------------- chi dorme

        public bool ChoosingSleeper => On(_sleepers);

        /// <summary>Chi dorme qui, ognuno nel suo letto. Sotto il tempo va avanti: all'alba si chiude da sola.</summary>
        public void ShowSleepers(string place, IReadOnlyList<string> report, IReadOnlyList<Sleepers.Sleeper> people)
        {
            _sleepers.Clear();
            var box = Ui.El("f1-panel f1-night", _sleepers);
            Ui.Text("Chi dorme a " + place, "f1-title", box);
            Ui.Text("Scegli in quale sogno entrare. È una parte in prova: si spegne dal menu.", "f1-always", box);
            foreach (var line in report) Ui.Text(line, "f1-small f1-wrap-note", box);
            var list = new ScrollView();
            list.AddToClassList("f1-night-list");
            box.Add(list);
            var beds = Ui.El("f1-night-beds", list);
            foreach (var p in people)
            {
                var card = Ui.Btn("", () => SleeperPicked?.Invoke(p.Id), "f1-btn f1-sleeper" + (p.Wishes ? " f1-sleeper--wishes" : ""), beds);
                card.name = "dorme-" + p.Id;
                card.focusable = false;
                card.SetEnabled(p.Can);
                var bed = Ignored(new SleeperBed());
                bed.AddToClassList("f1-sleeper-bed");
                bed.Set(p.Bed, p.Id);
                card.Add(bed);
                Ignored(Ui.Text(p.Name, "f1-btn-name f1-gold", card));
                Ignored(Ui.Text(p.About, "f1-small", card));
                if (p.Note.Length > 0) Ignored(Ui.Text(p.Note, "f1-small f1-wrap-note" + (p.Wishes ? " f1-gold" : ""), card));
            }
            Ui.Btn("Lasciali dormire", HideSleepers, "f1-btn", box).focusable = false;
            Ui.SetVisible(_sleepers, true);
        }

        public void HideSleepers() => Ui.SetVisible(_sleepers, false);

        // ---------------------------------------------------------------- il sogno

        /// <summary>Si è dentro un sogno: i tasti sono lettere, non comandi.</summary>
        public bool Dreaming => On(_dream);

        /// <param name="fresh">Si è appena entrati: i nomi si rimettono da capo.</param>
        public void ShowDream(DreamPage p, bool fresh)
        {
            if (fresh)
            {
                _dreamNames.Clear();
                _floating.Clear();
                HideSleepers();
                Ui.SetVisible(_toast, false);
            }
            LetGo();
            _dreamFear = p.Fear;
            _dreamRoom.Set(p.Fear);
            _dreamBed.Set(p.Bed, p.Name.Length);
            SetText(_dreamWho, p.Name);
            SetText(_dreamSaid, string.IsNullOrEmpty(p.Said) ? null : $"Tu: «{p.Said}»");
            _dreamAnswer.text = p.Answer;
            Float(p.Names, p.Awake);
            Side(p);
            foreach (var e in new VisualElement[] { _dreamText, _dreamSay, _dreamWords }) Ui.SetVisible(e, !p.Awake);
            Ui.SetVisible(_dream, true);
            _held.Clear();
            if (p.Awake) Root.Focus();
            else DreamText("");
        }

        private void Side(DreamPage p)
        {
            _dreamSide.Clear();
            Ui.Text("La tela", "f1-title", _dreamSide);
            Ui.Text("La missione che costruite insieme: ogni pezzo è un filo.", "f1-small f1-wrap-note", _dreamSide);
            foreach (var (what, value, missing) in p.Threads)
            {
                var t = Ui.El("f1-dream-thread" + (value.Length > 0 ? " f1-dream-thread--tied" : ""), _dreamSide);
                Ui.Text(what, "f1-small", t);
                Ui.Text(value.Length > 0 ? value : missing, value.Length > 0 ? "f1-dream-value" : "f1-dream-missing", t);
            }
            if (p.Offers.Count > 0 && !p.Awake)
            {
                Ui.Text("Stanotte desidera qualcosa. Puoi dirgli:", "f1-small f1-gold f1-wrap-note", _dreamSide).style.marginTop = 12;
                for (var i = 0; i < p.Offers.Count; i++)
                {
                    var text = p.Offers[i];
                    var b = Ui.Btn(text, () => DreamSaid?.Invoke(text), "f1-btn f1-dream-offer", _dreamSide);
                    b.name = "offerta-" + i;
                    b.focusable = false;
                }
            }
            Ui.El("spacer", _dreamSide);
            if (p.Ready)
            {
                if (p.Wait != null) Ui.Text(p.Wait, "f1-small f1-gold f1-wrap-note", _dreamSide);
                var go = Ui.Btn("Lascia che si svegli e agisca", () => DreamSent?.Invoke(), "f1-btn f1-strong", _dreamSide);
                go.name = "sogno-manda";
                go.focusable = false;
                go.SetEnabled(p.Wait == null);
            }
            Ui.Text($"Parlare è gratis, mentire e minacciare no. Potere: {p.Power}", "f1-small f1-wrap-note", _dreamSide).style.marginTop = 10;
            var leave = Ui.Btn(p.Awake ? "Sei fuori dal sogno" : "Esci dal sogno", LeaveDream, "f1-btn" + (p.Awake ? " f1-strong" : ""), _dreamSide);
            leave.name = "sogno-esci";
            leave.focusable = false;
        }

        /// <summary>Mette la frase nel campo, pronta da continuare.</summary>
        public void DreamText(string text)
        {
            _dreamText.value = text;
            _dreamText.Focus();
            _dreamText.SelectRange(text.Length, text.Length);
            // Anche se non è cambiata.
            DreamTyped?.Invoke(text);
        }

        /// <summary>Le parole che servono adesso, a parte dai nomi, e quanto costa la frase com'è.</summary>
        public void DreamWords(IReadOnlyList<Bubble> words, int cost, bool enough)
        {
            Ui.Rebuild(_dreamWords, into =>
            {
                foreach (var w in words)
                {
                    var e = Ui.Text(w.Text, "f1-dream-word" + (w.Kind == Bubble.Promise ? " f1-dream-word--promise" : ""), into);
                    e.name = "parola-" + w.Id;
                    Grab(e, w);
                }
            });
            _dreamSay.text = cost > 0 ? $"Dillo ({cost} Potere)" : "Dillo";
            _dreamSay.SetEnabled(enough);
        }

        private void SayIt()
        {
            if (_dreamSay.enabledSelf && On(_dreamSay)) DreamSaid?.Invoke(_dreamText.value);
        }

        private void LeaveDream() => DreamLeft?.Invoke();

        public void HideDream()
        {
            LetGo();
            Ui.SetVisible(_dream, false);
            // Il campo non deve tenersi i tasti.
            _dreamText?.Blur();
            _held.Clear();
        }

        // ---------------------------------------------------------------- i nomi che galleggiano

        /// <summary>I posti intorno al letto, in centesimi della scena: vicino, in mezzo, lontano, e ai bordi bui.</summary>
        private static readonly Vector2[] Slots =
        {
            new Vector2(35, 34), new Vector2(65, 33), new Vector2(50, 14),
            new Vector2(20, 54), new Vector2(80, 54), new Vector2(26, 15), new Vector2(75, 14),
            new Vector2(88, 34), new Vector2(87, 75), new Vector2(13, 74), new Vector2(50, 41),
            new Vector2(8, 12), new Vector2(9, 35), new Vector2(92, 11), new Vector2(9, 93), new Vector2(92, 93)
        };

        /// <summary>Da dove si comincia a cercare posto: chi ama sta vicino, chi odia o teme al buio.</summary>
        private static readonly Dictionary<int, int[]> Seats = new Dictionary<int, int[]>
        {
            [2] = new[] { 0, 1, 2, 10, 3, 4, 5, 6, 7, 8, 9, 11, 12, 13, 14, 15 }, [1] = new[] { 3, 4, 5, 6, 2, 10, 1, 0, 7, 8, 9, 11, 12, 13, 14, 15 },
            [0] = new[] { 7, 8, 9, 6, 5, 10, 2, 4, 3, 1, 0, 13, 15, 14, 12, 11 }, [-1] = new[] { 11, 12, 13, 14, 15, 9, 7, 8, 5, 6, 3, 4, 10, 2, 1, 0 }
        };

        private void Float(List<Bubble> names, bool awake)
        {
            if (_floating.Count == 0)
            {
                var taken = new HashSet<int>();
                names.Sort((a, b) => Mathf.Abs(b.Heart).CompareTo(Mathf.Abs(a.Heart)));
                foreach (var b in names)
                {
                    var slot = Array.Find(Seats[Mathf.Max(-1, b.Heart)], taken.Add);
                    var at = Ui.El("f1-dream-name", _dreamNames);
                    at.style.left = Length.Percent(Slots[slot].x);
                    at.style.top = Length.Percent(Slots[slot].y);
                    var e = Floating(b, at);
                    e.name = "nome-" + b.Id;
                    Grab(e, b);
                    _floating[b.Id] = (at, e, slot);
                }
            }
            var lines = new List<Vector2>();
            foreach (var f in _floating)
            {
                var gone = awake || !names.Exists(b => b.Id == f.Key);
                f.Value.at.EnableInClassList("f1-dream-name--gone", gone);
                f.Value.at.pickingMode = f.Value.bubble.pickingMode = gone ? PickingMode.Ignore : PickingMode.Position;
                if (!gone) lines.Add(Slots[f.Value.slot] / 100);
            }
            _dreamThreads.Set(lines);
        }

        private static VisualElement Floating(Bubble b, VisualElement parent)
        {
            var e = Ui.El("f1-dream-bubble" + (b.Heart > 1 ? " f1-dream-bubble--dear" : b.Heart < 0 ? " f1-dream-bubble--dark" : ""), parent);
            if (b.Voice != null) Portraits.Face(new PixelCrop("f1-dream-face", e), b.Voice);
            Ignored(Ui.Text(b.Text, null, e));
            return e;
        }

        private void Grab(VisualElement e, Bubble b) => e.RegisterCallback<PointerDownEvent>(p =>
        {
            LetGo();
            _heldBubble = b;
            _bubbleFrom = p.position;
        });

        private void DragBubble(Vector2 at)
        {
            if (_heldBubble == null || _dreamGhost == null && (at - _bubbleFrom).magnitude < DragFrom) return;
            if (_dreamGhost == null)
            {
                _dreamGhost = Ignored(Ui.El("f1-dream-ghost", _dream));
                if (_heldBubble.Name) Ignored(Floating(_heldBubble, _dreamGhost));
                else Ignored(Ui.Text(_heldBubble.Text, "f1-dream-word", _dreamGhost));
            }
            _dreamGhost.style.left = at.x;
            _dreamGhost.style.top = at.y;
            _dreamBox.EnableInClassList("f1-dream-box--over", OverBox(at));
        }

        /// <summary>Trascinato sulla frase, o solo toccato: va in fondo a quella che c'è.</summary>
        private void ReleaseBubble(Vector2 at)
        {
            var (b, dragged) = (_heldBubble, _dreamGhost != null);
            LetGo();
            if (b != null && (!dragged || OverBox(at))) BubbleDropped?.Invoke(b, _dreamText.value);
        }

        private bool OverBox(Vector2 at)
        {
            for (var e = _dream.panel?.Pick(at); e != null; e = e.parent)
                if (e == _dreamBox) return true;
            return false;
        }

        private void LetGo()
        {
            _dreamGhost?.RemoveFromHierarchy();
            _dreamGhost = null;
            _heldBubble = null;
            _dreamBox.EnableInClassList("f1-dream-box--over", false);
        }

        /// <summary>I nomi galleggiano; con la paura tremano, e chi dorme si agita.</summary>
        private void NightTick()
        {
            if (!Dreaming) return;
            var t = Time.unscaledTime;
            _dreamBed.Breathe(t, _dreamFear);
            var i = 0;
            foreach (var f in _floating.Values)
            {
                i++;
                float x = 0, y = Mathf.Sin(t * 0.9f + i * 1.7f) * 5;
                if (_dreamFear >= 2) (x, y) = (Mathf.Sin(t * 31 + i * 2.3f) * _dreamFear * 0.9f, y + Mathf.Cos(t * 37 + i) * _dreamFear * 0.7f);
                f.bubble.style.translate = new Translate(x, y);
            }
        }
    }
}
