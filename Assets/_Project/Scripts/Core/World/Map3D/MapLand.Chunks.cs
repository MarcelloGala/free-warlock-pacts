using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    public enum MapTreeKind
    {
        Abete,
        Quercia,
        Cespuglio,
        Morto
    }

    public struct MapTree
    {
        public MapTreeKind Kind;
        public float X, Y, D, Size, Turn;
        /// <summary>Quanto è chiaro (attorno a 1).</summary>
        public float Shade;
    }

    /// <summary>Un riquadro del plastico pronto da mostrare: terreno, trama, acqua, luoghi e alberi.</summary>
    public sealed class MapChunk
    {
        public int I, J;
        public float X, D;
        /// <summary>Vertici per lato del terreno, uno ogni <see cref="Spacing"/>.</summary>
        public const int Side = 61;
        public const float Spacing = MapLand.Tile / (Side - 1);
        public float[] Height, Normal;
        /// <summary>Pixel per lato della trama; i colori sono pronti per la scheda video (R nel byte basso), la prima riga è la più a sud.</summary>
        public const int Pixels = (int)MapLand.Tile * MapSkins.PerUnit;
        public uint[] Colors;
        /// <summary>Quadrati d'acqua: x, d e profondità (0-1) dei quattro angoli.</summary>
        public List<float> Water = new List<float>();
        public List<MapTown> Towns = new List<MapTown>();
        public MapTree[] Trees;
    }

    /// <summary>I riquadri del plastico e gli alberi.</summary>
    public sealed partial class MapLand
    {
        public int TilesX => (int)Math.Ceiling(Width / Tile);
        public int TilesD => (int)Math.Ceiling(Depth / Tile);

        private readonly ConcurrentDictionary<int, MapTree[]> _trees = new ConcurrentDictionary<int, MapTree[]>();
        private readonly ConcurrentDictionary<int, MapTown> _towns = new ConcurrentDictionary<int, MapTown>();

        public MapTown Town(Site s) => _towns.GetOrAdd(s.Index, _ => new MapTown(this, s));

        // ---------------------------------------------------------------- terreno

        /// <summary>Costruisce un riquadro. Lavoro lungo: va fatto su un altro thread.</summary>
        public MapChunk Chunk(int i, int j)
        {
            var c = new MapChunk { I = i, J = j, X = i * Tile, D = j * Tile };
            // Altezza e strade ogni 0,2 unità, con un bordo in più per le pendenze.
            const float step = 0.2f;
            const int edge = 2, n = (int)(Tile / step) + 1 + edge * 2;
            var road = new float[n * n];
            var high = new float[n * n];
            for (var b = 0; b < n; b++)
            for (var a = 0; a < n; a++)
            {
                float x = c.X + (a - edge) * step, d = c.D + (b - edge) * step;
                road[b * n + a] = ToRoad(x, d);
                high[b * n + a] = Height(x, d, road[b * n + a]);
            }
            const int side = MapChunk.Side, every = 2;
            c.Height = new float[side * side];
            c.Normal = new float[side * side * 3];
            for (var b = 0; b < side; b++)
            for (var a = 0; a < side; a++)
            {
                int at = (b * every + edge) * n + a * every + edge, o = b * side + a;
                c.Height[o] = high[at];
                float nx = high[at - every] - high[at + every], nd = high[at - every * n] - high[at + every * n], ny = 2 * MapChunk.Spacing, l = (float)Math.Sqrt(nx * nx + ny * ny + nd * nd);
                (c.Normal[o * 3], c.Normal[o * 3 + 1], c.Normal[o * 3 + 2]) = (nx / l, ny / l, nd / l);
            }
            Paint(c, road, high, n, edge, step);
            Flood(c, high, n, edge);
            foreach (var s in Sites)
                if ((int)(s.X / Tile) == i && (int)(s.D / Tile) == j) c.Towns.Add(Town(s));
            c.Trees = Trees(i, j);
            return c;
        }

        private uint[] Tones(int biome)
        {
            switch (biome < Grid.Biomes.Count ? Grid.Biomes[biome].Id : "")
            {
                case "deserto":
                case "brulla": return MapSkins.Sand;
                case "savana": return MapSkins.Dry;
                case "giungla": return MapSkins.Jungle;
                case "taiga": return MapSkins.Pine;
                case "tundra": return MapSkins.Tundra;
                case "ghiacciaio": return MapSkins.Snow;
                case "palude": return MapSkins.Marsh;
                case "corrotta": return MapSkins.Blight;
                default: return MapSkins.Grass;
            }
        }

        /// <summary>La trama del terreno, un pixel alla volta: erba o sabbia secondo il bioma, sentieri battuti, rive.</summary>
        private void Paint(MapChunk c, float[] road, float[] high, int n, int edge, float step)
        {
            const int size = MapChunk.Pixels, patch = 6;
            c.Colors = new uint[size * size];
            var tones = new uint[size / patch * (size / patch)][];
            var woods = new bool[tones.Length];
            for (var k = 0; k < tones.Length; k++)
            {
                var biome = Biome(c.X + k % (size / patch) * 0.25f, c.D + k / (size / patch) * 0.25f);
                tones[k] = Tones(biome);
                woods[k] = biome < Grid.Biomes.Count && Grid.Biomes[biome].Trees.Length > 0;
            }
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                int px = c.I * size + x, py = c.J * size + y, at = ((int)(y / (step * MapSkins.PerUnit)) + edge) * n + (int)(x / (step * MapSkins.PerUnit)) + edge;
                float q = high[at], r = Hash(px >> 1, py >> 1), k = Noise(px / 46f, py / 46f) * 0.55f + Noise(px / 13f + 9, py / 13f) * 0.3f + r * 0.22f;
                var d = road[at] >= 9 ? 9 : road[at] - 0.55f + (Noise(px / 7f, py / 7f) - 0.5f) * 0.5f;
                uint color;
                if (d < 0 && q > 0.1f) color = MapSkins.Pick(MapSkins.Path, Noise(px / 17f, py / 11f) * 0.55f + r * 0.3f + (d > -0.12f ? -0.05f : 0.15f));
                else if (q < 0.55f && q < 0.4f + (Noise(px / 9f, py / 9f) - 0.5f) * 0.25f) color = MapSkins.Pick(MapSkins.Sand, k * (q < 0.02f ? 0.6f : 1) + 0.12f);
                else
                {
                    var spot = y / patch * (size / patch) + x / patch;
                    if (d < 0.1f) k -= 0.25f;
                    if (woods[spot]) k -= 0.12f;
                    if ((px & 3) == 1 && Hash(px >> 2, (py >> 2) + 500) > 0.86f) k += 0.26f;
                    color = MapSkins.Pick(tones[spot], k);
                }
                c.Colors[(size - 1 - y) * size + x] = 0xff000000u | (color & 0xff) << 16 | (color & 0xff00) | color >> 16;
            }
        }

        private static void Flood(MapChunk c, float[] high, int n, int edge)
        {
            // L'acqua c'è solo dove serve, a quadrati di 0,8 unità.
            const int every = 4;
            float Deep(int a, int b) => Clamp(-high[(b + edge) * n + a + edge] / 1.6f);
            for (var b = 0; b < n - 1 - edge * 2; b += every)
            for (var a = 0; a < n - 1 - edge * 2; a += every)
            {
                var wet = false;
                for (var v = 0; v <= every && !wet; v++)
                for (var u = 0; u <= every && !wet; u++) wet = high[(b + v + edge) * n + a + u + edge] < WaterLevel + 0.05f;
                if (!wet) continue;
                foreach (var (u, v) in new[] { (0, 0), (every, 0), (every, every), (0, every) })
                {
                    c.Water.Add(c.X + (a + u) * 0.2f);
                    c.Water.Add(c.D + (b + v) * 0.2f);
                    c.Water.Add(Deep(a + u, b + v));
                }
            }
        }

        // ---------------------------------------------------------------- alberi

        /// <summary>Gli alberi di un riquadro: fitti nei boschi, mai sulle strade, nei luoghi, in acqua o sui dirupi.</summary>
        public MapTree[] Trees(int i, int j)
        {
            if (i < 0 || j < 0 || i >= TilesX || j >= TilesD) return Array.Empty<MapTree>();
            return _trees.GetOrAdd(j * TilesX + i, _ =>
            {
                var dice = new Dice((uint)(j * 1000 + i + 7));
                var all = new List<MapTree>();
                for (var k = 0; k < 1250; k++)
                {
                    float x = (i + 0.015f + dice.Next() * 0.97f) * Tile, d = (j + 0.015f + dice.Next() * 0.97f) * Tile, lot = dice.Next();
                    var biome = Biome(x, d);
                    var id = biome < Grid.Biomes.Count ? Grid.Biomes[biome].Id : "";
                    var chance = Thick(id, Noise(x / 6 + 20, d / 6));
                    if (lot > chance) continue;
                    if (Math.Min(ToRoad(x, d), Math.Min(ToRoad(x, d - 1.3f), ToRoad(x, d - 2.3f) + 0.35f)) < 1.25f) continue;
                    var near = In(_sitesNear, x, d);
                    if (near != null && near.Exists(s => Dist(x - s.X, d - s.D) < s.R + 0.5f)) continue;
                    var h = Height(x, d);
                    if (h < 0.42f || h > 4.4f || Math.Abs(Height(x + 0.4f, d) - h) + Math.Abs(Height(x, d + 0.4f) - h) > 0.42f) continue;
                    var kind = Kind(id, x, d, h);
                    var apart = kind == MapTreeKind.Cespuglio ? 1 : 0.78f;
                    if (all.Exists(t => t.Kind == kind && Dist(t.X - x, t.D - d) < apart)) continue;
                    all.Add(new MapTree { Kind = kind, X = x, Y = h - 0.05f, D = d, Size = 0.72f + dice.Next() * 0.55f, Turn = dice.Next() * 6.3f, Shade = 0.82f + dice.Next() * 0.34f });
                }
                return all.ToArray();
            });
        }

        private static float Thick(string biome, float wave)
        {
            switch (biome)
            {
                case "bosco":
                case "foresta_umida":
                case "giungla": return 0.5f + wave * 0.5f;
                case "taiga": return 0.35f + wave * 0.5f;
                case "boscaglia": return Ease(0.42f, 0.7f, wave) * 0.8f;
                case "prateria": return Ease(0.6f, 0.85f, wave) * 0.5f;
                case "palude":
                case "corrotta": return Ease(0.35f, 0.8f, wave) * 0.35f;
                case "savana": return 0.035f;
                case "tundra": return 0.03f;
                case "mare":
                case "ghiacciaio": return 0;
                default: return 0.02f;
            }
        }

        private static MapTreeKind Kind(string biome, float x, float d, float h)
        {
            switch (biome)
            {
                case "deserto":
                case "brulla":
                case "savana": return MapTreeKind.Cespuglio;
                case "palude":
                case "corrotta": return MapTreeKind.Morto;
                case "taiga":
                case "tundra": return MapTreeKind.Abete;
                case "giungla": return MapTreeKind.Quercia;
                default: return Noise(x / 9 + 60, d / 9) + (h - 1) * 0.14f > 0.52f ? MapTreeKind.Abete : MapTreeKind.Quercia;
            }
        }

        /// <summary>La forma di un albero, uguale per tutti quelli della sua specie. Con <paramref name="light"/> ha meno facce: serve da lontano.</summary>
        public static MapMesh TreeShape(MapTreeKind kind, bool light)
        {
            var mesh = new MapMesh();
            void Add(List<MapMesh.Corner> shape, float x, float y, float d, float r, float g, float b, float lean = 0)
            {
                float cos = (float)Math.Cos(lean), sin = (float)Math.Sin(lean);
                for (var i = 0; i < shape.Count; i++)
                {
                    var c = shape[i];
                    var f = shape[i - i % 3];
                    float ax = Math.Abs(f.Nx), ay = Math.Abs(f.Ny), ad = Math.Abs(f.Nd);
                    float px = c.X * cos - c.Y * sin + x, py = c.X * sin + c.Y * cos + y, pd = c.D + d;
                    mesh.Add(px, py, pd, c.Nx * cos - c.Ny * sin, c.Nx * sin + c.Ny * cos, c.Nd, (ax > ad && ax > ay ? pd : px) / MapMesh.SkinSize, (ay > ax && ay > ad ? pd : py) / MapMesh.SkinSize);
                    mesh.Color.Add(r); mesh.Color.Add(g); mesh.Color.Add(b);
                }
            }
            void Trunk(float r, float h) => Add(MapMesh.Round(r, r * 0.7f, h, light ? 3 : 5), 0, h / 2, 0, 0.34f, 0.22f, 0.14f);
            void Cone(float r, float h, float y, float cr, float cg, float cb) => Add(MapMesh.Round(r, 0, h, light ? 5 : 7), 0, y, 0, cr, cg, cb);
            void Leaves(float r, float x, float y, float d, float cr, float cg, float cb)
            {
                var ball = MapMesh.Ball(r, light ? 0 : 1);
                for (var i = 0; i < ball.Count; i++)
                {
                    var c = ball[i];
                    var k = 0.85f + 0.3f * Hash((int)Math.Round(c.X * 40), (int)Math.Round(c.Y * 40 + c.D * 17));
                    (c.X, c.Y, c.D) = (c.X * k, c.Y * k * 0.85f, c.D * k);
                    ball[i] = c;
                }
                Add(ball, x, y, d, cr, cg, cb);
            }
            switch (kind)
            {
                case MapTreeKind.Abete:
                    Trunk(0.12f, 0.6f);
                    Cone(0.72f, 1.1f, 0.95f, 0.16f, 0.30f, 0.20f);
                    Cone(0.56f, 0.95f, 1.5f, 0.19f, 0.35f, 0.23f);
                    Cone(0.36f, 0.8f, 2.05f, 0.24f, 0.42f, 0.27f);
                    break;
                case MapTreeKind.Quercia:
                    Trunk(0.16f, 1);
                    Leaves(0.46f, -0.42f, 1.1f, 0.12f, 0.17f, 0.30f, 0.09f);
                    Leaves(0.46f, 0.42f, 1.15f, 0.1f, 0.18f, 0.32f, 0.10f);
                    Leaves(0.44f, 0, 1.2f, 0.42f, 0.22f, 0.38f, 0.11f);
                    Leaves(0.44f, 0.05f, 1.2f, -0.4f, 0.17f, 0.30f, 0.09f);
                    Leaves(0.46f, -0.2f, 1.6f, 0, 0.27f, 0.45f, 0.13f);
                    Leaves(0.42f, 0.26f, 1.68f, 0.05f, 0.30f, 0.49f, 0.14f);
                    Leaves(0.32f, 0.02f, 1.98f, 0, 0.36f, 0.56f, 0.17f);
                    break;
                case MapTreeKind.Cespuglio:
                    Trunk(0.1f, 0.5f);
                    Leaves(0.42f, 0.1f, 0.62f, 0, 0.42f, 0.44f, 0.18f);
                    Leaves(0.32f, -0.26f, 0.5f, 0.1f, 0.36f, 0.38f, 0.16f);
                    break;
                default:
                    Add(MapMesh.Round(0.15f, 0.08f, 1.3f, 5), 0, 0.65f, 0, 0.30f, 0.25f, 0.24f);
                    Add(MapMesh.Round(0.08f, 0.02f, 0.9f, 4), 0.32f, 1.4f, 0, 0.33f, 0.28f, 0.27f, -0.7f);
                    Add(MapMesh.Round(0.07f, 0.02f, 0.8f, 4), -0.28f, 1.25f, 0.05f, 0.33f, 0.28f, 0.27f, 0.8f);
                    Add(MapMesh.Round(0.06f, 0.02f, 0.7f, 4), 0.02f, 1.6f, -0.05f, 0.33f, 0.28f, 0.27f, 0.12f);
                    break;
            }
            return mesh;
        }

        // ---------------------------------------------------------------- il mondo intero, da lontano

        /// <summary>L'altezza di tutto il mondo, <paramref name="fine"/> punti per cella (più il bordo): quello che si vede da molto lontano.</summary>
        public float[] Overview(int fine = 1)
        {
            int w = Grid.W * fine + 1, h = Grid.H * fine + 1;
            var y = new float[w * h];
            System.Threading.Tasks.Parallel.For(0, h, j =>
            {
                for (var i = 0; i < w; i++) y[j * w + i] = Height(i * Cell / fine, j * Cell / fine, 9);
            });
            return y;
        }

        /// <summary>Quanti pixel fa una cella nella trama del mondo intero.</summary>
        public const int OverviewPixels = 3;

        /// <summary>
        /// La trama di tutto il mondo per quando si guarda da lontano: terra, strade e boschi a puntini, un albero ogni due pixel
        /// (R nel byte basso, la prima riga è la più a sud).
        /// </summary>
        public uint[] OverviewColors(float[] heights)
        {
            int w = Grid.W * OverviewPixels, h = Grid.H * OverviewPixels;
            const float unit = Cell / OverviewPixels;
            var px = new uint[w * h];
            float High(float x, float d)
            {
                float u = Math.Min(Grid.W - 0.001f, x / Cell), v = Math.Min(Grid.H - 0.001f, d / Cell);
                int i = (int)u, j = (int)v, o = j * (Grid.W + 1) + i;
                return (heights[o] * (1 - u + i) + heights[o + 1] * (u - i)) * (1 - v + j) + (heights[o + Grid.W + 1] * (1 - u + i) + heights[o + Grid.W + 2] * (u - i)) * (v - j);
            }
            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                for (var x = 0; x < w; x++)
                {
                    float at = (x + 0.5f) * unit, d = (y + 0.5f) * unit, high = High(at, d), k = Noise(at / 6, d / 6) * 0.5f + Noise(at / 1.9f + 9, d / 1.9f) * 0.3f + Hash(x, y) * 0.22f;
                    int biome = Biome(at, d), bx = x >> 1, by = y >> 1;
                    uint color;
                    if (high > 0.1f && ToRoad(at, d) < 0.62f) color = MapSkins.Pick(MapSkins.Path, 0.35f + Hash(x, y) * 0.3f);
                    else if (high < 0.42f) color = MapSkins.Pick(MapSkins.Sand, k * 0.8f + 0.12f);
                    else
                    {
                        color = MapSkins.Pick(Tones(biome), k);
                        var id = biome < Grid.Biomes.Count ? Grid.Biomes[biome].Id : "";
                        float tx = (bx + 0.5f) * unit * 2, td = (by + 0.5f) * unit * 2;
                        if (high < 4.4f && Hash(bx + 900, by) < Thick(id, Noise(tx / 6 + 20, td / 6)) * 0.72f && ToRoad(tx, td) > 1.2f)
                            color = Crown(Kind(id, tx, td, high), (x & 1) == 0 || (y & 1) == 0, Hash(bx, by + 77));
                    }
                    px[(h - 1 - y) * w + x] = 0xff000000u | (color & 0xff) << 16 | (color & 0xff00) | color >> 16;
                }
            });
            return px;
        }

        /// <summary>Il colore di una chioma vista dall'alto: metà in luce, metà in ombra.</summary>
        private static uint Crown(MapTreeKind kind, bool lit, float luck)
        {
            var (r, g, b) = kind == MapTreeKind.Abete ? (0.16f, 0.29f, 0.20f) : kind == MapTreeKind.Quercia ? (0.20f, 0.35f, 0.11f) : kind == MapTreeKind.Cespuglio ? (0.37f, 0.38f, 0.16f) : (0.27f, 0.23f, 0.22f);
            var k = (lit ? 1.1f : 0.7f) * (0.75f + luck * 0.55f);
            uint Byte(float v) => (uint)(Clamp(v * k) * 255);
            return Byte(r) << 16 | Byte(g) << 8 | Byte(b);
        }

        /// <summary>
        /// Quello che i warlock hanno visto, cella per cella (255 = visto): attorno ai luoghi conosciuti e lungo le strade che li uniscono.
        /// La prima riga è la più a sud.
        /// </summary>
        public byte[] Seen(ICollection<string> known)
        {
            var far = new float[Grid.W * Grid.H];
            for (var k = 0; k < far.Length; k++) far[k] = 9;
            void Look(float x, float d, float r)
            {
                var reach = r + 6;
                for (var j = Math.Max(0, (int)((d - reach) / Cell)); j <= Math.Min(Grid.H - 1, (int)((d + reach) / Cell)); j++)
                for (var i = Math.Max(0, (int)((x - reach) / Cell)); i <= Math.Min(Grid.W - 1, (int)((x + reach) / Cell)); i++)
                {
                    float px = (i + 0.5f) * Cell, pd = (j + 0.5f) * Cell, at = Dist(px - x, pd - d) - r + (Noise(px / 3.5f, pd / 3.5f) - 0.5f) * 5;
                    if (at < far[j * Grid.W + i]) far[j * Grid.W + i] = at;
                }
            }
            foreach (var s in Sites)
                if (known.Contains(s.Id)) Look(s.X, s.D, s.Id == "gormash" ? 15 : 9.5f);
            foreach (var r in Roads)
                if (known.Contains(r.A.Id) && known.Contains(r.B.Id))
                    for (var i = 0; i < r.Points.Count; i += 6) Look(r.Points[i].X, r.Points[i].D, 8);
            var seen = new byte[far.Length];
            for (var j = 0; j < Grid.H; j++)
            for (var i = 0; i < Grid.W; i++) seen[(Grid.H - 1 - j) * Grid.W + i] = (byte)(255 * (1 - Ease(-3, 2.5f, far[j * Grid.W + i])));
            return seen;
        }
    }
}
