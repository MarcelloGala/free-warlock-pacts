using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Regioni collegate da strade. Il percorso è il più corto per numero di tappe.</summary>
    public sealed class WorldMap
    {
        private readonly Dictionary<string, Region> _regions = new Dictionary<string, Region>();
        private readonly Dictionary<string, List<string>> _adjacency = new Dictionary<string, List<string>>();
        private readonly List<(string a, string b)> _roads = new List<(string, string)>();

        public IReadOnlyCollection<Region> Regions => _regions.Values;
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

        public Region Get(string id) => id != null && _regions.TryGetValue(id, out var r) ? r : null;

        public IReadOnlyList<string> Neighbors(string id) =>
            _adjacency.TryGetValue(id, out var n) ? n : (IReadOnlyList<string>)Array.Empty<string>();

        /// <summary>Percorso da a a b incluse le estremità. Vuoto se non raggiungibile.</summary>
        public List<string> Path(string from, string to)
        {
            if (from == to) return new List<string> { from };
            var previous = new Dictionary<string, string> { [from] = null };
            var queue = new Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                if (node == to) break;
                foreach (var next in Neighbors(node))
                {
                    if (previous.ContainsKey(next)) continue;
                    previous[next] = node;
                    queue.Enqueue(next);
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

        public IEnumerable<Region> Cities => _regions.Values.Where(r => r.Kind == RegionKind.Citta || r.Kind == RegionKind.Porto);
    }
}
