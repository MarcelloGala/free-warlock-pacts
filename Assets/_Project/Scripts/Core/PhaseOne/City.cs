using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>La città conquistata: cosa c'è di nuovo, a cosa lavorano, dov'è la carovana. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class CityState
    {
        /// <summary>Le opere finite (<see cref="Work.Id"/>), nell'ordine in cui le hanno fatte.</summary>
        public List<string> built = new List<string>();
        /// <summary>Quella a cui lavorano (vuoto = nessuna), e da quando: in ore dall'inizio della partita (<see cref="Clock.Now"/>). Spostare avanti l'ora equivale a una pausa.</summary>
        public string building = "";
        public float startedAt;
        public CaravanState caravan = new CaravanState();
        /// <summary>Le città a cui la carovana è già arrivata, dalla visita più vecchia alla più recente.</summary>
        public List<string> reached = new List<string>();
        /// <summary>Dove c'è un pacco che aspetta il gruppo.</summary>
        public List<string> parcels = new List<string>();
    }

    /// <summary>Il viaggio della carovana.</summary>
    [Serializable]
    public sealed class CaravanState
    {
        /// <summary>La strada da casa alla città; vuota = è ferma a casa.</summary>
        public List<string> route = new List<string>();
        /// <summary>Sta tornando.</summary>
        public bool back;
        /// <summary>Quando ha cominciato questo pezzo di viaggio (a casa: da quando può ripartire), e a quanta strada da casa era.</summary>
        public float since, from;
        /// <summary>Per strada la derubano: si sa solo quando succede.</summary>
        public bool robbed;
        /// <summary>Dove l'ha mandata il giocatore la prossima volta; vuoto = sceglie chi la guida.</summary>
        public string next = "";
        public int trips;
    }

    /// <summary>Un'opera che gli abitanti possono costruire.</summary>
    public sealed class Work
    {
        public string Id, Name, Effect, Done;
        /// <summary>Quanto Potere costa, e quanti giorni ci lavorano.</summary>
        public int Cost, Days;
        /// <summary>L'opera che serve prima, o null.</summary>
        public string Needs;
    }

    /// <summary>
    /// Governare Gormash, dopo averla presa. Il giocatore sceglie un'opera e la paga in Potere; gli abitanti ci lavorano per giorni, una alla volta, e
    /// credono che l'idea sia loro. Con la stalla parte una carovana, che cammina davvero sulla mappa: porta nelle città le coperte di Gormash, e chi
    /// ci dorme sotto sogna la Tessitrice. Tutto segue l'orologio della partita, ovunque sia il gruppo.
    /// </summary>
    public static class City
    {
        public const string Stable = "stalla", Mill = "filanda", Tower = "torre", Garden = "orto", Shrine = "tela", Den = "covo";

        public static readonly IReadOnlyList<Work> Works = new[]
        {
            new Work
            {
                Id = Stable, Name = "Stalla delle carovane", Cost = 8, Days = 4, Effect = "Parte una carovana: 1 Potere per ogni giorno di strada, quando arriva.",
                Done = "A Gormash la stalla delle carovane è finita. Tutti ricordano di averla sempre voluta"
            },
            new Work
            {
                Id = Mill, Name = "Filanda", Cost = 15, Days = 6, Effect = "Il nido rende 1 Potere in più al giorno, la carovana 2 in più a viaggio.",
                Done = "A Gormash la filanda è finita. Tessono coperte, e nessuno chiede da dove arrivi il filo"
            },
            new Work
            {
                Id = Garden, Name = "Orto dei semplici", Cost = 8, Days = 3, Needs = Stable, Effect = "La carovana lascia due pozioni al gruppo in ogni città a cui arriva.",
                Done = "A Gormash l’orto dei semplici è pronto. L’erborista ci parla, e giura che qualcosa risponde"
            },
            new Work
            {
                Id = Tower, Name = "Torre di guardia", Cost = 12, Days = 5, Needs = Stable, Effect = "La carovana viaggia con la scorta: non la deruba più nessuno.",
                Done = "A Gormash la torre di guardia è in piedi. Le sentinelle non si addormentano mai, e la mattina non se ne ricordano"
            },
            new Work
            {
                Id = Shrine, Name = "Santuario della Tela", Cost = 30, Days = 9, Needs = Mill, Effect = "Il nido rende 1 Potere in più al giorno.",
                Done = "A Gormash il vecchio santuario ha di nuovo un tetto. È di seta, e nessuno ha visto chi l’ha tessuto"
            },
            new Work
            {
                Id = Den, Name = "Covo", Cost = 12, Days = 5, Needs = Stable, Effect = "Nei tuoi nidi puoi deporre soldati, e più avanti un ariete.",
                Done = "A Gormash il covo è finito. Sembra una cantina, e chi ci scende per il vino risale con l’acqua e non se ne accorge"
            }
        };

        public static Work Find(string id) => Works.FirstOrDefault(w => w.Id == id);

        /// <summary>Tra quante città vicine si sceglie dove mandare la carovana.</summary>
        public const int Reachable = 4;
        /// <summary>Quante ore la carovana resta ferma tra un viaggio e l'altro, a casa e in città.</summary>
        public const float Stop = 12;
        /// <summary>Quanto è facile che la derubino, senza la torre.</summary>
        public const float Robbery = 0.25f;
        public const int Potions = 2, Blankets = 2;

        /// <summary>Quanto Potere manca, a parole.</summary>
        internal static string Short(int missing) => missing == 1 ? "Ti manca 1 di Potere." : $"Ti mancano {missing} di Potere.";

        /// <summary>Gormash è della patrona, e si può governare.</summary>
        public static bool Open(PhaseOneState s) => s.Has(Conquest.Finished);
        public static bool Has(PhaseOneState s, string work) => s.city.built.Contains(work);

        // ---------------------------------------------------------------- le opere

        /// <summary>Perché quest'opera adesso non si può ordinare; null se si può.</summary>
        public static string WhyNot(PhaseOneState s, Work w) =>
            !Open(s) ? "Gormash non è ancora tua."
            : Has(s, w.Id) ? "È finita."
            : s.city.building == w.Id ? "Ci stanno lavorando."
            : w.Needs != null && !Has(s, w.Needs) ? $"Prima serve: {Find(w.Needs).Name.ToLowerInvariant()}."
            : Rite.Busy(s) ? "C’è il rito: le opere aspettano."
            : s.city.building.Length > 0 ? "Finiscono prima l’altro lavoro."
            : s.power < w.Cost ? Short(w.Cost - s.power)
            : null;

        /// <summary>Il giocatore paga, gli abitanti cominciano. Falso se non si può.</summary>
        public static bool Order(PhaseOneState s, string id)
        {
            var w = Find(id);
            if (w == null || WhyNot(s, w) != null) return false;
            s.power -= w.Cost;
            (s.city.building, s.city.startedAt) = (id, Clock.Now(s));
            return true;
        }

        private static float DoneAt(PhaseOneState s) => s.city.startedAt + Find(s.city.building).Days * 24;

        /// <summary>A che punto è il lavoro in corso, da 0 a 1.</summary>
        public static float Progress(PhaseOneState s) =>
            s.city.building.Length == 0 ? 0 : Math.Max(0, Math.Min(1, (Clock.Now(s) - s.city.startedAt) / (Find(s.city.building).Days * 24)));

        /// <summary>Quanto manca alla fine del lavoro, a parole.</summary>
        public static string TimeLeft(PhaseOneState s) => s.city.building.Length == 0 ? "" : Span(DoneAt(s) - Clock.Now(s));

        /// <summary>Ore, a parole: "3 giorni", "5 ore".</summary>
        internal static string Span(float hours)
        {
            var h = Math.Max(1, (int)Math.Ceiling(hours));
            var days = (int)Math.Round(h / 24f);
            return h == 1 ? "un’ora" : h < 24 ? $"{h} ore" : days == 1 ? "un giorno" : $"{days} giorni";
        }

        // ---------------------------------------------------------------- la carovana

        /// <summary>Le città a cui può andare, dalla più vicina.</summary>
        public static List<Region> Targets(WorldMap map) => (_near.map == map ? _near : _near = (map, Nearest(map))).cities;

        private static (WorldMap map, List<Region> cities) _near;

        private static List<Region> Nearest(WorldMap map) => map.Regions.Where(WorldTrip.IsCity).Select(r => (r, way: map.Path(WorldTrip.Home, r.Id)))
            .Where(x => x.way.Count > 1 && !BySea(map, x.way)).OrderBy(x => map.PathLength(x.way)).ThenBy(x => x.r.Id, StringComparer.Ordinal).Take(Reachable).Select(x => x.r).ToList();

        internal static bool BySea(WorldMap map, List<string> way) => way.Skip(1).Where((id, i) => map.IsSeaRoad(way[i], id)).Any();

        private static float Hours(WorldMap map, List<string> way) => map.PathLength(way) / WorldTrip.UnitsPerHour;

        /// <summary>Quanto Potere porta un viaggio fino a quella città.</summary>
        public static int Gain(PhaseOneState s, WorldMap map, string city) => Math.Max(1, (int)Math.Round(Hours(map, map.Path(WorldTrip.Home, city)) / 24)) + (Has(s, Mill) ? Blankets : 0);

        /// <summary>Quanto ci mette ad arrivarci, a parole.</summary>
        public static string Journey(WorldMap map, string city) => Span(Hours(map, map.Path(WorldTrip.Home, city)));

        /// <summary>Il giocatore dice dove andare la prossima volta. Ridirlo lascia scegliere di nuovo a chi la guida.</summary>
        public static void Send(PhaseOneState s, WorldMap map, string city)
        {
            if (Targets(map).Any(r => r.Id == city)) s.city.caravan.next = s.city.caravan.next == city ? "" : city;
        }

        /// <summary>Prima le città mai viste, dalla più vicina; poi quella dove non vanno da più tempo.</summary>
        private static string Choose(PhaseOneState s, WorldMap map)
        {
            var all = Targets(map).Select(r => r.Id).ToList();
            return all.Contains(s.city.caravan.next) ? s.city.caravan.next : all.FirstOrDefault(id => !s.city.reached.Contains(id)) ?? s.city.reached.FirstOrDefault(all.Contains);
        }

        public static bool Travelling(PhaseOneState s) => s.city.caravan.route.Count > 1;

        /// <summary>A quanta strada da casa è adesso.</summary>
        private static float Walked(PhaseOneState s, WorldMap map)
        {
            var c = s.city.caravan;
            var gone = Math.Max(0, Clock.Now(s) - c.since) * WorldTrip.UnitsPerHour;
            return c.back ? Math.Max(0, c.from - gone) : Math.Min(map.PathLength(c.route), gone);
        }

        /// <summary>Dov'è sulla mappa, e verso quale luogo della sua strada cammina.</summary>
        public static (float x, float y, int stop) Position(PhaseOneState s, WorldMap map) => WorldTrip.Along(map, s.city.caravan.route, Walked(s, map));

        /// <summary>È arrivata, e per ora sta ferma lì.</summary>
        public static bool Resting(PhaseOneState s) => s.city.caravan.back && Clock.Now(s) < s.city.caravan.since;

        /// <summary>Cosa fa la carovana, in una frase.</summary>
        public static string Caravan(PhaseOneState s, WorldMap map)
        {
            if (!Has(s, Stable)) return "Nessuna carovana: serve una stalla.";
            var c = s.city.caravan;
            if (!Travelling(s)) return "La carovana è a casa. Riparte tra " + Span(c.since - Clock.Now(s)) + ".";
            var name = map.Get(c.route[c.route.Count - 1]).Name;
            if (Resting(s)) return $"La carovana è ferma a {name}: vende coperte, e fa dormire la gente.";
            var left = c.back ? Walked(s, map) : map.PathLength(c.route) - Walked(s, map);
            return c.back ? $"La carovana torna a casa. Arriva tra {Span(left / WorldTrip.UnitsPerHour)}." : $"La carovana va a {name}. Arriva tra {Span(left / WorldTrip.UnitsPerHour)}.";
        }

        // ---------------------------------------------------------------- il tempo passa

        /// <summary>
        /// Porta la città all'ora di adesso: finiscono i lavori, la carovana parte, arriva e torna. Rende quello che è successo, una riga per fatto.
        /// Se è passato molto tempo tutto insieme (uno scontro, un riposo) recupera ogni cosa nell'ordine giusto.
        /// </summary>
        public static List<string> Tick(PhaseOneState s, WorldMap map)
        {
            var told = new List<string>();
            if (!Open(s)) return told;
            var now = Clock.Now(s);
            // Il rito viene prima: finché dura sposta avanti le opere.
            Rite.Tick(s, map, told);
            Scouts.Tick(s, map, told);
            Army.Tick(s, map, told);
            Siege.Tick(s, map, told);
            Hunt.Tick(s, map, told);
            Upkeep.Tick(s, map, told);
            Squatters.Tick(s, map, told);
            Partings.Tick(s, told);
            Joint.Tick(s);
            if (s.city.building.Length > 0 && now >= DoneAt(s))
            {
                var w = Find(s.city.building);
                // I giorni prima della fine rendono come prima.
                Nest.Collect(s);
                if (w.Id == Stable) s.city.caravan.since = DoneAt(s) + Stop;
                s.city.built.Add(w.Id);
                s.city.building = "";
                told.Add(w.Done);
            }
            Nest.Collect(s);
            while (Has(s, Stable) && Step(s, map, now, told))
            {
            }
            Collect(s, map, told);
            s.notes.AddRange(told);
            return told;
        }

        /// <summary>Il prossimo fatto della carovana, se è già ora. Falso se non succede ancora niente.</summary>
        private static bool Step(PhaseOneState s, WorldMap map, float now, List<string> told)
        {
            var c = s.city.caravan;
            if (!Travelling(s))
            {
                if (now < c.since || !(Choose(s, map) is { } to)) return false;
                c.route = map.Path(WorldTrip.Home, to);
                (c.back, c.from, c.next) = (false, 0, "");
                c.robbed = !Has(s, Tower) && !Army.Escorted(s) && s.dice.NextDouble() < Robbery;
                if (c.trips++ == 0) told.Add($"La prima carovana di Gormash è partita per {map.Get(to).Name}");
                return true;
            }
            var length = map.PathLength(c.route);
            var city = c.route[c.route.Count - 1];
            if (c.back)
            {
                var home = c.since + c.from / WorldTrip.UnitsPerHour;
                if (now < home) return false;
                c.route.Clear();
                (c.back, c.robbed, c.since) = (false, false, home + Stop);
                return true;
            }
            var reach = c.robbed ? length / 2 : length;
            var then = c.since + reach / WorldTrip.UnitsPerHour;
            if (now < then) return false;
            (c.back, c.from) = (true, reach);
            if (c.robbed)
            {
                c.since = then;
                told.Add($"Hanno derubato la carovana di Gormash sulla strada per {map.Get(city).Name}. Torna a casa vuota");
                return true;
            }
            c.since = then + Stop;
            var gain = Gain(s, map, city);
            s.power += gain;
            told.Add(s.city.reached.Remove(city) ? $"La carovana è arrivata a {map.Get(city).Name}: {gain} di Potere" : $"Le coperte di Gormash sono arrivate a {map.Get(city).Name}. Stanotte qualcuno ti sogna, e ti porta {gain} di Potere");
            s.city.reached.Add(city);
            if (Has(s, Garden) && !s.city.parcels.Contains(city)) s.city.parcels.Add(city);
            return true;
        }

        /// <summary>Il gruppo è in una città dove la carovana ha lasciato un pacco.</summary>
        private static void Collect(PhaseOneState s, WorldMap map, List<string> told)
        {
            if (!s.InWorld || s.world.target.Length > 0 || !s.city.parcels.Contains(s.world.at)) return;
            var got = 0;
            while (got < Potions && s.Give(Items.Potion)) got++;
            if (got == 0) return;
            s.city.parcels.Remove(s.world.at);
            told.Add($"A {map.Get(s.world.at).Name} c’era un pacco da Gormash: {(got == 1 ? "una pozione" : got + " pozioni")}. Fosco non sa chi ringraziare");
        }

        // ---------------------------------------------------------------- riassunti

        public static string Summary(PhaseOneState s) => $"Il nido rende {Nest.PerDay(s)} di Potere al giorno.";

        /// <summary>Cosa si legge nelle notizie.</summary>
        public static JournalEntry News(PhaseOneState s, WorldMap map) =>
            new JournalEntry("Gormash", s.city.building.Length > 0 ? $"{Find(s.city.building).Name}: ancora {TimeLeft(s)}." : s.city.built.Count < Works.Count ? "Nessuno sta costruendo niente. Clicca Gormash sulla mappa per scegliere un’opera." : null,
                Has(s, Stable) ? Caravan(s, map) : null, s.rite.phase.Length > 0 ? Rite.Status(s, map) : null, Upkeep.Report(s));
    }
}
