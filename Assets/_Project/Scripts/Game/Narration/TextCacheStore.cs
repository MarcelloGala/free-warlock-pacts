using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.Narration;
using UnityEngine;

namespace FreeWarlockPacts.Game.Narration
{
    /// <summary>
    /// Salva su disco i testi del narratore integrato, così si scrivono una volta sola.
    /// Carte ed evocazioni sono uguali in ogni partita (file comune); eroi, reliquie e missioni dipendono dal mondo (file dello slot).
    /// </summary>
    public static class TextCacheStore
    {
        [Serializable]
        private sealed class Data
        {
            public List<string> keys = new List<string>();
            public List<string> texts = new List<string>();
        }

        private static readonly string[] SharedPrefixes = { "carta:", "evocazione:" };
        private static bool Shared(string key) => SharedPrefixes.Any(key.StartsWith);

        private static string SharedPath => Path.Combine(Application.persistentDataPath, "fwp_narratore_comune.json");
        private static string SlotPath(int slot) => Path.Combine(Application.persistentDataPath, $"fwp_slot{slot + 1}_narratore.json");

        public static void Load(int slot, TextCache cache)
        {
            Read(SharedPath, cache);
            if (slot >= 0) Read(SlotPath(slot), cache);
            cache.Dirty = false;
        }

        public static void Save(int slot, TextCache cache)
        {
            if (!cache.Dirty) return;
            try
            {
                Write(SharedPath, cache.Entries.Where(kv => Shared(kv.Key)));
                if (slot >= 0) Write(SlotPath(slot), cache.Entries.Where(kv => !Shared(kv.Key)));
                cache.Dirty = false;
            }
            catch (Exception e) { Debug.LogWarning("[FWP] Testi del narratore non salvati: " + e.Message); }
        }

        /// <summary>Con lo slot se ne vanno anche i testi di quel mondo.</summary>
        public static void Delete(int slot)
        {
            if (File.Exists(SlotPath(slot))) File.Delete(SlotPath(slot));
        }

        private static void Read(string path, TextCache cache)
        {
            try
            {
                if (!File.Exists(path)) return;
                var data = JsonUtility.FromJson<Data>(File.ReadAllText(path));
                if (data == null) return;
                cache.Load(data.keys.Zip(data.texts, (k, t) => new KeyValuePair<string, string>(k, t)));
            }
            catch (Exception e) { Debug.LogWarning("[FWP] Testi del narratore illeggibili: " + e.Message); }
        }

        private static void Write(string path, IEnumerable<KeyValuePair<string, string>> entries)
        {
            var data = new Data();
            foreach (var kv in entries)
            {
                data.keys.Add(kv.Key);
                data.texts.Add(kv.Value);
            }
            File.WriteAllText(path, JsonUtility.ToJson(data));
        }
    }
}
