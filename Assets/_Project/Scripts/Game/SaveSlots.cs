using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;

namespace FreeWarlockPacts.Game
{
    /// <summary>
    /// Un salvataggio. Non contiene il mondo: contiene come è nato (setup) e cosa ha fatto il giocatore (comandi).
    /// Caricando, la simulazione rigioca tutto ed è identica. Il riassunto serve solo alla schermata titolo.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = SaveSlots.CurrentVersion;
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
    }

    /// <summary>I 3 slot di salvataggio, file JSON in Application.persistentDataPath.</summary>
    public static class SaveSlots
    {
        public const int Count = 3;
        /// <summary>Cambia quando cambia la simulazione: i registri vecchi rigiocati darebbero un altro mondo.</summary>
        public const int CurrentVersion = 3;

        public static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, $"fwp_slot{slot + 1}.json");

        public static SaveData Load(int slot)
        {
            try
            {
                var path = PathFor(slot);
                if (!File.Exists(path)) return null;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data?.setup == null ? null : data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FWP] Slot {slot + 1} illeggibile: {e.Message}");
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
