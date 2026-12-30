using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.Narration;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Quello che i menu del titolo e quelli in gioco dicono allo stesso modo: le opzioni e il riassunto di un salvataggio.</summary>
    public static class MenuData
    {
        /// <param name="again">Ridisegna le opzioni dopo una scelta.</param>
        public static List<MenuKit.Option> Options(GameController game, Action again)
        {
            Action Then(Action a) => () =>
            {
                a();
                again();
            };
            var llm = game.Narrator.UseLocal;
            var list = new List<MenuKit.Option>
            {
                new MenuKit.Option
                {
                    Title = "Narratore",
                    Note = "Integrato riscrive i testi sul tuo PC, senza internet. Arrivano qualche secondo dopo." + (llm ? $" Adesso: {game.Narrator.Local.StatusText}." : ""),
                    Choices = { ("Frasi scritte", !llm, Then(() => game.OptUseLlm = false)), ("Integrato", llm, Then(() => game.OptUseLlm = true)) }
                }
            };
            var models = LocalNarrator.AvailableModels();
            if (models.Count > 1)
                list.Add(new MenuKit.Option
                {
                    Title = "Modello del narratore",
                    Choices = models.Select(m => (m.Replace(".gguf", ""), game.OptModel == m, Then(() => game.OptModel = m))).ToList()
                });
            var low = game.OptScenes == SceneQuality.Bassa;
            list.Add(new MenuKit.Option
            {
                Title = "Qualità delle scene",
                Note = "Bassa toglie ombre morbide e sfocature, se il PC fatica.",
                Choices = { ("Bassa", low, Then(() => game.OptScenes = SceneQuality.Bassa)), ("Alta", !low, Then(() => game.OptScenes = SceneQuality.Alta)) }
            });
            list.Add(new MenuKit.Option
            {
                Title = "Velocità iniziale",
                Note = "Vale per le partite nuove. In gioco la cambi quando vuoi.",
                Choices = new[] { 1, 2, 4 }.Select(v => (v + "x", game.OptSpeed == v, Then(() => game.OptSpeed = v))).ToList()
            });
            list.Add(new MenuKit.Option
            {
                Title = "Sogni degli abitanti (in prova)",
                Note = "Di notte vedi chi dorme nei paesi, e puoi entrare nei suoi sogni.",
                Choices = { ("Spenti", !game.OptDreams, Then(() => game.OptDreams = false)), ("Accesi", game.OptDreams, Then(() => game.OptDreams = true)) }
            });
            return list;
        }

        // ---------------------------------------------------------------- salvataggi

        /// <summary>"Fosco, livello 4".</summary>
        public static string Who(SaveData d) => $"{d.heroName}, livello {d.heroLevel}";

        /// <summary>"Gormash, giorno 12".</summary>
        public static string Where(SaveData d) => $"{(d.IsPhaseOne ? Place(d.phaseOne) : "Gioco vecchio")}, giorno {d.day}";

        /// <summary>La riga sotto il nome, nella lista degli slot.</summary>
        public static string Info(SaveData d) => !d.Playable ? "Di una versione precedente del gioco: non si può continuare." : $"{Where(d)}, salvato il {d.savedAt}";

        /// <summary>Uno slot da caricare o da scrivere, con quello che c'è dentro.</summary>
        public static MenuKit.SlotRow Row(int slot, SaveData d) => new MenuKit.SlotRow { Number = $"Slot {slot + 1}", Title = d == null ? "Vuoto" : Who(d), Info = d == null ? "" : Info(d) };

        private static readonly string[] Ruin = { Steps.Buio, Steps.Risveglio, Steps.Patto, Steps.Soglia, Steps.Scontro, Steps.Rinascita, Steps.Vittoria };
        private static readonly string[] Road = { Steps.Partenza, Steps.Strada, Steps.ScontroStrada, Steps.Fuoco, Steps.VersoGormash };
        private static WorldMap _map;

        /// <summary>Dove si trovano, in due parole.</summary>
        public static string Place(PhaseOneState s) =>
            !s.InWorld ? Ruin.Contains(s.step) ? "La rovina" : Road.Contains(s.step) ? "In viaggio" : "Gormash"
            : s.world.target.Length > 0 ? "In viaggio"
            : (_map ??= WorldAssets.CreateMap(WorldAssets.WorldId))?.Get(s.world.at)?.Name ?? "Nel mondo";
    }
}
