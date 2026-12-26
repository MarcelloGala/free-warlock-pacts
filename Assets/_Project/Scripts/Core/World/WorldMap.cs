using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Un regno della mappa del mondo.</summary>
    public sealed class Kingdom
    {
        public string Id { get; }
        public string Name { get; }
        public string Race { get; }
        public string ColorHex { get; }

        public Kingdom(string id, string name, string race, string colorHex)
        {
            Id = id;
            Name = name;
            Race = race;
            ColorHex = colorHex;
        }
    }

    /// <summary>
    /// Un punto di riposo lungo una strada: un fuoco, due panche, una fonte. Non è un luogo della mappa (non ci si dirige, non si conquista): ci si
    /// ferma passando.
    /// </summary>
    public sealed class Halt
    {
        public string Id, A, B;
        /// <summary>A che punto della strada da A a B sta (0-1).</summary>
        public float At;
    }

    /// <summary>Regioni collegate da strade. Il percorso è il più corto per numero di tappe.</summary>
    public sealed class WorldMap
    {
        private readonly Dictionary<string, Region> _regions = new Dictionary<string, Region>();
        private readonly Dictionary<string, List<string>> _adjacency = new Dictionary<string, List<string>>();
        private readonly List<(string a, string b)> _roads = new List<(string, string)>();

        public IReadOnlyCollection<Region> Regions => _regions.Values;
        /// <summary>I luoghi "veri" (mete di avventure, conquiste, partenze): tutti tranne le soste.</summary>
        public IEnumerable<Region> Places => _regions.Values.Where(r => !r.IsRestStop);

        /// <summary>Dimensioni della mappa in unità (per inquadrarla).</summary>
        public float Width { get; private set; } = 1600;
        public float Height { get; private set; } = 1000;
        /// <summary>Unità mappa per pixel dell'immagine (0 = nessuna immagine di sfondo).</summary>
        public float PixelScale { get; private set; }
        public List<Kingdom> Kingdoms { get; } = new List<Kingdom>();
        /// <summary>La mappa a celle (biomi, rilievi, regni, province). Null sulla mappa di prova o senza "grid".</summary>
        public WorldGrid Grid { get; private set; }
        private readonly HashSet<(string, string)> _seaRoads = new HashSet<(string, string)>();
        public bool IsSeaRoad(string a, string b) => _seaRoads.Contains((a, b)) || _seaRoads.Contains((b, a));
        public Kingdom Kingdom(string id) => Kingdoms.FirstOrDefault(k => k.Id == id);
        public IReadOnlyList<(string a, string b)> Roads => _roads;

        public void AddRegion(Region region)
        {
            _regions[region.Id] = region;
            if (!_adjacency.ContainsKey(region.Id)) _adjacency[region.Id] = new List<string>();
        }

        public void AddRoad(string a, string b)
        {
            if (!_regions.ContainsKey(a) || !_regions.ContainsKey(b))
                throw new ArgumentException($"Strada tra regioni sconosciute: {a} - {b}");
            _adjacency[a].Add(b);
            _adjacency[b].Add(a);
            _roads.Add((a, b));
        }

        /// <summary>Ogni quanta strada c'è un punto di riposo, in unità di mappa: circa quattro ore di cammino, due minuti a 1x.</summary>
        private const float HaltEvery = 16;
        private readonly Dictionary<(string, string), List<Halt>> _halts = new Dictionary<(string, string), List<Halt>>();

        /// <summary>I punti di riposo della strada tra due luoghi vicini, dal primo al secondo: sempre gli stessi. In mare non ce ne sono.</summary>
        public IReadOnlyList<Halt> Halts(string a, string b)
        {
            lock (_halts)
            {
                if (_halts.TryGetValue((a, b), out var found)) return found;
                List<Halt> there = new List<Halt>(), back = new List<Halt>();
                if (_adjacency.TryGetValue(a, out var near) && near.Contains(b) && !IsSeaRoad(a, b))
                {
                    // I nomi e i posti non dipendono dal verso in cui si cammina.
                    var (first, last) = string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);
                    var n = (int)Math.Round(Distance(Get(a), Get(b)) / HaltEvery) - 1;
                    for (var k = 1; k <= n; k++) there.Add(new Halt { Id = $"sosta:{first}:{last}:{k}", A = first, B = last, At = k / (n + 1f) });
                    back = there.Select(h => new Halt { Id = h.Id, A = last, B = first, At = 1 - h.At }).Reverse().ToList();
                    if (first != a) (there, back) = (back, there);
                }
                _halts[(b, a)] = back;
                return _halts[(a, b)] = there;
            }
        }

        public Region Get(string id) => id != null && _regions.TryGetValue(id, out var r) ? r : null;

        public IReadOnlyList<string> Neighbors(string id) =>
            _adjacency.TryGetValue(id, out var n) ? n : (IReadOnlyList<string>)Array.Empty<string>();

        /// <summary>Percorso più corto (per distanza) da a a b, incluse le estremità. Vuoto se non raggiungibile.</summary>
        public List<string> Path(string from, string to)
        {
            if (from == to) return new List<string> { from };
            if (!_regions.ContainsKey(from) || !_regions.ContainsKey(to)) return new List<string>();
            var previous = new Dictionary<string, string> { [from] = null };
            var dist = new Dictionary<string, float> { [from] = 0f };
            var done = new HashSet<string>();
            while (true)
            {
                // Pochi luoghi (centinaia): basta cercare il minimo a mano, in ordine stabile.
                string node = null;
                var best = float.MaxValue;
                foreach (var kv in dist)
                    if (!done.Contains(kv.Key) && (kv.Value < best || (kv.Value == best && string.CompareOrdinal(kv.Key, node) < 0)))
                    {
                        best = kv.Value;
                        node = kv.Key;
                    }
                if (node == null || node == to) break;
                done.Add(node);
                var here = Get(node);
                foreach (var next in Neighbors(node))
                {
                    if (done.Contains(next)) continue;
                    var d = best + Distance(here, Get(next));
                    if (dist.TryGetValue(next, out var old) && old <= d) continue;
                    dist[next] = d;
                    previous[next] = node;
                }
            }
            if (!previous.ContainsKey(to)) return new List<string>();
            var path = new List<string>();
            for (var n = to; n != null; n = previous[n]) path.Insert(0, n);
            return path;
        }

        public static float Distance(Region a, Region b) =>
            (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        public float PathLength(IReadOnlyList<string> path)
        {
            float total = 0;
            for (var i = 1; i < path.Count; i++) total += Distance(Get(path[i - 1]), Get(path[i]));
            return total;
        }

        /// <summary>La mappa del prototipo D.</summary>
        public static WorldMap CreateDefault()
        {
            var map = new WorldMap();
            map.AddRegion(new Region("salici", "Valle dei Salici", RegionKind.Valle, 260, 720));
            map.AddRegion(new Region("cripte", "Cripte di Ombrafonda", RegionKind.Cripta, 420, 300));
            map.AddRegion(new Region("porto", "Porto Malvento", RegionKind.Porto, 780, 840));
            map.AddRegion(new Region("bosco", "Bosco Sussurrante", RegionKind.Bosco, 760, 500));
            map.AddRegion(new Region("altamura", "Altamura", RegionKind.Citta, 900, 170));
            map.AddRegion(new Region("picchi", "Picchi del Lamento", RegionKind.Monti, 1260, 260));
            map.AddRegion(new Region("palude", "Palude di Brago", RegionKind.Palude, 1240, 720));
            map.AddRegion(new Region("rovine", "Rovine di Kesh", RegionKind.Rovine, 1480, 480));
            map.AddRegion(new Region("valcorna", "Valcorna", RegionKind.Citta, 520, 560));
            map.AddRegion(new Region("portosalso", "Porto Salso", RegionKind.Porto, 1080, 900));

            foreach (var (a, b) in new[]
                     {
                         ("salici", "cripte"), ("salici", "porto"), ("salici", "valcorna"), ("valcorna", "bosco"),
                         ("valcorna", "cripte"), ("cripte", "altamura"), ("bosco", "porto"), ("bosco", "altamura"),
                         ("bosco", "palude"), ("altamura", "picchi"), ("picchi", "rovine"), ("palude", "rovine"),
                         ("porto", "portosalso"), ("portosalso", "palude"), ("bosco", "picchi")
                     })
                map.AddRoad(a, b);
            return map;
        }

        /// <summary>
        /// La mappa del mondo dal JSON del generatore: size [w,h] in pixel, kingdoms, sites, roads.
        /// Le coordinate vengono moltiplicate per <paramref name="scale"/> (unità per pixel) così le distanze restano quelle del gioco.
        /// </summary>
        public static WorldMap FromJson(string json, float scale)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var map = new WorldMap { PixelScale = scale };
            if (root.TryGetValue("size", out var sz) && sz is List<object> size && size.Count == 2)
            {
                map.Width = Num(size[0]) * scale;
                map.Height = Num(size[1]) * scale;
            }
            if (root.TryGetValue("kingdoms", out var ks) && ks is List<object> kingdoms)
                foreach (Dictionary<string, object> k in kingdoms)
                    map.Kingdoms.Add(new Kingdom(Str(k, "id"), Str(k, "name"), Str(k, "race"), Str(k, "color")));

            foreach (Dictionary<string, object> site in (List<object>)root["sites"])
            {
                var kindText = Str(site, "kind");
                var kind = Enum.TryParse<RegionKind>(kindText, true, out var parsed) ? parsed : KindFor(Str(site, "type"));
                var region = new Region(Str(site, "id"), Str(site, "name"), kind, Num(site["x"]) * scale, Num(site["y"]) * scale)
                {
                    SiteType = Str(site, "type"),
                    KingdomId = Str(site, "kingdom"),
                    Race = Str(site, "race")
                };
                if (site.TryGetValue("danger", out var d) && d != null) region.Threat = (int)Num(d);
                map.AddRegion(region);
            }

            var grid = WorldGrid.FromJson(root);
            if (grid != null)
            {
                map.Grid = grid;
                var sites = new List<(string, int, int)>();
                foreach (Dictionary<string, object> site in (List<object>)root["sites"])
                    sites.Add((Str(site, "id"), (int)Math.Round(Num(site["x"])), (int)Math.Round(Num(site["y"]))));
                grid.ComputeProvinces(sites);
                for (var i = 0; i < grid.ProvinceSites.Count; i++)
                {
                    var region = map.Get(grid.ProvinceSites[i]);
                    if (region == null) continue;
                    var (biome, rugged, cells) = grid.ProvinceSummary(i);
                    if (cells == 0 || biome >= grid.Biomes.Count) continue;
                    region.Biome = grid.Biomes[biome].Id;
                    region.Habitat = HabitatFor(region.Kind, grid.Biomes[biome].Habitat, rugged);
                }
            }

            foreach (List<object> road in (List<object>)root["roads"])
            {
                var a = (string)road[0];
                var b = (string)road[1];
                if (map.Get(a) == null || map.Get(b) == null) continue;
                map.AddRoad(a, b);
                if (road.Count > 2 && road[2] is bool sea && sea) map._seaRoads.Add((a, b));
            }
            return map;
        }

        private static float Num(object o) => o is double d ? (float)d : float.Parse(o.ToString(), CultureInfo.InvariantCulture);
        private static string Str(Dictionary<string, object> o, string key) => o.TryGetValue(key, out var v) && v != null ? v.ToString() : "";

        public static RegionKind KindFor(string siteType) => siteType switch
        {
            "capitale" => RegionKind.Citta,
            "citta" => RegionKind.Citta,
            "porto" => RegionKind.Porto,
            "castello" => RegionKind.Citta,
            "rovine" => RegionKind.Rovine,
            "dungeon" => RegionKind.Cripta,
            "caverna" => RegionKind.Monti,
            "capanna" => RegionKind.Bosco,
            _ => RegionKind.Valle
        };

        /// <summary>
        /// I luoghi "chiusi" (cripte, rovine, grotte) e le città tengono i loro mostri; villaggi e porti prendono quelli del
        /// paesaggio attorno: una provincia montuosa per un terzo è Monti.
        /// </summary>
        public static RegionKind HabitatFor(RegionKind site, RegionKind biome, float rugged)
        {
            if (site == RegionKind.Cripta || site == RegionKind.Rovine || site == RegionKind.Monti || site == RegionKind.Citta) return site;
            if (rugged >= 0.33f) return RegionKind.Monti;
            if (site == RegionKind.Porto && biome == RegionKind.Valle) return RegionKind.Porto;
            return biome;
        }

        /// <summary>Vero se da ogni luogo si arriva a tutti gli altri.</summary>
        public bool IsConnected()
        {
            var first = _regions.Keys.FirstOrDefault();
            if (first == null) return true;
            return _regions.Keys.All(k => Path(first, k).Count > 0);
        }

        public IEnumerable<Region> Cities => _regions.Values.Where(r => r.Kind == RegionKind.Citta || r.Kind == RegionKind.Porto);
    }
}
