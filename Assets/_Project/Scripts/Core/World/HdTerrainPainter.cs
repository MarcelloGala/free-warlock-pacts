using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Un'immagine RGBA in memoria: pixel 0xAARRGGBB, riga 0 in alto.</summary>
    public sealed class PixelImage
    {
        public int W, H;
        public uint[] Px;

        public PixelImage(int w, int h, uint[] px = null)
        {
            W = w;
            H = h;
            Px = px ?? new uint[w * h];
        }
    }

    /// <summary>
    /// Il terreno "in qualità sprite": <see cref="Scale"/> pixel per cella, texture per bioma, bordi organici, luce dal rilievo
    /// (da nord-ovest), acqua a fasce con schiuma e ombra della costa, fiumi sottili, montagne, colline secche, rocce, cactus
    /// e canne PixelLab stampati sopra. Gli alberi no: li disegna la mappa (crescono con lo zoom).
    /// Stesso algoritmo nell'editor (tools/mappa/editor, anteprima HD).
    /// </summary>
    public static class HdTerrainPainter
    {
        public const int Scale = 8;

        private static readonly double[] Bayer =
        {
            0 / 16.0, 8 / 16.0, 2 / 16.0, 10 / 16.0, 12 / 16.0, 4 / 16.0, 14 / 16.0, 6 / 16.0,
            3 / 16.0, 11 / 16.0, 1 / 16.0, 9 / 16.0, 15 / 16.0, 7 / 16.0, 13 / 16.0, 5 / 16.0
        };

        /// <summary>Quattro toni per bioma: scuro, medio, chiaro, accento.</summary>
        public static readonly Dictionary<string, uint[]> Palettes = new Dictionary<string, uint[]>
        {
            ["deserto"] = new uint[] { 0xb89a58, 0xd4b36c, 0xe6c886, 0xa8844a },
            ["brulla"] = new uint[] { 0x9a8a66, 0xb2a27c, 0xc4b690, 0x7e6e50 },
            ["savana"] = new uint[] { 0xa09a46, 0xb8b052, 0xccc46a, 0x8a7a3a },
            ["prateria"] = new uint[] { 0x4e7a32, 0x65913c, 0x7ca84a, 0x9ab85a },
            ["boscaglia"] = new uint[] { 0x44702c, 0x587f34, 0x6c923e, 0x86a04a },
            ["bosco"] = new uint[] { 0x2e5426, 0x3c6a2e, 0x4c7a36, 0x5e8a3e },
            ["giungla"] = new uint[] { 0x22501e, 0x2e6426, 0x3c7a2c, 0x4c8a34 },
            ["foresta_umida"] = new uint[] { 0x2a4e32, 0x36603a, 0x446e42, 0x547e4a },
            ["taiga"] = new uint[] { 0x324a3e, 0x3e5a48, 0x4c6a54, 0x5c7a62 },
            ["tundra"] = new uint[] { 0x7e8a7e, 0x929e90, 0xa6b0a2, 0x6a7468 },
            ["ghiacciaio"] = new uint[] { 0xc6d2e0, 0xdce6f0, 0xf0f4fa, 0xa8b8cc },
            ["palude"] = new uint[] { 0x3a4e3a, 0x4a5e44, 0x5a6e4e, 0x2e4a4a },
            ["corrotta"] = new uint[] { 0x3a2e48, 0x4a3a5a, 0x5a4a6a, 0x7a3a6a },
        };

        private static readonly uint[] WaterTones = { 0x3e66b4, 0x33569c, 0x2a4684, 0x22386c };
        private const uint Foam = 0x8eb2e6, Foam2 = 0x4a78c4, Glint = 0x7a9ad8, RiverColor = 0x3e6cb0, Pool = 0x2c4458, Outline = 0x1a1220;

        /// <summary>Nomi delle decorazioni stampate nel terreno (file in Resources/Map/decori).</summary>
        public static readonly string[] DecorNames =
            { "montagna_a", "montagna_b", "montagna_c", "montagna_neve_a", "montagna_neve_b", "collina_secca", "roccia", "cactus", "canne" };

        private static readonly HashSet<string> Grassy = new HashSet<string> { "prateria", "boscaglia", "savana", "bosco", "foresta_umida", "taiga", "giungla" };
        private static readonly HashSet<string> Dry = new HashSet<string> { "deserto", "brulla", "savana", "tundra" };

        // ------------------------------------------------------------------ rumore (uguale in JS)

        public static double Noise(double px, double py, double f, int salt)
        {
            var fx = px * f;
            var fy = py * f;
            var ix = (int)Math.Floor(fx);
            var iy = (int)Math.Floor(fy);
            var tx = fx - ix;
            var ty = fy - iy;
            tx = tx * tx * (3 - 2 * tx);
            ty = ty * ty * (3 - 2 * ty);
            var v00 = WorldGrid.Rand(ix, iy, salt);
            var v10 = WorldGrid.Rand(ix + 1, iy, salt);
            var v01 = WorldGrid.Rand(ix, iy + 1, salt);
            var v11 = WorldGrid.Rand(ix + 1, iy + 1, salt);
            var a = v00 + (v10 - v00) * tx;
            var b = v01 + (v11 - v01) * tx;
            return a + (b - a) * ty;
        }

        private static uint Mul(uint c, double f)
        {
            int Ch(int s) => Math.Max(0, Math.Min(255, (int)(((c >> s) & 0xff) * f)));
            return 0xff000000u | (uint)(Ch(16) << 16) | (uint)(Ch(8) << 8) | (uint)Ch(0);
        }

        private static uint Over(uint dst, uint src)
        {
            var a = (src >> 24) & 0xff;
            if (a == 0) return dst;
            if (a == 255) return src;
            int Ch(int s) => (int)((((src >> s) & 0xff) * a + ((dst >> s) & 0xff) * (255 - a)) / 255);
            return 0xff000000u | (uint)(Ch(16) << 16) | (uint)(Ch(8) << 8) | (uint)Ch(0);
        }

        /// <summary>Gaussiana (sigma 1) sulle altezze delle celle.</summary>
        private static float[] SmoothHeights(WorldGrid g)
        {
            float[] k = { 0.0044f, 0.054f, 0.242f, 0.399f, 0.242f, 0.054f, 0.0044f };
            var tmp = new float[g.W * g.H];
            var outp = new float[g.W * g.H];
            for (var y = 0; y < g.H; y++)
            for (var x = 0; x < g.W; x++)
            {
                float s = 0, ws = 0;
                for (var d = -3; d <= 3; d++)
                {
                    var xx = Math.Max(0, Math.Min(g.W - 1, x + d));
                    s += g.Height[y * g.W + xx] * k[d + 3];
                    ws += k[d + 3];
                }
                tmp[y * g.W + x] = s / ws;
            }
            for (var y = 0; y < g.H; y++)
            for (var x = 0; x < g.W; x++)
            {
                float s = 0, ws = 0;
                for (var d = -3; d <= 3; d++)
                {
                    var yy = Math.Max(0, Math.Min(g.H - 1, y + d));
                    s += tmp[yy * g.W + x] * k[d + 3];
                    ws += k[d + 3];
                }
                outp[y * g.W + x] = s / ws;
            }
            return outp;
        }

        private static float Bilinear(float[] a, int w, int h, double u, double v)
        {
            u = Math.Max(0, Math.Min(w - 1, u));
            v = Math.Max(0, Math.Min(h - 1, v));
            var x0 = (int)Math.Floor(u);
            var y0 = (int)Math.Floor(v);
            var x1 = Math.Min(w - 1, x0 + 1);
            var y1 = Math.Min(h - 1, y0 + 1);
            var tx = (float)(u - x0);
            var ty = (float)(v - y0);
            var top = a[y0 * w + x0] + (a[y0 * w + x1] - a[y0 * w + x0]) * tx;
            var bot = a[y1 * w + x0] + (a[y1 * w + x1] - a[y1 * w + x0]) * tx;
            return top + (bot - top) * ty;
        }

        // ------------------------------------------------------------------ pittura

        private static WorldGrid _smoothFor;
        private static float[] _smooth, _landCells;
        private static readonly object SmoothLock = new object();

        /// <summary>Altezze lisciate e terra/mare per cella, calcolate una volta per griglia (si rifanno se la griglia cambia oggetto).</summary>
        private static (float[] smooth, float[] land) Prepared(WorldGrid g)
        {
            lock (SmoothLock)
            {
                if (_smoothFor != g)
                {
                    _smooth = SmoothHeights(g);
                    _landCells = new float[g.W * g.H];
                    for (var i = 0; i < _landCells.Length; i++) _landCells[i] = g.IsLand(i) ? 1f : 0f;
                    _smoothFor = g;
                }
                return (_smooth, _landCells);
            }
        }

        /// <summary>
        /// Dipinge il rettangolo di celle (cx0, cy0, cw, ch) della mappa. Per tutta la mappa: 0, 0, g.W, g.H.
        /// <paramref name="decor"/>: le immagini di <see cref="DecorNames"/> (quelle mancanti si saltano).
        /// <paramref name="scale"/>: pixel per cella. A 8 è la mappa "HD"; più grande è la mappa dettagliata da vicino:
        /// stessa geografia (forme, colori, luce calcolati come a 8), più erba, fiori, sassi, onde e fiumi coi loro argini.
        /// </summary>
        public static PixelImage Paint(WorldGrid g, IReadOnlyDictionary<string, PixelImage> decor, int cx0 = 0, int cy0 = 0, int cw = -1, int ch = -1, int scale = Scale)
        {
            if (cw < 0) cw = g.W;
            if (ch < 0) ch = g.H;
            var S = scale;
            var k = scale / (double)Scale; // quanto è più fine della mappa HD
            var ki = Math.Max(1, (int)Math.Round(k));
            var fine = k > 1.01;
            var pw = cw * S;
            var ph = ch * S;
            var n = pw * ph;
            var col = new uint[n];
            var land = new bool[n];
            var hs = new float[n];
            var biome = new byte[n];
            var (smooth, landCells) = Prepared(g);
            var pal = new uint[g.Biomes.Count][];
            for (var b = 0; b < g.Biomes.Count; b++)
                pal[b] = Palettes.TryGetValue(g.Biomes[b].Id, out var p) ? p : Palettes["prateria"];
            var hill = g.HillLevel;

            // 1. terra, bioma (bordi deformati dal rumore) e altezza liscia per pixel.
            // Il rumore usa le coordinate della mappa HD (bx, by): da vicino la forma resta quella vista da lontano.
            for (var y = 0; y < ph; y++)
            for (var x = 0; x < pw; x++)
            {
                var i = y * pw + x;
                double bx = (x + cx0 * S + 0.5) / k - 0.5, by = (y + cy0 * S + 0.5) / k - 0.5;
                var wx = (Noise(bx, by, 1 / 22.0, 11) - 0.5) * 1.5 + (Noise(bx, by, 1 / 7.0, 12) - 0.5) * 0.5;
                var wy = (Noise(bx, by, 1 / 22.0, 13) - 0.5) * 1.5 + (Noise(bx, by, 1 / 7.0, 14) - 0.5) * 0.5;
                if (fine)
                {
                    wx += (Noise(bx, by, 1 / 2.5, 15) - 0.5) * 0.25;
                    wy += (Noise(bx, by, 1 / 2.5, 16) - 0.5) * 0.25;
                }
                var u = (bx + 0.5) / Scale - 0.5 + wx;
                var v = (by + 0.5) / Scale - 0.5 + wy;
                var ui = Math.Max(0, Math.Min(g.W - 1, (int)Math.Floor(u + 0.5)));
                var vi = Math.Max(0, Math.Min(g.H - 1, (int)Math.Floor(v + 0.5)));
                biome[i] = g.Biome[vi * g.W + ui];
                land[i] = Bilinear(landCells, g.W, g.H, u, v) >= 0.5f;
                var h0 = Bilinear(smooth, g.W, g.H, (bx + 0.5) / Scale - 0.5, (by + 0.5) / Scale - 0.5);
                var hilly = Math.Max(0, Math.Min(1, (h0 - hill + 4) / 8.0));
                hs[i] = (float)(h0 + (Noise(bx, by, 1 / 5.0, 21) - 0.5) * 3 + (Noise(bx, by, 1 / 11.0, 22) - 0.5) * 22 * hilly);
            }

            // 2. texture e luce
            var lo = Math.Max(1, (int)Math.Round(2 * k));
            for (var y = 0; y < ph; y++)
            for (var x = 0; x < pw; x++)
            {
                var i = y * pw + x;
                if (!land[i]) continue;
                int ax = x + cx0 * S, ay = y + cy0 * S;
                double bx = ax / k, by = ay / k;
                var bay = Bayer[(ay & 3) * 4 + (ax & 3)];
                var b = biome[i];
                var id = b < g.Biomes.Count ? g.Biomes[b].Id : "prateria";
                var pl = pal[Math.Min(b, pal.Length - 1)];
                var tex = Noise(bx, by, 1 / 6.0, 31) * 0.6 + Noise(bx, by, 1 / 2.5, 32) * 0.4;
                if (fine) tex = tex * 0.45 + Noise(ax, ay, 1 / 4.0, 33) * 0.3 + Noise(ax, ay, 1 / 1.6, 34) * 0.25;
                var tone = (int)Math.Max(0, Math.Min(2, Math.Floor((tex + (bay - 0.5) * 0.35) * 3.2 - 0.6)));
                var c = pl[tone];
                var spark = WorldGrid.Rand((int)bx, (int)by, 41);
                if (!fine && spark < 0.035 && Grassy.Contains(id)) c = pl[3];
                if (id == "deserto" && Math.Sin(bx * 0.35 + by * 0.9 + Noise(bx, by, 1 / 10.0, 42) * 6) > 0.85) c = pl[0];
                if (id == "palude" && Noise(bx, by, 1 / 4.0, 43) > 0.72) c = Pool;
                if (!fine && id == "corrotta" && spark < 0.02) c = pl[3];
                if (fine) c = FineDetail(id, pl, c, ax, ay, ki);
                // luce da nord-ovest, a gradini con dithering
                var gx = (Hs(hs, pw, ph, x + lo, y) - Hs(hs, pw, ph, x - lo, y)) / 4.0;
                var gy = (Hs(hs, pw, ph, x, y + lo) - Hs(hs, pw, ph, x, y - lo)) / 4.0;
                var shade = -(gx + gy) * 0.55;
                var lv = Math.Max(-2, Math.Min(2, Math.Floor(shade * 2.2 + bay)));
                var f = (1 + lv * 0.11) * (1 + Math.Max(0, Math.Min(0.25, (hs[i] - hill) / 40.0)));
                col[i] = Mul(0xff000000u | c, f);
            }

            // 3. fiumi: linee tra i centri delle celle di fiume vicine (da vicino più larghe, con riflessi)
            var river = new bool[n];
            var half = fine ? Math.Max(1, (int)Math.Round(k)) : 0;
            for (var cy = Math.Max(0, cy0 - 2); cy < Math.Min(g.H, cy0 + ch + 2); cy++)
            for (var cx = Math.Max(0, cx0 - 2); cx < Math.Min(g.W, cx0 + cw + 2); cx++)
            {
                if (g.River[cy * g.W + cx] == 0) continue;
                foreach (var (dx, dy) in RiverSteps)
                {
                    int nx = cx + dx, ny = cy + dy;
                    if (!IsRiver(g, nx, ny)) continue;
                    if (dx != 0 && dy != 0 && (IsRiver(g, cx + dx, cy) || IsRiver(g, cx, cy + dy))) continue;
                    RiverPoint(cx, cy, out var x0, out var y0);
                    RiverPoint(nx, ny, out var x1, out var y1);
                    x0 *= k; y0 *= k; x1 *= k; y1 *= k;
                    var steps = (int)Math.Ceiling(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) * 2) + 1;
                    for (var t0 = 0; t0 <= steps; t0++)
                    {
                        var t = (double)t0 / steps;
                        var px = (int)Math.Floor(x0 + (x1 - x0) * t) - cx0 * S;
                        var py = (int)Math.Floor(y0 + (y1 - y0) * t) - cy0 * S;
                        for (var oy = -1 - half; oy <= half; oy++)
                        for (var ox = -1 - half; ox <= half; ox++)
                        {
                            int qx = px + ox, qy = py + oy;
                            if (qx >= 0 && qy >= 0 && qx < pw && qy < ph && land[qy * pw + qx]) river[qy * pw + qx] = true;
                        }
                    }
                }
            }
            for (var y = 0; y < ph; y++)
            for (var x = 0; x < pw; x++)
            {
                var i = y * pw + x;
                if (!land[i] || river[i]) continue;
                if ((x > 0 && river[i - 1]) || (x < pw - 1 && river[i + 1]) || (y > 0 && river[i - pw]) || (y < ph - 1 && river[i + pw]))
                    col[i] = Mul(col[i], 0.78);
            }
            for (var y = 0; y < ph; y++)
            for (var x = 0; x < pw; x++)
            {
                var i = y * pw + x;
                if (!river[i]) continue;
                var c = RiverColor;
                if (fine)
                {
                    int ax = x + cx0 * S, ay = y + cy0 * S;
                    var bank = (x > 0 && !river[i - 1]) || (y > 0 && !river[i - pw]);
                    if (bank) c = 0x2e5490;
                    else if (Noise(ax, ay, 1 / 3.0, 91) > 0.74) c = 0x6a94d0;
                }
                col[i] = 0xff000000u | c;
            }

            // 4. acqua: fasce di profondità, ombra della costa, schiuma, riflessi (distanze in pixel della mappa HD)
            var dist = WaterDistance(land, pw, ph);
            var sh = Math.Max(1, (int)Math.Round(3 * k));
            for (var y = 0; y < ph; y++)
            for (var x = 0; x < pw; x++)
            {
                var i = y * pw + x;
                if (land[i]) continue;
                int ax = x + cx0 * S, ay = y + cy0 * S;
                double bx = ax / k, by = ay / k;
                var bay = Bayer[(ay & 3) * 4 + (ax & 3)];
                var d = dist[i] / k;
                var deep = Math.Min(1.0, d / 26.0);
                var wt = (int)Math.Max(0, Math.Min(3, Math.Floor(deep * 4 + (bay - 0.5) * 0.9)));
                var c = 0xff000000u | WaterTones[wt];
                if (x >= sh && y >= sh && land[(y - sh) * pw + x - sh]) c = Mul(c, 0.78);
                if (d <= 2.2 && Noise(bx, by, 1 / 3.0, 61) > 0.38) c = 0xff000000u | Foam;
                else if (d > 4 && d < 6 && Noise(bx, by, 1 / 5.0, 62) > 0.8) c = 0xff000000u | Foam2;
                else if (fine && d > 6 && FineWave(ax, ay, ki)) c = Mul(c, 1.22);
                else if (!fine && d > 9 && WorldGrid.Rand(ax, ay, 41) < 0.0025) c = 0xff000000u | Glint;
                col[i] = c;
            }

            // 5. contorno della costa
            for (var y = 0; y < ph; y++)
            for (var x = 0; x < pw; x++)
            {
                var i = y * pw + x;
                if (!land[i]) continue;
                if ((x > 0 && !land[i - 1]) || (x < pw - 1 && !land[i + 1]) || (y > 0 && !land[i - pw]) || (y < ph - 1 && !land[i + pw]))
                    col[i] = 0xff000000u | Outline;
            }

            // 6. decorazioni (dall'alto in basso, così quelle davanti coprono quelle dietro); da vicino ingrandite
            var img = new PixelImage(pw, ph, col);
            if (decor != null)
                foreach (var (by, bx, _, name) in DecorPlacements(g, cx0 - 6, cy0 - 6, cw + 12, ch + 12))
                    if (decor.TryGetValue(name, out var sp) && sp != null)
                        Blit(img, sp, (int)Math.Round(bx * k) - cx0 * S - sp.W * ki / 2,
                            (int)Math.Round(by * k) - cy0 * S - (sp.H - 4 - (sp.W >= 48 ? 4 : 0)) * ki, ki);
            return img;
        }

        // Fiori: rosso, giallo, bianco, lilla.
        private static readonly uint[] Flowers = { 0xc8484a, 0xe0c050, 0xe8e4d8, 0xa888d0 };

        /// <summary>Dettagli che si vedono solo da vicino: ciuffi d'erba, fiori, sassi, crepe, canne.</summary>
        private static uint FineDetail(string id, uint[] pl, uint c, int ax, int ay, int ki)
        {
            // Una griglia di "zolle" grandi quanto un pixel HD: in ognuna al massimo un dettaglio.
            var cell = Math.Max(5, ki * 2);
            int gx = ax / cell, gy = ay / cell, lx = ax - gx * cell, ly = ay - gy * cell;
            var r = WorldGrid.Rand(gx, gy, 83);
            var mid = cell / 2 + (int)(WorldGrid.Hash(gx, gy, 85) % 3) - 1; // non tutti allineati
            if (Grassy.Contains(id))
            {
                // ciuffo: tre fili verticali chiari col piede scuro
                if (r < 0.22 && ly <= mid + 1 && ly >= mid - 2 && (lx == mid || (ly >= mid && (lx == mid - 1 || lx == mid + 1))))
                    return ly == mid + 1 ? Mul(0xff000000u | pl[0], 0.85) & 0xffffff : ly == mid - 2 ? Mul(0xff000000u | pl[3], 1.12) & 0xffffff : pl[3];
                if (r > 0.985 && id != "taiga" && lx >= mid - 1 && lx <= mid && ly >= mid - 1 && ly <= mid) return Flowers[(int)(WorldGrid.Hash(gx, gy, 84) % 4)];
            }
            else if (Dry.Contains(id) || id == "ghiacciaio")
            {
                // sasso: due pixel chiari sopra uno scuro
                if (r < 0.06 && ly >= mid - 1 && ly <= mid + 1 && lx >= mid - 1 && lx <= mid + 1) return ly < mid + 1 ? Mul(0xff000000u | pl[2], 1.1) & 0xffffff : Mul(0xff000000u | pl[0], 0.8) & 0xffffff;
                if (id == "brulla" && r > 0.97 && lx == ly) return pl[0];
            }
            else if (id == "palude" && r < 0.08 && lx == mid && ly < cell - 1) return 0x5a6a34;
            else if (id == "corrotta" && r < 0.05 && ly == mid) return 0x7a3a6a;
            return c;
        }

        /// <summary>Onde: trattini chiari orizzontali che si spostano di riga in riga.</summary>
        private static bool FineWave(int ax, int ay, int ki)
        {
            var row = ay / (4 * ki);
            if (ay % (4 * ki) != 0) return false;
            var seg = (ax + row * 7) / (6 * ki);
            return WorldGrid.Rand(seg, row, 92) < 0.18;
        }

        private static readonly (int, int)[] RiverSteps = { (1, 0), (0, 1), (1, 1), (1, -1) };
        private static bool IsRiver(WorldGrid g, int x, int y) => g.In(x, y) && g.River[y * g.W + x] != 0;

        private static void RiverPoint(int cx, int cy, out double x, out double y)
        {
            x = cx * Scale + Scale / 2.0 + (Noise(cx * Scale, cy * Scale, 1 / 9.0, 51) - 0.5) * 3;
            y = cy * Scale + Scale / 2.0 + (Noise(cx * Scale, cy * Scale, 1 / 9.0, 52) - 0.5) * 3;
        }

        private static float Hs(float[] hs, int w, int h, int x, int y) =>
            hs[Math.Max(0, Math.Min(h - 1, y)) * w + Math.Max(0, Math.Min(w - 1, x))];

        /// <summary>Distanza (pixel, chamfer 3-4) di ogni pixel d'acqua dalla terra, fino a ~30.</summary>
        public static float[] WaterDistance(bool[] land, int w, int h)
        {
            const int Big = 1000;
            var d = new int[w * h];
            for (var i = 0; i < d.Length; i++) d[i] = land[i] ? 0 : Big;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var i = y * w + x;
                if (d[i] == 0) continue;
                var v = d[i];
                if (x > 0) v = Math.Min(v, d[i - 1] + 3);
                if (y > 0)
                {
                    v = Math.Min(v, d[i - w] + 3);
                    if (x > 0) v = Math.Min(v, d[i - w - 1] + 4);
                    if (x < w - 1) v = Math.Min(v, d[i - w + 1] + 4);
                }
                d[i] = v;
            }
            for (var y = h - 1; y >= 0; y--)
            for (var x = w - 1; x >= 0; x--)
            {
                var i = y * w + x;
                if (d[i] == 0) continue;
                var v = d[i];
                if (x < w - 1) v = Math.Min(v, d[i + 1] + 3);
                if (y < h - 1)
                {
                    v = Math.Min(v, d[i + w] + 3);
                    if (x < w - 1) v = Math.Min(v, d[i + w + 1] + 4);
                    if (x > 0) v = Math.Min(v, d[i + w - 1] + 4);
                }
                d[i] = v;
            }
            var outp = new float[w * h];
            for (var i = 0; i < d.Length; i++) outp[i] = d[i] / 3f;
            return outp;
        }

        private static void Blit(PixelImage dst, PixelImage src, int ox, int oy, int k = 1)
        {
            for (var y = 0; y < src.H * k; y++)
            {
                var dy = oy + y;
                if (dy < 0 || dy >= dst.H) continue;
                for (var x = 0; x < src.W * k; x++)
                {
                    var dx = ox + x;
                    if (dx < 0 || dx >= dst.W) continue;
                    var i = dy * dst.W + dx;
                    dst.Px[i] = Over(dst.Px[i], src.Px[(y / k) * src.W + x / k]);
                }
            }
        }

        /// <summary>Dove vanno montagne, colline secche, rocce, cactus e canne: (y base, x base, nome) in pixel della mappa intera.</summary>
        public static List<(int y, int x, int yb, string name)> DecorPlacements(WorldGrid g, int cx0, int cy0, int cw, int ch)
        {
            var items = new List<(int y, int x, int yb, string name)>();
            for (var y = Math.Max(0, cy0); y < Math.Min(g.H, cy0 + ch); y++)
            for (var x = Math.Max(0, cx0); x < Math.Min(g.W, cx0 + cw); x++)
            {
                var i = y * g.W + x;
                if (!g.IsLand(i) || TerrainPainter.IsCoast(g, x, y)) continue;
                var hv = g.Height[i];
                var b = g.BiomeAt(i).Id;
                var r = WorldGrid.Rand(x, y, 71);
                var r2 = WorldGrid.Hash(x, y, 72);
                var jx = (int)(WorldGrid.Hash(x, y, 73) % 5) - 2;
                var jy = (int)(WorldGrid.Hash(x, y, 74) % 5) - 2;
                string name = null;
                if (hv >= g.MountainLevel)
                {
                    if (x % 4 == 0 && y % 3 == 0)
                    {
                        var snow = hv >= g.SnowLevel || b == "ghiacciaio" || b == "tundra";
                        name = snow ? (r2 % 2 == 0 ? "montagna_neve_a" : "montagna_neve_b") : new[] { "montagna_a", "montagna_b", "montagna_c" }[r2 % 3];
                    }
                }
                else if (hv >= g.HillLevel)
                {
                    if (x % 5 == 0 && y % 4 == 0 && r < 0.35 && Dry.Contains(b)) name = "collina_secca";
                }
                if (name == null && b == "palude" && g.River[i] == 0 && r < 0.12 && (x + y) % 2 == 0) name = "canne";
                if (name == null && (b == "brulla" || b == "tundra" || b == "deserto") && r < 0.03)
                    name = b != "deserto" || r2 % 2 == 1 ? "roccia" : "cactus";
                if (name != null) items.Add((y * Scale + Scale / 2 + jy, x * Scale + Scale / 2 + jx, 0, name));
            }
            items.Sort((a, c) => a.y != c.y ? a.y.CompareTo(c.y) : a.x.CompareTo(c.x));
            return items;
        }
    }
}
