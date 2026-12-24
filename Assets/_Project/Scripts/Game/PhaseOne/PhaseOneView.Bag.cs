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
            public bool On, Dim, Fixed;
        }

        /// <summary>Tutto quello che si vede nella schermata.</summary>
        public sealed class BagPage
        {
            public List<(string Id, string Label, bool On)> Tabs = new List<(string, string, bool)>();
            public string Coins, Xp, Note;
            public float XpFraction;
            /// <summary>Chi sta nella nicchia, e come è vestito.</summary>
            public string Who, WhoInfo;
            public IEnumerable<Item> Worn;
            /// <summary>I dieci posti addosso; vuoto nella pagina delle magie.</summary>
            public List<Cell> Body = new List<Cell>();
            public List<(string What, string Value)> Sheet = new List<(string, string)>();
            public string GridTitle;
            public List<Cell> Grid = new List<Cell>();
            public string Title, Kind, Quote, Warning;
            public int Rarity;
            public List<string> Lines = new List<string>();
            public List<(string Text, int Sign)> Changes = new List<(string, int)>();
            public List<(string Label, bool Enabled, bool Strong, Action Go)> Buttons = new List<(string, bool, bool, Action)>();
        }

        private const int CellPixels = 72, IconPixels = 64, GridColumns = 6;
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
            if (p.Coins != null)
            {
                new PixelIcon(IconPixels, IconPixels, "f1-bag-coin", head).With("icone/monete-oro");
                Ui.Text(p.Coins, "f1-bag-coins", head);
            }
            if (p.Xp != null) AddXp(p.Xp, p.XpFraction, head);
            Ui.Btn("Chiudi", HideBag, "f1-btn f1-bag-close", head).focusable = false;

            var page = Ui.El("f1-row f1-bag-page", frame);
            if (p.Body.Count > 0) AddColumn(p.Body.GetRange(0, 5));
            var middle = Ui.El("f1-bag-middle", page);
            Ui.Text(Cast.Name(p.Who), "f1-title f1-bag-who", middle);
            Ui.Text(p.WhoInfo, "f1-small f1-bag-info", middle);
            var niche = Ui.El("f1-bag-niche", middle);
            new PixelIcon(56, 84, "f1-fill", niche).With("inventario/nicchia");
            Portraits.Doll(new PixelIcon(56, 84, "f1-fill", niche), p.Who, p.Worn);
            var sheet = Ui.El("f1-bag-sheet", middle);
            foreach (var (what, value) in p.Sheet)
            {
                var row = Ui.El("f1-fact f1-bag-fact", sheet);
                Ui.Text(what, "f1-dim", row);
                Ui.Text(value, "f1-fact-value", row);
            }
            if (p.Body.Count > 5) AddColumn(p.Body.GetRange(5, 5));

            var right = Ui.El("f1-bag-right", page);
            var grid = new ScrollView();
            grid.AddToClassList("f1-bag-scroll");
            var bar = p.Grid.Count > GridColumns * 4 ? 18 : 0;
            grid.style.width = side * GridColumns + bar;
            // La scheda sotto ha bisogno del suo spazio: sugli schermi bassi si vedono tre righe e si scorre.
            var rows = Root.panel.visualTree.layout.height - AroundCells - side * 4 >= 200 ? 4 : 3;
            if (rows == 3) grid.style.width = side * GridColumns + 18;
            grid.style.height = side * rows;
            right.Add(grid);
            var cells = Ui.El("f1-bag-grid", grid);
            cells.style.width = side * GridColumns;
            foreach (var c in p.Grid) AddTapCell(c, side, cells);

            var card = new PixelFrame("scheda", 2, "f1-bag-card", right);
            card.style.width = side * GridColumns;
            var text = Ui.El("f1-bag-text", card);
            if (p.Title != null) Ui.Text(p.Title, "f1-bag-title f1-rarity-" + p.Rarity, text);
            if (p.Kind != null) Ui.Text(p.Kind, "f1-small", text);
            foreach (var l in p.Lines) Ui.Text(l, "f1-item f1-bag-line", text);
            if (p.Warning != null) Ui.Text(p.Warning, "f1-item f1-bag-line f1-bag-bad", text);
            if (p.Quote != null) Ui.Text("«" + p.Quote + "»", "f1-item f1-bag-line f1-bag-quote", text);
            var side2 = Ui.El("f1-bag-side", card);
            foreach (var (change, sign) in p.Changes) Ui.Text(change, "f1-bag-change " + (sign > 0 ? "f1-bag-good" : "f1-bag-bad"), side2);
            foreach (var (label, enabled, strong, go) in p.Buttons)
            {
                var b = Ui.Btn(label, go, "f1-btn f1-bag-do" + (strong ? " f1-bag-do--strong" : ""), side2);
                b.focusable = false;
                b.SetEnabled(enabled);
            }
            if (p.Note != null) Ui.Text(p.Note, "f1-small f1-bag-note", frame);
            Ui.SetVisible(_bag, true);
            TellPause();

            void AddColumn(List<Cell> body)
            {
                var column = Ui.El("f1-bag-column", page);
                foreach (var c in body) AddTapCell(c, side, column);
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
