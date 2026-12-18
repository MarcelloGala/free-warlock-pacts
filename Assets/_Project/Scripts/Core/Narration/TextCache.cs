using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Narration
{
    /// <summary>
    /// Testi del narratore integrato scritti una volta sola (descrizioni di carte, reliquie, evocazioni, schede).
    /// Non fa parte del mondo: il gioco lo salva in un file suo, così il modello non riscrive le stesse cose.
    /// </summary>
    public sealed class TextCache
    {
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();
        private readonly HashSet<string> _asked = new HashSet<string>();

        public IReadOnlyDictionary<string, string> Entries => _texts;
        /// <summary>Ci sono testi nuovi da salvare.</summary>
        public bool Dirty { get; set; }

        public string Get(string key) => key != null && _texts.TryGetValue(key, out var t) ? t : null;

        public void Set(string key, string text)
        {
            _texts[key] = text;
            Dirty = true;
        }

        /// <summary>Segna la richiesta come partita. False se era già in corso.</summary>
        public bool TryAsk(string key) => _asked.Add(key);
        public void Forget(string key) => _asked.Remove(key);

        public void Load(IEnumerable<KeyValuePair<string, string>> entries)
        {
            foreach (var kv in entries) _texts[kv.Key] = kv.Value;
        }
    }
}
