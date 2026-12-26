using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Dove si cammina: chi viaggia segue le strade e gira attorno a case, tende e alberi. Nessuno passa mai dentro qualcosa.</summary>
    public sealed partial class MapLand
    {
        /// <summary>Da qui in su non si passa.</summary>
        public const int Blocked = 9;
        private const float Grain = 0.2f, Stride = 0.35f, Spare = 0.12f;

        /// <summary>Una strada come la si percorre davvero, un punto ogni passo, dal primo luogo al secondo.</summary>
        public sealed class Way
        {
            /// <summary>x, altezza e d di ogni punto.</summary>
            public float[] X, Y, D;
            /// <summary>Quanta strada si è fatta a ogni punto.</summary>
            public float[] Run;
            public bool Sea;
            public float Length => Run[Run.Length - 1];
            /// <summary>I punti di riposo: a che parte (0-1) della strada stanno sulla mappa, e a che distanza qui.</summary>
            internal readonly List<(float part, float run)> Halts = new List<(float, float)>();

            /// <summary>
            /// Quanta strada si è fatta a una certa parte (0-1) del viaggio. I giri attorno alle case allungano solo il loro pezzo: a ogni punto di
            /// riposo si è davvero lì.
            /// </summary>
            public float RunAt(float part)
            {
                (float part, float run) from = (0, 0), to = (1, Length);
                foreach (var h in Halts)
                    if (h.part <= part) from = h;
                    else
                    {
                        to = h;
                        break;
                    }
                return from.run + (to.run - from.run) * (part - from.part) / Math.Max(1e-4f, to.part - from.part);
            }

            /// <summary>Il punto a una certa distanza dalla partenza, e da che parte si va (di lato).</summary>
            public (float x, float y, float d, float side) At(float run)
            {
                if (X.Length == 1) return (X[0], Y[0], D[0], 1);
                run = Math.Max(0, Math.Min(Length, run));
                int a = 0, b = Run.Length - 1;
                while (b - a > 1)
                {
                    var m = (a + b) / 2;
                    if (Run[m] <= run) a = m;
                    else b = m;
                }
                var k = Run[b] > Run[a] ? (run - Run[a]) / (Run[b] - Run[a]) : 0;
                return (X[a] + (X[b] - X[a]) * k, Y[a] + (Y[b] - Y[a]) * k, D[a] + (D[b] - D[a]) * k, X[b] - X[a]);
            }
        }

        private readonly ConcurrentDictionary<string, Point[]> _spots = new ConcurrentDictionary<string, Point[]>();
        private readonly ConcurrentDictionary<(string, string), Way> _ways = new ConcurrentDictionary<(string, string), Way>();

        /// <summary>
        /// Quanto costa passare da un punto: 1 = libero, 4 = dietro o a ridosso di una casa (meglio davanti), da <see cref="Blocked"/> in su non si passa.
        /// </summary>
        /// <param name="spare">Quanto stare più larghi del minimo: chi sceglie la strada si tiene un margine.</param>
        public int Cost(float x, float d, float spare = 0)
        {
            var cost = 1;
            var near = In(_sitesNear, x, d);
            if (near != null)
                foreach (var s in near)
                foreach (var o in Town(s).Solids)
                {
                    float p = x - o.X, q = d - o.D, u = p * o.Cos - q * o.Sin, w = p * o.Sin + q * o.Cos;
                    var post = o.X1 - o.X0 < 1;
                    var m = (post ? 0.2f : 0.42f) + spare;
                    if (u < o.X0 - m || u > o.X1 + m || w > o.D1 + Math.Min(m, 0.3f + spare) || w < o.D0 - 1.6f) continue;
                    if (w > o.D0 - m) return Blocked;
                    if (!post) cost = 4;
                }
            var road = ToRoad(x, d);
            // Sulla strada non cresce niente: non serve nemmeno sapere che alberi ci sono attorno.
            if (road < 0.4f) return cost;
            if (Height(x, d, road) < 0.12f + spare * 0.2f && road > 0.5f - spare) return Blocked;
            for (var j = (int)((d - 0.7f) / Tile); j <= (int)((d + 0.7f) / Tile); j++)
            for (var i = (int)((x - 0.7f) / Tile); i <= (int)((x + 0.7f) / Tile); i++)
                foreach (var t in Trees(i, j))
                    if ((t.X - x) * (t.X - x) + (t.D - d) * (t.D - d) < (0.55f + spare) * (0.55f + spare)) return Blocked;
            return cost;
        }

        /// <summary>Due che si fermano così vicini, visti dalla telecamera, sarebbero uno sull'altro: in profondità serve più spazio.</summary>
        public static bool Crowded(Point a, Point b) => Math.Abs(a.X - b.X) < 1.1f && Math.Abs(a.D - b.D) < 1.9f;

        /// <summary>I posti liberi di un luogo, dal più vicino al centro: chi si ferma ne prende uno ciascuno.</summary>
        public IReadOnlyList<Point> Spots(Site s) => _spots.GetOrAdd(s.Id, _ =>
        {
            // Si parte da fuori e si entra dove si può: un angolo chiuso tra le case non è un posto dove fermarsi.
            const float grain = 0.3f;
            int half = (int)Math.Ceiling((s.R + 2.5f) / grain), side = half * 2 + 1;
            var cost = new int[side * side];
            Point Of(int c) => new Point(s.X + (c % side - half) * grain, s.D + (c / side - half) * grain);
            for (var c = 0; c < cost.Length; c++) cost[c] = Cost(Of(c).X, Of(c).D, Spare + 0.1f); // un po' più stretto di chi cammina: così ci si arriva di sicuro
            bool[] From(IEnumerable<int> gates)
            {
                var been = new bool[cost.Length];
                var queue = new Queue<int>();
                void Enter(int c)
                {
                    if (been[c] || cost[c] >= Blocked) return;
                    been[c] = true;
                    queue.Enqueue(c);
                }
                foreach (var c in gates) Enter(c);
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue();
                    if (c % side > 0) Enter(c - 1);
                    if (c % side < side - 1) Enter(c + 1);
                    if (c >= side) Enter(c - side);
                    if (c < side * (side - 1)) Enter(c + side);
                }
                return been;
            }
            // Un luogo può essere diviso in due da un fiume o dalle case: ci si ferma dove arrivano più strade.
            var roads = new List<int>();
            foreach (var r in Roads)
            {
                if (r.Sea || r.A != s && r.B != s) continue;
                var pts = r.A == s ? r.Points : Enumerable.Reverse(r.Points);
                var p = pts.First(q => Dist(q.X - s.X, q.D - s.D) > s.R + 1.7f);
                roads.Add((int)Math.Round((p.D - s.D) / grain + half) * side + (int)Math.Round((p.X - s.X) / grain + half));
            }
            var reached = roads.Select(g => From(new[] { g })).OrderByDescending(been => roads.Count(g => been[g])).FirstOrDefault();
            if (reached == null || !reached.Any(b => b))
                reached = From(Enumerable.Range(0, side).SelectMany(k => new[] { k, k * side, (side - 1) * side + k, k * side + side - 1 }));
            var found = new List<Point>();
            // Un po' più avanti del centro, così le case non coprono chi si ferma.
            var all = Enumerable.Range(0, cost.Length).Where(c => reached[c]).OrderBy(c => Dist(Of(c).X - s.X, Of(c).D - s.D - s.R * 0.25f)).ToList();
            foreach (var worst in new[] { 1, 4 })
            foreach (var c in all)
            {
                if (found.Count >= 12) break;
                if (cost[c] > worst || found.Any(f => Crowded(f, Of(c)))) continue;
                found.Add(Of(c));
            }
            if (found.Count == 0) found.Add(new Point(s.X, s.D));
            return found.ToArray();
        });

        /// <summary>La strada tra due luoghi vicini, da percorrere. Tra luoghi senza strada si va dritti.</summary>
        public Way Walk(string from, string to) => _ways.GetOrAdd((from, to), key =>
        {
            Site a = _byId[key.Item1], b = _byId[key.Item2];
            if (string.CompareOrdinal(key.Item1, key.Item2) > 0)
            {
                // Andata e ritorno sono la stessa strada.
                var back = Walk(key.Item2, key.Item1);
                float[] Flip(float[] v) => v.Reverse().ToArray();
                var way = new Way { X = Flip(back.X), Y = Flip(back.Y), D = Flip(back.D), Run = back.Run.Reverse().Select(r => back.Length - r).ToArray(), Sea = back.Sea };
                foreach (var h in Enumerable.Reverse(back.Halts)) way.Halts.Add((1 - h.part, back.Length - h.run));
                return way;
            }
            Point start = Spots(a)[0], end = Spots(b)[0];
            _roadOf.TryGetValue((a.Id, b.Id), out var road);
            var pts = road == null ? new List<Point> { start, end } : new List<Point>(road.Points);
            if (road != null && road.A != a) pts.Reverse();
            var sea = road == null || road.Sea;
            var steps = new List<Point> { start };
            if (!sea)
            {
                // I pezzi liberi della strada restano com'è; dove c'è qualcosa in mezzo ci si gira attorno.
                var fine = new List<Point>();
                for (var i = 0; i < pts.Count - 1; i++)
                for (var k = 0; k < 3; k++) fine.Add(new Point(pts[i].X + (pts[i + 1].X - pts[i].X) * k / 3, pts[i].D + (pts[i + 1].D - pts[i].D) * k / 3));
                fine.Add(pts[pts.Count - 1]);
                var gap = true;
                var skip = 0;
                foreach (var p in fine)
                {
                    if (skip-- > 0) continue;
                    skip = 0;
                    if (Dist(p.X - a.X, p.D - a.D) < 1 || Dist(p.X - b.X, p.D - b.D) < 1 || Cost(p.X, p.D, Spare) > 1)
                    {
                        gap = true;
                        continue;
                    }
                    // Tra due punti liberi può esserci lo spigolo di una casa: anche lì ci si gira attorno.
                    if (!gap && Open(steps[steps.Count - 1], p)) steps.Add(p);
                    // Un punto libero ma chiuso tutt'attorno (tra una casa e lo steccato) non serve: si prova più avanti.
                    else if (!Around(steps, p))
                    {
                        skip = 3;
                        continue;
                    }
                    gap = false;
                }
                // L'ultimo pezzo può finire in un angolo chiuso, o davanti a una casa che chiude la strada: si prova un giro più largo,
                // e se non basta si torna indietro finché si trova da dove passare.
                var there = Around(steps, end) || Around(steps, end, 10, 0.02f) || Around(steps, end, 24);
                while (!there && steps.Count > 1)
                {
                    steps.RemoveRange(Math.Max(1, steps.Count - 12), Math.Min(12, steps.Count - 1));
                    there = Around(steps, end, 16);
                }
                if (!there && !Around(steps, end, 40)) steps.Add(end);
            }
            else steps.Add(end);
            var paced = Paced(steps, sea);
            float last = 0;
            foreach (var h in Map.Halts(a.Id, b.Id))
            {
                var s = Find(h.Id);
                if (s == null) continue;
                var near = Enumerable.Range(0, paced.X.Length).OrderBy(i => Dist(paced.X[i] - s.X, paced.D[i] - s.D)).First();
                if (paced.Run[near] <= last) continue;
                paced.Halts.Add((h.At, last = paced.Run[near]));
            }
            return paced;
        });

        private Way Paced(List<Point> pts, bool sea)
        {
            var even = new List<Point> { pts[0] };
            var last = pts[0];
            foreach (var p in pts)
                for (var l = last.To(p); l >= Stride; l = last.To(p))
                    even.Add(last = new Point(last.X + (p.X - last.X) * Stride / l, last.D + (p.D - last.D) * Stride / l));
            if (last.To(pts[pts.Count - 1]) > 0.02f) even.Add(pts[pts.Count - 1]);
            if (!sea)
                for (var i = 1; i < even.Count - 1; i++) even[i] = Aside(even[i]);
            var w = new Way { X = even.Select(p => p.X).ToArray(), D = even.Select(p => p.D).ToArray(), Y = even.Select(p => Math.Max(WaterLevel, Height(p.X, p.D))).ToArray(), Run = new float[even.Count], Sea = sea };
            for (var i = 1; i < even.Count; i++) w.Run[i] = w.Run[i - 1] + even[i - 1].To(even[i]);
            return w;
        }

        private bool Open(Point a, Point b)
        {
            for (var k = 1; k < 4; k++)
                if (Cost(a.X + (b.X - a.X) * k / 4, a.D + (b.D - a.D) * k / 4, Spare) >= Blocked) return false;
            return true;
        }

        /// <summary>Lo stesso punto, o il più vicino dove si può stare: i passi tagliano un poco gli spigoli.</summary>
        private Point Aside(Point p)
        {
            if (Cost(p.X, p.D) < Blocked) return p;
            for (var r = 0.08f; r < 0.7f; r += 0.08f)
            for (var k = 0; k < 16; k++)
            {
                var q = new Point(p.X + (float)Math.Cos(k * Math.PI / 8) * r, p.D + (float)Math.Sin(k * Math.PI / 8) * r);
                if (Cost(q.X, q.D) < Blocked) return q;
            }
            return p;
        }

        /// <summary>Aggiunge al cammino il giro più breve fino a un punto, passando dove si può. Falso se non ci si arriva.</summary>
        private bool Around(List<Point> way, Point to, float margin = 10, float spare = Spare)
        {
            var from = way[way.Count - 1];
            float x0 = Math.Min(from.X, to.X) - margin, d0 = Math.Min(from.D, to.D) - margin;
            int n = (int)Math.Ceiling((Math.Abs(from.X - to.X) + margin * 2) / Grain), m = (int)Math.Ceiling((Math.Abs(from.D - to.D) + margin * 2) / Grain);
            int Of(Point p) => (int)Math.Round((p.D - d0) / Grain) * n + (int)Math.Round((p.X - x0) / Grain);
            int start = Of(from), goal = Of(to), gi = goal % n, gj = goal / n;
            var cost = new float[n * m];
            var came = new int[n * m];
            var price = new byte[n * m];
            for (var i = 0; i < cost.Length; i++) (cost[i], came[i]) = (float.MaxValue, -1);
            cost[start] = 0;
            var open = new SortedSet<(float, int)> { (0, start) };
            while (open.Count > 0)
            {
                var next = open.Min;
                open.Remove(next);
                var c = next.Item2;
                if (c == goal) break;
                int i = c % n, j = c / n;
                for (var v = -1; v <= 1; v++)
                for (var u = -1; u <= 1; u++)
                {
                    if (u == 0 && v == 0 || i + u < 0 || i + u >= n || j + v < 0 || j + v >= m) continue;
                    var t = c + v * n + u;
                    if (price[t] == 0) price[t] = (byte)Cost(x0 + (i + u) * Grain, d0 + (j + v) * Grain, spare);
                    if (price[t] >= Blocked && t != goal) continue;
                    // In diagonale non si passa tra due spigoli che si toccano.
                    if (u != 0 && v != 0 && price[c + u] >= Blocked && price[c + v * n] >= Blocked) continue;
                    var e = cost[c] + (u != 0 && v != 0 ? 1.41421f : 1) * price[t];
                    if (e >= cost[t] - 1e-4f) continue;
                    float Left() => e + Dist(i + u - gi, j + v - gj);
                    if (cost[t] < float.MaxValue) open.Remove((cost[t] + Dist(i + u - gi, j + v - gj), t));
                    cost[t] = e;
                    came[t] = c;
                    open.Add((Left(), t));
                }
            }
            if (came[goal] < 0 && goal != start) return false;
            var path = new List<Point>();
            for (var c = goal; c >= 0; c = came[c]) path.Add(new Point(x0 + c % n * Grain, d0 + c / n * Grain));
            path.Reverse();
            path[0] = from;
            path[path.Count - 1] = to;
            // Gli spigoli si smussano, senza mai finire dentro qualcosa.
            for (var k = 0; k < 6; k++)
                for (var i = 1; i < path.Count - 1; i++)
                {
                    var q = new Point((path[i - 1].X + path[i].X * 2 + path[i + 1].X) / 4, (path[i - 1].D + path[i].D * 2 + path[i + 1].D) / 4);
                    if (Cost(q.X, q.D, spare) < Blocked) path[i] = q;
                }
            way.AddRange(path.Skip(1));
            return true;
        }
    }
}
