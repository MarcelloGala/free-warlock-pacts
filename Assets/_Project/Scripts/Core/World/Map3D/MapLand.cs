using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// La terra della mappa "Plastico e tela": una funzione sola, da world.json, che dice quanto è alto ogni punto, dove passano le strade e dove si può
    /// camminare. La usano il plastico da vicino, la tela da lontano, la rete e chi viaggia, così stanno sempre insieme.
    /// Dati puri, senza Unity: si può interrogare da qualunque thread. Misure: x a destra, y in alto, d verso chi guarda (il sud della mappa).
    /// </summary>
    public sealed partial class MapLand
    {
        /// <summary>Unità del plastico per cella della mappa.</summary>
        public const float Cell = 1.6f;
        /// <summary>Lato di un riquadro del plastico: si costruiscono uno alla volta, attorno a chi guarda.</summary>
        public const float Tile = 24;
        /// <summary>Quanto è alta l'acqua.</summary>
        public const float WaterLevel = 0.02f;
        private const float RoadReach = 3, Bucket = 4;

        /// <summary>Un luogo della mappa, sul plastico.</summary>
        public sealed class Site
        {
            public string Id, Type;
            public int Index;
            public float X, D, Y;
            /// <summary>Quanto spazio piano occupa.</summary>
            public float R;
            /// <summary>Quanto si è dovuto stringere per non toccare un luogo vicino (1 = niente).</summary>
            public float Fit = 1;
            /// <summary>Un paese o una città: da qui partono i fili della rete.</summary>
            public bool Town;
            /// <summary>L'altezza a cui si annoda la rete.</summary>
            public float Top;
        }

        public struct Point
        {
            public float X, D;
            public Point(float x, float d) => (X, D) = (x, d);
            public float To(Point o) => Dist(X - o.X, D - o.D);
        }

        /// <summary>Una strada: non è una riga dritta, serpeggia tra un luogo e l'altro.</summary>
        public sealed class Road
        {
            public Site A, B;
            public bool Sea;
            public List<Point> Points;
        }

        public readonly WorldMap Map;
        public readonly WorldGrid Grid;
        public readonly float Width, Depth;
        /// <summary>Unità del plastico per unità di mappa.</summary>
        public readonly float Scale;
        public readonly List<Site> Sites = new List<Site>();
        public readonly List<Road> Roads = new List<Road>();
        private readonly Dictionary<string, Site> _byId = new Dictionary<string, Site>();
        private readonly Dictionary<(string, string), Road> _roadOf = new Dictionary<(string, string), Road>();
        private readonly float[] _soft, _wide, _river;
        private readonly int _bw, _bd;
        private readonly List<(Point a, Point b)>[] _near;
        private readonly List<Site>[] _sitesNear;

        public MapLand(WorldMap map)
        {
            Map = map;
            Grid = map.Grid ?? throw new ArgumentException("La mappa 3D vuole la griglia di world.json.");
            Width = Grid.W * Cell;
            Depth = Grid.H * Cell;
            Scale = Width / map.Width;
            (_soft, _wide, _river) = Smooth(Grid);
            _bw = (int)(Width / Bucket) + 1;
            _bd = (int)(Depth / Bucket) + 1;
            _near = new List<(Point, Point)>[_bw * _bd];
            _sitesNear = new List<Site>[_bw * _bd];
            foreach (var r in map.Regions) AddSite(r);
            // Dove due luoghi sono vicini si stringono, così le case di uno non finiscono in quelle dell'altro.
            foreach (var s in Sites)
            foreach (var o in Sites)
            {
                var room = Dist(s.X - o.X, s.D - o.D) - 0.6f;
                if (o.Index <= s.Index || s.R + o.R <= room) continue;
                var k = room / (s.R + o.R);
                (s.R, o.R, s.Fit, o.Fit) = (s.R * k, o.R * k, s.Fit * k, o.Fit * k);
            }
            foreach (var s in Sites) Spread(s.X - s.R - 9, s.D - s.R - 9, s.X + s.R + 9, s.D + s.R + 9, _sitesNear, s);
            foreach (var (a, b) in map.Roads) AddRoad(_byId[a], _byId[b], map.IsSeaRoad(a, b));
        }

        public Site Find(string id) => id != null && _byId.TryGetValue(id, out var s) ? s : null;
        public Point At(float mapX, float mapY) => new Point(mapX * Scale, mapY * Scale);

        // ---------------------------------------------------------------- luoghi e strade

        private static float Room(Region r)
        {
            if (r.Id == "gormash") return 6;
            switch (Kind(r))
            {
                case "capitale": return 8;
                case "citta":
                case "porto": return 6.4f;
                case "castello": return 5;
                case "villaggio": return 4.6f;
                case "caverna":
                case "dungeon": return 3.2f;
                case "rovine": return 3.6f;
                case "locanda": return 3.2f;
                case "accampamento": return 2.4f;
                default: return 2.7f;
            }
        }

        private static string Kind(Region r) => string.IsNullOrEmpty(r.SiteType) ? "villaggio" : r.SiteType;

        private void AddSite(Region r)
        {
            var s = new Site { Id = r.Id, Type = Kind(r), Index = Sites.Count, X = r.X * Scale, D = r.Y * Scale, R = Room(r) };
            s.Town = s.Id == "gormash" || s.Type == "villaggio" || s.Type == "citta" || s.Type == "capitale" || s.Type == "porto" || s.Type == "castello";
            var flat = Math.Max(0.3f, 0.3f + Math.Max(0, Level(_soft, s.X, s.D) - 20) * 0.07f + (Noise(s.X / 7 + 9, s.D / 7) - 0.35f) * 1.9f);
            s.Y = Math.Max(0.6f, (float)Math.Round(flat / Step) * Step);
            s.Top = s.Y + (s.Id == "gormash" || s.Type == "capitale" || s.Type == "citta" || s.Type == "castello" ? 3 : 2);
            Sites.Add(s);
            _byId[s.Id] = s;
        }

        private void AddRoad(Site a, Site b, bool sea)
        {
            float w = b.X - a.X, h = b.D - a.D, len = Math.Max(0.01f, Dist(w, h)), nx = -h / len, nd = w / len;
            var n = Roads.Count;
            var steps = Math.Max(2, (int)Math.Ceiling(len / 0.7f));
            var pts = new List<Point>(steps + 1);
            for (var i = 0; i <= steps; i++)
            {
                var u = i / (float)steps;
                var off = sea ? 0 : (float)Math.Sin(u * Math.PI) * ((Noise(u * len / 6 + n * 13, n) - 0.5f) * 5 + (Noise(u * len / 2.4f, n + 50) - 0.5f) * 1.4f);
                pts.Add(new Point(a.X + w * u + nx * off, a.D + h * u + nd * off));
            }
            var road = new Road { A = a, B = b, Sea = sea, Points = pts };
            Roads.Add(road);
            _roadOf[(a.Id, b.Id)] = _roadOf[(b.Id, a.Id)] = road;
            if (sea) return;
            for (var i = 1; i < pts.Count; i++)
            {
                Point p = pts[i - 1], q = pts[i];
                Spread(Math.Min(p.X, q.X) - RoadReach, Math.Min(p.D, q.D) - RoadReach, Math.Max(p.X, q.X) + RoadReach, Math.Max(p.D, q.D) + RoadReach, _near, (p, q));
            }
        }

        private void Spread<T>(float x0, float d0, float x1, float d1, List<T>[] into, T what)
        {
            for (var j = Math.Max(0, (int)(d0 / Bucket)); j <= Math.Min(_bd - 1, (int)(d1 / Bucket)); j++)
            for (var i = Math.Max(0, (int)(x0 / Bucket)); i <= Math.Min(_bw - 1, (int)(x1 / Bucket)); i++)
                (into[j * _bw + i] ??= new List<T>()).Add(what);
        }

        private List<T> In<T>(List<T>[] all, float x, float d) =>
            x < 0 || d < 0 || x >= Width || d >= Depth ? null : all[(int)(d / Bucket) * _bw + (int)(x / Bucket)];

        /// <summary>Quanto è lontana la strada più vicina; 9 se non ce n'è entro 3 unità.</summary>
        public float ToRoad(float x, float d)
        {
            var best = 81f;
            var near = In(_near, x, d);
            if (near == null) return 9;
            foreach (var (a, b) in near)
            {
                float u = b.X - a.X, v = b.D - a.D, k = ((x - a.X) * u + (d - a.D) * v) / Math.Max(1e-6f, u * u + v * v);
                k = k < 0 ? 0 : k > 1 ? 1 : k;
                float p = x - a.X - u * k, q = d - a.D - v * k, m = p * p + q * q;
                if (m < best) best = m;
            }
            return best > RoadReach * RoadReach ? 9 : (float)Math.Sqrt(best);
        }

        // ---------------------------------------------------------------- altezza

        /// <summary>Quanto è alto un gradino delle colline.</summary>
        private const float Step = 0.95f;

        public float Height(float x, float d) => Height(x, d, ToRoad(x, d));

        /// <summary>Come <see cref="Height(float,float)"/>, sapendo già quanto è lontana la strada.</summary>
        public float Height(float x, float d, float road)
        {
            var h = Shape(x, d, road);
            var near = In(_sitesNear, x, d);
            if (near == null) return h;
            foreach (var s in near)
            {
                var far = Dist(x - s.X, d - s.D);
                if (far < s.R + 2) h += (s.Y - h) * (1 - Ease(s.R * 0.75f, s.R + 1.4f, far));
            }
            return h;
        }

        private float Shape(float x, float d, float road)
        {
            float u = x + (Noise(x / 3, d / 3) - 0.5f) * 3 + (Noise(x / 1.1f, d / 1.1f) - 0.5f) * 0.9f, v = d + (Noise(x / 3 + 70, d / 3) - 0.5f) * 3;
            var level = Level(_soft, u, v);
            var causeway = 1 - Ease(0.5f, 1.6f, road);
            if (level < 15)
            {
                var low = Math.Max(-1.6f, (level - 15) * 0.22f);
                return low * (1 - causeway) + 0.45f * causeway;
            }
            var land = Ease(15, 21, level);
            var h = 0.3f + land * 0.35f + Math.Max(0, level - 20) * 0.07f + (Noise(x / 7 + 9, d / 7) - 0.35f) * 1.9f * land;
            var m = (float)Math.Pow(Clamp((Level(_wide, x, d) - 28) / 15), 1.5);
            var plain = Math.Max(0.3f, h);
            // Le colline salgono a gradini, come i pezzi di un plastico.
            var t = plain / Step;
            var f = t - (float)Math.Floor(t);
            h = Math.Max(0.3f, Step * ((float)Math.Floor(t) + Ease(0.42f, 0.6f, f)));
            if (m > 0)
            {
                float ridge = 1 - Math.Abs(2 * Noise(x / 4.2f, d / 4.2f + 30) - 1), crag = 1 - Math.Abs(2 * Noise(x / 1.7f + 8, d / 1.7f) - 1), chip = 1 - Math.Abs(2 * Noise(x / 0.8f, d / 0.8f) - 1);
                h = h * (1 - m * 0.5f) + m * (1.6f + ridge * ridge * 7 + crag * 2 * ridge + chip * 0.5f);
            }
            var river = Level(_river, u, v);
            if (river > 0.12f) h += (-0.4f - h) * Ease(0.15f, 0.27f, river);
            var flat = 1 - Ease(0.6f, 2, road);
            return h * (1 - flat) + (Math.Max(0.42f, plain) + m * 1.2f) * flat;
        }

        private float Level(float[] a, float x, float d)
        {
            float u = x / Cell - 0.5f, v = d / Cell - 0.5f;
            int i = (int)Math.Floor(u), j = (int)Math.Floor(v);
            float f = u - i, g = v - j;
            return (Get(a, i, j) * (1 - f) + Get(a, i + 1, j) * f) * (1 - g) + (Get(a, i, j + 1) * (1 - f) + Get(a, i + 1, j + 1) * f) * g;
        }

        private float Get(float[] a, int i, int j) => a[(j < 0 ? 0 : j >= Grid.H ? Grid.H - 1 : j) * Grid.W + (i < 0 ? 0 : i >= Grid.W ? Grid.W - 1 : i)];

        private static (float[] soft, float[] wide, float[] river) Smooth(WorldGrid g)
        {
            float[] Pass(Func<int, float> from, int r, bool weighted)
            {
                var to = new float[g.W * g.H];
                for (var j = 0; j < g.H; j++)
                for (var i = 0; i < g.W; i++)
                {
                    float s = 0, w = 0;
                    for (var b = -r; b <= r; b++)
                    for (var a = -r; a <= r; a++)
                    {
                        var k = weighted ? 1f / (1 + a * a + b * b) : 1;
                        s += k * from(Math.Max(0, Math.Min(g.H - 1, j + b)) * g.W + Math.Max(0, Math.Min(g.W - 1, i + a)));
                        w += k;
                    }
                    to[j * g.W + i] = s / w;
                }
                return to;
            }
            var soft = Pass(n => g.Height[n], 1, false);
            return (soft, Pass(n => soft[n], 3, true), Pass(n => g.River[n] != 0 ? 1 : 0, 1, false));
        }

        /// <summary>Il bioma di un punto, con i confini mossi.</summary>
        public int Biome(float x, float d)
        {
            float a = (Noise(x / 2.2f, d / 2.2f) - 0.5f) * 4, b = (Noise(x / 2.2f + 40, d / 2.2f) - 0.5f) * 4;
            int i = Math.Max(0, Math.Min(Grid.W - 1, (int)((x + a) / Cell))), j = Math.Max(0, Math.Min(Grid.H - 1, (int)((d + b) / Cell)));
            return Grid.Biome[j * Grid.W + i];
        }

        // ---------------------------------------------------------------- conti comuni

        public static float Hash(int x, int y)
        {
            unchecked
            {
                var n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return (n ^ (n >> 16)) / 4294967296f;
            }
        }

        /// <summary>Rumore morbido tra 0 e 1.</summary>
        public static float Noise(float x, float y)
        {
            int a = (int)x, b = (int)y;
            if (x < a) a--;
            if (y < b) b--;
            float f = x - a, g = y - b, u = f * f * (3 - 2 * f), v = g * g * (3 - 2 * g);
            return (Hash(a, b) * (1 - u) + Hash(a + 1, b) * u) * (1 - v) + (Hash(a, b + 1) * (1 - u) + Hash(a + 1, b + 1) * u) * v;
        }

        public static float Clamp(float x) => x < 0 ? 0 : x > 1 ? 1 : x;

        public static float Ease(float a, float b, float x)
        {
            x = Clamp((x - a) / (b - a));
            return x * x * (3 - 2 * x);
        }

        public static float Dist(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        /// <summary>Numeri a caso sempre uguali a parità di seme.</summary>
        internal sealed class Dice
        {
            private uint _s;
            public Dice(uint seed) => _s = seed;

            public float Next()
            {
                unchecked
                {
                    _s += 0x6D2B79F5;
                    var t = (_s ^ (_s >> 15)) * (1 | _s);
                    t = (t + (t ^ (t >> 7)) * (61 | t)) ^ t;
                    return (t ^ (t >> 14)) / 4294967296f;
                }
            }
        }
    }
}
