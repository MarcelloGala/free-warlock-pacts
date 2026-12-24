using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Il diario: compagnia, patti, missioni e cronaca. Si apre da ogni scena e ferma la partita.</summary>
    public sealed partial class PhaseOneView
    {
        private VisualElement _book;
        private Button _diary;

        private void BuildBook() => _book = Ui.El("f1-fill f1-veil f1-center", Root);

        /// <summary>Il pulsante del diario c'è da quando c'è qualcosa da leggere.</summary>
        public void Diary(bool available)
        {
            Ui.SetVisible(_diary, available);
            Ui.SetVisible(_bagButton, available);
        }

        public void ShowBook(string open, IReadOnlyList<(string id, string label)> tabs, IReadOnlyList<JournalEntry> entries)
        {
            _book.Clear();
            var box = Ui.El("f1-panel f1-panel--wide f1-book", _book);
            var row = Ui.El("f1-row f1-book-tabs", box);
            foreach (var (id, label) in tabs) Ui.Btn(label, () => BookAsked?.Invoke(id), id == open ? "f1-btn f1-btn--on" : "f1-btn", row).focusable = false;
            var scroll = new ScrollView();
            scroll.AddToClassList("f1-book-page");
            box.Add(scroll);
            foreach (var e in entries)
            {
                var item = Ui.El("f1-entry" + (e.State == JournalEntry.Mark.Done ? " f1-entry--done" : ""), scroll);
                if (e.Who != null) Portraits.Face(new PixelCrop("f1-entry-face", item), e.Who);
                var text = Ui.El("f1-entry-text", item);
                if (e.Title != null)
                {
                    var head = Ui.El("f1-card-top", text);
                    Ui.Text(e.Title, "f1-btn-name f1-gold", head);
                    if (e.State != JournalEntry.Mark.Plain) Ui.Text(e.State == JournalEntry.Mark.Done ? "fatta" : "in corso", "f1-small", head);
                }
                foreach (var l in e.Lines) Ui.Text(l, "f1-item", text);
            }
            Ui.Btn("Chiudi", HideBook, "f1-btn f1-strong", box).focusable = false;
            Ui.SetVisible(_book, true);
            TellPause();
        }

        public void HideBook()
        {
            Ui.SetVisible(_book, false);
            TellPause();
        }

        private void TellPause() => MenuToggled?.Invoke(On(_menu) || On(_book) || On(_bag));
    }
}
