using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Dove si può stare in piedi in ogni luogo senza finire dentro una cassa, un muro, un recinto o un altro personaggio. Vale per ogni scena, anche
    /// quelle nuove: chi mette qualcuno passa da <see cref="Clear"/>. Le mappe (Standing.Maps.cs) sono ricavate dalle forme dei luoghi, e le riscrive
    /// StandingTests quando un luogo cambia.
    /// </summary>
    public static partial class Standing
    {
        /// <summary>Quanto è grande una casella delle mappe.</summary>
        public const float Cell = 0.2f;
        /// <summary>Quanto si sta lontani dagli altri, ai lati e in profondità: più vicini, uno copre l'altro.</summary>
        public const float Apart = 0.7f, Deep = 0.75f;
        /// <summary>Fin dove si cerca un posto libero.</summary>
        private const float Reach = 3;

        public sealed class Map
        {
            public readonly Area Room;
            public readonly int Width, Depth;
            private readonly byte[] _full;

            public Map(Area room, string full)
            {
                Room = room;
                (Width, Depth) = Size(room);
                _full = Convert.FromBase64String(full);
            }

            public static (int width, int depth) Size(Area room) => ((int)Math.Round((room.X1 - room.X0) / Cell), (int)Math.Round((room.D1 - room.D0) / Cell));

            public bool Full(Spot p)
            {
                int x = (int)Math.Floor((p.X - Room.X0) / Cell), d = (int)Math.Floor((p.D - Room.D0) / Cell);
                if (x < 0 || d < 0 || x >= Width || d >= Depth) return false;
                var k = d * Width + x;
                return (_full[k >> 3] >> (k & 7) & 1) != 0;
            }
        }

        /// <summary>Chi sta in piedi qui è dentro qualcosa. Dove non c'è una mappa (il sogno) non c'è niente contro cui finire.</summary>
        public static bool Inside(string place, Spot p) => Maps.TryGetValue(CityMap.KindOf(place), out var map) && map.Full(p);

        public static bool Overlap(Spot a, Spot b) => Math.Abs(a.X - b.X) < Apart && Math.Abs(a.D - b.D) < Deep;

        /// <summary>Il posto libero più vicino a quello voluto; se intorno non ce n'è, quello voluto.</summary>
        /// <param name="others">Chi c'è già.</param>
        /// <param name="floor">Dove si può stare; null = dappertutto.</param>
        public static Spot Clear(string place, Spot want, IEnumerable<Spot> others, Func<Spot, bool> floor = null)
        {
            var taken = others.ToList();
            bool Free(Spot p) => !Inside(place, p) && !taken.Any(o => Overlap(o, p));
            if (Free(want)) return want;
            for (var r = Cell / 2; r <= Reach; r += Cell / 2)
            {
                var around = (int)Math.Ceiling(r * Math.PI * 2 / 0.15);
                for (var i = 0; i < around; i++)
                {
                    // Si comincia da davanti: dietro si finirebbe coperti.
                    var a = Math.PI / 2 + Math.PI * 2 * (i % 2 == 0 ? -1 : 1) * ((i + 1) / 2) / around;
                    var p = new Spot(want.X + (float)Math.Cos(a) * r, want.D + (float)Math.Sin(a) * r);
                    if ((floor == null || floor(p)) && Free(p)) return p;
                }
            }
            return want;
        }

        /// <summary>La strada tra due punti girando attorno alle cose; dritta se non c'è niente in mezzo, o se non si passa.</summary>
        /// <param name="floor">Dove si può mettere i piedi; null = dappertutto.</param>
        public static List<Spot> Route(string place, Spot from, Spot to, Func<Spot, bool> floor = null)
        {
            var straight = new List<Spot> { from, to };
            bool Open(Spot p) => !Inside(place, p) && (floor == null || floor(p));
            bool Sees(Spot a, Spot b)
            {
                var n = (int)Math.Ceiling(a.To(b) / (Cell / 2));
                for (var i = 1; i < n; i++)
                    if (!Open(a.Toward(b, i / (float)n))) return false;
                return true;
            }
            if (!Maps.ContainsKey(place) || Sees(from, to)) return straight;
            (int x, int d) Key(Spot p) => ((int)Math.Round((p.X - from.X) / Cell), (int)Math.Round((p.D - from.D) / Cell));
            Spot At((int x, int d) k) => new Spot(from.X + k.x * Cell, from.D + k.d * Cell);
            var goal = Key(to);
            var start = (x: 0, d: 0);
            var cost = new Dictionary<(int x, int d), float> { [start] = 0 };
            var previous = new Dictionary<(int x, int d), (int x, int d)>();
            var next = new SortedSet<(float score, int x, int d)> { (0, 0, 0) };
            while (next.Count > 0 && cost.Count < 20000)
            {
                var c = next.Min;
                next.Remove(c);
                var here = (c.x, c.d);
                if (here == goal)
                {
                    var cells = new List<Spot> { to };
                    for (var k = here; k != start; k = previous[k]) cells.Add(At(k));
                    cells.Add(from);
                    cells.Reverse();
                    // Dritti dove si può.
                    var path = new List<Spot> { from };
                    for (var i = 0; i < cells.Count - 1;)
                    {
                        var j = cells.Count - 1;
                        while (j > i + 1 && !Sees(cells[i], cells[j])) j--;
                        path.Add(cells[j]);
                        i = j;
                    }
                    return path;
                }
                for (var i = -1; i <= 1; i++)
                for (var j = -1; j <= 1; j++)
                {
                    var k = (x: here.x + i, d: here.d + j);
                    if (k == here || k != goal && !Open(At(k))) continue;
                    var total = cost[here] + (i != 0 && j != 0 ? 1.414f : 1);
                    if (cost.TryGetValue(k, out var old) && old <= total) continue;
                    cost[k] = total;
                    previous[k] = here;
                    next.Add((total + (float)Math.Sqrt((k.x - goal.x) * (k.x - goal.x) + (k.d - goal.d) * (k.d - goal.d)), k.x, k.d));
                }
            }
            return straight;
        }
    }
}
