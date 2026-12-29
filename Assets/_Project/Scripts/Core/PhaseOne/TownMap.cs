using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Uno dei luoghi di Gormash, o della città (<see cref="CityMap"/>).</summary>
    public sealed class TownPlace
    {
        public string Id, Name;
        /// <summary>Come si dice che uno è qui: "al mulino".</summary>
        public string Where;
        /// <summary>Per quali abitudini va bene (vedi <see cref="TownHabit.Uses"/>).</summary>
        public Use Uses;
        /// <summary>È all'aperto: chi ci va resta lì davanti, e si vede.</summary>
        public bool Open;
        /// <summary>Dove si ferma chi entra.</summary>
        public Spot Door;
        /// <summary>Altezza a cui arriva il filo che vibra, e altezza del cartello.</summary>
        public float Top, Sign;
        /// <summary>Da dove si guarda una scena che succede qui, rispetto alla porta.</summary>
        public Spot3 Camera;

        /// <summary>Lo stesso edificio, con la porta in un altro punto.</summary>
        internal TownPlace At(Spot door) =>
            new TownPlace { Id = Id, Name = Name, Where = Where, Uses = Uses, Open = Open, Door = door, Top = Top, Sign = Sign, Camera = Camera };
    }

    /// <summary>
    /// Dove si cammina: il paese all'aperto (<see cref="Town"/>) o l'interno di una casa (<see cref="TownRoom.Map"/>).
    /// Le forme sono quelle della demo HTML (tools/luoghi/sorgente/citta.js), le stesse da cui nasce la scena 3D.
    /// </summary>
    public sealed class TownMap
    {
        public static readonly IReadOnlyList<TownPlace> Places = new[]
        {
            Place("locanda", "Locanda", "in locanda", Use.Table | Use.Games | Use.Stage | Use.Trade, -5.2f, 1, 5.4f, 4.2f, 0, 4.6f, 9.5f),
            Place("fabbro", "Fabbro", "dal fabbro", Use.Arms | Use.Trade | Use.Training, -13, 0.7f, 4.2f, 3.2f, 5, 4.4f, 5.2f),
            Place("erborista", "Erborista", "dall’erborista", Use.Potions | Use.Bath, -12, -6.9f, 5.8f, 4.7f, 2.6f, 7.6f, 8.6f),
            Place("capo", "Casa del capo", "dal capo", Use.Books | Use.Games, 1.5f, -6.8f, 7, 5.4f, 0, 5.6f, 11),
            Place("bacheca", "Bacheca", "alla bacheca", Use.Board, 4.3f, -0.5f, 2.6f, 2.9f, -1, 4, 8.6f, true),
            Place("mulino", "Mulino", "al mulino", Use.Bath | Use.Stage, 7.2f, -0.2f, 7, 5.6f, 0, 5, 11),
            Place("santuario", "Santuario", "al santuario", Use.Prayer | Use.Books, 15.8f, -2.6f, 4, 3.8f, -1, 4.6f, 9.5f, true),
            Place("ortolana", "Ortolana", "dall’ortolana", Use.Green | Use.Training | Use.Trade, -12.7f, 8, 4, 3, 0, 4.6f, 8.6f, true)
        };

        internal static TownPlace Place(string id, string name, string where, Use uses, float x, float d, float top, float sign, float cx, float cy, float cd, bool open = false) =>
            new TownPlace { Id = id, Name = name, Where = where, Uses = uses, Open = open, Door = new Spot(x, d), Top = top, Sign = sign, Camera = new Spot3(cx, cy, cd) };

        public static TownPlace Find(string id) => Places.First(p => p.Id == id);

        // ---------------------------------------------------------------- forma del paese

        private static readonly Area Bridge = new Area(9, 13, 0.65f, 2.35f);
        /// <summary>Le due scale che salgono alla terrazza: centro e mezza larghezza.</summary>
        private static readonly (float x, float half)[] Stairs = { (1.5f, 1.5f), (-9.2f, 1) };

        private static readonly Area[] Blocks =
        {
            new Area(-8.4f, -2, -5, -0.4f), new Area(-15.6f, -10.6f, -4.2f, -0.5f), new Area(-14.3f, -9.6f, -11.6f, -8), new Area(-2.6f, 5.6f, -12, -8.1f),
            new Area(3.5f, 5.1f, -2, -1.3f), new Area(5.2f, 9.2f, -5, -1.3f), new Area(13.8f, 17.8f, -6.6f, -4.2f), new Area(-3.9f, -2.5f, 3, 4.2f),
            new Area(0.6f, 1.9f, 1.1f, 2.4f), new Area(-15, -11.2f, 4.4f, 7.4f),
            // I posti delle opere di Gormash (vedi City): liberi anche prima che ci siano, così le strade non cambiano.
            new Area(12.3f, 16.4f, 3, 7.8f), new Area(5.3f, 8.8f, 4.2f, 7.6f), new Area(7, 9, -10, -8), new Area(-2, -0.2f, -4.6f, -1.9f), new Area(-8.7f, -7.1f, -10, -8.1f), new Area(-4.6f, -3.2f, -10.2f, -8.3f)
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
            if (Standing.Inside("gormash", p)) return false;
            var h = Ground(p);
            return Math.Abs(Ground(new Spot(p.X + 0.3f, p.D)) - h) <= 0.45f && Math.Abs(Ground(new Spot(p.X - 0.3f, p.D)) - h) <= 0.45f
                && Math.Abs(Ground(new Spot(p.X, p.D + 0.3f)) - h) <= 0.45f && Math.Abs(Ground(new Spot(p.X, p.D - 0.3f)) - h) <= 0.45f;
        }

        // ---------------------------------------------------------------- strade

        public static readonly TownMap Town = new TownMap("gormash", FreeInTown, Height, 0.25f);

        /// <summary>Il pavimento di una casa: libero ovunque tranne dove ci sono i mobili.</summary>
        internal static TownMap Indoors(string room, Area floor, Area[] furniture) => new TownMap(room, (p, margin) =>
        {
            if (!floor.Has(p)) return false;
            foreach (var f in furniture)
                if (f.Has(p, margin)) return false;
            return !Standing.Inside(room, p);
        }, _ => 0, 0.2f);

        /// <summary>Un posto tutto piano, dentro questi bordi: libero ovunque tranne dove c'è qualcosa.</summary>
        internal static TownMap Flat(string place, Area floor) => new TownMap(place, (p, room) =>
        {
            // Tra due file di case si passa anche stretti.
            var margin = room * 0.75f;
            return floor.Has(p) && !Standing.Inside(place, p) && !Standing.Inside(place, new Spot(p.X + margin, p.D)) && !Standing.Inside(place, new Spot(p.X - margin, p.D))
                   && !Standing.Inside(place, new Spot(p.X, p.D + margin)) && !Standing.Inside(place, new Spot(p.X, p.D - margin));
        }, _ => 0, 0.25f);

        private const float Cell = 0.4f, OriginX = -21, OriginD = -12;
        private const int Width = 105, Depth = 55;

        private readonly Func<Spot, float, bool> _free;
        private readonly Func<Spot, float> _height;
        private readonly bool[] _open = new bool[Width * Depth];

        private readonly string _place;

        private TownMap(string place, Func<Spot, float, bool> free, Func<Spot, float> height, float margin)
        {
            _place = place;
            _free = free;
            _height = height;
            for (var k = 0; k < _open.Length; k++) _open[k] = free(At(k), margin);
        }

        private static Spot At(int k) => new Spot(OriginX + k % Width * Cell, OriginD + k / Width * Cell);

        /// <summary>Si può fare un passo da un punto all'altro (per chi guida con le frecce).</summary>
        public bool CanStep(Spot from, Spot to) => _free(to, 0.2f) && Math.Abs(_height(to) - _height(from)) < 0.45f;

        /// <summary>Il posto libero più vicino a quello voluto: fuori dalle cose e dagli altri.</summary>
        public Spot Stand(Spot want, IEnumerable<Spot> others) =>
            Standing.Clear(_place, want, others, p => _free(p, 0.1f) && Math.Abs(_height(p) - _height(want)) < 0.45f);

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

        /// <summary>Ci si arriva in linea retta.</summary>
        public bool Straight(Spot a, Spot b)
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
