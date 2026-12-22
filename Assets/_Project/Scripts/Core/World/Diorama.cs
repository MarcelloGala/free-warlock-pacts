using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Un oggetto in piedi nel diorama (sagoma da Resources/Map/vicino): base in (X, Y, D), specchiato o no.</summary>
    public struct DioramaProp
    {
        public string Name;
        public float X, Y, D, Scale, Shade;
        public bool Flip;
    }

    /// <summary>Un parallelepipedo di legno (assi e parapetti dei ponti): centro e misure.</summary>
    public struct DioramaBox
    {
        public float X, Y, D, W, H, Depth;
    }

    /// <summary>Triangoli pronti per una mesh: posizioni (x, y, d), normali e uv, quattro vertici per faccia.</summary>
    public sealed class DioramaMesh
    {
        public readonly List<float> Pos = new List<float>();
        public readonly List<float> Normal = new List<float>();
        public readonly List<float> Uv = new List<float>();
        public int Quads => Pos.Count / 12;

        /// <summary>Quattro vertici in ordine attorno alla faccia.</summary>
        internal void Quad(float nx, float ny, float nd,
            float x0, float y0, float d0, float u0, float v0, float x1, float y1, float d1, float u1, float v1,
            float x2, float y2, float d2, float u2, float v2, float x3, float y3, float d3, float u3, float v3)
        {
            Pos.Add(x0); Pos.Add(y0); Pos.Add(d0); Pos.Add(x1); Pos.Add(y1); Pos.Add(d1);
            Pos.Add(x2); Pos.Add(y2); Pos.Add(d2); Pos.Add(x3); Pos.Add(y3); Pos.Add(d3);
            for (var i = 0; i < 4; i++) { Normal.Add(nx); Normal.Add(ny); Normal.Add(nd); }
            Uv.Add(u0); Uv.Add(v0); Uv.Add(u1); Uv.Add(v1); Uv.Add(u2); Uv.Add(v2); Uv.Add(u3); Uv.Add(v3);
        }
    }

    /// <summary>Un pezzo del sentiero in 3D, largo <see cref="Diorama.ChunkWidth"/> unità a partire da x = K * ChunkWidth.</summary>
    public sealed class DioramaChunk
    {
        public int K;
        /// <summary>I pixel del terreno visto dall'alto (riga 0 = in fondo alla scena).</summary>
        public PixelImage Ground;
        public readonly DioramaMesh Top = new DioramaMesh();
        public readonly DioramaMesh Sides = new DioramaMesh();
        /// <summary>Acqua: v &gt; 1,5 vuol dire cascata.</summary>
        public readonly DioramaMesh Water = new DioramaMesh();
        public readonly List<DioramaProp> Props = new List<DioramaProp>();
        public readonly List<DioramaBox> Wood = new List<DioramaBox>();
        /// <summary>Ciuffi d'erba: x, y, d, misura.</summary>
        public readonly List<float> Grass = new List<float>();
    }

    /// <summary>
    /// Il paesaggio di viaggio in 3D: un sentiero senza fine su un terreno a gradoni, con ruscelli, ponti, alberi e cespugli
    /// scelti dal bioma e dalla quota (stessa chiave di <see cref="TravelScenery"/>). Tutto dipende solo dalla posizione:
    /// i pezzi combaciano e ripassando dallo stesso punto si rivede lo stesso posto.
    /// Assi: x lungo il sentiero, y in alto, d verso chi guarda. Un'unità = <see cref="Texels"/> pixel degli sprite.
    /// </summary>
    public sealed class Diorama
    {
        public const int Texels = 32;
        public const int ChunkWidth = 16;
        public const float Back = -18f, Front = 9f;
        private const float Cell = 0.5f;
        /// <summary>Quanto è alta (in unità) una ripetizione della texture delle pareti.</summary>
        public const float SideTile = 3f;

        private readonly string _biome;
        private readonly string _trees;
        private readonly bool _snowy, _dry, _hills, _mountain;
        private readonly float _step1, _step2;
        private readonly uint[] _tones;
        private readonly uint[] _path;
        private readonly uint[] _stone;

        public string Key { get; }
        public string Biome => _biome;
        public bool Snowy => _snowy;

        private static readonly HashSet<string> DryBiomes = new HashSet<string> { "deserto", "brulla", "savana", "tundra" };
        private static readonly HashSet<string> NoStream = new HashSet<string> { "deserto", "brulla", "savana", "ghiacciaio" };
        private static readonly HashSet<string> Bare = new HashSet<string> { "deserto", "ghiacciaio" };

        private static readonly string[] Bushes = { "cespuglio_1", "cespuglio_2", "cespuglio_3", "cespuglio_fiori_1", "cespuglio_fiori_2", "felci_1" };
        private static readonly string[] DryBushes = { "cespuglio_secco_1", "cespuglio_secco_2", "sassi_2", "sassi_1" };
        private static readonly string[] Rocks = { "masso_1", "masso_3", "sassi_1", "sassi_2" };
        private static readonly string[] Reeds = { "canne_1", "canne_2", "felci_1" };

        public Diorama(string key, BiomeDef biome, WorldGrid levels, int height)
        {
            Key = key;
            _biome = HdTerrainPainter.Palettes.ContainsKey(biome.Id) ? biome.Id : "prateria";
            _trees = biome.Trees ?? "";
            _snowy = height >= levels.SnowLevel || _biome == "ghiacciaio";
            _mountain = height >= levels.MountainLevel;
            _hills = height >= levels.HillLevel;
            _dry = DryBiomes.Contains(_biome);
            _step1 = _mountain ? 2f : _hills || _trees != "" ? 1.5f : 0.75f;
            _step2 = _step1 * 2f + (_mountain ? 0.5f : 0f);
            if (_biome == "palude") { _step1 = 0.5f; _step2 = 1f; }

            var p = HdTerrainPainter.Palettes[_snowy ? "ghiacciaio" : _biome];
            _tones = new[] { Mul(p[0], 0.82), p[0], p[1], p[2], Mul(p[2], 1.12) };
            _path = _snowy ? new uint[] { 0x8a93a6, 0x9fa8ba, 0xb3bccb, 0xc6cedb, 0xd8dee8 }
                : _biome == "deserto" ? new uint[] { 0x9a7a48, 0xae8c56, 0xc29e66, 0xd2b07a, 0xe0c290 }
                : _biome == "corrotta" ? new uint[] { 0x33283a, 0x43354a, 0x54445a, 0x66546a, 0x7a667c }
                : new uint[] { 0x5e4229, 0x75553a, 0x8a694a, 0xa17f5b, 0xb8976e };
            _stone = _snowy ? new uint[] { 0x2c3246, 0x3f4860, 0x56617a, 0x707c94, 0x909cb0 }
                : _biome == "deserto" || _biome == "savana" ? new uint[] { 0x5a3a26, 0x7a5234, 0x966844, 0xb08258, 0xc89c70 }
                : _biome == "corrotta" ? new uint[] { 0x1e1828, 0x2e243a, 0x40324e, 0x544264, 0x6a567a }
                : new uint[] { 0x2c2830, 0x3d3840, 0x544c50, 0x6d625f, 0x8a7b70 };
        }

        /// <summary>Il diorama per una cella della mappa del mondo (stessa scelta di bioma e quota della scena 2D).</summary>
        public static Diorama For(WorldGrid src, int cellX, int cellY)
        {
            var (biome, height) = TravelScenery.Sample(src, cellX, cellY);
            var def = biome < src.Biomes.Count ? src.Biomes[biome] : new BiomeDef { Id = "prateria" };
            return new Diorama(TravelScenery.KeyFor(src, cellX, cellY), def, src, height);
        }

        // ------------------------------------------------------------------ forma

        /// <summary>Dove passa il sentiero (d) alla distanza x.</summary>
        public static float PathD(float x) => 1.1f + (float)Math.Sin(x * 0.28) * 0.4f + (float)Math.Sin(x * 0.11 + 2) * 0.2f;

        private const int StreamEvery = 48;

        /// <summary>Il centro del ruscello più vicino a x alla profondità d; NaN se da quelle parti non ce n'è.</summary>
        private float StreamX(float x, float d)
        {
            if (NoStream.Contains(_biome) || _snowy) return float.NaN;
            var best = float.NaN;
            var n = (int)Math.Floor(x / StreamEvery);
            for (var i = n - 1; i <= n + 1; i++)
            {
                if (WorldGrid.Rand(i, 0, 301) > 0.7) continue;
                var c = StreamCenter(i) + (float)Math.Sin(d * 0.35 + i) * 0.7f;
                if (float.IsNaN(best) || Math.Abs(c - x) < Math.Abs(best - x)) best = c;
            }
            return best;
        }

        private static float StreamCenter(int i) => (i + 0.25f + 0.5f * (float)WorldGrid.Rand(i, 1, 302)) * StreamEvery;

        /// <summary>Altezza del terreno senza l'acqua.</summary>
        private float Dry(float x, float d)
        {
            var e1 = -3.6 + Math.Sin(x * 0.55 + 1) * 0.55 + Math.Sin(x * 1.3) * 0.25 + (HdTerrainPainter.Noise(x, 0, 1 / 9.0, 303) - 0.5) * 1.6;
            var e2 = -7.2 + Math.Sin(x * 0.4 + 2) * 0.9 + (HdTerrainPainter.Noise(x, 0, 1 / 11.0, 304) - 0.5) * 2;
            return d < e2 ? _step2 : d < e1 ? _step1 : 0f;
        }

        /// <summary>Di quanto si scava per l'acqua (0 = asciutto).</summary>
        private float Dig(float x, float d)
        {
            var h = Dry(x, d);
            var s = StreamX(x, d);
            if (!float.IsNaN(s) && Math.Abs(x - s) < (h > 0.4f ? 0.85f : 1.15f)) return h > 0.4f ? 0.35f : 0.75f;
            // Paludi: pozze ovunque, mai sul sentiero.
            if (_biome == "palude" && h < 0.1f && Math.Abs(d - PathD(x)) > 1.2f && HdTerrainPainter.Noise(x, d, 1 / 2.6, 305) > 0.62) return 0.4f;
            return 0f;
        }

        public float Height(float x, float d) => Dry(x, d) - Dig(x, d);

        public bool IsWater(float x, float d) => Dig(x, d) > 0f;

        /// <summary>Altezza a cui cammina la compagnia: il sentiero è in piano, sui ponti si sale un poco.</summary>
        public float WalkHeight(float x)
        {
            var d = PathD(x);
            var s = StreamX(x, d);
            if (float.IsNaN(s)) return 0f;
            var t = (x - (s - 1.8f)) / 3.6f;
            return t <= 0f || t >= 1f ? 0f : 0.145f * Math.Min(1f, Math.Min(t, 1f - t) * 8f) + (float)Math.Sin(t * Math.PI) * 0.14f;
        }

        // ------------------------------------------------------------------ colori

        private static uint Mul(uint c, double f)
        {
            uint Ch(int s) => (uint)Math.Max(0, Math.Min(255, ((c >> s) & 0xff) * f));
            return Ch(16) << 16 | Ch(8) << 8 | Ch(0);
        }

        private static uint Tone(uint[] pal, double k) => 0xff000000u | pal[Math.Max(0, Math.Min(4, (int)Math.Floor(k * 5)))];

        private uint GroundPixel(int px, int py)
        {
            var x = (px + 0.5f) / Texels;
            var d = Back + (py + 0.5f) / Texels;
            var n = HdTerrainPainter.Noise(px, py, 1 / 46.0, 310) * 0.55 + HdTerrainPainter.Noise(px, py, 1 / 13.0, 311) * 0.3
                    + WorldGrid.Rand(px >> 1, py >> 1, 312) * 0.22;
            var edge = Math.Abs(d - PathD(x)) - 0.72 + (HdTerrainPainter.Noise(px, py, 1 / 9.0, 313) - 0.5) * 0.55;
            if (edge < 0)
            {
                var k = HdTerrainPainter.Noise(px, py * 1.5, 1 / 17.0, 314) * 0.55 + WorldGrid.Rand(px, py, 315) * 0.25 + WorldGrid.Rand(px >> 2, py >> 1, 316) * 0.25;
                if (edge > -0.09) k -= 0.35;
                if (WorldGrid.Rand(px >> 2, py >> 2, 317) > 0.955) k = 0.98;
                return Tone(_path, k);
            }
            if (edge < 0.07) n -= 0.3;
            if (_biome == "deserto" || _biome == "ghiacciaio" || _snowy)
            {
                // dune e neve: onde morbide al posto dei ciuffi
                if (Math.Sin(x * 1.1 + d * 5 + HdTerrainPainter.Noise(px, py, 1 / 60.0, 318) * 7) > 0.88) n -= 0.18;
                return Tone(_tones, n * 0.8 + 0.12);
            }
            if (WorldGrid.Rand(px >> 3, py >> 3, 319) > 0.72)
            {
                int lx = px & 7, ly = py & 7;
                if ((lx == 2 && ly > 2 && ly < 6) || (lx == 4 && ly > 1 && ly < 6) || (lx == 5 && ly == 4)) n += 0.28;
                if (ly == 6 && lx > 1 && lx < 6) n -= 0.2;
            }
            if (!_dry && _biome != "corrotta" && _biome != "palude" && WorldGrid.Rand(px, py, 320) > 0.9985)
                return 0xff000000u | new uint[] { 0xe8d9a0, 0xd98f9a, 0xcfd4ee }[(px & 0x7fffffff) % 3];
            return Tone(_tones, n);
        }

        /// <summary>La parete dei gradoni: pietre con la frangia d'erba in cima (128×96, si ripete in orizzontale).</summary>
        public PixelImage CliffTexture()
        {
            const int w = 128, h = 96;
            var img = new PixelImage(w, h);
            double Nx(int x, double y, double f, int salt)
            {
                // rumore che si richiude dopo 128 pixel
                var t = x / (double)w;
                return HdTerrainPainter.Noise(x, y, f, salt) * (1 - t) + HdTerrainPainter.Noise(x - w, y, f, salt) * t;
            }
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var fringe = 5 + (int)(Nx(x, 3, 1 / 4.0, 330) * 7 + WorldGrid.Rand(x >> 1, 2, 331) * 4);
                if (y < fringe)
                {
                    img.Px[y * w + x] = Tone(_tones, (4 - Math.Floor(y / 2.6) + (WorldGrid.Rand(x, y, 332) > 0.7 ? 1 : 0)) / 5.0);
                    continue;
                }
                var wob = y + Nx(x, y, 1 / 14.0, 333) * 9;
                var row = (int)Math.Floor(wob / 13);
                var bx = (x + (row & 1) * 8 + (int)(Nx(x, row * 3, 1 / 7.0, 338) * 9)) % w;
                var brick = bx / 16;
                double fy = wob / 13 - row, fx = (bx % 16) / 16.0;
                var k = 0.35 + WorldGrid.Rand(brick, row, 334) * 0.3 + (0.5 - fy) * 0.35 + WorldGrid.Rand(x >> 1, y >> 1, 335) * 0.14 - (fx > 0.88 ? 0.25 : 0);
                if (fy > 0.88 || fx < 0.06) k = 0.05;
                if (y < fringe + 3) k -= 0.25;
                img.Px[y * w + x] = !Bare.Contains(_biome) && !_snowy && Nx(x, y, 1 / 9.0, 336) > 0.72 && WorldGrid.Rand(x, y, 337) > 0.3
                    ? Tone(_tones, Math.Min(0.5, k * 0.6)) : Tone(_stone, k);
            }
            return img;
        }

        /// <summary>Il ciuffo d'erba alta (16×12, trasparente attorno).</summary>
        public PixelImage GrassTexture()
        {
            int[] blade = { 0, 0, 5, 0, 8, 3, 0, 10, 6, 0, 9, 0, 7, 4, 0, 0 };
            var img = new PixelImage(16, 12);
            for (var y = 0; y < 12; y++)
            for (var x = 0; x < 16; x++)
            {
                var top = 12 - blade[x];
                if (y >= top) img.Px[y * 16 + x] = Tone(_tones, Math.Max(1, 4 - (int)((y - top) / 2.5)) / 5.0 + 0.01);
            }
            return img;
        }

        /// <summary>Le assi dei ponti (32×32, si ripete).</summary>
        public static PixelImage WoodTexture()
        {
            var pal = new uint[] { 0x3a2517, 0x573822, 0x634226, 0x6f4a2c, 0x8a6039 };
            var img = new PixelImage(32, 32);
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
            {
                var f = y % 8;
                var k = 0.4 + WorldGrid.Rand(0, y >> 3, 340) * 0.2 + HdTerrainPainter.Noise(x, y * 12, 1 / 9.0, 341) * 0.35;
                if (f == 7) k = 0;
                if (f == 0) k += 0.15;
                img.Px[y * 32 + x] = Tone(pal, k);
            }
            return img;
        }

        // ------------------------------------------------------------------ un pezzo

        public DioramaChunk Build(int k)
        {
            var c = new DioramaChunk { K = k };
            BuildGround(c);
            BuildMeshes(c);
            BuildBridges(c);
            BuildProps(c);
            BuildGrass(c);
            return c;
        }

        private void BuildGround(DioramaChunk c)
        {
            const int w = ChunkWidth * Texels;
            const int h = (int)((Front - Back) * Texels);
            var img = new PixelImage(w, h);
            var x0 = c.K * w;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                img.Px[y * w + x] = GroundPixel(x0 + x, y);
            c.Ground = img;
        }

        private void BuildMeshes(DioramaChunk c)
        {
            const int cols = (int)(ChunkWidth / Cell);
            const int rows = (int)((Front - Back) / Cell);
            float X(int i) => c.K * ChunkWidth + i * Cell;
            float D(int j) => Back + j * Cell;
            for (var j = 0; j < rows; j++)
            for (var i = 0; i < cols; i++)
            {
                float x = X(i), d = D(j), mx = x + Cell / 2, md = d + Cell / 2;
                var h = Height(mx, md);
                float u0 = i / (float)cols, u1 = (i + 1) / (float)cols, v0 = 1f - j / (float)rows, v1 = 1f - (j + 1) / (float)rows;
                c.Top.Quad(0, 1, 0, x, h, d, u0, v0, x + Cell, h, d, u1, v0, x + Cell, h, d + Cell, u1, v1, x, h, d + Cell, u0, v1);

                // pareti verso chi guarda, destra e sinistra (dietro non si vede)
                var hf = j + 1 < rows ? Height(mx, md + Cell) : h - 2f;
                if (hf < h - 0.01f) Side(c.Sides, 0, 1, x, d + Cell, x + Cell, d + Cell, h, hf, x);
                var hr = Height(mx + Cell, md);
                if (hr < h - 0.01f) Side(c.Sides, 1, 0, x + Cell, d + Cell, x + Cell, d, h, hr, -d);
                var hl = Height(mx - Cell, md);
                if (hl < h - 0.01f) Side(c.Sides, -1, 0, x, d, x, d + Cell, h, hl, d);

                var dig = Dig(mx, md);
                if (dig <= 0) continue;
                var y = h + dig * 0.5f;
                c.Water.Quad(0, 1, 0, x, y, d, 0, 0, x + Cell, y, d, 1, 0, x + Cell, y, d + Cell, 1, 1, x, y, d + Cell, 0, 1);
                if (j + 1 >= rows) continue;
                var digF = Dig(mx, md + Cell);
                var yf = Height(mx, md + Cell) + digF * 0.5f;
                if (yf < y - 0.3f)
                    c.Water.Quad(0, 0, 1, x, y, d + Cell + 0.03f, 0, 2, x + Cell, y, d + Cell + 0.03f, 1, 2, x + Cell, yf, d + Cell + 0.03f, 1, 2, x, yf, d + Cell + 0.03f, 0, 2);
            }
        }

        private static void Side(DioramaMesh m, float nx, float nd, float xa, float da, float xb, float db, float top, float bottom, float along)
        {
            float u0 = along / 4f, u1 = (along + Cell) / 4f, v1 = 1f - (top - bottom) / SideTile;
            m.Quad(nx, 0, nd, xa, top, da, u0, 1, xb, top, db, u1, 1, xb, bottom, db, u1, v1, xa, bottom, da, u0, v1);
        }

        private void BuildBridges(DioramaChunk c)
        {
            float x0 = c.K * ChunkWidth, x1 = x0 + ChunkWidth;
            if (NoStream.Contains(_biome) || _snowy) return;
            var n = (int)Math.Floor(x0 / StreamEvery);
            for (var i = n - 1; i <= n + 1; i++)
            {
                if (WorldGrid.Rand(i, 0, 301) > 0.7) continue;
                // Il centro del ruscello dove lo attraversa il sentiero.
                var s = StreamCenter(i);
                var d = PathD(s);
                s += (float)Math.Sin(d * 0.35 + i) * 0.7f;
                if (s < x0 || s >= x1) continue;
                d = PathD(s);
                for (var p = 0; p < 12; p++)
                {
                    var t = p / 11f;
                    c.Wood.Add(new DioramaBox { X = s - 1.65f + p * 0.3f, Y = 0.1f + (float)Math.Sin(t * Math.PI) * 0.14f, D = d, W = 0.27f, H = 0.09f, Depth = 1.75f });
                }
                foreach (var side in new[] { -0.88f, 0.88f })
                {
                    for (var p = 0; p < 4; p++)
                        c.Wood.Add(new DioramaBox { X = s - 1.6f + p * 1.067f, Y = 0.42f, D = d + side, W = 0.12f, H = 0.85f, Depth = 0.12f });
                    c.Wood.Add(new DioramaBox { X = s, Y = 0.78f, D = d + side, W = 3.4f, H = 0.09f, Depth = 0.09f });
                }
            }
        }

        private bool Clear(float x, float d, float r) =>
            !IsWater(x, d) && !IsWater(x - r, d) && !IsWater(x + r, d) && !IsWater(x, d + 0.5f);

        private void BuildProps(DioramaChunk c)
        {
            const float gx = 1.6f, gd = 1.35f;
            float x0 = c.K * ChunkWidth, x1 = x0 + ChunkWidth;
            for (var j = 0; j < (int)((Front - Back) / gd); j++)
            for (var i = (int)Math.Floor(x0 / gx) - 1; i * gx < x1 + gx; i++)
            {
                var x = (i + 0.15f + 0.7f * (float)WorldGrid.Rand(i, j, 351)) * gx;
                var d = Back + (j + 0.15f + 0.7f * (float)WorldGrid.Rand(i, j, 352)) * gd;
                if (x < x0 || x >= x1) continue;
                var name = Choose(x, d, WorldGrid.Rand(i, j, 353), WorldGrid.Hash(i, j, 354), out var scale);
                if (name == null) continue;
                var tall = scale >= 1.2f && d < 4f;
                if (!Clear(x, d, tall ? 0.8f : 0.5f) || Height(x, d + 0.6f) < Height(x, d) - 0.1f || Height(x, d - 0.3f) > Height(x, d) + 0.1f) continue;
                c.Props.Add(new DioramaProp
                {
                    Name = name, X = x, D = d, Y = Height(x, d), Scale = scale, Flip = WorldGrid.Rand(i, j, 355) > 0.5,
                    Shade = d < -3 ? 0.82f + 0.18f * (float)WorldGrid.Rand(i, j, 356) : 1f
                });
            }
            BuildLandmarks(c, x0, x1);
            c.Props.Sort((a, b) => a.D != b.D ? a.D.CompareTo(b.D) : a.X.CompareTo(b.X));
        }

        /// <summary>Staccionate a tratti e ogni tanto un cartello, una lanterna o un cippo lungo il sentiero.</summary>
        private void BuildLandmarks(DioramaChunk c, float x0, float x1)
        {
            const int every = 24;
            void Put(string name, float x, float off, float scale)
            {
                var d = PathD(x) + off;
                if (x < x0 || x >= x1 || !Clear(x, d, 1f)) return;
                c.Props.RemoveAll(p => Math.Abs(p.X - x) < 1.3f && Math.Abs(p.D - d) < 0.8f);
                c.Props.Add(new DioramaProp { Name = name, X = x, D = d, Y = Height(x, d), Scale = scale, Shade = 1f });
            }
            for (var n = (int)Math.Floor(x0 / every) - 1; n * every < x1; n++)
            {
                var r = WorldGrid.Rand(n, 0, 361);
                var at = n * every + 4 + 14 * (float)WorldGrid.Rand(n, 1, 362);
                if (r < 0.3 && !_dry && !_snowy && _biome != "corrotta" && _biome != "palude")
                    for (var i = 0; i < 4; i++) Put("staccionata_1", at + i * 1.75f, -1.35f, 1f);
                else if (r < 0.5) Put("cartello_1", at, -1.15f, 1.1f);
                else if (r < 0.65) Put("lanterna_1", at, -1.2f, 1.2f);
                else if (r < 0.75) Put("cippo_1", at, -1.3f, 1.1f);
            }
        }

        /// <summary>Che cosa sta in piedi in quel punto (o niente) e quanto è grande.</summary>
        private string Choose(float x, float d, double r, uint h, out float scale)
        {
            scale = 1f;
            var path = PathD(x);
            var size = 1.25f + (h >> 8 & 0xff) / 255f * 0.45f;
            // Sfondo: sui gradoni.
            if (Dry(x, d) > 0.1f)
            {
                if (_mountain && d < -9f)
                {
                    if (r > 0.3) return null;
                    scale = 1.1f + (h >> 8 & 0xff) / 255f * 0.4f;
                    return _snowy ? (h % 2 == 0 ? "montagna_neve_1" : "montagna_neve_2") : (h % 2 == 0 ? "montagna_1" : "montagna_3");
                }
                scale = size;
                if (_trees != "") return r < (_trees == "morto" ? 0.38 : 0.62) ? Tree(h) : Small(r, 0.72, h, out scale);
                if (_biome == "deserto") return r < 0.05 ? (h % 2 == 0 ? "cactus_1" : "roccia_sabbia_1") : null;
                if (r < (_dry || _snowy ? 0.05 : 0.12)) return Tree(h);
                return Small(r, _dry || _snowy ? 0.12 : 0.26, h, out scale);
            }
            // Dietro la compagnia: qualche albero in fondo, poi solo cose basse.
            if (d < path - 1.3f)
            {
                if (d < -1.5f && _trees != "" && r < 0.22) { scale = size; return Tree(h); }
                return Small(r, _dry || _snowy || _biome == "deserto" ? 0.12 : 0.32, h, out scale);
            }
            if (d < path + 1.9f) return null;
            // Davanti: basso vicino, cespugli grandi (sfocati) sul bordo.
            if (d < 4.6f)
            {
                if (r > 0.1) return null;
                if (!_dry && !_snowy && h % 3 == 0) return h % 2 == 0 ? "tronco_1" : "ceppo_1";
                return Rock(h);
            }
            if (d < 6f || d > 7.8f || r > (_dry || _snowy ? 0.12 : 0.34)) return null;
            scale = 1.35f;
            return Low(h);
        }

        private string Small(double r, double limit, uint h, out float scale)
        {
            scale = 1f;
            if (r >= limit) return null;
            return h % 5 == 0 ? Rock(h / 5) : Low(h);
        }

        /// <summary>I massi col muschio stonano su neve e sabbia: lì solo pietra nuda.</summary>
        private string Rock(uint h) => _snowy ? (h % 2 == 0 ? "sassi_1" : "masso_1") : _dry || _biome == "corrotta" ? (h % 2 == 0 ? "sassi_2" : "masso_1") : Rocks[h % Rocks.Length];

        private string Low(uint h)
        {
            if (_snowy) return Rock(h);
            if (_biome == "deserto") return h % 3 == 0 ? "cactus_2" : "sassi_2";
            if (_biome == "palude") return Reeds[h % Reeds.Length];
            if (_dry || _biome == "corrotta") return DryBushes[h % DryBushes.Length];
            return Bushes[h % Bushes.Length];
        }

        private string Tree(uint h)
        {
            if (_snowy) return h % 2 == 0 ? "abete_neve_1" : "abete_neve_2";
            switch (_biome)
            {
                case "palude": return h % 3 == 0 ? "salice_1" : h % 3 == 1 ? "mangrovia_1" : "morto_1";
                case "corrotta": return h % 2 == 0 ? "morto_3" : "morto_1";
                case "savana": return h % 2 == 0 ? "latifoglia_4" : "morto_1";
                case "brulla": return "morto_2";
                case "tundra": return "conifera_3";
            }
            switch (_trees)
            {
                case "conifera": return "conifera_" + (h % 4 + 1);
                case "giungla": return h % 4 == 3 ? "palma_1" : "giungla_" + (h % 4 + 1);
                default:
                    var v = h % 8;
                    return v < 2 ? "quercia_" + (v + 1) : v < 6 ? "latifoglia_" + (v - 1) : v == 6 ? "betulla_1" : "conifera_1";
            }
        }

        private void BuildGrass(DioramaChunk c)
        {
            if (Bare.Contains(_biome) || _snowy) return;
            const float step = 0.3f;
            var threshold = _dry || _biome == "corrotta" ? 0.62 : 0.48;
            float x0 = c.K * ChunkWidth;
            for (var j = 0; j < (int)(17f / step); j++)
            for (var i = (int)Math.Ceiling(x0 / step); i * step < x0 + ChunkWidth; i++)
            {
                if (WorldGrid.Rand(i, j, 371) > 0.62) continue;
                var x = (i + 0.9f * (float)WorldGrid.Rand(i, j, 372)) * step;
                var d = -9f + (j + 0.9f * (float)WorldGrid.Rand(i, j, 373)) * step;
                if (HdTerrainPainter.Noise(x, d, 0.9, 374) < threshold || Math.Abs(d - PathD(x)) < 1.05f || IsWater(x, d)) continue;
                var h = Height(x, d);
                if (Math.Abs(Height(x, d + 0.3f) - h) > 0.01f || Math.Abs(Height(x, d - 0.2f) - h) > 0.01f) continue;
                c.Grass.Add(x); c.Grass.Add(h); c.Grass.Add(d); c.Grass.Add(0.7f + 0.6f * (float)WorldGrid.Rand(i, j, 375));
            }
        }
    }
}
