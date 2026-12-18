using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;

namespace FreeWarlockPacts.Core.Events
{
    public enum EventTone
    {
        Normal,
        Dark,
        Gold
    }

    /// <summary>
    /// Un fatto già deciso dalla simulazione. Il narratore (template o LLM) lo trasforma in prosa,
    /// ma non può cambiarne l'esito.
    /// </summary>
    public sealed class GameEvent
    {
        public int Id { get; }
        public int Day { get; }
        /// <summary>Chiave del tipo, in italiano: "partenza", "supplica", "sigillo"...</summary>
        public string Type { get; }
        public IReadOnlyList<Dictionary<string, object>> Heroes { get; }
        public IReadOnlyList<string> HeroIds { get; }
        public string RegionId { get; set; }
        public string RegionName { get; set; }
        public string LordId { get; set; }
        public Dictionary<string, object> Extra { get; } = new Dictionary<string, object>();
        public EventTone Tone { get; set; }
        /// <summary>Nascosto dalla Diffidenza: nel pannello eventi si vede "??".</summary>
        public bool Hidden { get; set; }
        /// <summary>Visibile solo nella cronaca del Lord del giocatore? (eventi dei rivali sono pubblici solo se in vista)</summary>
        public string Text { get; set; }

        public GameEvent(int id, int day, string type, IEnumerable<Hero> heroes, System.Func<Hero, Dictionary<string, object>> facts)
        {
            Id = id;
            Day = day;
            Type = type;
            var list = heroes?.Where(h => h != null).ToList() ?? new List<Hero>();
            Heroes = list.Select(facts).ToList();
            HeroIds = list.Select(h => h.Id).ToList();
        }

        public string Get(string key) => Extra.TryGetValue(key, out var v) ? v?.ToString() : null;

        /// <summary>Il pacchetto JSON per l'LLM, con chiavi in italiano come nel prototipo.</summary>
        public Dictionary<string, object> ToPacket()
        {
            var packet = new Dictionary<string, object>
            {
                ["giorno"] = Day,
                ["tipo"] = Type,
                ["eroi"] = Heroes
            };
            if (RegionName != null) packet["regione"] = RegionName;
            foreach (var kv in Extra) packet[kv.Key] = kv.Value;
            return packet;
        }

        public string ToJson(bool pretty = false) => Json.Serialize(ToPacket(), pretty);
    }
}
