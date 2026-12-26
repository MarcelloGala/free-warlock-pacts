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
        /// <summary>Quanto il mondo è più largo di com'era nato: case, alberi e personaggi restano grandi uguale, le distanze no.</summary>
        public const float Grow = 5;
        /// <summary>Unità del plastico per cella della mappa.</summary>
        public const float Cell = 1.6f * Grow;
        /// <summary>Lato di un riquadro del plastico: si costruiscono uno alla volta, attorno a chi guarda.</summary>
        public const float Tile = 24;
        /// <summary>Quanto è alta l'acqua.</summary>
        public const float WaterLevel = 0.02f;
        private const float RoadReach = 3, RiverReach = 4, Bucket = 4;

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
        /// <summary>I punti di riposo accanto alle strade: si costruiscono come i luoghi, ma sulla mappa non hanno un nome.</summary>
        public readonly List<Site> Halts = new List<Site>();
        private readonly Dictionary<string, Site> _byId = new Dictionary<string, Site>();
        private readonly Dictionary<(string, string), Road> _roadOf = new Dictionary<(string, string), Road>();
        private readonly float[] _soft, _wide;
        /// <summary>Quanto è lontana la strada, o il luogo, più vicina: un conto a maglie larghe, che arriva più in là di <see cref="ToRoad"/>.</summary>
        private readonly float[] _valley;
        private readonly int _bw, _bd;
        private readonly List<(Point a, Point b)>[] _near;
        private readonly List<Site>[] _sitesNear;
        private readonly List<(Point a, Point b)>[] _rivers;

        public MapLand(WorldMap map)
        {
            Map = map;
            Grid = map.Grid ?? throw new ArgumentException("La mappa 3D vuole la griglia di world.json.");
            Width = Grid.W * Cell;
            Depth = Grid.H * Cell;
            Scale = Width / map.Width;
            (_soft, _wide) = Smooth(Grid);
            _bw = (int)(Width / Bucket) + 1;
            _bd = (int)(Depth / Bucket) + 1;
            _near = new List<(Point, Point)>[_bw * _bd];
            _sitesNear = new List<Site>[_bw * _bd];
            _rivers = new List<(Point, Point)>[_bw * _bd];
            _valley = new float[_bw * _bd];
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
            foreach (var r in Roads) AddHalts(r);
            Clearings();
            AddRivers();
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
            var steps = Math.Max(2, (int)Math.Ceiling(len / 0.9f));
            var pts = new List<Point>(steps + 1);
            for (var i = 0; i <= steps; i++)
            {
                var u = i / (float)steps;
                var off = sea ? 0 : (float)Math.Sin(u * Math.PI) * ((Noise(u * len / 34 + n * 13, n) - 0.5f) * 24 + (Noise(u * len / 11, n + 90) - 0.5f) * 6.5f + (Noise(u * len / 3.4f, n + 50) - 0.5f) * 1.5f);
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

        /// <summary>Uno spiazzo di fianco alla strada, dal lato di chi guarda finché si può: così chi si ferma non è coperto da niente.</summary>
        private void AddHalts(Road r)
        {
            float length = 0;
            for (var i = 1; i < r.Points.Count; i++) length += r.Points[i - 1].To(r.Points[i]);
            foreach (var h in Map.Halts(r.A.Id, r.B.Id))
            {
                float left = h.At * length;
                var k = 1;
                while (k < r.Points.Count - 1 && left > r.Points[k - 1].To(r.Points[k])) left -= r.Points[k - 1].To(r.Points[k++]);
                Point p = r.Points[k - 1], q = r.Points[k];
                float l = Math.Max(0.01f, p.To(q)), nx = -(q.D - p.D) / l, nd = (q.X - p.X) / l;
                if (nd < 0) (nx, nd) = (-nx, -nd);
                foreach (var side in new[] { 1, -1 })
                {
                    float x = p.X + nx * side * 2.3f, d = p.D + nd * side * 2.3f;
                    var dry = Level(_soft, x, d) >= 17 && Level(_soft, x + nx * side * 9, d + nd * side * 9) >= 15;
                    if (side > 0 && !dry) continue;
                    var s = new Site { Id = h.Id, Type = "sosta", Index = Sites.Count + Halts.Count, X = x, D = d, R = 1.9f };
                    s.Y = Math.Max(0.6f, Shape(p.X, p.D, 0, 0));
                    s.Top = s.Y + 1;
                    Halts.Add(s);
                    _byId[s.Id] = s;
                    Spread(x - s.R - 9, d - s.R - 9, x + s.R + 9, d + s.R + 9, _sitesNear, s);
                    break;
                }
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
        public float ToRoad(float x, float d) => Closest(_near, x, d, RoadReach);

        private float Closest(List<(Point a, Point b)>[] lines, float x, float d, float reach)
        {
            var best = 81f;
            var near = In(lines, x, d);
            if (near == null) return 9;
            foreach (var (a, b) in near)
            {
                float u = b.X - a.X, v = b.D - a.D, k = ((x - a.X) * u + (d - a.D) * v) / Math.Max(1e-6f, u * u + v * v);
                k = k < 0 ? 0 : k > 1 ? 1 : k;
                float p = x - a.X - u * k, q = d - a.D - v * k, m = p * p + q * q;
                if (m < best) best = m;
            }
            return best > reach * reach ? 9 : (float)Math.Sqrt(best);
        }

        /// <summary>Attorno a strade e luoghi le montagne si aprono: ci si passa per una valle, non per una crepa.</summary>
        private void Clearings()
        {
            const float open = 24;
            for (var k = 0; k < _valley.Length; k++) _valley[k] = open;
            void Clear(float x, float d, float r)
            {
                var reach = r + open;
                for (var j = Math.Max(0, (int)((d - reach) / Bucket)); j <= Math.Min(_bd - 1, (int)((d + reach) / Bucket)); j++)
                for (var i = Math.Max(0, (int)((x - reach) / Bucket)); i <= Math.Min(_bw - 1, (int)((x + reach) / Bucket)); i++)
                    _valley[j * _bw + i] = Math.Min(_valley[j * _bw + i], Math.Max(0, Dist(i * Bucket - x, j * Bucket - d) - r));
            }
            foreach (var s in Sites) Clear(s.X, s.D, s.R);
            foreach (var s in Halts) Clear(s.X, s.D, s.R);
            foreach (var r in Roads)
                for (var i = 0; i < r.Points.Count && !r.Sea; i += 3) Clear(r.Points[i].X, r.Points[i].D, 0);
        }

        private float Valley(float x, float d)
        {
            float u = Math.Max(0, Math.Min(_bw - 1.001f, x / Bucket)), v = Math.Max(0, Math.Min(_bd - 1.001f, d / Bucket));
            int i = (int)u, j = (int)v, o = j * _bw + i;
            (u, v) = (u - i, v - j);
            return (_valley[o] * (1 - u) + _valley[o + 1] * u) * (1 - v) + (_valley[o + _bw] * (1 - u) + _valley[o + _bw + 1] * u) * v;
        }

        /// <summary>I fiumi: una riga d'acqua da una cella all'altra, fino al mare o al lago in cui finiscono.</summary>
        private void AddRivers()
        {
            bool Wet(int i, int j) => Grid.In(i, j) && Grid.River[j * Grid.W + i] != 0;
            // Ogni punto sta tra quelli accanto: le curve sono morbide, non a gradini.
            Point Middle(int i, int j)
            {
                float x = 0, d = 0, n = 0;
                for (var v = -1; v <= 1; v++)
                for (var u = -1; u <= 1; u++)
                    if (Wet(i + u, j + v)) (x, d, n) = (x + i + u, d + j + v, n + 1);
                return n < 2 ? new Point((i + 0.5f) * Cell, (j + 0.5f) * Cell) : new Point((x / n + 0.5f) * Cell, (d / n + 0.5f) * Cell);
            }
            for (var j = 0; j < Grid.H; j++)
            for (var i = 0; i < Grid.W; i++)
            {
                if (!Wet(i, j)) continue;
                foreach (var (u, v) in new[] { (1, 0), (0, 1), (1, 1), (1, -1), (-1, 0), (0, -1) })
                {
                    if (!Grid.In(i + u, j + v)) continue;
                    var flows = Wet(i + u, j + v);
                    // Due celle che si toccano solo di spigolo si uniscono se non c'è già un giro più largo.
                    if (flows ? u + v < 0 || u * v != 0 && (Wet(i + u, j) || Wet(i, j + v)) : u * v != 0 || Grid.IsLand(i + u, j + v)) continue;
                    Point p = Middle(i, j), q = Middle(i + u, j + v);
                    Spread(Math.Min(p.X, q.X) - RiverReach, Math.Min(p.D, q.D) - RiverReach, Math.Max(p.X, q.X) + RiverReach, Math.Max(p.D, q.D) + RiverReach, _rivers, (p, q));
                }
            }
        }

        // ---------------------------------------------------------------- altezza

        /// <summary>Quanto è alto un gradino delle colline.</summary>
        private const float Step = 0.95f;

        public float Height(float x, float d) => Height(x, d, ToRoad(x, d));

        /// <summary>Come <see cref="Height(float,float)"/>, sapendo già quanto è lontana la strada.</summary>
        /// <param name="coarse">Quanto è grossolano il disegno per cui serve: 0 = da vicino, 1 = la mezza distanza, 2 = il mondo intero.
        /// Da lontano i sassi si saltano, e il piano di ogni luogo si allarga perché le sue case si vedono più grandi.</param>
        public float Height(float x, float d, float road, int coarse = 0)
        {
            var h = Shape(x, d, road, coarse);
            var near = In(_sitesNear, x, d);
            if (near == null) return h;
            foreach (var s in near)
            {
                var far = Dist(x - s.X, d - s.D);
                if (far < s.R + 2 + coarse * 3) h += (s.Y - h) * (1 - Ease(s.R * (0.75f + coarse * 0.35f), s.R + 1.4f + coarse * 3, far));
            }
            return h;
        }

        private float Shape(float x, float d, float road, int coarse)
        {
            float u = x + (Noise(x / 17 + 11, d / 17) - 0.5f) * 15 + (Noise(x / 5, d / 5) - 0.5f) * 4, v = d + (Noise(x / 17 + 70, d / 17) - 0.5f) * 15 + (Noise(x / 5 + 70, d / 5) - 0.5f) * 4;
            if (coarse == 0) u += (Noise(x / 1.1f, d / 1.1f) - 0.5f) * 1.2f;
            var level = Level(_soft, u, v);
            var causeway = 1 - Ease(0.5f, 1.6f, road);
            if (level < 15)
            {
                var low = Math.Max(-1.6f, (level - 15) * 0.22f);
                return low * (1 - causeway) + 0.45f * causeway;
            }
            var land = Ease(15, 21, level);
            var h = 0.3f + land * 0.35f + Math.Max(0, level - 20) * 0.07f + ((Noise(x / 7 + 9, d / 7) - 0.35f) * 1.5f + (Noise(x / 37 + 3, d / 37) - 0.4f) * 1.9f) * land;
            var m = (float)Math.Pow(Clamp((Level(_wide, x, d) - 28) / 15), 1.2);
            if (m > 0) m *= Ease(3, 21, Valley(x, d) + (Noise(x / 9, d / 9 + 50) - 0.5f) * 6);
            var plain = Math.Max(0.3f + land * 0.3f, h);
            // Le colline salgono a gradini, come i pezzi di un plastico.
            var t = plain / Step;
            var f = t - (float)Math.Floor(t);
            h = Math.Max(0.3f, Step * ((float)Math.Floor(t) + Ease(0.42f, 0.6f, f)));
            if (m > 0)
            {
                // Le creste sono storte e di traverso, o seguirebbero la quadrettatura del rumore.
                float p = x * 0.8f - d * 0.6f + (Noise(x / 19, d / 19 + 80) - 0.5f) * 19, q = x * 0.6f + d * 0.8f + (Noise(x / 19 + 33, d / 19) - 0.5f) * 19;
                float ridge = 1 - Math.Abs(2 * Noise(p / 25 + 300, q / 25 + 30) - 1), crag = 1 - Math.Abs(2 * Noise((x + p * 0.5f) / 9 + 300, (d + q * 0.5f) / 9) - 1), chip = coarse > 1 ? 0.5f : 1 - Math.Abs(2 * Noise(x / 2.3f, d / 2.3f) - 1);
                h = h * (1 - m * 0.5f) + m * (2.5f + ridge * ridge * 16 + crag * 5.5f * ridge + chip * 1.3f);
                if (coarse == 0) h += m * 0.5f * (1 - Math.Abs(2 * Noise(x / 0.8f, d / 0.8f) - 1));
            }
            // Da lontano il fiume è un po' più largo, per vedersi.
            var river = Closest(_rivers, x + (Noise(x / 8 + 5, d / 8) - 0.5f) * 4.4f, d + (Noise(x / 8, d / 8 + 60) - 0.5f) * 4.4f, RiverReach);
            if (river < RiverReach) h += (-0.45f - h) * (1 - Ease(1.1f + coarse * 0.6f, 2.5f + coarse * 0.7f, river));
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

        private static (float[] soft, float[] wide) Smooth(WorldGrid g)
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
            return (soft, Pass(n => soft[n], 3, true));
        }

        /// <summary>Il bioma di un punto, con i confini mossi.</summary>
        public int Biome(float x, float d)
        {
            float a = (Noise(x / 14, d / 14 + 20) - 0.5f) * 17 + (Noise(x / 2.7f, d / 2.7f) - 0.5f) * 4.5f, b = (Noise(x / 14 + 40, d / 14) - 0.5f) * 17 + (Noise(x / 2.7f + 40, d / 2.7f) - 0.5f) * 4.5f;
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
