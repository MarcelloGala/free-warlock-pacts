using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.Prayers
{
    /// <summary>
    /// La coda delle preghiere al Lord del giocatore, con le candele che si consumano.
    /// Una candela spenta vale come "Taci".
    /// </summary>
    public sealed class Altar
    {
        private readonly List<Prayer> _open = new List<Prayer>();

        public IReadOnlyList<Prayer> Open => _open;
        public int MaxOpen { get; set; } = PrayerRules.MaxOpenPrayers;

        /// <summary>Aggiunge una preghiera. Ritorna quelle più vecchie spente per far posto (le Suppliche hanno la precedenza).</summary>
        public List<Prayer> Add(Prayer prayer)
        {
            _open.Add(prayer);
            var expired = new List<Prayer>();
            // Le scelte di livello non contano: al massimo una per warlock, e non spengono le altre.
            while (_open.Count(p => p.Type != PrayerType.Crescita) > MaxOpen)
            {
                var oldest = _open.Where(p => !p.Urgent && p.Type != PrayerType.Crescita).OrderBy(p => p.CandleLeft).FirstOrDefault()
                             ?? _open.First(p => p.Type != PrayerType.Crescita);
                _open.Remove(oldest);
                expired.Add(oldest);
            }
            return expired;
        }

        /// <summary>Consuma le candele. Ritorna le preghiere che si sono spente.</summary>
        public List<Prayer> Burn(long ticks = 1)
        {
            var expired = new List<Prayer>();
            foreach (var p in _open.ToList())
            {
                p.CandleLeft -= ticks;
                if (p.CandleLeft > 0) continue;
                _open.Remove(p);
                expired.Add(p);
            }
            return expired;
        }

        public bool Remove(Prayer prayer) => _open.Remove(prayer);

        public Prayer Find(string id) => _open.FirstOrDefault(p => p.Id == id);

        public bool HasPending(string heroId, PrayerType type) => _open.Any(p => p.HeroId == heroId && p.Type == type);

        public void RemoveAllFor(string heroId) => _open.RemoveAll(p => p.HeroId == heroId);
    }
}
