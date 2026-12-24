using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;

namespace FreeWarlockPacts.Game
{
    /// <summary>
    /// Un salvataggio. Per la Fase 1 è una fotografia della partita (<see cref="phaseOne"/>).
    /// Per il gioco vecchio contiene come è nato il mondo (setup) e cosa ha fatto il giocatore (comandi): caricando,
    /// la simulazione rigioca tutto ed è identica. Il riassunto serve solo alla schermata titolo.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const string ModePhaseOne = "fase1";

        public int version = SaveSlots.CurrentVersion;
        /// <summary>Vuoto = gioco vecchio.</summary>
        public string mode;
        public PhaseOneState phaseOne;
        public SessionSetup setup;
        public List<Command> log = new List<Command>();
        public long steps;

        // Riassunto per lo slot.
        public string lordName;
        public string heroName;
        public string heroClass;
        public int heroLevel;
        public int day;
        public int era;
        public string savedAt;

        public bool IsPhaseOne => mode == ModePhaseOne;
        /// <summary>Si può ancora caricare con questa versione del gioco?</summary>
        public bool Playable => IsPhaseOne ? phaseOne != null && phaseOne.version == PhaseOneState.CurrentVersion : version == SaveSlots.CurrentVersion;
    }

    /// <summary>I 3 slot di salvataggio, file JSON in Application.persistentDataPath.</summary>
    public static class SaveSlots
    {
        public const int Count = 3;
        /// <summary>Il posto in più dove la Fase 1 si salva da sola: gli slot li scrive solo il giocatore.</summary>
        public const int Auto = -2;
        /// <summary>Cambia quando cambia la simulazione: i registri vecchi rigiocati darebbero un altro mondo.</summary>
        public const int CurrentVersion = 7;

        public static string PathFor(int slot) =>
            Path.Combine(Application.persistentDataPath, slot == Auto ? "fwp_fase1_auto.json" : $"fwp_slot{slot + 1}.json");

        public static SaveData Load(int slot)
        {
            try
            {
                var path = PathFor(slot);
                if (!File.Exists(path)) return null;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data == null || !data.IsPhaseOne && data.setup == null ? null : data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FWP] {Path.GetFileName(PathFor(slot))} illeggibile: {e.Message}");
                return null;
            }
        }

        public static void Save(int slot, Session session)
        {
            var sim = session.Sim;
            var s = sim.State;
            var hero = sim.PlayerWarlock;
            var data = new SaveData
            {
                setup = session.Setup,
                log = session.Log.ToList(),
                steps = sim.Steps,
                lordName = s.Player.Name,
                heroName = hero?.Name ?? "nessun patto",
                heroClass = hero?.Class.Name ?? "",
                heroLevel = hero?.Level ?? 0,
                day = s.Day,
                era = s.Era,
                savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
            };
            Write(slot, data);
        }

        /// <summary>La Fase 1: si scrive la partita com'è adesso.</summary>
        public static void Save(int slot, PhaseOneState state) => Write(slot, new SaveData
        {
            mode = SaveData.ModePhaseOne,
            phaseOne = state,
            lordName = "Tessitrice dei Sogni",
            heroName = "Fosco",
            heroClass = "Warlock",
            heroLevel = state.level,
            day = state.day,
            savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
        });

        private static void Write(int slot, SaveData data)
        {
            var path = PathFor(slot);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static void Delete(int slot)
        {
            var path = PathFor(slot);
            if (File.Exists(path)) File.Delete(path);
        }

        /// <summary>Lo slot salvato più di recente, o -1.</summary>
        public static int MostRecent()
        {
            var best = -1;
            var bestTime = DateTime.MinValue;
            for (var i = 0; i < Count; i++)
            {
                var path = PathFor(i);
                if (!File.Exists(path)) continue;
                var t = File.GetLastWriteTime(path);
                if (t > bestTime)
                {
                    bestTime = t;
                    best = i;
                }
            }
            return best;
        }
    }
}
