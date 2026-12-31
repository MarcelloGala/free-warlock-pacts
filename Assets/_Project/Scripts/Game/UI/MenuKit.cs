using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// I pezzi con cui sono fatti tutti i menu, dal titolo alla fine di Gormash: la finestra con la cornice, i bottoni, le righe degli slot e delle opzioni.
    /// Le misure e i colori stanno in Resources/UI/FwpMenu.uss.
    /// </summary>
    public static class MenuKit
    {
        public enum Look
        {
            Normal,
            /// <summary>La scelta principale della schermata, o quella già presa.</summary>
            On,
            /// <summary>Non si torna indietro.</summary>
            Danger
        }

        /// <summary>Quanto è grande un pixel delle cornici, in unità dell'interfaccia: 3 pixel dello schermo in full HD.</summary>
        private const float PixelSize = 2.5f;

        private static string Frame(Look look) => look == Look.On ? "bottone-acceso" : look == Look.Danger ? "bottone-rosso" : "bottone";

        /// <summary>Un bottone con la cornice; con <paramref name="note"/>, una riga piccola sotto.</summary>
        public static Button Btn(VisualElement parent, string label, Action go, Look look = Look.Normal, string classes = null, string note = null)
        {
            var b = Framed(parent, go, look, "mk-btn " + classes);
            Ui.Text(label, "mk-btn-text" + (look == Look.On ? " mk-strong" : ""), b).pickingMode = PickingMode.Ignore;
            if (note != null) Ui.Text(note, "mk-note", b).pickingMode = PickingMode.Ignore;
            return b;
        }

        private static Button Framed(VisualElement parent, Action go, Look look, string classes)
        {
            var b = new Button(go) { text = "", focusable = false };
            Ui.AddClasses(b, classes);
            var frame = new PixelFrame(Frame(look), PixelSize, "mk-fill", b) { pickingMode = PickingMode.Ignore };
            b.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (b.enabledSelf) frame.Image = Frame(look) + "-sopra";
            });
            b.RegisterCallback<PointerLeaveEvent>(_ => frame.Image = Frame(look));
            parent.Add(b);
            return b;
        }

        /// <summary>Una scritta che si preme, senza cornice.</summary>
        private static void Link(VisualElement parent, string label, Action go, bool danger)
        {
            var b = new Button(go) { text = label, focusable = false };
            Ui.AddClasses(b, "mk-link" + (danger ? " mk-bad" : ""));
            parent.Add(b);
        }

        /// <summary>La finestra al centro dello schermo. Quello che contiene va aggiunto qui dentro.</summary>
        public static VisualElement Window(VisualElement parent, string classes, string title)
        {
            var box = Ui.El("mk-window " + classes, parent);
            new PixelFrame("finestra", PixelSize, "mk-fill", box).pickingMode = PickingMode.Ignore;
            Ui.Text(title, "mk-title", box);
            return box;
        }

        /// <summary>La fila di bottoni in fondo a una finestra.</summary>
        public static VisualElement Foot(VisualElement box) => Ui.El("mk-foot", box);

        // ---------------------------------------------------------------- slot

        public sealed class SlotRow
        {
            /// <summary>"Slot 1"; vuoto quando la riga fa una domanda.</summary>
            public string Number = "";
            public string Title, Info = "";
            public Look Look;
            public bool Enabled = true;
            /// <summary>Null = la riga non si preme, solo le scritte a destra.</summary>
            public Action Go;
            public List<(string label, bool danger, Action go)> Links = new List<(string, bool, Action)>();
        }

        public static void Slots(VisualElement box, IEnumerable<SlotRow> rows)
        {
            foreach (var r in rows)
            {
                var row = Ui.El("mk-slot", box);
                var b = Framed(row, r.Go, r.Look, "mk-btn mk-slot-btn");
                b.SetEnabled(r.Enabled);
                if (r.Go == null) b.pickingMode = PickingMode.Ignore;
                if (r.Number.Length > 0) Ui.Text(r.Number, "mk-slot-number", b).pickingMode = PickingMode.Ignore;
                var text = Ui.El("mk-slot-text", b);
                text.pickingMode = PickingMode.Ignore;
                Ui.Text(r.Title, "mk-btn-text" + (r.Info.Length > 0 ? " mk-strong" : ""), text).pickingMode = PickingMode.Ignore;
                if (r.Info.Length > 0) Ui.Text(r.Info, "mk-note", text).pickingMode = PickingMode.Ignore;
                if (r.Links.Count == 0) continue;
                // Fuori dal bottone della riga: così un clic qui non sceglie anche lo slot.
                var links = Ui.El("mk-links", row);
                links.pickingMode = PickingMode.Ignore;
                foreach (var (label, danger, go) in r.Links) Link(links, label, go, danger);
            }
        }

        // ---------------------------------------------------------------- opzioni

        public sealed class Option
        {
            public string Title, Note;
            public List<(string label, bool on, Action go)> Choices = new List<(string, bool, Action)>();
        }

        public static void Options(VisualElement box, IEnumerable<Option> options)
        {
            foreach (var o in options)
            {
                var row = Ui.El("mk-option", box);
                var text = Ui.El("mk-option-text", row);
                Ui.Text(o.Title, "mk-btn-text mk-strong", text);
                if (o.Note != null) Ui.Text(o.Note, "mk-note", text);
                foreach (var (label, on, go) in o.Choices) Btn(row, label, go, on ? Look.On : Look.Normal, "mk-choice");
            }
        }
    }
}
