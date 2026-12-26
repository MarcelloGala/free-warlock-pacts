using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// La rete della Tessitrice sulla mappa: una sola, e solo sulle zone conquistate. Ogni paese suo è un nucleo da cui partono i fili, tesi fino al bordo
    /// della zona; dove due tele si toccano lo stesso filo passa dall'una all'altra; un luogo piccolo entra nella tela del paese vicino. Quando si
    /// conquista qualcosa la rete ci cresce sopra, partendo dal nucleo più vicino.
    /// Si vede solo da lontanissimo, dove il mondo sembra piccolo: i conti si fanno su un mondo rimpicciolito (<see cref="MapLand.Grow"/>), e si
    /// allargano quando si disegna.
    /// </summary>
    public sealed class MapWeb
    {
        private const float Grow = MapLand.Grow;
        /// <summary>Quanto si allarga la zona di un luogo, e a che velocità crescono i fili (unità al secondo).</summary>
        public const float Reach = 13.5f, Speed = 7;
        private const float Px = 0.96f, StepLength = 0.8f, RopeWidth = 0.034f, Never = 1e9f, Already = -9;

        /// <summary>Uno dei tuoi che si muove: passando sulla rete la tira e ci si aggancia.</summary>
        public sealed class Walker
        {
            public float X, Y, D, R, G, B;
            internal int First, Second;
            internal float Near1, Near2;
        }

        private struct Node
        {
            public float X, Y, D;
            /// <summary>Distanza dal cuore della rete lungo i fili: ci corrono sopra i lampi.</summary>
            public float Far;
            /// <summary>Quando la crescita arriva qui, e quando questo filo vecchio se ne va.</summary>
            public float Born, Dies;
            public float Phase;
        }

        private struct Strand
        {
            public int A, B;
            public float Width, Power;
        }

        /// <summary>La rete com'è tessuta per un certo elenco di luoghi.</summary>
        private sealed class Weave
        {
            public float X0, D0, Start;
            public int N, M;
            public bool[] Mine;
            public float[] Born, G;
            public int[] Of, From;
            public List<MapLand.Site> Cores, Owned;
            public readonly List<Node> Nodes = new List<Node>();
            public readonly List<Strand> Strands = new List<Strand>();
            public float[] Live;

            public int CellAt(float x, float d)
            {
                int i = (int)Math.Floor((x - X0) / Px), j = (int)Math.Floor((d - D0) / Px);
                return i < 0 || j < 0 || i >= N || j >= M ? -1 : j * N + i;
            }

            public float Cx(int c) => X0 + (c % N + 0.5f) * Px;
            public float Cd(int c) => D0 + (c / N + 0.5f) * Px;

            public bool Has(float x, float d)
            {
                var c = CellAt(x, d);
                return c >= 0 && Mine[c];
            }
        }

        private readonly MapLand _land;
        private readonly Dictionary<string, float> _grown = new Dictionary<string, float>();
        private Weave _now, _old;
        private string _signature = "";
        private float _last;

        private readonly Dictionary<string, MapLand.Site> _sites;

        public MapWeb(MapLand land)
        {
            _land = land;
            _sites = land.Sites.ToDictionary(s => s.Id, s => new MapLand.Site { Id = s.Id, Type = s.Type, Index = s.Index, X = s.X / Grow, D = s.D / Grow, R = s.R / Grow, Town = s.Town, Top = (s.Y + (s.Top - s.Y) * 3) / Grow });
        }

        private float Ground(float x, float d) => _land.Height(x * Grow, d * Grow, 9, 2) / Grow;

        /// <summary>La zona illuminata: luce 0-255 per ogni quadretto del rettangolo, riga per riga verso sud. Cambia quando <see cref="ZoneDirty"/> è vero.</summary>
        public byte[] Zone { get; private set; } = new byte[1];
        private float[] _light = new float[1];
        public int ZoneW { get; private set; } = 1;
        public int ZoneH { get; private set; } = 1;
        private float _zoneX, _zoneD;
        /// <summary>Dov'è il rettangolo nel mondo vero, e quanto è largo.</summary>
        public float ZoneX => _zoneX * Grow;
        public float ZoneD => _zoneD * Grow;
        public float ZoneWidth => ZoneW * Px * Grow;
        public float ZoneDepth => ZoneH * Px * Grow;
        public bool ZoneDirty { get; set; } = true;

        public int NodeCount => _now?.Nodes.Count ?? 0;
        public int StrandCount => _now?.Strands.Count ?? 0;
        public IReadOnlyList<string> Cores => _now == null ? (IReadOnlyList<string>)Array.Empty<string>() : _now.Cores.Select(c => c.Id).ToList();

        /// <summary>Quanto la rete ha già preso un luogo, da 0 a 1.</summary>
        public float Grown(string id) => _grown.TryGetValue(id, out var g) ? g : 0;

        /// <summary>Tutta la rete è un pezzo solo? (Si percorrono i fili partendo da uno qualunque.)</summary>
        public bool Single
        {
            get
            {
                if (_now == null || _now.Nodes.Count == 0) return true;
                // Due punti che quasi si toccano sono annodati: i giri si appoggiano ai fili tesi.
                const float touch = 0.45f;
                var cells = new Dictionary<(int, int), List<int>>();
                (int, int) At(Node p) => ((int)Math.Floor(p.X / touch), (int)Math.Floor(p.D / touch));
                for (var i = 0; i < _now.Nodes.Count; i++)
                {
                    if (!cells.TryGetValue(At(_now.Nodes[i]), out var l)) cells[At(_now.Nodes[i])] = l = new List<int>();
                    l.Add(i);
                }
                var up = Enumerable.Range(0, _now.Nodes.Count).ToArray();
                int Root(int i)
                {
                    while (up[i] != i) i = up[i] = up[up[i]];
                    return i;
                }
                for (var i = 0; i < _now.Nodes.Count; i++)
                {
                    var p = _now.Nodes[i];
                    var (cx, cd) = At(p);
                    for (var v = -1; v <= 1; v++)
                    for (var u = -1; u <= 1; u++)
                        if (cells.TryGetValue((cx + u, cd + v), out var l))
                            foreach (var o in l)
                                if (o < i && MapLand.Dist(_now.Nodes[o].X - p.X, _now.Nodes[o].D - p.D) < touch) up[Root(o)] = Root(i);
                }
                foreach (var s in _now.Strands) up[Root(s.A)] = Root(s.B);
                return _now.Strands.Select(s => Root(s.A)).Distinct().Count() <= 1;
            }
        }

        /// <summary>Quanti fili escono dalle zone conquistate di più di un quadretto, corde tra i nuclei a parte (deve essere zero).</summary>
        public int Outside
        {
            get
            {
                bool In(Node p) => _now.Has(p.X, p.D) || _now.Has(p.X + Px, p.D) || _now.Has(p.X - Px, p.D) || _now.Has(p.X, p.D + Px) || _now.Has(p.X, p.D - Px);
                return _now == null ? 0 : _now.Strands.Count(s => s.Width != RopeWidth && !(In(_now.Nodes[s.A]) && In(_now.Nodes[s.B])));
            }
        }

        // ---------------------------------------------------------------- un frame

        /// <summary>
        /// Da chiamare a ogni frame con i luoghi conquistati: si accorge da sola di cosa è cambiato. La prima volta la rete c'è già, poi cresce.
        /// </summary>
        public void Update(float t, IReadOnlyCollection<string> owned)
        {
            var dt = Math.Min(0.1f, Math.Max(0, t - _last));
            _last = t;
            var sign = string.Join(",", owned.OrderBy(o => o, StringComparer.Ordinal));
            if (_now == null || sign != _signature)
            {
                Weft(t, owned.Where(_sites.ContainsKey).Select(id => _sites[id]).OrderBy(s => s.Index).ToList(), _now == null);
                _signature = sign;
            }
            var front = (t - _now.Start) * Speed;
            if (front > 90) _old = null;
            foreach (var s in _now.Owned)
            {
                var c = _now.CellAt(s.X, s.D);
                var g = Math.Max(0, Math.Min(1, (front - _now.Born[c]) / 6));
                _grown[s.Id] = Math.Max(Grown(s.Id), g);
            }
            foreach (var id in _grown.Keys.Where(k => _now.Owned.All(o => o.Id != k)).ToList())
                if ((_grown[id] -= dt) <= 0) _grown.Remove(id);
            Light(front, dt);
        }

        private bool _lighting = true;

        private void Light(float front, float dt)
        {
            if (!_lighting) return;
            _lighting = false;
            for (var n = 0; n < _light.Length; n++)
            {
                var want = _now.Mine[n] && front > _now.Born[n] ? 1 : 0;
                if (_light[n] != want)
                {
                    _light[n] += Math.Max(-dt * 1.6f, Math.Min(dt * 1.6f, want - _light[n]));
                    _lighting = true;
                }
                else if (_now.Mine[n] && want == 0 && _now.Born[n] < Never) _lighting = true;
                Zone[n] = (byte)(_light[n] * 255);
            }
            ZoneDirty = true;
        }

        /// <summary>I fili di questo frame, con le onde, i lampi che partono dal cuore e chi ci cammina sopra.</summary>
        public void Draw(float t, IReadOnlyList<Walker> walkers, MapStrands to)
        {
            if (_now == null) return;
            var front = (t - _now.Start) * Speed;
            if (_old != null) Lay(_old, t, front, true, walkers, to);
            Lay(_now, t, front, false, walkers, to);
        }

        private static void Lay(Weave w, float t, float front, bool leaving, IReadOnlyList<Walker> walkers, MapStrands to)
        {
            var live = w.Live ??= new float[w.Nodes.Count * 4];
            foreach (var u in walkers) (u.First, u.Second, u.Near1, u.Near2) = (-1, -1, 9, 9);
            for (var i = 0; i < w.Nodes.Count; i++)
            {
                var p = w.Nodes[i];
                var o = i * 4;
                var power = leaving ? 1 : MapLand.Clamp((front - p.Born) / 1.4f);
                if (leaving) power *= MapLand.Clamp(1 - (front - p.Dies) / 6);
                live[o + 3] = 0;
                if (power <= 0) continue;
                float k = ((p.Far - t * 8) % 42 + 42) % 42 - 21, wave = (float)Math.Exp(-k * k * 0.35f), head = !leaving && front - p.Born < 5 && p.Born > -5 ? 1.6f * (1 - (front - p.Born) / 5) : 0;
                float x = p.X + (float)Math.Sin(t * 1.1f + p.Phase) * 0.045f, y = p.Y + (float)Math.Sin(t * 1.5f + p.Far * 0.9f) * 0.06f + wave * 0.22f, d = p.D + (float)Math.Cos(t * 1.3f + p.Phase) * 0.045f, f = power * (1 + wave * 1.1f + head);
                if (!leaving)
                    foreach (var u in walkers)
                    {
                        float dx = u.X / Grow - p.X, dd = u.D / Grow - p.D, far = dx * dx + dd * dd;
                        if (far >= 12) continue;
                        var e = (1 - far / 12) * (1 - far / 12);
                        x += dx * e * 0.3f;
                        d += dd * e * 0.3f;
                        y += (float)Math.Sin(t * 9 - far * 2) * 0.09f * e;
                        f += e * 0.8f;
                        if (far < u.Near1) (u.Near2, u.Second, u.Near1, u.First) = (u.Near1, u.First, far, i);
                        else if (far < u.Near2) (u.Near2, u.Second) = (far, i);
                    }
                (live[o], live[o + 1], live[o + 2], live[o + 3]) = (x, y, d, f);
            }
            foreach (var s in w.Strands)
            {
                int a = s.A * 4, b = s.B * 4;
                var f = Math.Min(live[a + 3], live[b + 3]) * s.Power;
                if (f >= 0.015f) to.Add(live[a] * Grow, live[a + 1] * Grow, live[a + 2] * Grow, live[b] * Grow, live[b + 1] * Grow, live[b + 2] * Grow, s.Width * Grow, 0.85f * f, 0.45f * f, 1.6f * f);
            }
            if (leaving) return;
            // Chi passa sulla rete ci si aggancia: due fili corti, del suo colore.
            foreach (var u in walkers)
            foreach (var v in new[] { u.First, u.Second })
                if (v >= 0 && live[v * 4 + 3] > 0.3f) to.Add(u.X, u.Y + 0.4f * Grow, u.D, live[v * 4] * Grow, live[v * 4 + 1] * Grow, live[v * 4 + 2] * Grow, 0.045f * Grow, u.R, u.G, u.B);
        }

        // ---------------------------------------------------------------- tessere

        private void Weft(float t, List<MapLand.Site> owned, bool atOnce)
        {
            var w = new Weave { Start = t, Owned = owned };
            Zones(w);
            Hearts(w);
            var before = _now;
            var wasCore = new HashSet<string>((before?.Cores ?? w.Cores).Select(c => c.Id));
            bool WasMine(int c) => before == null || before.Has(w.Cx(c), w.Cd(c));
            var isNew = w.Cores.Select(c => !atOnce && !wasCore.Contains(c.Id)).ToArray();

            // Le corde: ogni nucleo è legato al più vicino già nella rete, a partire dal cuore.
            var heart = new float[w.Cores.Count];
            var arrives = new float[w.Cores.Count];
            var ropes = new List<(int a, int b, float l)>();
            var tied = new List<int>();
            if (w.Cores.Count > 0) tied.Add(0);
            while (tied.Count < w.Cores.Count)
            {
                float best = Never;
                int a = 0, b = 0;
                foreach (var p in tied)
                    for (var k = 0; k < w.Cores.Count; k++)
                    {
                        if (tied.Contains(k)) continue;
                        var d = Between(w.Cores[k], w.Cores[p]) + (isNew[p] ? 60 : 0);
                        if (d < best) (best, a, b) = (d, p, k);
                    }
                tied.Add(b);
                var l = Between(w.Cores[a], w.Cores[b]);
                heart[b] = heart[a] + l;
                arrives[b] = isNew[b] ? arrives[a] + l : 0;
                ropes.Add((a, b, l));
            }

            // Quando la crescita arriva in ogni punto.
            var first = w.Cores.Select(_ => Never).ToArray();
            for (var c = 0; c < w.Mine.Length; c++)
                if (w.Mine[c] && w.Of[c] >= 0 && !WasMine(c)) first[w.Of[c]] = Math.Min(first[w.Of[c]], w.G[c]);
            float When(int core, int cell, float far) =>
                atOnce ? Already : isNew[core] ? arrives[core] + far : cell >= 0 && w.Mine[cell] && !WasMine(cell) ? Math.Max(0, far - first[core]) : Already;
            w.Born = new float[w.Mine.Length];
            for (var c = 0; c < w.Mine.Length; c++) w.Born[c] = w.Mine[c] && w.Of[c] >= 0 ? When(w.Of[c], c, w.G[c]) : Never;

            Threads(w, heart, When);
            foreach (var (a, b, l) in ropes) Rope(w, a, b, l, heart[a], isNew[b] ? (Func<float, float>)(s => arrives[a] + s) : s => atOnce || before != null && before.Cores.Contains(w.Cores[b]) ? Already : 0);

            if (before != null && !atOnce)
            {
                _old = before;
                for (var i = 0; i < before.Nodes.Count; i++)
                {
                    var n = before.Nodes[i];
                    var c = w.CellAt(n.X, n.D);
                    n.Dies = c >= 0 && w.Mine[c] && w.Of[c] >= 0 ? Math.Max(0, w.Born[c]) : 0;
                    before.Nodes[i] = n;
                }
            }
            CarryLight(w, atOnce);
            _now = w;
        }

        /// <summary>La luce della zona passa sul rettangolo nuovo, senza spegnersi.</summary>
        private void CarryLight(Weave w, bool atOnce)
        {
            var light = new float[w.N * w.M];
            for (var c = 0; c < light.Length; c++)
            {
                if (atOnce) light[c] = w.Mine[c] ? 1 : 0;
                else
                {
                    int i = (int)Math.Round((w.Cx(c) - _zoneX) / Px - 0.5f), j = (int)Math.Round((w.Cd(c) - _zoneD) / Px - 0.5f);
                    if (i >= 0 && j >= 0 && i < ZoneW && j < ZoneH) light[c] = _light[j * ZoneW + i];
                }
            }
            (_light, Zone, ZoneW, ZoneH, _zoneX, _zoneD) = (light, new byte[light.Length], w.N, w.M, w.X0, w.D0);
            _lighting = true;
        }

        private static float Between(MapLand.Site a, MapLand.Site b) => MapLand.Dist(a.X - b.X, a.D - b.D);

        /// <summary>Quali quadretti sono suoi: quelli più vicini a un luogo conquistato che a ogni altro, all'asciutto.</summary>
        private void Zones(Weave w)
        {
            if (w.Owned.Count == 0) (w.N, w.M) = (1, 1);
            else
            {
                // Il rettangolo sta sulla stessa quadrettatura anche quando si allarga, così la zona non trema.
                float Down(float v) => (float)Math.Floor(v / Px) * Px;
                w.X0 = Down(w.Owned.Min(s => s.X) - Reach - 3);
                w.D0 = Down(w.Owned.Min(s => s.D) - Reach - 3);
                w.N = (int)Math.Ceiling((w.Owned.Max(s => s.X) + Reach + 3 - w.X0) / Px);
                w.M = (int)Math.Ceiling((w.Owned.Max(s => s.D) + Reach + 3 - w.D0) / Px);
            }
            w.Mine = new bool[w.N * w.M];
            if (w.Owned.Count == 0) return;
            var mine = new HashSet<MapLand.Site>(w.Owned);
            var near = _sites.Values.Where(s => s.X > w.X0 - Reach && s.D > w.D0 - Reach && s.X < w.X0 + w.N * Px + Reach && s.D < w.D0 + w.M * Px + Reach).ToList();
            for (var c = 0; c < w.Mine.Length; c++)
            {
                float x = w.Cx(c), d = w.Cd(c), best = Never, far = Never;
                MapLand.Site owner = null;
                foreach (var s in near)
                {
                    float l = MapLand.Dist(s.X - x, s.D - d), weigh = l * (s.Id == "gormash" ? 0.8f : 1);
                    if (weigh < best) (best, far, owner) = (weigh, l, s);
                }
                w.Mine[c] = owner != null && far < Reach && mine.Contains(owner) && (far < 2 || Ground(x, d) > 0.05f);
            }
        }

        /// <summary>I nuclei: i paesi e le città, più i luoghi rimasti staccati da ogni paese (ci arriva comunque una corda).</summary>
        private void Hearts(Weave w)
        {
            var old = _now?.Cores ?? new List<MapLand.Site>();
            w.Cores = w.Owned.Where(s => s.Town).OrderBy(s => old.Any(o => o.Id == s.Id) ? 0 : 1).ThenBy(s => s.Id == "gormash" ? 0 : 1).ThenBy(s => s.Index).ToList();
            Spread(w);
            foreach (var s in w.Owned)
                if (w.Of[w.CellAt(s.X, s.D)] < 0)
                {
                    w.Cores.Add(s);
                    Spread(w);
                }
        }

        /// <summary>Quanto dista ogni quadretto dal nucleo più vicino, camminando solo sulle zone conquistate.</summary>
        private static void Spread(Weave w)
        {
            var n = w.N * w.M;
            (w.G, w.Of, w.From) = (new float[n], new int[n], new int[n]);
            for (var c = 0; c < n; c++) (w.G[c], w.Of[c], w.From[c]) = (Never, -1, -1);
            var buckets = new List<List<int>>();
            void Push(int c)
            {
                var at = (int)(w.G[c] * 4);
                while (buckets.Count <= at) buckets.Add(new List<int>());
                buckets[at].Add(c);
            }
            for (var k = 0; k < w.Cores.Count; k++)
            {
                var c = w.CellAt(w.Cores[k].X, w.Cores[k].D);
                (w.G[c], w.Of[c]) = (0, k);
                Push(c);
            }
            for (var b = 0; b < buckets.Count; b++)
                for (var q = 0; q < buckets[b].Count; q++)
                {
                    var c = buckets[b][q];
                    if ((int)(w.G[c] * 4) != b) continue;
                    int i = c % w.N, j = c / w.N;
                    for (var v = -1; v <= 1; v++)
                    for (var u = -1; u <= 1; u++)
                    {
                        if (u == 0 && v == 0 || i + u < 0 || i + u >= w.N || j + v < 0 || j + v >= w.M) continue;
                        var to = c + v * w.N + u;
                        var far = w.G[c] + (u != 0 && v != 0 ? 1.41421f : 1) * Px;
                        if (!w.Mine[to] || far >= w.G[to] - 1e-3f) continue;
                        (w.G[to], w.Of[to], w.From[to]) = (far, w.Of[c], c);
                        Push(to);
                    }
                }
        }

        private sealed class Hook
        {
            public float X, D;
            public int Core, Other = -1, Node = -1;
            public MapLand.Site Site;
        }

        private sealed class Ray
        {
            public readonly List<float> Far = new List<float>();
            public readonly List<int> Nodes = new List<int>();
            public float Length;
            public Hook Hook;
        }

        private int Knot(Weave w, float x, float y, float d, float far, float born)
        {
            w.Nodes.Add(new Node { X = x, Y = y, D = d, Far = far, Born = born, Dies = Never, Phase = MapLand.Hash(w.Nodes.Count, 7) * 6.28f });
            return w.Nodes.Count - 1;
        }

        /// <summary>L'altezza dei fili: scendono dal tetto del nucleo e poi stanno poco sopra il terreno.</summary>
        private float Up(MapLand.Site core, float x, float d, float far)
        {
            float ground = Ground(x, d) + 0.45f, k = Math.Min(1, far / 5);
            return Math.Max(ground, core.Top * (1 - k) + ground * k);
        }

        private static bool Sees(Weave w, float x0, float d0, float x1, float d1)
        {
            var n = (int)Math.Ceiling(MapLand.Dist(x1 - x0, d1 - d0) / 0.3f);
            for (var i = 0; i <= n; i++)
            {
                var k = n == 0 ? 0 : i / (float)n;
                if (!w.Has(x0 + (x1 - x0) * k, d0 + (d1 - d0) * k)) return false;
            }
            return true;
        }

        private void Threads(Weave w, float[] heart, Func<int, int, float, float> when)
        {
            var hooks = Hooks(w);
            var rays = w.Cores.Select(_ => new List<Ray>()).ToArray();
            var done = new HashSet<(int, int)>();
            foreach (var h in hooks)
            foreach (var k in h.Other >= 0 ? new[] { h.Core, h.Other } : new[] { h.Core })
            {
                var ray = Stretch(w, h, k, rays[k], heart[k], when, done);
                if (ray != null) rays[k].Add(ray);
            }
            for (var k = 0; k < w.Cores.Count; k++) Rings(w, k, rays[k], heart[k], when);
            Stitch(w, hooks, rays);
        }

        /// <summary>Dove si attaccano i fili: sul bordo della zona, sulla giunta con un'altra tela, e nei luoghi piccoli.</summary>
        private static List<Hook> Hooks(Weave w)
        {
            var hooks = new List<Hook>();
            void Take(int cell, int other, float gap)
            {
                float x = w.Cx(cell), d = w.Cd(cell);
                var k = w.Of[cell];
                if (!hooks.Exists(h => (h.Core == k || h.Other == k) && MapLand.Dist(h.X - x, h.D - d) < gap)) hooks.Add(new Hook { X = x, D = d, Core = k, Other = other });
            }
            foreach (var s in w.Owned)
            {
                var k = w.Of[w.CellAt(s.X, s.D)];
                if (k >= 0 && w.Cores[k] != s) hooks.Add(new Hook { X = s.X, D = s.D, Core = k, Site = s });
            }
            var rim = new List<int>();
            var seam = new List<(int cell, int other)>();
            for (var j = 1; j < w.M - 1; j++)
            for (var i = 1; i < w.N - 1; i++)
            {
                var c = j * w.N + i;
                if (!w.Mine[c] || w.Of[c] < 0) continue;
                var open = false;
                foreach (var o in new[] { 1, -1, w.N, -w.N })
                {
                    if (!w.Mine[c + o]) open = true;
                    else if (w.Of[c + o] > w.Of[c]) seam.Add((c, w.Of[c + o]));
                }
                if (open) rim.Add(c);
            }
            foreach (var (c, other) in seam) Take(c, other, 2.1f);
            double Around(int c) => Math.Atan2(w.Cd(c) - w.Cores[w.Of[c]].D, w.Cx(c) - w.Cores[w.Of[c]].X);
            foreach (var c in rim.OrderBy(c => w.Of[c]).ThenBy(Around)) Take(c, -1, 2.5f + MapLand.Hash(c, 3) * 0.9f);
            return hooks;
        }

        /// <summary>Il filo teso più corto dal nucleo a un aggancio, senza uscire dalle zone conquistate.</summary>
        private Ray Stretch(Weave w, Hook h, int k, List<Ray> others, float heart, Func<int, int, float, float> when, HashSet<(int, int)> done)
        {
            var core = w.Cores[k];
            var via = new List<(float x, float d)> { (h.X, h.D) };
            var cell = w.CellAt(h.X, h.D);
            if (w.Of[cell] != k)
            {
                float best = Never;
                var found = -1;
                int ci = cell % w.N, cj = cell / w.N;
                for (var v = -2; v <= 2; v++)
                for (var u = -2; u <= 2; u++)
                {
                    if (ci + u < 0 || cj + v < 0 || ci + u >= w.N || cj + v >= w.M) continue;
                    var c = cell + v * w.N + u;
                    if (w.Of[c] == k && MapLand.Dist(u, v) < best) (best, found) = (MapLand.Dist(u, v), c);
                }
                if (found < 0) return null;
                cell = found;
            }
            var steps = new List<(float x, float d)>();
            for (var c = cell; c >= 0; c = w.From[c]) steps.Add((w.Cx(c), w.Cd(c)));
            steps[steps.Count - 1] = (core.X, core.D);
            for (var i = -1; i < steps.Count - 1;)
            {
                var (x, d) = via[via.Count - 1];
                var next = i + 1;
                if (Sees(w, x, d, core.X, core.D)) next = steps.Count - 1;
                else
                    for (var j = steps.Count - 1; j > i + 1; j -= 2)
                        if (Sees(w, x, d, steps[j].x, steps[j].d))
                        {
                            next = j;
                            break;
                        }
                via.Add(steps[next]);
                i = next;
            }
            via.Reverse();
            float L(int i) => MapLand.Dist(via[i + 1].x - via[i].x, via[i + 1].d - via[i].d);
            var ray = new Ray { Hook = h };
            for (var i = 0; i < via.Count - 1; i++) ray.Length += L(i);
            var n = Math.Max(2, (int)Math.Ceiling(ray.Length / StepLength));
            int leg = 0;
            float gone = 0;
            for (var q = 0; q <= n; q++)
            {
                var s = ray.Length * q / n;
                while (leg < via.Count - 2 && s > gone + L(leg)) gone += L(leg++);
                var f = Math.Min(1, (s - gone) / Math.Max(1e-4f, L(leg)));
                float x = via[leg].x + (via[leg + 1].x - via[leg].x) * f, d = via[leg].d + (via[leg + 1].d - via[leg].d) * f;
                var id = q == n ? h.Node : -1;
                // Due fili che corrono vicini si uniscono, e si separano più avanti: come rami.
                if (id < 0 && s > 3 && q < n)
                {
                    var best = 0.5f;
                    foreach (var o in others)
                        for (var e = 0; e < o.Nodes.Count; e++)
                        {
                            if (Math.Abs(o.Far[e] - s) >= 0.5f) continue;
                            var p = w.Nodes[o.Nodes[e]];
                            var far = MapLand.Dist(p.X - x, p.D - d);
                            if (far < best) (best, id) = (far, o.Nodes[e]);
                        }
                }
                if (id < 0) id = Knot(w, x, q == n && h.Site != null ? h.Site.Top : Up(core, x, d, s), d, heart + s, when(k, w.CellAt(x, d), s));
                if (q == n) h.Node = id;
                ray.Far.Add(s);
                ray.Nodes.Add(id);
                if (q == 0) continue;
                var pair = (ray.Nodes[q - 1], id);
                if (pair.Item1 != id && done.Add(pair)) w.Strands.Add(new Strand { A = pair.Item1, B = id, Width = h.Site != null ? 0.06f : 0.036f, Power = 1 - 0.5f * Math.Min(1, s / 16) });
            }
            return ray;
        }

        /// <summary>I giri attorno al nucleo: ogni filo è legato al vicino, un po' molle verso l'interno.</summary>
        private void Rings(Weave w, int k, List<Ray> rays, float heart, Func<int, int, float, float> when)
        {
            var core = w.Cores[k];
            var max = rays.Count == 0 ? 0 : rays.Max(r => r.Length);
            var j = 0;
            for (var far = 1.5f; far < max; far += 1.25f + j++ * 0.07f)
            {
                var ring = new List<(float x, float y, float d, double a, int id)>();
                foreach (var r in rays)
                {
                    if (r.Length <= far) continue;
                    var last = r.Far.Count - 1;
                    var at = Math.Min(last, far / r.Length * last);
                    var i = Math.Min(last - 1, (int)at);
                    var f = at - i;
                    Node a = w.Nodes[r.Nodes[i]], b = w.Nodes[r.Nodes[i + 1]];
                    float x = a.X + (b.X - a.X) * f, d = a.D + (b.D - a.D) * f;
                    if (!ring.Exists(o => MapLand.Dist(o.x - x, o.d - d) < 0.16f)) ring.Add((x, a.Y + (b.Y - a.Y) * f, d, Math.Atan2(d - core.D, x - core.X), 0));
                }
                ring.Sort((a, b) => a.a.CompareTo(b.a));
                for (var i = 0; i < ring.Count; i++)
                {
                    var p = ring[i];
                    p.id = Knot(w, p.x, p.y, p.d, heart + far, when(k, w.CellAt(p.x, p.d), far));
                    ring[i] = p;
                }
                for (var i = 0; i < ring.Count && ring.Count > 1; i++)
                {
                    var (a, b) = (ring[i], ring[(i + 1) % ring.Count]);
                    var gap = MapLand.Dist(a.x - b.x, a.d - b.d);
                    if (gap > Math.Max(2.4f, Math.Min(5.5f, far * 0.62f)) || !Sees(w, a.x, a.d, b.x, b.d)) continue;
                    var n = Math.Max(2, Math.Min(4, (int)Math.Round(gap / 0.7f)));
                    var before = a.id;
                    for (var q = 1; q <= n; q++)
                    {
                        var id = b.id;
                        if (q < n)
                        {
                            float u = q / (float)n, sag = 1 - (float)Math.Sin(u * Math.PI) * Math.Min(0.09f, gap * 0.16f / far);
                            float x = core.X + (a.x + (b.x - a.x) * u - core.X) * sag, d = core.D + (a.d + (b.d - a.d) * u - core.D) * sag;
                            // Dove la zona fa una rientranza il giro resta dritto.
                            if (!w.Has(x, d)) (x, d) = (a.x + (b.x - a.x) * u, a.d + (b.d - a.d) * u);
                            id = Knot(w, x, Up(core, x, d, far), d, heart + far, when(k, w.CellAt(x, d), far));
                        }
                        w.Strands.Add(new Strand { A = before, B = id, Width = 0.02f, Power = Math.Max(0.26f, 0.62f - 0.03f * j) });
                        before = id;
                    }
                }
            }
        }

        /// <summary>La cucitura: dove due tele si toccano i fili si incrociano a zigzag da una parte all'altra.</summary>
        private static void Stitch(Weave w, List<Hook> hooks, List<Ray>[] rays)
        {
            foreach (var g in hooks.Where(h => h.Other >= 0).GroupBy(h => (a: Math.Min(h.Core, h.Other), b: Math.Max(h.Core, h.Other))))
            {
                MapLand.Site p = w.Cores[g.Key.a], q = w.Cores[g.Key.b];
                float ux = p.D - q.D, ud = q.X - p.X;
                var line = g.OrderBy(h => h.X * ux + h.D * ud).ToList();
                int Inside(Hook h, int k, int back)
                {
                    var r = rays[k].Find(o => o.Hook == h);
                    return r == null ? -1 : r.Nodes[Math.Max(0, r.Nodes.Count - 1 - back)];
                }
                for (var i = 1; i < line.Count; i++)
                {
                    if (MapLand.Dist(line[i].X - line[i - 1].X, line[i].D - line[i - 1].D) >= 4.5f) continue;
                    foreach (var back in new[] { 2, 4 })
                    foreach (var (m, n) in new[] { (g.Key.a, g.Key.b), (g.Key.b, g.Key.a) })
                    {
                        int a = Inside(line[i - 1], m, back), b = Inside(line[i], n, back);
                        if (a >= 0 && b >= 0) w.Strands.Add(new Strand { A = a, B = b, Width = 0.024f, Power = 0.7f });
                    }
                }
            }
        }

        /// <summary>La corda: tre fili intrecciati da un nucleo all'altro, così la rete è sempre una sola.</summary>
        private void Rope(Weave w, int from, int to, float length, float heart, Func<float, float> born)
        {
            MapLand.Site a = w.Cores[from], b = w.Cores[to];
            var n = (int)Math.Ceiling(length / 0.45f);
            float ux = -(b.D - a.D) / length, ud = (b.X - a.X) / length;
            for (var f = 0; f < 3; f++)
            {
                var before = -1;
                for (var i = 0; i <= n; i++)
                {
                    float u = i / (float)n, s = (float)Math.Sin(u * Math.PI), turn = i * 0.62f + f * 2.094f, side = (float)Math.Sin(turn) * 0.3f * s;
                    float x = a.X + (b.X - a.X) * u + ux * side, d = a.D + (b.D - a.D) * u + ud * side;
                    var y = Math.Max(Ground(x, d) + 0.8f, a.Top + (b.Top - a.Top) * u - s * 1.1f) + (float)Math.Cos(turn) * 0.2f * s;
                    var id = Knot(w, x, y, d, heart + length * u, born(length * u));
                    if (before >= 0) w.Strands.Add(new Strand { A = before, B = id, Width = RopeWidth, Power = 0.95f });
                    before = id;
                }
            }
        }
    }
}
