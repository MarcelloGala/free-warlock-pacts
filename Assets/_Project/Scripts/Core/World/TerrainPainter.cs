using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// Disegna il terreno in pixel art dalla griglia (1 pixel per cella): mare a fasce, biomi, rilievi, fiumi, costa.
    /// Colori in 0xAARRGGBB, righe dall'alto. Lo stesso algoritmo è nell'editor (tools/mappa/editor): tenerli uguali.
    /// </summary>
    public static class TerrainPainter
    {
        public const uint Outline = 0xff1a1220, Deep = 0xff24346a, Sea = 0xff2f4a8a, Shallow = 0xff3a5aa8, Foam = 0xff6a8ad8;
        public const uint Hill = 0xff8a7a5a, Rock = 0xff8a8a94, RockDark = 0xff564a5e, Snow = 0xfff0ece0, RiverColor = 0xff3a5aa8;
        public const uint Border = 0xff7a1830;

        private static readonly string[] MountainSprite = { "..s..", ".srR.", "rrrRR", "rrRRR" };
        private static readonly string[] HillSprite = { ".hh.", "hhhH" };

        public static uint Shade(uint c, double f)
        {
            int Ch(int shift) => Math.Max(0, Math.Min(255, (int)(((c >> shift) & 0xff) * f)));
            return 0xff000000u | (uint)(Ch(16) << 16) | (uint)(Ch(8) << 8) | (uint)Ch(0);
        }

        private static uint Mix(uint a, uint b, double wa)
        {
            int Ch(int shift) => (int)(((a >> shift) & 0xff) * wa + ((b >> shift) & 0xff) * (1 - wa));
            return 0xff000000u | (uint)(Ch(16) << 16) | (uint)(Ch(8) << 8) | (uint)Ch(0);
        }

        /// <summary>Distanza (in celle, max 12) di ogni cella d'acqua dalla terra.</summary>
        public static int[] CoastDistance(WorldGrid g)
        {
            var n = g.W * g.H;
            var dist = new int[n];
            var q = new Queue<int>();
            for (var i = 0; i < n; i++)
            {
                dist[i] = g.IsLand(i) ? 0 : 99;
                if (dist[i] == 0) q.Enqueue(i);
            }
            while (q.Count > 0)
            {
                var i = q.Dequeue();
                var d = dist[i];
                if (d >= 12) continue;
                var x = i % g.W;
                var y = i / g.W;
                Visit(x + 1, y);
                Visit(x - 1, y);
                Visit(x, y + 1);
                Visit(x, y - 1);

                void Visit(int nx, int ny)
                {
                    if (!g.In(nx, ny)) return;
                    var j = ny * g.W + nx;
                    if (dist[j] <= d + 1) return;
                    dist[j] = d + 1;
                    q.Enqueue(j);
                }
            }
            return dist;
        }

        public static bool IsCoast(WorldGrid g, int x, int y) =>
            g.IsLand(x, y) && (Off(g, x + 1, y) || Off(g, x - 1, y) || Off(g, x, y + 1) || Off(g, x, y - 1));

        private static bool Off(WorldGrid g, int x, int y) => g.In(x, y) && !g.IsLand(x, y);

        public static uint[] Paint(WorldGrid g)
        {
            var w = g.W;
            var h = g.H;
            var px = new uint[w * h];
            var dist = CoastDistance(g);
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var i = y * w + x;
                uint c;
                if (!g.IsLand(i))
                {
                    var d = dist[i];
                    if (d <= 1) c = (x + y) % 2 == 0 ? Foam : Shallow;
                    else if (d <= 3) c = Shallow;
                    else if (d <= 4) c = (x + y) % 2 == 0 ? Shallow : Sea;
                    else if (d <= 7) c = Sea;
                    else c = Deep;
                    if (d > 6 && WorldGrid.Rand(x, y, 1) < 0.0012) c = Foam;
                }
                else
                {
                    var b = g.BiomeAt(i);
                    c = b.Color;
                    if (b.Trees.Length > 0 && b.Trees != "morto") c = Shade(c, 0.9); // sottobosco più scuro
                    if (g.Height[i] >= g.HighLevel) c = Shade(c, 0.88);
                    if (b.Id != "ghiacciaio" && WorldGrid.Rand(x, y, 2) < 0.12) c = Shade(c, 0.93);
                    if (g.River[i] != 0) c = RiverColor;
                }
                px[i] = c;
            }

            // Rilievi: timbri di montagne e colline su una griglia sfalsata.
            for (var y = 0; y < h; y += 5)
            for (var x = (y / 5) % 2 * 3; x < w; x += 6)
            {
                var jx = x + (int)(WorldGrid.Hash(x, y, 3) % 3) - 1;
                var jy = y + (int)(WorldGrid.Hash(x, y, 4) % 3) - 1;
                if (!g.IsLand(jx, jy) || !g.IsLand(jx + 4, jy + 3) || !g.IsLand(jx + 2, jy + 2)) continue;
                var hh = g.Height[(jy + 2) * w + jx + 2];
                if (hh >= g.MountainLevel)
                    Stamp(g, px, jx, jy, MountainSprite, ch => ch == 's' ? (hh >= g.SnowLevel ? Snow : Rock) : ch == 'r' ? Rock : RockDark);
                else if (hh >= g.HillLevel && WorldGrid.Rand(x, y, 5) < 0.7)
                    Stamp(g, px, jx, jy + 2, HillSprite, ch => ch == 'h' ? Hill : Shade(Hill, 0.75));
            }

            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                if (IsCoast(g, x, y))
                    px[y * w + x] = Outline;
            return px;
        }

        private static void Stamp(WorldGrid g, uint[] px, int x0, int y0, string[] sprite, Func<char, uint> color)
        {
            for (var j = 0; j < sprite.Length; j++)
            for (var i = 0; i < sprite[j].Length; i++)
            {
                var ch = sprite[j][i];
                if (ch == '.' || !g.IsLand(x0 + i, y0 + j)) continue;
                px[(y0 + j) * g.W + x0 + i] = color(ch);
            }
        }

        /// <summary>Il terreno tinto col colore del regno, con i confini tra regni tratteggiati.</summary>
        public static uint[] PaintKingdoms(WorldGrid g, uint[] terrain, IReadOnlyList<uint> kingdomColors)
        {
            var w = g.W;
            var px = (uint[])terrain.Clone();
            for (var y = 0; y < g.H; y++)
            for (var x = 0; x < w; x++)
            {
                var i = y * w + x;
                if (!g.IsLand(i)) continue;
                var k = g.Kingdom[i];
                var c = px[i];
                if (k > 0 && k <= kingdomColors.Count && c != Outline && c != RiverColor) px[i] = Mix(c, kingdomColors[k - 1], 0.6);
                if (px[i] == Outline || (x + y) % 3 == 0) continue;
                if ((g.IsLand(x + 1, y) && g.Kingdom[i + 1] != k) || (g.IsLand(x, y + 1) && g.Kingdom[i + w] != k)) px[i] = Border;
            }
            return px;
        }

        /// <summary>Dove crescono gli alberi: 64 latifoglia, 128 conifera, 192 giungla, 255 alberi morti (radi). 0 = niente.</summary>
        public static byte[] ForestMask(WorldGrid g)
        {
            var mask = new byte[g.W * g.H];
            for (var y = 0; y < g.H; y++)
            for (var x = 0; x < g.W; x++)
            {
                var i = y * g.W + x;
                if (!g.IsLand(i) || g.Height[i] >= g.MountainLevel || g.River[i] != 0 || IsCoast(g, x, y)) continue;
                switch (g.BiomeAt(i).Trees)
                {
                    case "latifoglia": mask[i] = 64; break;
                    case "conifera": mask[i] = 128; break;
                    case "giungla": mask[i] = 192; break;
                    case "morto":
                        if ((x * 7 + y * 3) % 5 < 2) mask[i] = 255;
                        break;
                }
            }
            return mask;
        }
    }
}
