using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le città maggiori: gli stessi dodici edifici, ma ogni città ha la sua pianta, la sua gente e la sua scena (tools/luoghi/sorgente/piante.js e
    /// metropoli.js; le porte arrivano da lì, in CityMap.Plans.cs). Ogni edificio dice per quali abitudini va bene, e in quelli chiusi si entra.
    /// </summary>
    public static partial class CityMap
    {
        /// <summary>Com'è fatta una città: di che gente è, da dove si entra, fin dove si cammina e dove sono le porte.</summary>
        private sealed class Plan
        {
            public readonly string People;
            public readonly Spot Gate;
            public readonly float West, East;
            public readonly Dictionary<string, Spot> Doors;

            public Plan(string people, Spot gate, float west, float east, Dictionary<string, Spot> doors) => (People, Gate, West, East, Doors) = (people, gate, west, east, doors);
        }

        /// <summary>Gli edifici che ci sono in ogni città. Dove sta la porta lo dice la pianta.</summary>
        private static readonly TownPlace[] Kinds =
        {
            TownMap.Place("biblioteca", "Biblioteca", "in biblioteca", Use.Books, 0, 0, 6, 4.9f, 0, 5, 9.5f),
            TownMap.Place("tempio", "Tempio", "al tempio", Use.Prayer | Use.Books, 0, 0, 7, 5.2f, 0, 5, 10),
            TownMap.Place("terme", "Terme", "alle terme", Use.Bath, 0, 0, 5, 3.6f, 0, 5, 9.5f),
            TownMap.Place("teatro", "Teatro", "a teatro", Use.Stage, 0, 0, 6, 5.2f, 0, 5, 9.5f, true),
            TownMap.Place("speziale", "Speziale", "dallo speziale", Use.Potions, 0, 0, 5, 3.9f, 0, 4.6f, 9),
            TownMap.Place("gilda", "Gilda", "alla gilda", Use.Board, 0, 0, 4, 3, 0, 4.6f, 9),
            TownMap.Place("armaiolo", "Fabbro", "dal fabbro", Use.Arms, 0, 0, 4.6f, 3.5f, 0, 4.6f, 9),
            TownMap.Place("mercato", "Mercato", "al mercato", Use.Trade, 0, 0, 3.6f, 2.9f, 0, 4.8f, 9, true),
            TownMap.Place("osteria", "Locanda", "in locanda", Use.Table, 0, 0, 6, 4.6f, 0, 4.6f, 9),
            TownMap.Place("bisca", "Bisca", "alla bisca", Use.Games, 0, 0, 4.6f, 3.6f, 0, 4.6f, 9),
            TownMap.Place("cortile", "Cortile d’armi", "al cortile d’armi", Use.Training, 0, 0, 3, 2.6f, 0, 4.6f, 9, true),
            TownMap.Place("giardino", "Giardino", "in giardino", Use.Green, 0, 0, 3, 2.4f, 0, 4.6f, 9, true)
        };

        /// <summary>Le città che hanno una pianta, e i nomi dei loro edifici.</summary>
        public static IEnumerable<string> Towns => Plans.Keys;
        public static IEnumerable<(string id, string name)> Names => Kinds.Select(k => (k.Id, k.Name));

        /// <summary>Quanto è grande la scena di una città, per chi ci cammina e per i segni a terra.</summary>
        public static readonly Area Ground = new Area(-21, 21, -8, 9.4f);

        // ---------------------------------------------------------------- scene

        private const string City = "citta-";

        private static bool Village(string town) => town == WorldTrip.Home;
        /// <summary>Una città nuova sulla mappa che non ha ancora la sua pianta prende in prestito la prima.</summary>
        private static string Known(string town) => Plans.ContainsKey(town) ? town : Plans.Keys.First();

        /// <summary>Il file della scena, in Resources/Luoghi.</summary>
        public static string SceneOf(string town) => Village(town) ? "gormash" : City + Known(town);
        /// <summary>Questa scena è una città vista da fuori.</summary>
        public static bool IsCity(string scene) => scene.StartsWith(City, StringComparison.Ordinal);

        /// <summary>L'interno di un edificio, com'è in questa città; null se è all'aperto. Le stanze sono le stesse, i colori e il segno al muro no.</summary>
        public static string RoomOf(string town, string place)
        {
            if (Village(town)) return TownRooms.Find(place)?.Id;
            return Find(town, place) is { Open: false } ? (place == "osteria" ? "locanda" : place) + "@" + Known(town) : null;
        }

        /// <summary>Che stanza è, senza la città in cui si trova: "tempio@altamura" è un tempio.</summary>
        public static string KindOf(string scene)
        {
            var at = scene.IndexOf('@');
            return at < 0 ? scene : scene.Substring(0, at);
        }

        /// <summary>In quale città è una scena, che sia per strada o in una stanza; null per i luoghi che non sono di una città.</summary>
        public static string TownOf(string scene)
        {
            var at = scene.IndexOf('@');
            if (at >= 0) return scene.Substring(at + 1);
            if (IsCity(scene)) return scene.Substring(City.Length);
            return scene == "gormash" || TownRooms.Find(scene) != null ? WorldTrip.Home : null;
        }

        public static IEnumerable<string> Peoples => Plans.Values.Select(p => p.People).Distinct();
        /// <summary>Di che gente è una città: "nani", "elfi"... Gormash è di orchi.</summary>
        public static string PeopleOf(string town) => Village(town) ? "orchi" : Plans[Known(town)].People;

        // ---------------------------------------------------------------- Gormash o una città qualsiasi

        private static readonly Dictionary<string, (IReadOnlyList<TownPlace> places, TownMap map)> Built = new Dictionary<string, (IReadOnlyList<TownPlace>, TownMap)>();

        private static (IReadOnlyList<TownPlace> places, TownMap map) Of(string town)
        {
            if (Village(town)) return (TownMap.Places, TownMap.Town);
            town = Known(town);
            lock (Built)
            {
                if (Built.TryGetValue(town, out var b)) return b;
                var plan = Plans[town];
                var places = Kinds.Select(k => k.At(plan.Doors[k.Id])).ToList();
                return Built[town] = (places, TownMap.Flat(City + town, new Area(plan.West, plan.East, -7.4f, 8.9f)));
            }
        }

        public static IReadOnlyList<TownPlace> PlacesOf(string town) => Of(town).places;
        public static TownMap MapOf(string town) => Of(town).map;
        /// <summary>Un edificio di questa città, o null.</summary>
        public static TownPlace Find(string town, string id) => PlacesOf(town).FirstOrDefault(p => p.Id == id);
        /// <summary>Dove dormono, e dove si ritrovano la sera.</summary>
        public static TownPlace Inn(string town) => PlacesOf(town).First(p => p.Uses.HasFlag(Use.Table));
        /// <summary>Da dove si entra in città.</summary>
        public static Spot GateOf(string town) => Village(town) ? new Spot(17.4f, 1.5f) : Plans[Known(town)].Gate;

        // ---------------------------------------------------------------- quanto ci si mette

        /// <summary>A che velocità si cammina in città, in passi al secondo a 1x.</summary>
        public const float Pace = 2.5f;

        private static readonly Dictionary<string, List<Spot>> Ways = new Dictionary<string, List<Spot>>();

        /// <summary>La strada da un edificio a un altro; da un nome vuoto si parte dalla porta della città.</summary>
        public static List<Spot> Way(string town, string from, string to)
        {
            var key = SceneOf(town) + from + ">" + to;
            lock (Ways)
            {
                if (Ways.TryGetValue(key, out var way)) return way;
                Spot a = Find(town, from)?.Door ?? GateOf(town), b = Find(town, to).Door;
                way = from == to ? new List<Spot> { b } : MapOf(town).Path(a, b);
                if (way.Count == 0) way = new List<Spot> { a, b };
                way = way.Prepend(a).ToList();
                return Ways[key] = way;
            }
        }

        /// <summary>Quante ore di strada ci sono tra due edifici.</summary>
        public static float Walk(string town, string from, string to)
        {
            var way = Way(town, from, to);
            float l = 0;
            for (var i = 1; i < way.Count; i++) l += way[i - 1].To(way[i]);
            return l / Pace / Timing.TownHour;
        }
    }
}
