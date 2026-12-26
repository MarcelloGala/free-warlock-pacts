using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// Un luogo della mappa costruito come un modellino: case, tende, mura e rovine, sempre fatte con gli stessi pochi pezzi e lo stesso pixel.
    /// Tiene anche l'ingombro di ogni cosa, così chi cammina ci gira attorno.
    /// </summary>
    public sealed class MapTown
    {
        /// <summary>L'ingombro di una cosa costruita: un rettangolo girato, con le misure dal suo punto d'appoggio.</summary>
        public struct Solid
        {
            public float X, D, Cos, Sin, X0, X1, D0, D1;
        }

        public struct Fire
        {
            public float X, Y, D, Size;
        }

        public readonly Dictionary<MapSkin, MapMesh> Meshes = new Dictionary<MapSkin, MapMesh>();
        public readonly List<Solid> Solids = new List<Solid>();
        public readonly List<Fire> Fires = new List<Fire>();
        /// <summary>Le cime dei camini, da cui esce il fumo.</summary>
        public readonly List<Fire> Chimneys = new List<Fire>();
        /// <summary>Il centro delle pale del mulino, se c'è.</summary>
        public Fire? Mill;

        private readonly MapLand _land;
        private readonly MapLand.Site _s;
        public MapLand.Site Site => _s;
        // Il pezzo che si sta posando: dove, quanto grande, quanto girato, e quanto ingombra.
        private float _x, _y, _d, _size, _cos = 1, _sin;
        private float _x0, _x1, _d0, _d1;

        internal MapTown(MapLand land, MapLand.Site site)
        {
            (_land, _s) = (land, site);
            switch (site.Id == "gormash" ? "gormash" : site.Type)
            {
                case "gormash": Gormash(); break;
                case "capitale": Capital(); break;
                case "citta": City(6, false); break;
                case "porto": City(5.6f, true); break;
                case "castello": Castle(); break;
                case "locanda": Inn(); break;
                case "capanna": Hut(); break;
                case "accampamento": Camp(); break;
                case "caverna": Cave(); break;
                case "dungeon": Dungeon(); break;
                case "rovine": Ruins(); break;
                case "sosta": Halt(); break;
                default: Village(); break;
            }
        }

        // ---------------------------------------------------------------- pezzi

        private float Luck(int k) => MapLand.Hash(_s.Index * 31 + 7, k);

        /// <summary>Posa qualcosa a terra: <paramref name="x"/> e <paramref name="d"/> dal centro del luogo, girata di <paramref name="turn"/>.</summary>
        private void Put(float x, float d, float size, float turn, Action build)
        {
            (_x, _d, _size) = (_s.X + x * _s.Fit, _s.D + d * _s.Fit, size * _s.Fit);
            _y = Math.Max(_land.Height(_x, _d), 0.3f);
            (_cos, _sin) = ((float)Math.Cos(turn), (float)Math.Sin(turn));
            (_x0, _x1, _d0, _d1) = (float.MaxValue, float.MinValue, float.MaxValue, float.MinValue);
            build();
            Solids.Add(new Solid { X = _x, D = _d, Cos = _cos, Sin = _sin, X0 = _x0 * _size, X1 = _x1 * _size, D0 = _d0 * _size, D1 = _d1 * _size });
        }

        /// <summary>Dove finisce il posto per le case: dentro le mura, se ci sono.</summary>
        private float _room = float.MaxValue;

        private readonly List<(float x, float d, float r)> _yards = new List<(float, float, float)>();
        private readonly List<(float x, float d, float half, float deep, float turn)> _walls = new List<(float, float, float, float, float)>();

        /// <summary>Due case, tetto compreso, si toccano? Si guarda se c'è una direzione in cui stanno separate.</summary>
        private static bool Touch((float x, float d, float half, float deep, float turn) a, (float x, float d, float half, float deep, float turn) b)
        {
            foreach (var turn in new[] { a.turn, a.turn + (float)Math.PI / 2, b.turn, b.turn + (float)Math.PI / 2 })
            {
                float ux = (float)Math.Cos(turn), ud = -(float)Math.Sin(turn);
                float Wide((float x, float d, float half, float deep, float turn) h)
                {
                    float c = (float)Math.Cos(h.turn), s = (float)Math.Sin(h.turn);
                    return h.half * Math.Abs(ux * c - ud * s) + h.deep * Math.Abs(ux * s + ud * c);
                }
                if (Math.Abs((a.x - b.x) * ux + (a.d - b.d) * ud) > Wide(a) + Wide(b)) return false;
            }
            return true;
        }

        /// <summary>Quanto passa lontana la strada dai muri di una casa: tra i due ci deve stare chi cammina.</summary>
        private float Street((float x, float d, float half, float deep, float turn) h)
        {
            float c = (float)Math.Cos(h.turn), s = (float)Math.Sin(h.turn), near = 9;
            for (var i = -2; i <= 2; i++)
            for (var j = -2; j <= 2; j++)
            {
                float u = h.half * i / 2, v = h.deep * j / 2;
                near = Math.Min(near, _land.ToRoad(_s.X + (h.x + u * c + v * s) * _s.Fit, _s.D + (h.d - u * s + v * c) * _s.Fit));
            }
            return near;
        }

        /// <summary>Lo spigolo di una casa più lontano dal centro.</summary>
        private static float Corner((float x, float d, float half, float deep, float turn) h)
        {
            float c = (float)Math.Cos(h.turn), s = (float)Math.Sin(h.turn), far = 0;
            foreach (var i in Sides)
            foreach (var j in Sides) far = Math.Max(far, MapLand.Dist(h.x + i * h.half * c + j * h.deep * s, h.d - i * h.half * s + j * h.deep * c));
            return far;
        }

        /// <summary>
        /// Posa una casa dove dice il disegno del luogo; se lì passa una strada o c'è già qualcosa gira attorno al centro finché trova posto.
        /// </summary>
        private void Settle(float x, float d, float size, float turn, float w, float depth, Action build, bool main = false)
        {
            float far = MapLand.Dist(x, d), start = (float)Math.Atan2(d, x), best = float.MinValue;
            var at = (x, d, size, turn);
            (float, float, float, float, float) Walls(float px, float pd, float big, float round) => (px, pd, (w / 2 + 0.45f) * big, (depth / 2 + 0.45f) * big, round);
            float Yard(float big) => big * (w + depth + 1.8f) / 4;
            // L'edificio grande c'è sempre: pur di lasciare libera la strada va anche dalla parte opposta, si gira o si fa più piccolo.
            foreach (var small in main ? new[] { 1, 0.85f, 0.7f } : new[] { 1f })
            for (var k = 0; k <= (main ? 48 : 24) && best < 0; k++)
            foreach (var reach in new[] { far, far * 0.86f, far * 1.1f, Math.Min(_room - Yard(size * small), _s.R / _s.Fit - Yard(size * small) * 0.8f), far * 0.6f })
            foreach (var aside in main ? new[] { false, true } : new[] { false })
            {
                if (best >= 0) break;
                var a = start + (k + 1) / 2 * (k % 2 == 0 ? -0.13f : 0.13f);
                float px = (float)Math.Cos(a) * reach, pd = (float)Math.Sin(a) * reach, big = size * small, r = Yard(big), round = aside ? turn - Math.Sign(px) * (float)Math.PI / 2 : turn;
                var walls = Walls(px, pd, big, round);
                if (reach + r * 0.8f > _s.R / _s.Fit + 0.01f || Corner(walls) > _room) continue;
                if (_walls.Exists(o => Touch(o, walls))) continue;
                // Quanto manca perché ci stia: zero o più = va bene.
                var spare = main ? 0 : Math.Min(0, _land.ToRoad(_s.X + px * _s.Fit, _s.D + pd * _s.Fit) - (r * 0.85f + 0.5f) * _s.Fit);
                spare = Math.Min(spare, Street(walls) - 0.8f);
                foreach (var o in _yards) spare = Math.Min(spare, MapLand.Dist(o.x - px, o.d - pd) - o.r - r);
                if (spare > best) (best, at) = (spare, (px, pd, big, round));
            }
            // Meglio una casa in meno che una strada chiusa.
            if (best < -0.15f && !main) return;
            _yards.Add((at.Item1, at.Item2, Yard(at.Item3)));
            _walls.Add(Walls(at.Item1, at.Item2, at.Item3, at.Item4));
            Put(at.Item1, at.Item2, at.Item3, at.Item4, build);
        }

        private void Shape(MapSkin skin, List<MapMesh.Corner> shape, float x, float y, float d, float rx = 0, float ry = 0, float rz = 0)
        {
            if (!Meshes.TryGetValue(skin, out var mesh)) mesh = Meshes[skin] = new MapMesh();
            float cx = (float)Math.Cos(rx), sx = (float)Math.Sin(rx), cy = (float)Math.Cos(ry), sy = (float)Math.Sin(ry), cz = (float)Math.Cos(rz), sz = (float)Math.Sin(rz);
            (float, float, float) Turn(float px, float py, float pd)
            {
                (px, py) = (px * cz - py * sz, px * sz + py * cz);
                (px, pd) = (px * cy + pd * sy, -px * sy + pd * cy);
                (py, pd) = (py * cx - pd * sx, py * sx + pd * cx);
                return (px, py, pd);
            }
            foreach (var c in shape)
            {
                bool side = Math.Abs(c.Nx) > 0.6f, flat = Math.Abs(c.Ny) > 0.6f;
                float u = (side ? c.D + d : c.X + x) * _size / MapMesh.SkinSize, v = (flat ? c.D : c.Y + y) * _size / MapMesh.SkinSize;
                var (px, py, pd) = Turn(c.X, c.Y, c.D);
                var (nx, ny, nd) = Turn(c.Nx, c.Ny, c.Nd);
                (px, py, pd) = (px + x, py + y, pd + d);
                (_x0, _x1, _d0, _d1) = (Math.Min(_x0, px), Math.Max(_x1, px), Math.Min(_d0, pd), Math.Max(_d1, pd));
                var at = World(px, py, pd);
                mesh.Add(at.X, at.Y, at.D, nx * _cos + nd * _sin, ny, -nx * _sin + nd * _cos, u, v);
            }
        }

        private Fire World(float x, float y, float d) => new Fire { X = _x + (x * _cos + d * _sin) * _size, Y = _y + y * _size, D = _d + (-x * _sin + d * _cos) * _size, Size = 1 };

        private void Box(MapSkin skin, float x, float y, float d, float w, float h, float depth, float rx = 0, float ry = 0, float rz = 0) => Shape(skin, MapMesh.Box(w, h, depth), x, y, d, rx, ry, rz);
        private void Round(MapSkin skin, float x, float y, float d, float bottom, float top, float h, int sides = 9, float rx = 0) => Shape(skin, MapMesh.Round(bottom, top, h, sides), x, y, d, rx);

        private void Triangle(MapSkin skin, float nx, float nd, params float[] p)
        {
            var t = new List<MapMesh.Corner>();
            for (var i = 0; i < 9; i += 3) t.Add(new MapMesh.Corner(p[i], p[i + 1], p[i + 2], nx, 0, nd));
            Shape(skin, t, 0, 0, 0);
        }

        /// <summary>Una casa con lo zoccolo di pietra, le travi agli angoli e il tetto a due falde.</summary>
        private void House(float w, float d, float h, float roof, MapSkin cover = MapSkin.Paglia, MapSkin wall = MapSkin.Intonaco, bool smoke = true)
        {
            Box(MapSkin.Pietra, 0, 0.1f, 0, w + 0.2f, 0.9f, d + 0.2f);
            Box(wall, 0, h / 2, 0, w, h, d);
            foreach (var s in Sides)
            foreach (var f in Sides) Box(MapSkin.Legno, s * w / 2, h / 2, f * d / 2, 0.26f, h, 0.26f);
            Box(MapSkin.Legno, 0, h - 0.1f, d / 2, w, 0.24f, 0.2f);
            float a = (float)Math.Atan2(roof, d / 2), l = MapLand.Dist(roof, d / 2) + 0.5f;
            foreach (var s in Sides)
            {
                Box(cover, 0, h + roof - (float)Math.Sin(a) * l / 2 + 0.12f, s * (float)Math.Cos(a) * l / 2, w + 1, 0.28f, l + 0.1f, s * a);
                Triangle(wall, s, 0, s * w / 2, h, -d / 2, s * w / 2, h, d / 2, s * w / 2, h + roof, 0);
                Box(MapSkin.Vetro, s * w * 0.32f, 1.6f, d / 2 + 0.06f, 0.8f, 0.8f, 0.08f);
                Box(MapSkin.Legno, s * w * 0.32f, 1.6f, d / 2 + 0.1f, 0.1f, 0.8f, 0.06f);
            }
            Box(MapSkin.Legno, 0, h + roof + 0.2f, 0, w + 1.1f, 0.2f, 0.34f);
            Box(MapSkin.Buio, 0, 0.95f, d / 2 + 0.06f, 0.95f, 1.7f, 0.08f);
            Box(MapSkin.Legno, 0, 1.9f, d / 2 + 0.1f, 1.3f, 0.2f, 0.2f);
            if (!smoke) return;
            Box(MapSkin.Pietra, w * 0.32f, h + roof * 0.7f + 0.3f, -d * 0.22f, 0.7f, 1.9f, 0.7f);
            Chimneys.Add(World(w * 0.32f, h + roof * 0.7f + 1.4f, -d * 0.22f));
        }

        private static readonly float[] Sides = { -1, 1 };

        private void Bonfire(float x, float d, float size = 1)
        {
            Put(x, d, 0.5f * size, 0, () =>
            {
                Round(MapSkin.Pietra, 0, 0.12f, 0, 0.75f, 0.65f, 0.35f);
                Round(MapSkin.Brace, 0, 0.32f, 0, 0.45f, 0.3f, 0.25f, 7);
            });
            Fires.Add(new Fire { X = _x, Y = _y + 0.35f, D = _d, Size = size });
        }

        /// <summary>Il recinto o le mura attorno a un luogo, aperti dove passa una strada.</summary>
        private void Ring(float r, int count, Action<int> piece, float gap = 1.9f)
        {
            for (var i = 0; i < count; i++)
            {
                var a = (float)(Math.PI * 2 * i / count);
                float x = (float)Math.Cos(a) * r, d = (float)Math.Sin(a) * r;
                if (_land.ToRoad(_s.X + x * _s.Fit, _s.D + d * _s.Fit) < gap) continue;
                var n = i;
                Put(x, d, 0.5f, -a + (float)Math.PI / 2, () => piece(n));
            }
        }

        private void Palisade(float r, int count) => Ring(r, count, i =>
        {
            Round(MapSkin.Legno, 0, 0.9f, 0, 0.26f, 0.24f, 2 + MapLand.Hash(i, 1) * 0.4f, 6);
            Round(MapSkin.Legno, 0, 2.2f, 0, 0.24f, 0, 0.5f, 6);
        });

        /// <summary>Mura di pietra con i merli, e una torre ogni tanto.</summary>
        private void Walls(float r, int count, int towers) => Ring(r, count, i =>
        {
            if (i % (count / towers) == 0)
            {
                Tower(1.3f, 4.6f);
                return;
            }
            var w = (float)(Math.PI * 2 * r / count) * 2 + 0.25f;
            Box(MapSkin.Pietra, 0, 1.1f, 0, w, 2.8f, 0.8f);
            foreach (var s in Sides) Box(MapSkin.Pietra, s * w / 4, 2.75f, 0, w / 4, 0.5f, 0.8f);
        }, 2.3f);

        private void Tower(float r, float h, bool roof = true)
        {
            Round(MapSkin.Pietra, 0, h / 2, 0, r, r * 0.92f, h, 9);
            if (roof) Round(MapSkin.Tegole, 0, h + 0.9f, 0, r * 1.25f, 0, 1.8f, 9);
            else Round(MapSkin.Pietra, 0, h + 0.2f, 0, r * 1.12f, r * 1.12f, 0.5f, 9);
            Box(MapSkin.Vetro, 0, h * 0.7f, r * 0.94f, 0.4f, 0.8f, 0.1f);
        }

        /// <summary>La piazza col pozzo e il fuoco resta libera dalle case.</summary>
        private void Middle()
        {
            _yards.Add((0.3f, 1, 0.8f));
            _yards.Add((-1.4f, 1.5f, 0.6f));
        }

        private void Well() => Put(0.3f, 1, 0.5f, 0, () =>
        {
            Round(MapSkin.Pietra, 0, 0.4f, 0, 0.8f, 0.8f, 0.9f);
            foreach (var s in Sides)
            {
                Box(MapSkin.Legno, s * 0.7f, 1.1f, 0, 0.14f, 1.8f, 0.14f);
                Box(MapSkin.Paglia, 0, 2.1f, s * 0.35f, 2, 0.14f, 0.9f, s * 0.6f);
            }
        });

        // ---------------------------------------------------------------- luoghi

        private void Gormash()
        {
            Middle();
            _room = 6.05f;
            Settle(0.2f, -3.6f, 0.5f, 0, 7.4f, 3.8f, () => House(7.4f, 3.8f, 3, 2.3f, MapSkin.Tegole, MapSkin.Roccia), true);
            Settle(-3.4f, -1.1f, 0.5f, 0.12f, 5.6f, 4, () => House(5.6f, 4, 3.4f, 1.9f));
            Settle(3.6f, 2.7f, 0.46f, -0.3f, 3.6f, 3.2f, () => House(3.6f, 3.2f, 2.3f, 1.6f));
            Settle(-4.1f, 2.5f, 0.46f, 0.35f, 3.6f, 3.2f, () => House(3.6f, 3.2f, 2.3f, 1.6f, MapSkin.Tegole));
            Settle(-0.8f, 4.1f, 0.44f, 0.1f, 3.8f, 3, () => House(3.8f, 3, 2.2f, 1.6f));
            Settle(4.6f, -2.6f, 0.44f, -0.4f, 3.4f, 3, () => House(3.4f, 3, 2.2f, 1.5f));
            Settle(3.6f, 0.1f, 0.5f, 0, 3.4f, 3.4f, () =>
            {
                Round(MapSkin.Pietra, 0, 0.5f, 0, 1.95f, 1.85f, 1.3f, 10);
                Round(MapSkin.Intonaco, 0, 2.7f, 0, 1.8f, 1.35f, 3.6f, 10);
                Round(MapSkin.Paglia, 0, 5.4f, 0, 1.95f, 0, 1.9f, 10);
                Box(MapSkin.Buio, 0, 0.95f, 1.9f, 0.9f, 1.6f, 0.1f);
                Mill = new Fire { X = _x, Y = _y + 2.1f, D = _d + 0.95f, Size = _s.Fit };
            });
            Well();
            Bonfire(-1.4f, 1.5f);
            Palisade(6.2f, 78);
        }

        private void Village()
        {
            // Quattro case attorno a un fuoco: cambiano tetti, misure e verso, così due paesi non sono mai uguali.
            _yards.Add((0, 0.6f, 0.5f));
            var mirror = Luck(1) < 0.5f ? -1 : 1;
            (float x, float d, float s, float t, float w, float dd)[] plan =
            {
                (-1.6f, -1.5f, 0.46f, 0.2f, 4.4f, 3.4f), (1.9f, -1.2f, 0.42f, -0.3f, 3.6f, 3), (-2.4f, 1.5f, 0.4f, 0.5f, 3.2f, 2.8f), (1.9f, 1.9f, 0.42f, -0.2f, 3.6f, 3)
            };
            for (var i = 0; i < plan.Length; i++)
            {
                var (x, d, s, t, w, dd) = plan[i];
                var n = i;
                Settle(x * mirror + (Luck(i + 10) - 0.5f) * 0.4f, d + (Luck(i + 20) - 0.5f) * 0.4f, s, (t + (Luck(i + 30) - 0.5f) * 0.2f) * mirror, w, dd,
                    () => House(w, dd, 2.2f + Luck(n + 40) * 0.4f, 1.5f + Luck(n + 50) * 0.3f, Luck(n + 60) < 0.45f ? MapSkin.Tegole : MapSkin.Paglia, MapSkin.Intonaco, n < 3));
            }
            Bonfire(0, 0.6f, 0.9f);
        }

        /// <summary>Case in due cerchi attorno a una piazza, dentro le mura.</summary>
        private void City(float r, bool port)
        {
            Middle();
            _room = r + 0.2f - 0.7f;
            Settle(0, -r * 0.55f, 0.56f, 0, 8, 4, () =>
            {
                House(6.4f, 4, 4, 2.4f, MapSkin.Tegole, MapSkin.Pietra);
                Round(MapSkin.Pietra, 4.2f, 3.4f, 0, 1.1f, 1, 6.8f);
                Round(MapSkin.Tegole, 4.2f, 7.8f, 0, 1.4f, 0, 2.2f);
            }, true);
            Houses(r, 8);
            Well();
            Bonfire(-1.2f, 1.3f);
            Walls(r + 0.2f, 26, 6);
            if (port) Pier(r);
        }

        private void Houses(float r, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var a = (float)(Math.PI * (-0.12f + 1.24f * i / (count - 1)));
                float ring = r * (i % 2 == 0 ? 0.68f : 0.55f), x = (float)Math.Cos(a) * ring, d = (float)Math.Sin(a) * ring * 0.95f;
                var n = i;
                Settle(x, d, 0.42f, (Luck(i + 10) - 0.5f) * 0.7f, 3.7f, 3, () => House(3.2f + Luck(n + 20), 2.8f + Luck(n + 30) * 0.4f, 2.3f + Luck(n + 40) * 1.4f, 1.6f, Luck(n + 50) < 0.7f ? MapSkin.Tegole : MapSkin.Paglia, Luck(n + 60) < 0.3f ? MapSkin.Pietra : MapSkin.Intonaco, n % 2 == 0));
            }
        }

        /// <summary>Un molo verso l'acqua più vicina.</summary>
        private void Pier(float r)
        {
            float best = float.MaxValue, turn = 0, at = 0;
            for (var i = 0; i < 32; i++)
            {
                var a = (float)(Math.PI * 2 * i / 32);
                for (var l = r + 0.6f; l < r + 9; l += 0.4f)
                {
                    if (_land.Height(_s.X + (float)Math.Sin(a) * l, _s.D + (float)Math.Cos(a) * l) > -0.05f) continue;
                    if (l < best) (best, turn, at) = (l, a, l);
                    break;
                }
            }
            if (best > r + 9) return;
            var fit = Math.Max(0.1f, _s.Fit);
            Put((float)Math.Sin(turn) * at / fit, (float)Math.Cos(turn) * at / fit, 0.5f, turn, () =>
            {
                Box(MapSkin.Legno, 0, 0.35f, 1.5f, 1.8f, 0.2f, 7);
                for (var i = 0; i < 3; i++)
                    foreach (var s in Sides) Round(MapSkin.Legno, s * 0.9f, -0.2f, -1 + i * 2.6f, 0.16f, 0.16f, 2.2f, 6);
                Box(MapSkin.Legno, 2.3f, 0.1f, 2.4f, 1.3f, 0.7f, 3.2f);
                Round(MapSkin.Legno, 2.3f, 1.9f, 2.2f, 0.1f, 0.08f, 3.6f, 6);
                Box(MapSkin.Telo, 2.3f, 2.3f, 2.3f, 1.7f, 1.8f, 0.08f);
            });
        }

        private void Capital()
        {
            Middle();
            _room = 7;
            Settle(0, -4.2f, 0.62f, 0, 7, 6, Keep, true);
            Houses(7.2f, 11);
            Well();
            Bonfire(-1.6f, 1.8f);
            Bonfire(2.2f, 1.8f);
            Walls(7.7f, 32, 8);
        }

        /// <summary>Il mastio: un corpo quadrato tra quattro torri.</summary>
        private void Keep()
        {
            Box(MapSkin.Pietra, 0, 2.4f, 0, 6, 5.2f, 4.2f);
            for (var i = -2; i <= 2; i++) Box(MapSkin.Pietra, i * 1.25f, 5.25f, 2, 0.7f, 0.6f, 0.4f);
            foreach (var s in Sides)
            {
                Round(MapSkin.Pietra, s * 3.1f, 3.4f, 2.1f, 1.05f, 0.95f, 7);
                Round(MapSkin.Tegole, s * 3.1f, 8, 2.1f, 1.35f, 0, 2.3f);
                Round(MapSkin.Pietra, s * 3.1f, 4.2f, -2.1f, 1.05f, 0.95f, 8.6f);
                Round(MapSkin.Tegole, s * 3.1f, 9.6f, -2.1f, 1.35f, 0, 2.3f);
                Box(MapSkin.Vetro, s * 1.5f, 3.4f, 2.16f, 0.6f, 1.1f, 0.08f);
            }
            Box(MapSkin.Buio, 0, 1.2f, 2.16f, 1.5f, 2.4f, 0.1f);
        }

        private void Castle()
        {
            Settle(0, -1.4f, 0.6f, 0, 7, 6, Keep, true);
            Bonfire(-1.2f, 1.6f, 0.9f);
            Walls(4.8f, 20, 5);
        }

        private void Inn()
        {
            Settle(0, -0.7f, 0.52f, 0.08f, 6, 4, () =>
            {
                House(6, 4, 4, 2, MapSkin.Tegole);
                Box(MapSkin.Legno, 3.6f, 2.6f, 2.2f, 0.14f, 0.14f, 1.2f);
                Box(MapSkin.Brace, 3.6f, 2.1f, 2.6f, 0.34f, 0.5f, 0.34f);
                var lamp = World(3.6f, 2.1f, 2.6f);
                lamp.Size = 0.6f;
                Fires.Add(lamp);
            }, true);
            Settle(-2.1f, 0.8f, 0.45f, 0.6f, 2, 1.2f, () =>
            {
                Box(MapSkin.Legno, 0, 0.7f, 0, 2, 0.7f, 1.2f);
                foreach (var s in Sides) Round(MapSkin.Legno, s * 0.6f, 0.45f, 0.7f, 0.45f, 0.45f, 0.12f, 10, (float)Math.PI / 2);
            });
        }

        private void Hut()
        {
            var side = Luck(1) < 0.5f ? -1 : 1;
            Settle(0, -0.4f, 0.46f, 0.15f * side, 3.8f, 3.2f, () => House(3.8f, 3.2f, 2.2f, 1.8f), true);
            Settle(1.5f * side, 0.5f, 0.4f, 0.4f * side, 1.6f, 1.6f, () =>
            {
                for (var i = 0; i < 6; i++) Round(MapSkin.Legno, i % 3 * 0.5f - 0.5f + (i > 2 ? 0.25f : 0), 0.25f + (i > 2 ? 0.42f : 0), 0, 0.25f, 0.25f, 1.6f, 7, (float)Math.PI / 2);
            });
        }

        private void Camp()
        {
            foreach (var s in Sides)
                Settle(1.3f * s, -0.75f, 0.5f, -0.4f * s, 2.6f, 2.8f, () =>
                {
                    foreach (var f in Sides) Box(MapSkin.Telo, f * 0.72f, 1.05f, 0, 0.12f, 2.5f, 2.8f, 0, 0, f * 0.6f);
                    Triangle(MapSkin.Buio, 0, 1, -1.3f, 0.05f, 1.36f, 1.3f, 0.05f, 1.36f, 0, 1.9f, 1.36f);
                    Box(MapSkin.Legno, 0, 2.1f, 0, 0.14f, 0.14f, 3.2f);
                }, true);
            Bonfire(0, 0.8f, 0.9f);
        }

        /// <summary>Un punto di riposo: un fuoco, due tronchi per sedersi, e qualcosa che lo fa riconoscere.</summary>
        private void Halt()
        {
            Bonfire(0, -0.1f, 0.6f);
            foreach (var s in Sides)
                Put(s * 0.95f, -0.35f - Luck(1) * 0.2f, 0.42f, s * (0.9f + Luck(2) * 0.4f), () => Round(MapSkin.Legno, 0, 0.28f, 0, 0.27f, 0.25f, 1.7f, 8, (float)Math.PI / 2));
            switch ((int)(Luck(3) * 4))
            {
                case 0: // una tenda lasciata a chi passa
                    Put(0, -1.35f, 0.42f, 0, () =>
                    {
                        foreach (var f in Sides) Box(MapSkin.Telo, f * 0.72f, 1.05f, 0, 0.12f, 2.5f, 2.2f, 0, 0, f * 0.6f);
                        Triangle(MapSkin.Buio, 0, 1, -1.3f, 0.05f, 1.06f, 1.3f, 0.05f, 1.06f, 0, 1.9f, 1.06f);
                        Box(MapSkin.Legno, 0, 2.1f, 0, 0.14f, 0.14f, 2.6f);
                    });
                    break;
                case 1: // un'edicola di pietra, con il lume
                    Put(0, -1.3f, 0.45f, 0, () =>
                    {
                        Box(MapSkin.Pietra, 0, 0.7f, 0, 1, 1.5f, 0.8f);
                        Box(MapSkin.Buio, 0, 1.75f, 0.36f, 0.6f, 0.7f, 0.1f);
                        Box(MapSkin.Pietra, 0, 1.75f, -0.05f, 1, 0.9f, 0.7f);
                        foreach (var f in Sides) Box(MapSkin.Tegole, 0, 2.45f, f * 0.28f, 1.3f, 0.16f, 0.85f, f * 0.6f);
                        Box(MapSkin.Brace, 0, 1.65f, 0.4f, 0.2f, 0.28f, 0.1f);
                    });
                    break;
                case 2: // una fonte
                    Put(0, -1.3f, 0.45f, 0, () =>
                    {
                        Round(MapSkin.Pietra, 0, 0.3f, 0, 1.05f, 1, 0.7f, 9);
                        Round(MapSkin.Buio, 0, 0.62f, 0, 0.8f, 0.8f, 0.1f, 9);
                        Box(MapSkin.Pietra, 0, 0.95f, -0.75f, 0.7f, 1.9f, 0.5f);
                    });
                    break;
                default: // un cippo con il cartello, e un carretto fermo
                    Put(0, -1.35f, 0.42f, 0.3f, () =>
                    {
                        Box(MapSkin.Legno, 0, 0.75f, 0, 2, 0.6f, 1.2f);
                        foreach (var f in Sides) Round(MapSkin.Legno, f * 0.6f, 0.45f, 0.7f, 0.45f, 0.45f, 0.12f, 10, (float)Math.PI / 2);
                        Box(MapSkin.Telo, 0, 1.2f, 0, 1.8f, 0.4f, 1.05f);
                    });
                    break;
            }
        }

        private void Cave()
        {
            Settle(0, -1, 0.5f, 0, 7, 5, () =>
            {
                for (var i = 0; i < 9; i++)
                {
                    var a = (float)(i / 8f * Math.PI);
                    Shape(MapSkin.Roccia, MapMesh.Ball(1.5f + MapLand.Hash(i, 2) * 0.7f, 1), (float)Math.Cos(a) * 2.6f, 0.6f + (float)Math.Sin(a) * 2.6f, -0.3f - MapLand.Hash(i, 5), MapLand.Hash(i, 6) * 3, MapLand.Hash(i, 7) * 3);
                }
                Shape(MapSkin.Roccia, MapMesh.Ball(3.1f, 1), 0, 1.3f, -2.8f);
                Round(MapSkin.Buio, 0, 1, 0.1f, 2.2f, 2.2f, 0.1f, 12, (float)Math.PI / 2);
                foreach (var s in Sides)
                {
                    Box(MapSkin.Pietra, s * 2, 0.8f, 1.4f, 0.5f, 1.8f, 0.5f);
                    var torch = World(s * 2, 2.1f, 1.4f);
                    torch.Size = 0.7f;
                    Fires.Add(torch);
                }
            }, true);
        }

        /// <summary>Un sepolcro con la scala che scende nel buio.</summary>
        private void Dungeon()
        {
            Settle(0, -0.9f, 0.5f, 0, 6, 5, () =>
            {
                Box(MapSkin.Pietra, 0, 0.3f, 0, 6, 0.8f, 5);
                Box(MapSkin.Pietra, 0, 1.9f, -0.5f, 4.4f, 3, 3.4f);
                Box(MapSkin.Buio, 0, 1.7f, 1.22f, 1.6f, 2.4f, 0.1f);
                foreach (var s in Sides)
                {
                    foreach (var f in new[] { 0.55f, 1 }) Round(MapSkin.Pietra, s * 2.4f * f, 2, 2, 0.3f, 0.26f, 3.2f, 8);
                    Box(MapSkin.Roccia, 0, 4.3f, s * 1.15f, 5.6f, 0.4f, 2.7f, s * 0.42f);
                }
                foreach (var s in Sides)
                {
                    var torch = World(s * 1.3f, 2.4f, 2.4f);
                    torch.Size = 0.6f;
                    Fires.Add(torch);
                }
            }, true);
            for (var i = 0; i < 5; i++)
            {
                var side = i % 2 == 0 ? -1 : 1;
                Put(side * (2.2f + Luck(i) * 0.7f), 0.2f + i * 0.45f, 0.42f, (Luck(i + 9) - 0.5f) * 0.5f, () => Box(MapSkin.Pietra, 0, 0.5f, 0, 0.8f, 1.3f, 0.3f, 0, 0, (Luck(side + 20) - 0.5f) * 0.3f));
            }
        }

        private void Ruins()
        {
            Settle(0, -1.9f, 0.5f, 0, 7, 3, () =>
            {
                Box(MapSkin.Pietra, -1.8f, 1.6f, 0, 2.8f, 3.6f, 0.7f);
                Box(MapSkin.Pietra, 1.2f, 0.7f, 0, 3.2f, 1.8f, 0.7f);
                Box(MapSkin.Pietra, -3.2f, 1, 1.4f, 0.7f, 2.4f, 2.6f);
            }, true);
            for (var i = 0; i < 7; i++)
            {
                var a = (float)(i / 7f * Math.PI * 2 + 0.3f);
                float x = (float)Math.Cos(a) * 2.7f, d = 0.3f + (float)Math.Sin(a) * 2.2f;
                if (_land.ToRoad(_s.X + x * _s.Fit, _s.D + d * _s.Fit) < 0.9f) continue;
                var h = 1 + Luck(i) * 3;
                var fallen = Luck(i + 10) < 0.3f;
                Put(x, d, 0.5f, Luck(i + 20) * 3, () =>
                {
                    Box(MapSkin.Pietra, 0, 0.15f, 0, 1.2f, 0.5f, 1.2f);
                    if (fallen) Round(MapSkin.Pietra, 0, 0.6f, 1.6f, 0.42f, 0.42f, 2.8f, 8, (float)Math.PI / 2);
                    else Round(MapSkin.Pietra, 0, h / 2 + 0.3f, 0, 0.44f, 0.4f, h, 8);
                });
            }
        }
    }
}
