using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Il menu in gioco con le sue pagine (slot e opzioni), e il riassunto quando Gormash è presa. I pezzi sono in <see cref="MenuKit"/>.</summary>
    public sealed partial class PhaseOneView
    {
        private VisualElement _menu, _end;
        private Label _menuNote;
        private string _menuPlace = "";
        /// <summary>Aperta una pagina del menu: Indietro ed Esc riportano al menu.</summary>
        private bool _menuPage;

        public event Action SaveClicked, ReloadClicked, OptionsClicked, TitleClicked, QuitClicked;

        private void BuildEnd() => _end = Ui.El("mk mk-fill mk-veil", Root);

        private void BuildMenu() => _menu = Ui.El("mk mk-fill mk-veil", Root);

        public void ShowMenu(bool on)
        {
            if (on) MenuHome();
            Ui.SetVisible(_menu, on);
            TellPause();
        }

        /// <summary>La riga sotto il titolo del menu: se intanto il tempo passa.</summary>
        public void MenuNote(string text)
        {
            _menuPlace = text;
            if (_menuNote != null) _menuNote.text = text;
        }

        private void MenuHome()
        {
            _menuPage = false;
            _menu.Clear();
            var box = MenuKit.Window(_menu, "mk-window--menu", "Menu");
            _menuNote = Ui.Text(_menuPlace, "mk-note mk-under", box);
            MenuKit.Btn(box, "Torna al gioco", () => ShowMenu(false), MenuKit.Look.On, "mk-entry");
            MenuKit.Btn(box, "Salva partita", () => SaveClicked?.Invoke(), MenuKit.Look.Normal, "mk-entry");
            MenuKit.Btn(box, "Carica partita", () => ReloadClicked?.Invoke(), MenuKit.Look.Normal, "mk-entry");
            MenuKit.Btn(box, "Opzioni", () => OptionsClicked?.Invoke(), MenuKit.Look.Normal, "mk-entry");
            MenuKit.Btn(box, "Torna al titolo", () => TitleClicked?.Invoke(), MenuKit.Look.Normal, "mk-entry");
            MenuKit.Btn(box, "Salva ed esci dal gioco", () => QuitClicked?.Invoke(), MenuKit.Look.Normal, "mk-entry");
        }

        private VisualElement MenuPage(string title)
        {
            _menuPage = true;
            _menu.Clear();
            return MenuKit.Window(_menu, "mk-window--wide", title);
        }

        /// <param name="go">Il bottone principale in fondo; senza scritta non c'è.</param>
        public void ShowSlots(string title, IEnumerable<MenuKit.SlotRow> rows, (string label, bool enabled, Action go) go = default)
        {
            var box = MenuPage(title);
            MenuKit.Slots(box, rows);
            var foot = MenuKit.Foot(box);
            MenuKit.Btn(foot, "Indietro", MenuHome, MenuKit.Look.Normal, "mk-medium");
            if (go.label != null) MenuKit.Btn(foot, go.label, go.go, MenuKit.Look.On, "mk-medium").SetEnabled(go.enabled);
        }

        public void ShowOptions(IEnumerable<MenuKit.Option> options)
        {
            var box = MenuPage("Opzioni");
            MenuKit.Options(box, options);
            MenuKit.Btn(MenuKit.Foot(box), "Indietro", MenuHome, MenuKit.Look.Normal, "mk-medium");
        }

        // ---------------------------------------------------------------- la fine

        /// <summary>Il riassunto di Gormash.</summary>
        public sealed class Ending
        {
            public string Outcome, HeroInfo;
            public IEnumerable<Item> Worn;
            public List<(string what, string value)> Facts = new List<(string, string)>();
            public IReadOnlyList<string> Happened, Missed;
            public Action Title, Again, World;
        }

        public void ShowEnd(Ending e)
        {
            _end.Clear();
            var box = MenuKit.Window(_end, "mk-window--end", "Gormash è tua");
            Ui.Text(e.Outcome, "mk-outcome", box);
            new PixelIcon(120, 12, "mk-rule", box).With("menu/separatore");
            var body = Ui.El("mk-end", box);

            var niche = Ui.El("mk-niche", body);
            new PixelIcon(54, 82, "mk-fill", niche).With("inventario/nicchia");
            Portraits.Doll(new PixelIcon(54, 82, "mk-fill", niche), Cast.Fosco, e.Worn);

            var hero = Ui.El("mk-end-hero", body);
            Ui.Text("Fosco", "mk-sub", hero);
            Ui.Text(e.HeroInfo, "mk-note mk-lilac", hero);
            foreach (var (what, value) in e.Facts)
            {
                var row = Ui.El("mk-fact", hero);
                Ui.Text(what, "mk-note", row);
                Ui.Text(value, "mk-fact-value mk-strong", row);
            }

            var story = new ScrollView();
            story.AddToClassList("mk-end-story");
            body.Add(story);
            void List(string title, IReadOnlyList<string> items, string classes)
            {
                if (items.Count == 0) return;
                Ui.Text(title, "mk-sub" + (story.childCount > 0 ? " mk-sub--next" : ""), story);
                foreach (var i in items) Ui.Text(i, classes, story);
            }
            List("Cosa è successo", e.Happened, "mk-item");
            List("Cosa ti sei perso", e.Missed, "mk-item mk-item--missed");

            var foot = MenuKit.Foot(box);
            MenuKit.Btn(foot, "Torna al titolo", e.Title, MenuKit.Look.Normal, "mk-medium");
            MenuKit.Btn(foot, "Ricomincia dal bozzolo", e.Again, MenuKit.Look.Normal, "mk-medium");
            MenuKit.Btn(foot, "Continua nel mondo", e.World, MenuKit.Look.On, "mk-medium");
            Ui.SetVisible(_end, true);
        }

        public void HideEnd() => Ui.SetVisible(_end, false);
    }
}
