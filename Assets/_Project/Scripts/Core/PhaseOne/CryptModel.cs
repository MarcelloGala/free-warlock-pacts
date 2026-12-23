using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una luce puntiforme della stanza: posizione (y in alto, d verso chi guarda), colore, forza e portata.</summary>
    public struct RoomLight
    {
        public float X, Y, D;
        public uint Color;
        public float Power, Range;
        /// <summary>Trema come una fiamma.</summary>
        public bool Flicker;
    }

    /// <summary>Un disegno piatto appeso nella stanza (ragnatele): centro, lato e rotazioni in gradi.</summary>
    public struct RoomPicture
    {
        public float X, Y, D, Size, Turn, Tilt, Roll;
    }

    /// <summary>La cripta in 3D, costruita dai numeri di <see cref="Arena.Crypt"/>: mesh, luci e texture a pixel. Dati puri, senza Unity.</summary>
    public sealed class CryptModel
    {
        private const int Texels = 32;

        public readonly DioramaMesh Floor = new DioramaMesh();
        public readonly DioramaMesh Stone = new DioramaMesh();
        public readonly DioramaMesh Wood = new DioramaMesh();
        /// <summary>Quello che resta sempre nero: la porta e il buio oltre.</summary>
        public readonly DioramaMesh Void = new DioramaMesh();
        /// <summary>Il fondo viola della fossa.</summary>
        public readonly DioramaMesh Glow = new DioramaMesh();
        /// <summary>Il lampadario, attorno a (0, 0, 0).</summary>
        public readonly DioramaMesh Lamp = new DioramaMesh();
        /// <summary>Il foglio trasparente appena sopra il pavimento dove si disegnano area di movimento, strada e bersagli.</summary>
        public readonly DioramaMesh Marks = new DioramaMesh();
        public readonly List<RoomLight> Lights = new List<RoomLight>();
        public readonly List<RoomPicture> Webs = new List<RoomPicture>();
        /// <summary>Le fiaccole al muro (x, y, d).</summary>
        public readonly List<(float x, float y, float d)> Torches = new List<(float, float, float)>();
        public Arena Arena { get; }

        public CryptModel(Arena a)
        {
            Arena = a;
            BuildFloor();
            BuildStone();
            BuildLights();
        }

        // ---------------------------------------------------------------- forme

        /// <summary>Un parallelepipedo con la texture a misura del mondo (una ripetizione ogni 2 unità).</summary>
        private static void Box(DioramaMesh m, float x, float y, float d, float w, float h, float depth, float turn = 0)
        {
            float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn), hw = w / 2, hh = h / 2, hd = depth / 2;
            void Face(float nx, float ny, float nd, (float x, float y, float d)[] c)
            {
                var p = new (float x, float y, float d, float u, float v)[4];
                for (var i = 0; i < 4; i++)
                {
                    float px = x + c[i].x * cos + c[i].d * sin, pd = d - c[i].x * sin + c[i].d * cos, py = y + c[i].y;
                    var u = Math.Abs(nx) > 0.5f ? d + c[i].d : x + c[i].x;
                    var v = Math.Abs(ny) > 0.5f ? d + c[i].d : py;
                    p[i] = (px, py, pd, u / 2, v / 2);
                }
                m.Quad(nx * cos + nd * sin, ny, -nx * sin + nd * cos,
                    p[0].x, p[0].y, p[0].d, p[0].u, p[0].v, p[1].x, p[1].y, p[1].d, p[1].u, p[1].v,
                    p[2].x, p[2].y, p[2].d, p[2].u, p[2].v, p[3].x, p[3].y, p[3].d, p[3].u, p[3].v);
            }
            Face(0, 1, 0, new[] { (-hw, hh, -hd), (hw, hh, -hd), (hw, hh, hd), (-hw, hh, hd) });
            Face(0, -1, 0, new[] { (-hw, -hh, hd), (hw, -hh, hd), (hw, -hh, -hd), (-hw, -hh, -hd) });
            Face(0, 0, 1, new[] { (-hw, hh, hd), (hw, hh, hd), (hw, -hh, hd), (-hw, -hh, hd) });
            Face(0, 0, -1, new[] { (hw, hh, -hd), (-hw, hh, -hd), (-hw, -hh, -hd), (hw, -hh, -hd) });
            Face(1, 0, 0, new[] { (hw, hh, hd), (hw, hh, -hd), (hw, -hh, -hd), (hw, -hh, hd) });
            Face(-1, 0, 0, new[] { (-hw, hh, -hd), (-hw, hh, hd), (-hw, -hh, hd), (-hw, -hh, -hd) });
        }

        private static void Flat(DioramaMesh m, Area a, float y, Area whole)
        {
            float U(float x) => (x - whole.X0) / (whole.X1 - whole.X0);
            float V(float d) => 1 - (d - whole.D0) / (whole.D1 - whole.D0);
            m.Quad(0, 1, 0, a.X0, y, a.D0, U(a.X0), V(a.D0), a.X1, y, a.D0, U(a.X1), V(a.D0), a.X1, y, a.D1, U(a.X1), V(a.D1), a.X0, y, a.D1, U(a.X0), V(a.D1));
        }

        /// <summary>Il pavimento a rettangoli: si taglia lungo i bordi di fossa, pedana e gradini, così ogni pezzo ha una sola altezza.</summary>
        private void BuildFloor()
        {
            var a = Arena;
            var xs = Cuts(a.Room.X0, a.Room.X1, a.Pit.X0, a.Pit.X1, a.Dais.X1, a.Steps.X0, a.Steps.X1);
            var ds = Cuts(a.Room.D0, a.Room.D1, a.Pit.D0, a.Pit.D1, a.Dais.D1, a.Steps.D0, a.Steps.D1);
            for (var i = 1; i < xs.Count; i++)
            for (var j = 1; j < ds.Count; j++)
            {
                var part = new Area(xs[i - 1], xs[i], ds[j - 1], ds[j]);
                var middle = new Spot((part.X0 + part.X1) / 2, (part.D0 + part.D1) / 2);
                if (!a.InPit(middle)) Flat(Floor, part, a.Height(middle), a.Room);
            }
            Flat(Glow, a.Pit, -3.6f, a.Pit);
            const float above = 0.035f;
            Flat(Marks, a.Room, above, a.Room); // passa sotto pedana e gradini, che hanno il loro
            Flat(Marks, new Area(a.Room.X0, a.Dais.X1, a.Room.D0, a.Dais.D1), a.DaisHeight + above, a.Room);
            Flat(Marks, a.Steps, a.StepsHeight + above, a.Room);
        }

        private static List<float> Cuts(params float[] at)
        {
            return new List<float>(new SortedSet<float>(at));
        }

        private void BuildStone()
        {
            var a = Arena;
            Area r = a.Room, p = a.Pit;
            float w = r.X1 - r.X0, depth = r.D1 - r.D0, px = (p.X0 + p.X1) / 2, pd = (p.D0 + p.D1) / 2;
            // Dentro la fossa: dietro e ai lati (il davanti non si vede mai).
            Box(Stone, px, -2.01f, p.D0 - 0.1f, p.X1 - p.X0 + 0.4f, 4, 0.2f);
            Box(Stone, p.X0 - 0.1f, -2.01f, pd, 0.2f, 4, p.D1 - p.D0);
            Box(Stone, p.X1 + 0.1f, -2.01f, pd, 0.2f, 4, p.D1 - p.D0);
            // Pedana e gradini: le facce davanti e a destra.
            var top = a.DaisHeight;
            Box(Stone, (r.X0 + a.Dais.X1) / 2, top / 2 - 0.01f, a.Dais.D1 - 0.06f, a.Dais.X1 - r.X0, top, 0.12f);
            Box(Stone, a.Dais.X1 - 0.06f, top / 2 - 0.01f, (r.D0 + a.Dais.D1) / 2, 0.12f, top, a.Dais.D1 - r.D0);
            Box(Stone, (a.Steps.X0 + a.Steps.X1) / 2, a.StepsHeight / 2 - 0.01f, (a.Steps.D0 + a.Steps.D1) / 2, a.Steps.X1 - a.Steps.X0, a.StepsHeight, a.Steps.D1 - a.Steps.D0);
            Box(Stone, 0, -2.51f, r.D1 - 0.02f, w + 1, 5, 0.02f);
            // Muri, contrafforti, colonne.
            Box(Stone, 0, 2.6f, r.D0 - 0.3f, w + 1, 5.4f, 0.6f);
            Box(Stone, r.X0 - 0.3f, 2.6f, 0, 0.6f, 5.4f, depth);
            Box(Stone, r.X1 + 0.3f, 2.6f, 0, 0.6f, 5.4f, depth);
            foreach (var x in new[] { -8.4f, -5.2f, -0.4f, 3.4f, 7.8f })
            {
                Box(Stone, x, 2.4f, r.D0 + 0.12f, 0.6f, 4.8f, 0.3f);
                Box(Stone, x, 4.3f, r.D0 + 0.18f, 0.9f, 0.3f, 0.45f);
            }
            foreach (var c in a.Columns)
            {
                Box(Stone, c.At.X, c.Height / 2, c.At.D, c.R * 1.7f, c.Height, c.R * 1.7f);
                Box(Stone, c.At.X, 0.12f, c.At.D, c.R * 2.4f, 0.24f, c.R * 2.4f);
                if (c.Height > 3) Box(Stone, c.At.X, c.Height - 0.2f, c.At.D, c.R * 2.4f, 0.3f, c.R * 2.4f);
                else Box(Stone, c.At.X + 0.75f, 0.12f, c.At.D + 0.35f, 0.4f, 0.24f, 0.3f, 0.6f);
            }
            // La porta verso l'uscita, a destra.
            Box(Void, r.X1 - 0.02f, 1.2f, 2.2f, 0.06f, 2.4f, 1.5f);
            Box(Wood, r.X1 - 0.1f, 2.5f, 2.2f, 0.25f, 0.25f, 2);
            for (var i = 0; i < 4; i++) Box(Lamp, 0, 0, 0, 1.7f, 0.1f, 0.13f, i * (float)Math.PI / 4);
            foreach (var x in new[] { -2.9f, 1.6f, 6 })
            {
                Box(Wood, x, 2.1f, r.D0 + 0.15f, 0.1f, 0.5f, 0.1f);
                Torches.Add((x, 2.55f, r.D0 + 0.25f));
            }
            Webs.Add(new RoomPicture { X = a.Web.At.X, Y = 0.03f, D = a.Web.At.D, Size = a.Web.R * 2, Tilt = 90 });
            Webs.Add(new RoomPicture { X = -6.9f, Y = 2.6f, D = -4.6f, Size = 3.6f, Roll = 17 });
            Webs.Add(new RoomPicture { X = -8.6f, Y = 3, D = -2.6f, Size = 3.4f, Turn = 69 });
            Webs.Add(new RoomPicture { X = 5.6f, Y = 3.6f, D = -4.55f, Size = 2.6f, Roll = 57 });
            Webs.Add(new RoomPicture { X = -3.9f, Y = 3.8f, D = -4.55f, Size = 2, Roll = 40 });
            Webs.Add(new RoomPicture { X = 0.4f, Y = 3.5f, D = -4.55f, Size = 1.9f, Roll = 115 });
        }

        private void BuildLights()
        {
            foreach (var (x, y, d) in Torches)
                Lights.Add(new RoomLight { X = x, Y = y + 0.1f, D = d + 0.4f, Color = 0xffa050, Power = 9, Range = 9, Flicker = true });
            var p = Arena.Pit;
            Lights.Add(new RoomLight { X = (p.X0 + p.X1) / 2, Y = -2.2f, D = (p.D0 + p.D1) / 2, Color = 0x8b46ff, Power = 16, Range = 6 });
        }

        // ---------------------------------------------------------------- texture

        private static readonly uint[] FloorTones = { 0x211d2b, 0x322c3d, 0x484050, 0x5f5562, 0x7a6d74 };
        private static readonly uint[] WallTones = { 0x1c1a28, 0x2b2838, 0x3f3a4b, 0x575061, 0x706776 };
        private static readonly uint[] WoodTones = { 0x2c1c14, 0x472d1d, 0x5f4028, 0x795538 };
        private static readonly uint[] SilkTones = { 0x4a3e64, 0x70628e, 0x9c8eb8, 0xc8bedc, 0xe8e2f4 };

        private static double Rand(int x, int y) => WorldGrid.Rand(x, y, 977);
        private static double Noise(double x, double y) => HdTerrainPainter.Noise(x, y, 1, 978);
        private static uint Tone(uint[] tones, double k) => 0xff000000 | tones[Math.Max(0, Math.Min(tones.Length - 1, (int)Math.Floor(k * tones.Length)))];

        private static PixelImage Paint(int w, int h, Func<int, int, uint> pixel)
        {
            var img = new PixelImage(w, h);
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                img.Px[y * w + x] = pixel(x, y);
            return img;
        }

        /// <summary>Lastroni consumati, con muschio e crepe.</summary>
        public PixelImage FloorTexture() => Paint((int)((Arena.Room.X1 - Arena.Room.X0) * Texels), (int)((Arena.Room.D1 - Arena.Room.D0) * Texels), (x, y) =>
        {
            int r = y / 32, o = r % 2 * 20, b = (x + o) / 40, fx = (x + o) % 40, fy = y % 32;
            var k = 0.38 + Rand(b, r) * 0.26 + Rand(x >> 1, (y >> 1) + 500) * 0.13 + (Noise(x / 30.0, y / 30.0) - 0.5) * 0.35;
            if (fx < 1 || fy < 1) k += 0.12;
            if (fx > 38 || fy > 30) k = 0.06;
            if (Rand(b + 9, r + 70) > 0.8 && Math.Abs(fx - 20 - Math.Sin(fy / 3.0) * 4) < 1) k = 0.08;
            if (Noise(x / 13.0 + 40, y / 13.0) > 0.76) return 0xff2c3a30 + ((uint)(Rand(x, y) * 18) << 8);
            return Tone(FloorTones, k);
        });

        public static PixelImage BrickTexture() => Paint(64, 64, (x, y) =>
        {
            int r = y >> 3, o = (r & 1) * 8, b = (x + o) / 16, fx = (x + o) % 16, fy = y & 7;
            var k = 0.42 + Rand(b % 4, r) * 0.3 + Rand(x >> 1, (y >> 1) + 300) * 0.12;
            if (fy == 0) k += 0.18;
            if (fy == 7 || fx == 15) k = 0.07;
            return Tone(WallTones, k);
        });

        public static PixelImage WoodTexture() => Paint(32, 32, (x, y) => Tone(WoodTones, y % 8 == 7 ? 0 : 0.45 + Rand(0, y >> 3) * 0.2 + Noise(x / 9.0, y * 1.3) * 0.35));

        /// <summary>Una ragnatela: raggi e anelli su fondo trasparente, con qualche filo rotto.</summary>
        public static PixelImage WebTexture()
        {
            const int n = 96, rays = 11;
            var img = new PixelImage(n, n);
            void Thread(double x0, double y0, double x1, double y1)
            {
                var steps = (int)Math.Ceiling(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)));
                for (var i = 0; i <= steps; i++)
                {
                    var t = steps == 0 ? 0 : i / (double)steps;
                    int x = (int)Math.Round(x0 + (x1 - x0) * t), y = (int)Math.Round(y0 + (y1 - y0) * t);
                    if (x >= 0 && y >= 0 && x < n && y < n) img.Px[y * n + x] = 0xd8d6ccf0;
                }
            }
            const double m = n / 2.0, turn = Math.PI * 2 / rays;
            for (var i = 0; i < rays; i++) Thread(m, m, m + Math.Cos(i * turn) * m * 0.97, m + Math.Sin(i * turn) * m * 0.97);
            for (var q = 1; q < 8; q++)
            for (var i = 0; i < rays; i++)
            {
                if (Rand(q, i + 40) < 0.12) continue;
                double a = i * turn, b = (i + 1) * turn, r = q / 8.0 * m, c = (a + b) / 2;
                // Ogni filo pende un po' verso il centro.
                double mx = m + Math.Cos(c) * r * 0.9, my = m + Math.Sin(c) * r * 0.9;
                Thread(m + Math.Cos(a) * r, m + Math.Sin(a) * r, mx, my);
                Thread(mx, my, m + Math.Cos(b) * r, m + Math.Sin(b) * r);
            }
            return img;
        }

        /// <summary>Il bozzolo, chiuso (<paramref name="open"/> 0) o squarciato (1).</summary>
        public static PixelImage CocoonTexture(double open) => Paint(48, 77, (px, py) =>
        {
            double x = px * 40 / 48.0, y = py * 64 / 77.0, dx = (x - 20) / 17, dy = (y - 32) / 31, r = dx * dx + dy * dy;
            if (r > 1) return 0;
            if (Math.Abs(x - 20 - Math.Sin(y / 5) * 1.6) < 6 * open * (1 - Math.Abs(dy) * 1.05)) return Rand(px, py) > 0.93 ? 0xff9682beu : 0xff120a1eu;
            return Tone(SilkTones, 0.35 + (1 - r) * 0.4 + Math.Sin(x * 0.7 + y * 0.45) * 0.12 + Math.Sin(x * 0.5 - y * 0.6) * 0.12 + Rand(px, py) * 0.12);
        });

        /// <summary>Tre disegni di fiamma affiancati (12×18 l'uno).</summary>
        public static PixelImage FlameTexture() => Paint(36, 18, (px, y) =>
        {
            int f = px / 12, x = px % 12;
            double cx = 5.5 + Math.Sin(y * 0.6 + f * 2) * (1 - y / 18.0) * 1.6, w = y < 3 ? 1 : y < 13 ? 1 + (y - 3) * 0.38 : 4.6 - (y - 13) * 0.6, d = Math.Abs(x - cx);
            return d > w ? 0 : d < w * 0.35 && y > 7 ? 0xfffff4d2 : d < w * 0.7 && y > 4 ? 0xffffb256 : 0xffe85828;
        });

        /// <summary>La Tessitrice come appare per ora: l'ombra di un ragno con gli occhi accesi. Segnaposto in attesa del disegno vero.</summary>
        public static PixelImage SpiderTexture()
        {
            const int w = 128, h = 112;
            var img = new PixelImage(w, h);
            const uint body = 0xff0b0713, rim = 0xff34205a;
            void Dot(double x, double y, double r, uint c)
            {
                for (var j = (int)Math.Floor(y - r); j <= y + r; j++)
                for (var i = (int)Math.Floor(x - r); i <= x + r; i++)
                    if (i >= 0 && j >= 0 && i < w && j < h && (i - x) * (i - x) + (j - y) * (j - y) <= r * r) img.Px[j * w + i] = c;
            }
            void Limb(double x0, double y0, double x1, double y1, double r0, double r1, uint c, double shift)
            {
                for (var i = 0; i <= 60; i++)
                {
                    var t = i / 60.0;
                    Dot(x0 + (x1 - x0) * t - shift, y0 + (y1 - y0) * t - shift, r0 + (r1 - r0) * t, c);
                }
            }
            // Prima il contorno illuminato, spostato di un pixel, poi il nero sopra.
            foreach (var (c, shift) in new[] { (rim, 1.0), (body, 0.0) })
            {
                for (var s = -1; s <= 1; s += 2)
                    for (var i = 0; i < 4; i++)
                    {
                        double kneeX = 64 + s * (26 + i * 8), kneeY = 10 + i * 13, footX = 64 + s * (40 + i * 7), footY = 74 + i * 11 - (i == 3 ? 4 : 0);
                        Limb(64 + s * 8, 52 + i * 4, kneeX, kneeY, 3.2, 2.4, c, shift);
                        Limb(kneeX, kneeY, footX, footY, 2.4, 0.8, c, shift);
                    }
                for (var y = -26; y <= 26; y++) Dot(64 - shift, 38 + y * 0.45 - shift, Math.Sqrt(Math.Max(0, 1 - y * y / 700.0)) * 24, c);
                Dot(64 - shift, 70 - shift, 15, c);
                Limb(58, 82, 60, 92, 2.6, 0.8, c, shift);
                Limb(70, 82, 68, 92, 2.6, 0.8, c, shift);
            }
            foreach (var (x, y, r) in new[] { (58, 72, 2.3), (70, 72, 2.3), (52, 68, 1.4), (76, 68, 1.4), (61, 65, 1.2), (67, 65, 1.2), (55, 63, 0.9), (73, 63, 0.9) })
            {
                Dot(x, y, r, 0xffc79bff);
                Dot(x - 0.4, y - 0.4, r * 0.45, 0xffffffff);
            }
            return img;
        }
    }
}
