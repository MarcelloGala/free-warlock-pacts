using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Events;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    public enum Relic
    {
        /// <summary>Altare delle offerte: +2 Potere al giorno per livello.</summary>
        Altare,
        /// <summary>Occhio insonne: le Suppliche aspettano più a lungo.</summary>
        Occhio,
        /// <summary>Sussurro rassicurante: la Diffidenza da abbandoni e revoche cresce la metà.</summary>
        Sussurro
    }

    public sealed class DeadRecord
    {
        public string Name { get; set; }
        public int Level { get; set; }
        public int Day { get; set; }
        public string LordId { get; set; }
        public string Cause { get; set; }
    }

    /// <summary>Lo stato completo di una partita. Niente Unity qui: si può salvare e testare.</summary>
    public sealed class GameState
    {
        public IRandom Random { get; }
        public Calendar Calendar { get; } = new Calendar();
        public WorldMap Map { get; }
        public List<Hero> Heroes { get; } = new List<Hero>();
        public List<DeadRecord> Dead { get; } = new List<DeadRecord>();
        public List<Party> Parties { get; } = new List<Party>();
        public List<Party> RecentlyFinished { get; } = new List<Party>();
        public List<Lord> Lords { get; }
        public Altar Altar { get; } = new Altar();
        public List<GameEvent> Events { get; } = new List<GameEvent>();
        public List<Crossing> Crossings { get; } = new List<Crossing>();
        public List<RelicQuest> RelicQuests { get; } = new List<RelicQuest>();
        /// <summary>Rifiuti in attesa del giudizio del giocatore (punire o perdonare).</summary>
        public List<Judgment> Judgments { get; } = new List<Judgment>();
        public List<Summoned> Summons { get; } = new List<Summoned>();
        public List<Siege> Sieges { get; } = new List<Siege>();
        /// <summary>Le trame dei Lord rivali contro il giocatore (attive e concluse).</summary>
        public List<RivalScheme> Schemes { get; } = new List<RivalScheme>();
        public List<BoonOffer> BoonOffers { get; } = new List<BoonOffer>();
        /// <summary>Signori, vescovi e mercanti: patti che non vanno all'avventura.</summary>
        public List<Notable> Notables { get; } = new List<Notable>();
        public List<ActiveWork> Works { get; } = new List<ActiveWork>();
        public List<Coalition> Coalitions { get; } = new List<Coalition>();
        /// <summary>Ricariche: "opera:lord", "favore:notabile", "pausa:notabile" → giorno.</summary>
        public Dictionary<string, int> Cooldowns { get; } = new Dictionary<string, int>();
        /// <summary>Legami tra personaggi (amicizia, rivalità, debiti, amore).</summary>
        public List<Bond> Bonds { get; } = new List<Bond>();
        /// <summary>Bivacchi in attesa del sussurro del Lord (al massimo uno).</summary>
        public List<Campfire> Campfires { get; } = new List<Campfire>();
        public int LastCampfireDay { get; set; }
        public int CampfiresHeld { get; set; }
        /// <summary>Argomenti già usati ai bivacchi (per non ripetersi).</summary>
        public List<string> TopicsSeen { get; } = new List<string>();
        public Dictionary<Relic, int> Relics { get; } = new Dictionary<Relic, int> { [Relic.Altare] = 0, [Relic.Occhio] = 0, [Relic.Sussurro] = 0 };
        public HeroFactory HeroFactory { get; }

        public int Era { get; set; } = 1;
        /// <summary>Rito Finale in corso: Lord, party e giorno di fine.</summary>
        public (string lordId, string partyId, int endDay)? Ritual { get; set; }
        /// <summary>Quante compagnie di Cacciatori sono state respinte durante il Rito in corso (il prezzo sale).</summary>
        public int RitualWards { get; set; }

        /// <summary>Compagnia osservata da vicino: il resto del mondo è fermo.</summary>
        public string FocusPartyId { get; set; }
        /// <summary>Mondo fermo (preghiera aperta, negozio, pausa manuale).</summary>
        public bool Paused { get; set; }
        /// <summary>In focus, la battaglia procede da sola invece che a passi.</summary>
        public bool AutoBattle { get; set; } = true;

        /// <summary>Ultimi giorni in cui due Lord si sono scontrati (per il limite di 1 ogni 10 giorni).</summary>
        public Dictionary<string, int> LastClashDay { get; } = new Dictionary<string, int>();
        /// <summary>I luoghi che il giocatore conosce (nebbia di guerra): dove sono passati i suoi, più i vicini lungo le strade.</summary>
        public HashSet<string> Discovered { get; } = new HashSet<string>();
        /// <summary>I luoghi dove i suoi sono stati davvero (di questi si conoscono anche i vicini).</summary>
        public HashSet<string> Visited { get; } = new HashSet<string>();
        public Dictionary<string, int> LastHuntDay { get; } = new Dictionary<string, int>();

        private int _nextId = 1;

        /// <summary>Modalità Racconto: solo le compagnie con un warlock partono; la Presa parte bassa.</summary>
        public bool Story { get; set; }

        /// <param name="activeLordIds">Se dato, solo questi Lord sono in gioco (il giocatore va incluso).</param>
        public GameState(int seed, string playerLordId = LordCatalog.Tessitrice, ICollection<string> activeLordIds = null, WorldMap map = null)
        {
            Random = new SeededRandom(seed);
            Map = map ?? WorldMap.CreateDefault();
            Lords = LordCatalog.CreateAll();
            if (activeLordIds != null) Lords.RemoveAll(l => !activeLordIds.Contains(l.Id));
            HeroFactory = new HeroFactory(Random);
            foreach (var l in Lords) l.IsPlayer = l.Id == playerLordId;
        }

        public string NewId(string prefix) => prefix + _nextId++;
        public int NextEventId() => _nextId++;

        public Lord Player => Lords.First(l => l.IsPlayer);
        public IEnumerable<Lord> Rivals => Lords.Where(l => !l.IsPlayer);
        public Lord Lord(string id) => id == null ? null : Lords.FirstOrDefault(l => l.Id == id);
        public Hero Hero(string id) => id == null ? null : Heroes.FirstOrDefault(h => h.Id == id);
        public Party Party(string id) => id == null ? null : Parties.FirstOrDefault(p => p.Id == id);
        public Region Region(string id) => Map.Get(id);
        public Crossing Crossing(string id) => Crossings.FirstOrDefault(c => c.Id == id);
        public RelicQuest RelicQuest(string id) => RelicQuests.FirstOrDefault(q => q.Id == id);
        public Judgment Judgment(string id) => Judgments.FirstOrDefault(j => j.Id == id);

        public IEnumerable<Hero> Alive => Heroes.Where(h => h.Alive);
        public IEnumerable<Hero> WarlocksOf(string lordId) => Alive.Where(h => h.Pact != null && !h.IsHunter && h.Pact.LordId == lordId);
        public IEnumerable<Hero> Members(Party p) => p.MemberIds.Select(Hero).Where(h => h != null && h.Alive);
        public IEnumerable<Hero> Standing(Party p) => Members(p).Where(h => h.CanFight);
        public int Day => Calendar.Day;
        public bool WorldFrozen => Paused || FocusPartyId != null;
    }
}
