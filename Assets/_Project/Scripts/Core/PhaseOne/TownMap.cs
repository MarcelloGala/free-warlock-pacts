using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Uno dei sette luoghi di Gormash.</summary>
    public sealed class TownPlace
    {
        public string Id, Name;
        /// <summary>Dove si ferma chi entra.</summary>
        public Spot Door;
        /// <summary>Altezza a cui arriva il filo che vibra, e altezza del cartello.</summary>
        public float Top, Sign;
        /// <summary>Da dove si guarda una scena che succede qui, rispetto alla porta.</summary>
        public Spot3 Camera;
    }

    /// <summary>Qualcosa dentro la locanda: dove ci si ferma e dove sta il cartellino.</summary>
    public sealed class InnSpot
    {
        public string Id, Name;
        public Spot Door;
        public Spot3 Sign;
    }

    /// <summary>
    /// Dove si cammina: il paese all'aperto (<see cref="Town"/>) o la sala della locanda (<see cref="Room"/>).
    /// Le forme sono quelle della demo HTML (tools/luoghi/sorgente/citta.js), le stesse da cui nasce la scena 3D.
    /// </summary>
    public sealed class TownMap
    {
        public static readonly IReadOnlyList<TownPlace> Places = new[]
        {
            Place("locanda", "Locanda", -5.2f, 1, 5.4f, 4.2f, 0, 4.6f, 9.5f),
            Place("fabbro", "Fabbro", -13, 0.7f, 4.2f, 3.2f, 2.2f, 4, 7.6f),
            Place("erborista", "Erborista", -12, -6.9f, 5.8f, 4.7f, 2.6f, 7.6f, 8.6f),
            Place("capo", "Casa del capo", 1.5f, -6.8f, 7, 5.4f, 0, 5.6f, 11),
            Place("bacheca", "Bacheca", 4.3f, -0.5f, 2.6f, 2.9f, -1, 4, 8.6f),
            Place("mulino", "Mulino", 7.2f, -0.2f, 7, 5.6f, 0, 5, 11),
            Place("santuario", "Santuario", 15.8f, -2.6f, 4, 3.8f, -1, 4.6f, 9.5f)
        };

        public static readonly IReadOnlyList<InnSpot> Inn = new[]
        {
            Inside("oste", "Oste", -4, -1.1f, -3.4f, 2.75f, -2.7f),
            Inside("mercante", "Mercante", -1.5f, 2.3f, -3.1f, 1.9f, 1.5f),
            Inside("viandante", "Viandante", 2.6f, 2.5f, 4, 1.9f, 2.1f),
            Inside("camino", "Camino", 1.6f, -2.3f, 1.6f, 2.9f, -3.4f),
            Inside("scale", "Stanze", 5.2f, 0.9f, 5.4f, 2.4f, -1.6f),
            Inside("esci", "Esci", 0, 3.5f, 2.3f, 0.2f, 3.3f)
        };

        private static TownPlace Place(string id, string name, float x, float d, float top, float sign, float cx, float cy, float cd) =>
            new TownPlace { Id = id, Name = name, Door = new Spot(x, d), Top = top, Sign = sign, Camera = new Spot3(cx, cy, cd) };

        private static InnSpot Inside(string id, string name, float x, float d, float sx, float sy, float sd) =>
            new InnSpot { Id = id, Name = name, Door = new Spot(x, d), Sign = new Spot3(sx, sy, sd) };

        public static TownPlace Find(string id) => Places.First(p => p.Id == id);
        public static InnSpot FindInside(string id) => Inn.First(p => p.Id == id);

        // ---------------------------------------------------------------- forma del paese

        private static readonly Area Bridge = new Area(9, 13, 0.65f, 2.35f);
        /// <summary>Le due scale che salgono alla terrazza: centro e mezza larghezza.</summary>
        private static readonly (float x, float half)[] Stairs = { (1.5f, 1.5f), (-9.2f, 1) };

        private static readonly Area[] Blocks =
        {
            new Area(-8.4f, -2, -5, -0.4f), new Area(-15.6f, -10.6f, -4.2f, -0.5f), new Area(-14.3f, -9.6f, -11.6f, -8), new Area(-2.6f, 5.6f, -12, -8.1f),
            new Area(3.5f, 5.1f, -2, -1.3f), new Area(5.2f, 9.2f, -5, -1.3f), new Area(13.8f, 17.8f, -6.6f, -4.2f), new Area(-3.9f, -2.5f, 3, 4.2f),
            new Area(0.6f, 1.9f, 1.1f, 2.4f), new Area(-17.7f, -12.8f, 4.8f, 8)
        };

        private static readonly Area[] Furniture =
        {
            new Area(-6.4f, -2.2f, -2.4f, -1.6f), new Area(0.2f, 3, -4, -3), new Area(-3.1f, -1.7f, 1, 2.2f), new Area(3, 4.4f, 0.9f, 2.1f), new Area(0.9f, 2.3f, -1.3f, -0.1f),
            new Area(4.4f, 6.4f, -4, 0.3f), new Area(-6.4f, -5.4f, 0.3f, 1.5f), new Area(-3.8f, -3.1f, 1.2f, 1.9f), new Area(4.4f, 4.9f, 1.5f, 2.3f)
        };

        private static float Stream(float d) => 11 + (float)Math.Sin(d * 0.33) * 0.5f;

        private static float Ground(Spot p)
        {
            foreach (var (x, half) in Stairs)
                if (Math.Abs(p.X - x) < half && p.D > -6.05f && p.D < -4)
                    return Math.Min(1.5f, Math.Max(0, (float)Math.Ceiling((-4 - p.D) / 0.5f) * 0.375f));
            var h = p.D < -12.4f + (float)Math.Sin(p.X * 0.5) * 0.8f ? 3.2f : p.D < -6 - Math.Max(0, Math.Abs(p.X + 4) - 10) * 0.25f ? 1.5f : 0;
            if (Math.Abs(p.X - Stream(p.D)) < 1.2f) h -= h > 0 ? 0.4f : 0.75f;
            return h;
        }

        /// <summary>L'altezza a cui si cammina in paese, ponte compreso.</summary>
        public static float Height(Spot p) =>
            Bridge.Has(p) ? 0.12f + (float)Math.Sin((p.X - Bridge.X0) / (Bridge.X1 - Bridge.X0) * Math.PI) * 0.2f : Ground(p);

        private static bool FreeInTown(Spot p, float margin)
        {
            if (p.X < -16.2f || p.X > 18.2f || p.D < -11.6f || p.D > 9.2f) return false;
            if (Bridge.Has(p)) return true;
            if (Math.Abs(p.X - Stream(p.D)) < 1.45f) return false;
            foreach (var b in Blocks)
                if (b.Has(p, margin)) return false;
            var h = Ground(p);
            return Math.Abs(Ground(new Spot(p.X + 0.3f, p.D)) - h) <= 0.45f && Math.Abs(Ground(new Spot(p.X - 0.3f, p.D)) - h) <= 0.45f
                && Math.Abs(Ground(new Spot(p.X, p.D + 0.3f)) - h) <= 0.45f && Math.Abs(Ground(new Spot(p.X, p.D - 0.3f)) - h) <= 0.45f;
        }

        private static bool FreeInRoom(Spot p, float margin)
        {
            if (p.X <= -6.1f || p.X >= 6.1f || p.D <= -3.6f || p.D >= 3.8f) return false;
            foreach (var f in Furniture)
                if (f.Has(p, margin)) return false;
            return true;
        }

        // ---------------------------------------------------------------- strade

        public static readonly TownMap Town = new TownMap(FreeInTown, Height, 0.25f);
        public static readonly TownMap Room = new TownMap(FreeInRoom, _ => 0, 0.2f);

        private const float Cell = 0.4f, OriginX = -17, OriginD = -12;
        private const int Width = 90, Depth = 55;

        private readonly Func<Spot, float, bool> _free;
        private readonly Func<Spot, float> _height;
        private readonly bool[] _open = new bool[Width * Depth];

        private TownMap(Func<Spot, float, bool> free, Func<Spot, float> height, float margin)
        {
            _free = free;
            _height = height;
            for (var k = 0; k < _open.Length; k++) _open[k] = free(At(k), margin);
        }

        private static Spot At(int k) => new Spot(OriginX + k % Width * Cell, OriginD + k / Width * Cell);

        /// <summary>Si può fare un passo da un punto all'altro (per chi guida con le frecce).</summary>
        public bool CanStep(Spot from, Spot to) => _free(to, 0.2f) && Math.Abs(_height(to) - _height(from)) < 0.45f;

        private int Nearest(Spot p)
        {
            int ci = (int)Math.Floor((p.X - OriginX) / Cell + 0.5f), cj = (int)Math.Floor((p.D - OriginD) / Cell + 0.5f), best = -1;
            var distance = float.MaxValue;
            for (var j = Math.Max(0, cj - 9); j < Math.Min(Depth, cj + 10); j++)
            for (var i = Math.Max(0, ci - 9); i < Math.Min(Width, ci + 10); i++)
            {
                var k = j * Width + i;
                if (!_open[k]) continue;
                var l = At(k).To(p);
                if (l >= distance) continue;
                distance = l;
                best = k;
            }
            return best;
        }

        private bool Straight(Spot a, Spot b)
        {
            var n = (int)Math.Ceiling(a.To(b) / 0.15f);
            var h = _height(a);
            for (var i = 1; i <= n; i++)
            {
                var p = a.Toward(b, i / (float)n);
                var y = _height(p);
                if (!_free(p, 0.2f) || Math.Abs(y - h) > 0.45f) return false;
                h = y;
            }
            return true;
        }

        /// <summary>I punti da toccare per arrivare vicino a <paramref name="to"/>; vuota se non ci si arriva.</summary>
        public List<Spot> Path(Spot from, Spot to)
        {
            int start = Nearest(from), end = Nearest(to);
            var path = new List<Spot>();
            if (start < 0 || end < 0) return path;
            int ex = end % Width, ed = end / Width;
            var cost = new float[Width * Depth];
            var previous = new int[Width * Depth];
            var done = new bool[Width * Depth];
            for (var k = 0; k < cost.Length; k++)
            {
                cost[k] = float.MaxValue;
                previous[k] = -1;
            }
            cost[start] = 0;
            var open = new List<(float score, int cell)> { (0, start) };
            while (open.Count > 0)
            {
                var q = 0;
                for (var i = 1; i < open.Count; i++)
                    if (open[i].score < open[q].score) q = i;
                var c = open[q].cell;
                open[q] = open[open.Count - 1];
                open.RemoveAt(open.Count - 1);
                if (done[c]) continue;
                done[c] = true;
                if (c == end) break;
                int cx = c % Width, cd = c / Width;
                var h = _height(At(c));
                for (var dj = -1; dj < 2; dj++)
                for (var di = -1; di < 2; di++)
                {
                    int i = cx + di, j = cd + dj;
                    if (di == 0 && dj == 0 || i < 0 || j < 0 || i >= Width || j >= Depth) continue;
                    var n = j * Width + i;
                    if (done[n] || !_open[n] || di != 0 && dj != 0 && !(_open[cd * Width + i] && _open[j * Width + cx]) || Math.Abs(_height(At(n)) - h) > 0.8f) continue;
                    var total = cost[c] + (di != 0 && dj != 0 ? 1.414f : 1);
                    if (total >= cost[n]) continue;
                    cost[n] = total;
                    previous[n] = c;
                    open.Add((total + (float)Math.Sqrt((i - ex) * (i - ex) + (j - ed) * (j - ed)), n));
                }
            }
            if (previous[end] < 0 && end != start) return path;
            var raw = new List<Spot>();
            for (var c = end; c >= 0; c = previous[c]) raw.Add(At(c));
            raw.Reverse();
            if (raw.Count == 1) path.Add(raw[0]);
            for (var i = 0; i < raw.Count - 1;)
            {
                var j = raw.Count - 1;
                while (j > i + 1 && !Straight(raw[i], raw[j])) j--;
                path.Add(raw[j]);
                i = j;
            }
            return path;
        }
    }
}
