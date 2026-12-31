using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Cosa c'è scritto nel menu in gioco, e cosa fa.</summary>
    public sealed partial class PhaseOneGame
    {
        private void ListenMenu()
        {
            _view.SaveClicked += () => SaveMenu(-1);
            _view.ReloadClicked += () =>
            {
                var recent = SaveSlots.MostRecent();
                LoadMenu(CanLoad(recent) ? recent : Enumerable.Range(0, SaveSlots.Count).Where(CanLoad).DefaultIfEmpty(-1).First());
            };
            _view.OptionsClicked += OptionsMenu;
            _view.TitleClicked += () => _game.QuitToTitle();
            _view.QuitClicked += () => _game.QuitGame();
        }

        private void OptionsMenu() => _view.ShowOptions(MenuData.Options(_game, () =>
        {
            _view.Narrator(_game.Narrator.Label);
            OptionsMenu();
        }));

        private static bool CanLoad(int slot) => slot >= 0 && SaveSlots.Load(slot) is { IsPhaseOne: true, Playable: true };

        /// <param name="sure">Lo slot pieno di cui si chiede se sovrascriverlo, o -1.</param>
        private void SaveMenu(int sure)
        {
            var rows = new List<MenuKit.SlotRow>();
            for (var i = 0; i < SaveSlots.Count; i++)
            {
                var slot = i;
                var data = SaveSlots.Load(slot);
                var row = MenuData.Row(slot, data);
                if (data == null) row.Title = "Vuoto, salva qui";
                row.Go = data == null ? () => SaveTo(slot) : () => SaveMenu(slot);
                rows.Add(slot != sure || data == null ? row : new MenuKit.SlotRow
                {
                    Title = $"Sovrascrivere lo slot {slot + 1}?", Info = $"Perdi {MenuData.Who(data)}, giorno {data.day}. Non si torna indietro.", Look = MenuKit.Look.Danger,
                    Links = { ("Annulla", false, () => SaveMenu(-1)), ("Sovrascrivi", true, () => SaveTo(slot)) }
                });
            }
            _view.ShowSlots("Salva partita", rows);
        }

        private void SaveTo(int slot)
        {
            _view.Toast(_game.SavePhaseOne(slot) ? $"Partita salvata nello slot {slot + 1}." : "Salvataggio non riuscito.");
            SaveMenu(-1);
        }

        private void LoadMenu(int chosen)
        {
            var rows = new List<MenuKit.SlotRow>();
            for (var i = 0; i < SaveSlots.Count; i++)
            {
                var slot = i;
                var row = MenuData.Row(slot, SaveSlots.Load(slot));
                row.Enabled = CanLoad(slot);
                row.Look = slot == chosen ? MenuKit.Look.On : MenuKit.Look.Normal;
                row.Go = () => LoadMenu(slot);
                rows.Add(row);
            }
            _view.ShowSlots("Carica partita", rows, chosen < 0 ? default : ($"Carica lo slot {chosen + 1}", true, () => _game.Continue(chosen)));
        }

        /// <summary>Con il menu aperto il tempo passa lo stesso, tranne nei sogni: il menu lo dice.</summary>
        private string TimeNote()
        {
            if (_dreaming || Still) return "Nel sogno il tempo è fermo";
            var place = MenuData.Place(State);
            return (place == "Gormash" || State.InWorld && State.world.target.Length == 0 ? place : "Il mondo") + " va avanti anche mentre sei qui";
        }

#if FWP_URP
        private void ShowEnd()
        {
            List<string> Titles(params SceneStatus[] which) => TownStories.Scenes.Where(s => which.Contains(State.town.Status(s.Id))).Select(s => s.Title).ToList();
            var branch = Spells.BranchOf(State.branch)?.Name;
            _view.ShowEnd(new PhaseOneView.Ending
            {
                // Il titolo lo dice già.
                Outcome = Conquest.Outcome(State).Replace("Gormash è tua. ", ""),
                HeroInfo = $"Livello {State.level}" + (branch == null ? "" : ", ramo " + (branch == "Vedova" ? "della " : "AEIOU".IndexOf(branch[0]) >= 0 ? "dell’" : "del ") + branch),
                Worn = State.KitOf(Cast.Fosco).Worn.ToList(),
                Facts =
                {
                    ("Verso di te", State.DevotionText), ("Segni degli ordini", Relic.Marks(State)), ("Con Ottavia", State.BondText), ("Con Nello", State.NelloText),
                    ("Volte che è morto", State.deaths.ToString()), ("Potere rimasto", State.power.ToString())
                },
                Happened = State.notes, Missed = Titles(SceneStatus.Missed, SceneStatus.Never),
                Title = () => _game.QuitToTitle(), Again = () => _game.NewPhaseOne(), World = IntoTheWorld
            });
        }
#endif
    }
}
