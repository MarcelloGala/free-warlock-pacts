using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le città maggiori: una scena sola per tutte, con dodici edifici attorno a una piazza (tools/luoghi/sorgente/metropoli.js). Ogni edificio
    /// dice per quali abitudini va bene. Se se ne sposta uno va spostato anche nella scena.
    /// </summary>
    public static class CityMap
    {
        /// <summary>Il file della scena, in Resources/Luoghi.</summary>
        public const string Scene = "citta";

        public static readonly IReadOnlyList<TownPlace> Places = new[]
        {
            TownMap.Place("biblioteca", "Biblioteca", "in biblioteca", Use.Books, -13, -6.5f, 6, 4.9f, 0, 5, 9.5f),
            TownMap.Place("tempio", "Tempio", "al tempio", Use.Prayer | Use.Books, -4, -6, 7, 5.2f, 0, 5, 10),
            TownMap.Place("terme", "Terme", "alle terme", Use.Bath, 4, -6.7f, 5, 3.6f, 0, 5, 9.5f),
            TownMap.Place("teatro", "Teatro", "a teatro", Use.Stage, 14, -6.5f, 6, 5.2f, 0, 5, 9.5f, true),
            TownMap.Place("speziale", "Speziale", "dallo speziale", Use.Potions, -14.6f, -0.8f, 5, 3.9f, 0, 4.6f, 9),
            TownMap.Place("gilda", "Bacheca della gilda", "alla bacheca", Use.Board, -5.6f, -0.5f, 4, 3, 0, 4.6f, 9, true),
            TownMap.Place("armaiolo", "Fabbro", "dal fabbro", Use.Arms, 12.5f, -0.6f, 4.6f, 3.5f, 0, 4.6f, 9, true),
            TownMap.Place("mercato", "Mercato", "al mercato", Use.Trade, 6, -3.3f, 3.6f, 2.9f, 0, 4.8f, 9, true),
            TownMap.Place("osteria", "Locanda", "in locanda", Use.Table, -13, 7.3f, 6, 4.6f, 0, 4.6f, 9),
            TownMap.Place("bisca", "Bisca", "alla bisca", Use.Games, -4.9f, 7.4f, 4.6f, 3.6f, 0, 4.6f, 9),
            TownMap.Place("cortile", "Cortile d’armi", "al cortile d’armi", Use.Training, 4.6f, 5, 3, 2.6f, 0, 4.6f, 9, true),
            TownMap.Place("giardino", "Giardino", "in giardino", Use.Green, 11.4f, 6.7f, 3, 2.4f, 0, 4.6f, 9, true)
        };

        /// <summary>Da dove si entra in città.</summary>
        public static readonly Spot Gate = new Spot(-0.5f, 8.6f);

        public static readonly TownMap Map = TownMap.Flat(Scene, new Area(-17.4f, 17.4f, -7.4f, 8.9f));

        // ---------------------------------------------------------------- Gormash o una città qualsiasi

        private static bool Village(string town) => town == WorldTrip.Home;

        public static string SceneOf(string town) => Village(town) ? "gormash" : Scene;
        public static IReadOnlyList<TownPlace> PlacesOf(string town) => Village(town) ? TownMap.Places : Places;
        public static TownMap MapOf(string town) => Village(town) ? TownMap.Town : Map;
        /// <summary>Un edificio, per nome: quelli della città e quelli di Gormash non si chiamano mai uguale.</summary>
        public static TownPlace Find(string id) => Places.FirstOrDefault(p => p.Id == id) ?? TownMap.Places.FirstOrDefault(p => p.Id == id);
        /// <summary>Dove dormono, e dove si ritrovano la sera.</summary>
        public static TownPlace Inn(string town) => PlacesOf(town).First(p => p.Uses.HasFlag(Use.Table));
        public static Spot GateOf(string town) => Village(town) ? new Spot(17.4f, 1.5f) : Gate;

        // ---------------------------------------------------------------- quanto ci si mette

        /// <summary>A che velocità si cammina in città, in passi al secondo a 1x.</summary>
        public const float Pace = 2.5f;

        private static readonly Dictionary<string, List<Spot>> Known = new Dictionary<string, List<Spot>>();

        /// <summary>La strada da un edificio a un altro; da un nome vuoto si parte dalla porta della città.</summary>
        public static List<Spot> Way(string town, string from, string to)
        {
            var key = SceneOf(town) + from + ">" + to;
            lock (Known)
            {
                if (Known.TryGetValue(key, out var way)) return way;
                Spot a = Find(from)?.Door ?? GateOf(town), b = Find(to).Door;
                way = from == to ? new List<Spot> { b } : MapOf(town).Path(a, b);
                if (way.Count == 0) way = new List<Spot> { a, b };
                way = way.Prepend(a).ToList();
                return Known[key] = way;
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
