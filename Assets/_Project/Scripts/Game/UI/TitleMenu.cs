using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Game.Narration;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>La schermata del titolo e quello che si apre da lì: nuova partita, slot, opzioni, crediti.</summary>
    public sealed class TitleMenu
    {
        private const string NoScene = "La scena 3D non parte: serve il pacchetto Universal RP (vedi Console).";

        private readonly VisualElement _root;
        private readonly GameController _game;

        public TitleMenu(VisualElement parent, GameController game)
        {
            _game = game;
            _root = Ui.El("mk mk-fill", parent);
            Hide();
        }

        public void Hide()
        {
            _root.Clear();
            Ui.SetVisible(_root, false);
        }

        public void Show() => Show(null);

        private void Show(string warning)
        {
            Background();
            var left = Ui.El("mk-front", _root);
            Ui.Text("Free Warlock\nPacts", "mk-logo", left);
            Ui.Text("Sei un'entità antica. Loro sono i tuoi patti.", "mk-tagline", left);
            var auto = SaveSlots.Load(SaveSlots.Auto);
            var resume = auto != null && auto.Playable;
            if (resume) MenuKit.Btn(left, "Riprendi", () => Play(_game.Continue(SaveSlots.Auto)), MenuKit.Look.On, "mk-entry mk-entry--tall", $"{MenuData.Who(auto)}. {MenuData.Where(auto)}");
            MenuKit.Btn(left, "Nuova partita", NewGame, resume ? MenuKit.Look.Normal : MenuKit.Look.On, "mk-entry");
            MenuKit.Btn(left, "Carica partita", () => LoadGame(Newest(), -1), MenuKit.Look.Normal, "mk-entry").SetEnabled(Newest() >= 0);
            MenuKit.Btn(left, "Opzioni", Options, MenuKit.Look.Normal, "mk-entry");
            MenuKit.Btn(left, "Crediti", ShowCredits, MenuKit.Look.Normal, "mk-entry");
            MenuKit.Btn(left, "Esci dal gioco", () => _game.QuitGame(), MenuKit.Look.Normal, "mk-entry");
            if (warning != null) Ui.Text(warning, "mk-note mk-bad", left);
        }

        private void Background()
        {
            _root.Clear();
            Ui.SetVisible(_root, true);
            Ui.El("mk-fill mk-background", _root);
        }

        private VisualElement Window(string classes, string title)
        {
            Background();
            return MenuKit.Window(Ui.El("mk-fill mk-veil", _root), classes, title);
        }

        /// <summary>Se la partita non si apre, si torna al titolo e lo si dice.</summary>
        private void Play(bool open)
        {
            if (!open) Show(NoScene);
        }

        private void NewGame()
        {
            var box = Window("mk-window--new", "Nuova partita");
            Ui.Text("Da dove vuoi cominciare?", "mk-note mk-under", box);
            var row = Ui.El("mk-starts", box);
            void Start(string label, string note, Func<bool> go, MenuKit.Look look)
            {
                var column = Ui.El("mk-start", row);
                MenuKit.Btn(column, label, () => Play(go()), look, "mk-entry");
                Ui.Text(note, "mk-note", column);
            }
            Start("Dal bozzolo", "Fosco si sveglia da solo in una rovina, e impari a guidarlo un passo alla volta.", _game.NewPhaseOne, MenuKit.Look.On);
            Start("Salta il tutorial", "Parti dal primo viaggio sulla mappa, con le basi già imparate.", _game.NewPhaseOneAfterTutorial, MenuKit.Look.Normal);
            MenuKit.Btn(MenuKit.Foot(box), "Indietro", Show, MenuKit.Look.Normal, "mk-medium");
        }

        // ---------------------------------------------------------------- slot

        /// <summary>L'ultimo slot salvato che si può ancora aprire, o -1.</summary>
        private static int Newest()
        {
            bool Good(int i) => SaveSlots.Load(i) is { Playable: true };
            var recent = SaveSlots.MostRecent();
            return recent >= 0 && Good(recent) ? recent : Enumerable.Range(0, SaveSlots.Count).Where(Good).DefaultIfEmpty(-1).First();
        }

        /// <param name="chosen">Lo slot che si sta per caricare, o -1.</param>
        /// <param name="erase">Lo slot di cui si chiede se eliminarlo, o -1.</param>
        private void LoadGame(int chosen, int erase)
        {
            var box = Window("mk-window--wide", "Carica partita");
            var rows = new List<MenuKit.SlotRow>();
            for (var i = 0; i < SaveSlots.Count; i++)
            {
                var slot = i;
                var data = SaveSlots.Load(slot);
                var row = MenuData.Row(slot, data);
                if (data == null) row.Enabled = false;
                else if (slot == erase)
                    row = new MenuKit.SlotRow
                    {
                        Title = $"Eliminare lo slot {slot + 1}?", Info = $"Perdi {MenuData.Who(data)}, giorno {data.day}. Non si torna indietro.", Look = MenuKit.Look.Danger,
                        Links = { ("Annulla", false, () => LoadGame(chosen, -1)), ("Elimina", true, () => Erase(slot)) }
                    };
                else
                {
                    if (slot == chosen) row.Look = MenuKit.Look.On;
                    if (data.Playable) row.Go = () => LoadGame(slot, -1);
                    row.Links.Add(("Elimina", true, () => LoadGame(chosen, slot)));
                }
                rows.Add(row);
            }
            MenuKit.Slots(box, rows);
            var foot = MenuKit.Foot(box);
            MenuKit.Btn(foot, "Indietro", Show, MenuKit.Look.Normal, "mk-medium");
            if (chosen >= 0) MenuKit.Btn(foot, $"Carica lo slot {chosen + 1}", () => Play(_game.Continue(chosen)), MenuKit.Look.On, "mk-medium").SetEnabled(erase < 0);
        }

        private void Erase(int slot)
        {
            SaveSlots.Delete(slot);
            TextCacheStore.Delete(slot);
            LoadGame(Newest(), -1);
        }

        // ---------------------------------------------------------------- opzioni e crediti

        private void Options()
        {
            var box = Window("mk-window--wide", "Opzioni");
            MenuKit.Options(box, MenuData.Options(_game, Options));
            MenuKit.Btn(MenuKit.Foot(box), "Indietro", Show, MenuKit.Look.Normal, "mk-medium");
        }

        private void ShowCredits()
        {
            var box = Window("mk-window--wide", "Crediti");
            var scroll = new ScrollView();
            scroll.AddToClassList("mk-scroll");
            box.Add(scroll);
            foreach (var c in Credits.All)
            {
                Ui.Text(c.Title, "mk-sub", scroll);
                Ui.Text(c.What, "mk-note", scroll);
                Ui.Text(c.Notice, "mk-note", scroll);
            }
            Ui.Text(Credits.Disclaimer, "mk-note mk-last", scroll);
            MenuKit.Btn(MenuKit.Foot(box), "Indietro", Show, MenuKit.Look.Normal, "mk-medium");
        }
    }
}
