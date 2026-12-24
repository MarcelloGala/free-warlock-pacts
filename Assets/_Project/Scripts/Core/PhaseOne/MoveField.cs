using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Tutti i punti che un personaggio può raggiungere con il passo che gli resta, girando attorno a muri e persone.
    /// Il movimento è libero: la griglia fitta (<see cref="Cell"/>) serve solo a trovare la strada, che poi si raddrizza.
    /// </summary>
    public sealed class MoveField
    {
        public const float Cell = 0.25f;
        /// <summary>Dislivello che si riesce a salire o scendere camminando.</summary>
        private const float MaxStep = 0.45f;
        private const float BodyGap = 0.72f;

        private static readonly (int x, int d, float cost)[] Moves =
        {
            (1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1), (1, 1, 1.414f), (1, -1, 1.414f), (-1, 1, 1.414f), (-1, -1, 1.414f)
        };

        private readonly Arena _arena;
        private readonly Spot _from;
        private readonly bool[] _blocked;
        private readonly float[] _height;
        private readonly float[] _cost;
        private readonly int[] _previous;
        private readonly int _start;

        public int Width { get; }
        public int Depth { get; }

        public MoveField(Arena arena, Spot from, IEnumerable<Spot> others, float reach, Func<Spot, bool> avoid = null)
        {
            _arena = arena;
            _from = from;
            Width = (int)Math.Round((arena.Room.X1 - arena.Room.X0) / Cell);
            Depth = (int)Math.Round((arena.Room.D1 - arena.Room.D0) / Cell);
            var n = Width * Depth;
            _blocked = new bool[n];
            _height = new float[n];
            _cost = new float[n];
            _previous = new int[n];
            var bodies = new List<Spot>(others);
            for (var k = 0; k < n; k++)
            {
                var p = Center(k);
                _height[k] = arena.Height(p);
                _blocked[k] = arena.Blocked(p) || bodies.Exists(b => b.To(p) < BodyGap) || avoid != null && avoid(p);
                _cost[k] = float.PositiveInfinity;
                _previous[k] = -1;
            }
            _start = Index(from);
            Spread(reach);
        }

        private void Spread(float reach)
        {
            _cost[_start] = 0;
            // Secchi larghi meno di un passo: basta scorrerli in ordine, senza una coda con priorità.
            const float width = 0.1f;
            var buckets = new List<List<int>> { new List<int> { _start } };
            for (var b = 0; b < buckets.Count; b++)
            {
                if (buckets[b] == null) continue;
                for (var q = 0; q < buckets[b].Count; q++)
                {
                    var u = buckets[b][q];
                    if ((int)(_cost[u] / width) != b) continue;
                    int ux = u % Width, ud = u / Width;
                    foreach (var (mx, md, cost) in Moves)
                    {
                        int x = ux + mx, d = ud + md;
                        if (x < 0 || d < 0 || x >= Width || d >= Depth) continue;
                        var v = d * Width + x;
                        if (_blocked[v] || Math.Abs(_height[v] - _height[u]) > MaxStep) continue;
                        if (mx != 0 && md != 0 && (_blocked[ud * Width + x] || _blocked[d * Width + ux])) continue;
                        var total = _cost[u] + cost * Cell;
                        if (total > reach || total >= _cost[v] - 1e-5f) continue;
                        _cost[v] = total;
                        _previous[v] = u;
                        var into = (int)(total / width);
                        while (buckets.Count <= into) buckets.Add(null);
                        (buckets[into] ??= new List<int>()).Add(v);
                    }
                }
            }
        }

        private int Index(Spot p)
        {
            var x = Math.Max(0, Math.Min(Width - 1, (int)Math.Floor((p.X - _arena.Room.X0) / Cell)));
            var d = Math.Max(0, Math.Min(Depth - 1, (int)Math.Floor((p.D - _arena.Room.D0) / Cell)));
            return d * Width + x;
        }

        private Spot Center(int k) => new Spot(_arena.Room.X0 + (k % Width + 0.5f) * Cell, _arena.Room.D0 + (k / Width + 0.5f) * Cell);

        /// <summary>Vero se la cella (x, d) si raggiunge: serve a disegnare l'area sul pavimento.</summary>
        public bool Reaches(int x, int d) => x >= 0 && d >= 0 && x < Width && d < Depth && _cost[d * Width + x] < float.PositiveInfinity;

        public bool Reaches(Spot p) => _arena.Room.Has(p) && _cost[Index(p)] < float.PositiveInfinity;

        /// <summary>La strada fino a <paramref name="to"/>, a tratti dritti. Null se non ci si arriva.</summary>
        public List<Spot> PathTo(Spot to)
        {
            if (!Reaches(to)) return null;
            var raw = new List<Spot>();
            for (var k = Index(to); k != _start && k >= 0; k = _previous[k]) raw.Add(Center(k));
            raw.Add(_from);
            raw.Reverse();
            // L'ultimo punto è proprio quello scelto, a meno che non cada addosso a un muro.
            if (raw.Count > 1 && !_arena.Blocked(to)) raw[raw.Count - 1] = to;
            var path = new List<Spot> { raw[0] };
            for (var i = 0; i < raw.Count - 1;)
            {
                var j = raw.Count - 1;
                while (j > i + 1 && !Clear(raw[i], raw[j])) j--;
                path.Add(raw[j]);
                i = j;
            }
            return path;
        }

        private bool Clear(Spot a, Spot b)
        {
            var n = (int)Math.Ceiling(a.To(b) / 0.1f);
            var h = _height[Index(a)];
            for (var i = 1; i <= n; i++)
            {
                var k = Index(a.Toward(b, i / (float)n));
                if (_blocked[k] || Math.Abs(_height[k] - h) > MaxStep) return false;
                h = _height[k];
            }
            return true;
        }

        public static float Length(IReadOnlyList<Spot> path)
        {
            var l = 0f;
            for (var i = 1; i < path.Count; i++) l += path[i - 1].To(path[i]);
            return l;
        }

        /// <summary>Il punto raggiungibile con il voto più alto (voto = funzione di punto e strada fatta).</summary>
        public Spot Best(Func<Spot, float, float> score)
        {
            var best = float.NegativeInfinity;
            var at = _from;
            for (var k = 0; k < _cost.Length; k++)
            {
                if (float.IsPositiveInfinity(_cost[k])) continue;
                // Il centro della cella di partenza può cadere dentro un muro: lì conta dove sta davvero.
                var p = k == _start ? _from : Center(k);
                var s = score(p, _cost[k]);
                if (s <= best) continue;
                best = s;
                at = p;
            }
            return at;
        }
    }
}
