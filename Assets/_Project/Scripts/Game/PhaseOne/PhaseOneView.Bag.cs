using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>L'inventario a tutto schermo: chi è vestito come, le caselle, le magie, e il bottino dopo uno scontro.</summary>
    public sealed partial class PhaseOneView
    {
        /// <summary>Una casella: cosa mostra e come si chiama (<see cref="Id"/>, usato per i clic e per trascinare).</summary>
        public sealed class Cell
        {
            public string Id = "", Icon, Frame = "casella", Badge, Hint;
            /// <summary>Una scritta in alto: quanto è raro. E una striscia in basso, con il suo colore (<see cref="Good"/>, <see cref="Bad"/>, <see cref="Weak"/>).</summary>
            public string Mark, Tag, Tone;
            public int Rarity;
            public bool On, Dim, Fixed;
        }

        /// <summary>I colori di una casella: entra, esce, non la sa usare.</summary>
        public const string Good = "good", Bad = "bad", Weak = "weak";

        /// <summary>Una cosa nella scheda del confronto.</summary>
        public sealed class Half
        {
            public string Head, Icon, Name, Kind;
            public int Rarity;
            public List<string> Words = new List<string>();
        }

        /// <summary>Quello che ha e quello che lo sostituirebbe, uno accanto all'altro.</summary>
        public sealed class Pair
        {
            public Half Now, Then;
            public List<ItemText.Row> Rows = new List<ItemText.Row>();
            public string Warning, Foot;
        }

        /// <summary>Tutto quello che si vede nella schermata.</summary>
        public sealed class BagPage
        {
            public List<(string Id, string Label, bool On)> Tabs = new List<(string, string, bool)>();
            public string Coins, Xp, Note, Room;
            public float XpFraction;
            /// <summary>Chi sta nella nicchia, e come è vestito.</summary>
            public string Who, WhoInfo;
            public IEnumerable<Item> Worn;
            /// <summary>I dieci posti addosso; vuoto nella pagina delle magie.</summary>
            public List<Cell> Body = new List<Cell>();
            public List<(string What, string Value)> Sheet = new List<(string, string)>();
            public List<Cell> Grid = new List<Cell>();
            public string Title, Kind, Quote, Warning;
            public int Rarity;
            public List<string> Lines = new List<string>();
            /// <summary>Il confronto con quello che ha addosso, al posto della descrizione; null se non c'è niente da confrontare.</summary>
            public Pair Pair;
            /// <summary>Cosa succede a premere il primo bottone.</summary>
            public string ActNote;
            public List<(string Label, bool Enabled, bool Strong, Action Go)> Buttons = new List<(string, bool, bool, Action)>();
        }

        private const int CellPixels = 72, IconPixels = 64, MostColumns = 8, FewColumns = 6;
        /// <summary>Quanto spazio vogliono la figura al centro e la scheda sotto le caselle.</summary>
        private const float MiddleWidth = 270, CardHeight = 300, FactHeight = 28;
        private const float MostCell = 148, DoubleTap = 0.35f, DragFrom = 9;

        private VisualElement _bag, _spoils, _ghost;
        private Button _bagButton;
        private string _heldCell, _heldIcon, _lastTap;
        private Vector2 _heldFrom;
        private bool _dragging;
        private float _lastTapAt;
        private Action _closeSpoils;

        /// <summary>Aperto l'inventario; toccata una casella (due volte = usala); trascinata una su un'altra.</summary>
        public event Action BagAsked;
        public event Action<string, bool> CellTapped;
        public event Action<string, string> CellDropped;

        /// <summary>Quanto sta sopra e sotto le cinque caselle in colonna.</summary>
        private const float AroundCells = 156;

        /// <summary>Il lato di una casella: il più grande che cade giusto sui pixel dello schermo e ne lascia stare cinque in colonna.</summary>
        private float CellSide => PixelIcon.Snap(Root, CellPixels, Mathf.Min(MostCell, ((Root.panel?.visualTree.layout.height ?? 900) - AroundCells) / 5));

        private void BuildBag()
        {
            _bag = Ui.El("f1-fill f1-bag", Root);
            _bag.RegisterCallback<PointerMoveEvent>(e => Drag(e.position));
            _bag.RegisterCallback<PointerUpEvent>(e => Release(e.position));
            _spoils = Ui.El("f1-fill f1-veil f1-center", Root);
            Ui.SetVisible(_bag, false);
            Ui.SetVisible(_spoils, false);
        }

        public void AskBag() => BagAsked?.Invoke();

        private void ResetBag()
        {
            HideBag();
            HideSpoils();
        }

        public void HideBag()
        {
            Drop();
            Ui.SetVisible(_bag, false);
            TellPause();
        }

        // ---------------------------------------------------------------- caselle

        /// <summary>Una casella quadrata, larga giusto quanto serve perché l'icona non si deformi.</summary>
        private VisualElement AddCell(Cell c, float side, VisualElement parent)
        {
            var e = Ui.El("f1-cell" + (c.Dim ? " f1-cell--dim" : "") + (c.Fixed ? " f1-cell--fixed" : ""), parent);
            e.name = c.Id;
            e.style.width = side;
            e.style.height = side;
            new PixelIcon(CellPixels, CellPixels, "f1-fill", e).With("inventario/" + (c.On ? "casella-presa" : c.Frame));
            if (c.Icon != null) new PixelIcon(CellPixels, CellPixels, "f1-fill f1-cell-icon", e).With("icone/" + c.Icon);
            else if (c.Hint != null) Ignored(Ui.Text(c.Hint, "f1-cell-hint", e));
            if (c.Mark != null) Ignored(Ui.Text(c.Mark, "f1-cell-mark f1-rarity-" + c.Rarity, e));
            if (c.Tag != null) Ignored(Ui.Text(c.Tag, "f1-cell-tag f1-cell-tag--" + c.Tone, e));
            if (c.Tone == Good || c.Tone == Bad) Ignored(Ui.El("f1-fill f1-cell-edge f1-cell-edge--" + c.Tone, e));
            if (!string.IsNullOrEmpty(c.Badge)) Ignored(Ui.Text(c.Badge, "f1-cell-badge", e));
            Ignored(Ui.El("f1-fill f1-cell-glow", e));
            return e;
        }

        private VisualElement AddTapCell(Cell c, float side, VisualElement parent)
        {
            var e = AddCell(c, side, parent);
            e.RegisterCallback<PointerDownEvent>(p =>
            {
                _heldCell = c.Id;
                _heldIcon = c.Fixed ? null : c.Icon;
                _heldFrom = p.position;
            });
            return e;
        }

        private void Drag(Vector2 at)
        {
            if (_heldCell == null || _heldIcon == null) return;
            if (!_dragging && (at - _heldFrom).magnitude < DragFrom) return;
            var side = CellSide;
            if (!_dragging)
            {
                _dragging = true;
                _ghost = new PixelIcon(CellPixels, CellPixels, "f1-ghost", _bag).With("icone/" + _heldIcon);
                _ghost.style.width = side;
                _ghost.style.height = side;
            }
            _ghost.style.left = at.x - side / 2;
            _ghost.style.top = at.y - side / 2;
        }

        private void Release(Vector2 at)
        {
            var (from, dragged) = (_heldCell, _dragging);
            Drop();
            if (from == null) return;
            if (dragged)
            {
                for (var e = _bag.panel?.Pick(at); e != null && e != _bag; e = e.parent)
                {
                    if (string.IsNullOrEmpty(e.name) || !e.name.Contains(":")) continue;
                    if (e.name != from) CellDropped?.Invoke(from, e.name);
                    return;
                }
                return;
            }
            var twice = _lastTap == from && Time.unscaledTime - _lastTapAt < DoubleTap;
            (_lastTap, _lastTapAt) = (twice ? null : from, Time.unscaledTime);
            CellTapped?.Invoke(from, twice);
        }

        /// <summary>Lascia andare quello che si stava trascinando.</summary>
        private void Drop()
        {
            _ghost?.RemoveFromHierarchy();
            _ghost = null;
            _heldCell = _heldIcon = null;
            _dragging = false;
        }

        // ---------------------------------------------------------------- la schermata

        public void ShowBag(BagPage p)
        {
            Drop();
            _bag.Clear();
            var side = CellSide;
            var frame = new PixelFrame("finestra", 2, "f1-bag-frame", _bag);

            var head = Ui.El("f1-row f1-bag-head", frame);
            foreach (var (id, label, on) in p.Tabs)
            {
                // Il nome serve anche per lasciarci sopra un oggetto trascinato.
                var tab = new PixelFrame(on ? "linguetta-accesa" : "linguetta", 2, "f1-bag-tab" + (on ? " f1-bag-tab--on" : ""), head) { name = id };
                var b = Ui.Btn(label, () => CellTapped?.Invoke(id, false), "f1-btn f1-bag-tab-btn", tab);
                b.focusable = false;
            }
            Ui.El("spacer", head);
            if (p.Room != null) Ui.Text(p.Room, "f1-small f1-bag-room", head);
            if (p.Coins != null)
            {
                new PixelIcon(IconPixels, IconPixels, "f1-bag-coin", head).With("icone/monete-oro");
                Ui.Text(p.Coins, "f1-bag-coins", head);
            }
            if (p.Xp != null) AddXp(p.Xp, p.XpFraction, head);
            Ui.Btn("Chiudi", HideBag, "f1-btn f1-bag-close", head).focusable = false;

            var screen = Root.panel.visualTree.layout;
            var room = screen.height - AroundCells;
            var page = Ui.El("f1-row f1-bag-page", frame);
            var left = Ui.El("f1-bag-left", page);
            var dressed = Ui.El("f1-row f1-bag-dressed", left);
            if (p.Body.Count > 0) AddColumn(p.Body.GetRange(0, 5));
            var middle = Ui.El("f1-bag-middle", dressed);
            Ui.Text(Cast.Name(p.Who), "f1-title f1-bag-who", middle);
            Ui.Text(p.WhoInfo, "f1-small f1-bag-info", middle);
            var niche = Ui.El("f1-bag-niche", middle);
            new PixelIcon(56, 84, "f1-fill", niche).With("inventario/nicchia");
            Portraits.Doll(new PixelIcon(56, 84, "f1-fill", niche), p.Who, p.Worn);
            if (p.Body.Count > 5) AddColumn(p.Body.GetRange(5, 5));
            // I numeri stanno sotto le caselle, se ci stanno; se no sotto la figura.
            var under = p.Body.Count > 0 && room - side * 5 >= FactHeight * p.Sheet.Count;
            var sheet = Ui.El("f1-bag-sheet", under ? left : middle);
            foreach (var (what, value) in p.Sheet)
            {
                var row = Ui.El("f1-fact f1-bag-fact", sheet);
                Ui.Text(what, "f1-dim", row);
                Ui.Text(value, "f1-fact-value", row);
            }

            var right = Ui.El("f1-bag-right", page);
            var grid = new ScrollView();
            grid.AddToClassList("f1-bag-scroll");
            // Otto caselle per riga dove ci stanno. La scheda sotto ha bisogno del suo spazio: se le righe sono troppe si scorre.
            var columns = screen.width - 100 - side * (MostColumns + 2) >= MiddleWidth ? MostColumns : FewColumns;
            var all = (p.Grid.Count + columns - 1) / columns;
            var rows = Mathf.Min(all, room - side * 4 >= CardHeight ? 4 : 3);
            grid.style.width = side * columns + (all > rows ? 18 : 0);
            grid.style.height = side * rows;
            right.Add(grid);
            var cells = Ui.El("f1-bag-grid", grid);
            cells.style.width = side * columns;
            foreach (var c in p.Grid) AddTapCell(c, side, cells);

            var card = new PixelFrame("scheda", 2, "f1-bag-card", right);
            card.style.width = side * columns;
            if (p.Pair != null) AddPair(p.Pair, card);
            else
            {
                var text = Ui.El("f1-bag-text", card);
                if (p.Title != null) Ui.Text(p.Title, "f1-bag-title f1-rarity-" + p.Rarity, text);
                if (p.Kind != null) Ui.Text(p.Kind, "f1-small", text);
                foreach (var l in p.Lines) Ui.Text(l, "f1-item f1-bag-line", text);
                if (p.Warning != null) Ui.Text(p.Warning, "f1-item f1-bag-line f1-bag-bad", text);
                if (p.Quote != null) Ui.Text("«" + p.Quote + "»", "f1-item f1-bag-line f1-bag-quote", text);
            }
            var side2 = Ui.El("f1-bag-side", card);
            foreach (var (label, enabled, strong, go) in p.Buttons)
            {
                var b = Ui.Btn(label, go, "f1-btn f1-bag-do" + (strong ? " f1-bag-do--strong" : ""), side2);
                b.focusable = false;
                b.SetEnabled(enabled);
                if (p.ActNote != null && side2.childCount == 1) Ui.Text(p.ActNote, "f1-small f1-bag-act", side2);
            }
            if (p.Pair != null && p.Quote != null)
            {
                Ui.El("spacer", side2);
                Ui.Text("«" + p.Quote + "»", "f1-bag-line f1-bag-quote f1-bag-aside", side2);
            }
            if (p.Note != null) Ui.Text(p.Note, "f1-small f1-bag-note", frame);
            Ui.SetVisible(_bag, true);
            TellPause();

            void AddColumn(List<Cell> body)
            {
                var column = Ui.El("f1-bag-column", dressed);
                foreach (var c in body) AddTapCell(c, side, column);
            }
        }

        /// <summary>Le due metà di un confronto: a sinistra quello che ha, a destra quello che prenderebbe il suo posto.</summary>
        private static void AddPair(Pair p, VisualElement parent)
        {
            AddHalf(p.Now, true);
            AddHalf(p.Then, false);

            void AddHalf(Half one, bool now)
            {
                var box = Ui.El("f1-pair-half" + (now ? " f1-pair-half--now" : ""), parent);
                Ui.Text(one.Head, "f1-pair-head " + (now ? "f1-bag-bad" : "f1-bag-good"), box);
                var top = Ui.El("f1-row f1-pair-top", box);
                var icon = new PixelIcon(IconPixels, IconPixels, "f1-pair-icon", top);
                if (one.Icon != null) icon.With("icone/" + one.Icon);
                var names = Ui.El("f1-pair-names", top);
                Ui.Text(one.Name, "f1-pair-name f1-rarity-" + one.Rarity, names);
                if (one.Kind != null) Ui.Text(one.Kind, "f1-small f1-pair-kind", names);
                foreach (var r in p.Rows)
                {
                    var row = Ui.El("f1-fact f1-pair-row", box);
                    Ui.Text(r.What, "f1-dim f1-pair-what", row);
                    Ui.Text(now ? r.Now : r.Then, "f1-fact-value", row);
                    if (!now) Ui.Text(r.Change, "f1-pair-change" + (r.Sign > 0 ? " f1-bag-good" : r.Sign < 0 ? " f1-bag-bad" : ""), row);
                }
                foreach (var w in one.Words) Ui.Text(w, "f1-pair-word", box);
                if (!now && p.Warning != null) Ui.Text(p.Warning, "f1-pair-word f1-bag-bad", box);
            }
        }

        private static void AddXp(string text, float fraction, VisualElement parent)
        {
            var box = new PixelFrame("barra-esperienza", 2, "f1-xp", parent);
            var fill = Ui.El("f1-xp-fill", Ui.El("f1-xp-track", box));
            fill.style.width = Length.Percent(Mathf.Clamp01(fraction) * 100);
            Ui.Text(text, "f1-xp-text", box);
        }

        // ---------------------------------------------------------------- bottino

        public void ShowSpoils(IReadOnlyList<string> purses, string xp, float fraction, IReadOnlyList<Cell> found, string left, Action bag, Action close)
        {
            _spoils.Clear();
            var box = new PixelFrame("finestra", 2, "f1-spoils", _spoils);
            Ui.Text("Bottino", "f1-title f1-title--big", box);
            AddXp(xp, fraction, box);
            if (purses.Count > 0)
            {
                var row = Ui.El("f1-row f1-spoils-coins", box);
                new PixelIcon(IconPixels, IconPixels, "f1-bag-coin", row).With("icone/monete-oro");
                foreach (var p in purses) Ui.Text(p, "f1-bag-coins", row);
            }
            var side = CellSide;
            var cells = Ui.El("f1-row f1-spoils-found", box);
            foreach (var c in found)
            {
                var one = Ui.El("f1-spoil", cells);
                one.style.width = side + 26;
                AddCell(c, side, one);
                Ui.Text(c.Hint, "f1-spoil-name", one);
            }
            if (left != null) Ui.Text(left, "f1-item f1-bag-bad", box);
            var last = Ui.El("f1-row", box);
            Ui.Btn("Continua", close, "f1-btn f1-strong", last).focusable = false;
            Ui.Btn("Apri l’inventario", bag, "f1-btn", last).focusable = false;
            _closeSpoils = close;
            Ui.SetVisible(_spoils, true);
        }

        public void HideSpoils()
        {
            _closeSpoils = null;
            Ui.SetVisible(_spoils, false);
        }
    }
}
