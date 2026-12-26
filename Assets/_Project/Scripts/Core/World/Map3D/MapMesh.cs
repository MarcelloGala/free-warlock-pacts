using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Di cosa è fatto un pezzo del plastico (vedi <see cref="MapSkins"/>).</summary>
    public enum MapSkin
    {
        Pietra,
        Roccia,
        Legno,
        Intonaco,
        Paglia,
        Tegole,
        Telo,
        /// <summary>Porte e grotte: buio pieno.</summary>
        Buio,
        /// <summary>I vetri: di notte si accendono.</summary>
        Vetro,
        Brace,
        /// <summary>Le chiome degli alberi: il colore è nei vertici.</summary>
        Fronde
    }

    /// <summary>Triangoli sciolti con normali, uv e (solo gli alberi) colore. x a destra, y in alto, d verso chi guarda.</summary>
    public sealed class MapMesh
    {
        /// <summary>Unità coperte da una trama di 64 pixel: 24 pixel per unità, come il terreno.</summary>
        public const float SkinSize = 64 / 24f;

        public readonly List<float> Pos = new List<float>(), Normal = new List<float>(), Uv = new List<float>(), Color = new List<float>();
        public int Count => Pos.Count / 3;

        public void Add(float x, float y, float d, float nx, float ny, float nd, float u, float v)
        {
            Pos.Add(x); Pos.Add(y); Pos.Add(d);
            Normal.Add(nx); Normal.Add(ny); Normal.Add(nd);
            Uv.Add(u); Uv.Add(v);
        }

        /// <summary>Un punto con la sua normale.</summary>
        internal struct Corner
        {
            public float X, Y, D, Nx, Ny, Nd;
            public Corner(float x, float y, float d, float nx, float ny, float nd) => (X, Y, D, Nx, Ny, Nd) = (x, y, d, nx, ny, nd);
        }

        // ---------------------------------------------------------------- forme semplici, centrate nell'origine

        internal static List<Corner> Box(float w, float h, float d)
        {
            float x = w / 2, y = h / 2, z = d / 2;
            var o = new List<Corner>(36);
            void Face(float nx, float ny, float nd, params float[] p)
            {
                foreach (var i in new[] { 0, 1, 2, 0, 2, 3 }) o.Add(new Corner(p[i * 3], p[i * 3 + 1], p[i * 3 + 2], nx, ny, nd));
            }
            Face(0, 1, 0, -x, y, -z, x, y, -z, x, y, z, -x, y, z);
            Face(0, -1, 0, -x, -y, -z, x, -y, -z, x, -y, z, -x, -y, z);
            Face(0, 0, 1, -x, y, z, x, y, z, x, -y, z, -x, -y, z);
            Face(0, 0, -1, -x, y, -z, x, y, -z, x, -y, -z, -x, -y, -z);
            Face(1, 0, 0, x, y, -z, x, y, z, x, -y, z, x, -y, -z);
            Face(-1, 0, 0, -x, y, -z, -x, y, z, -x, -y, z, -x, -y, -z);
            return o;
        }

        /// <summary>Un'asse o un blocco, vertice per vertice con la sua normale: per i pezzi che si muovono (pale, barche).</summary>
        public static IEnumerable<(float x, float y, float d, float nx, float ny, float nd)> Slab(float w, float h, float d)
        {
            foreach (var c in Box(w, h, d)) yield return (c.X, c.Y, c.D, c.Nx, c.Ny, c.Nd);
        }

        /// <summary>Un tronco di cono con le basi chiuse; con <paramref name="top"/> zero è un cono.</summary>
        internal static List<Corner> Round(float bottom, float top, float h, int sides)
        {
            var o = new List<Corner>();
            float slope = (bottom - top) / h, tilt = 1 / (float)Math.Sqrt(1 + slope * slope);
            for (var i = 0; i < sides; i++)
            {
                double a = i * Math.PI * 2 / sides, b = (i + 1) * Math.PI * 2 / sides;
                float sa = (float)Math.Sin(a), ca = (float)Math.Cos(a), sb = (float)Math.Sin(b), cb = (float)Math.Cos(b);
                Corner Side(float s, float c, float r, float y) => new Corner(s * r, y, c * r, s * tilt, slope * tilt, c * tilt);
                Corner a0 = Side(sa, ca, bottom, -h / 2), a1 = Side(sa, ca, top, h / 2), b0 = Side(sb, cb, bottom, -h / 2), b1 = Side(sb, cb, top, h / 2);
                o.Add(a0); o.Add(b0); o.Add(b1);
                if (top > 0)
                {
                    o.Add(a0); o.Add(b1); o.Add(a1);
                    foreach (var p in new[] { (0f, 0f), (sa * top, ca * top), (sb * top, cb * top) }) o.Add(new Corner(p.Item1, h / 2, p.Item2, 0, 1, 0));
                }
            }
            return o;
        }

        /// <summary>Una palla a facce; <paramref name="split"/> 0 = 20 facce, 1 = 80.</summary>
        internal static List<Corner> Ball(float r, int split)
        {
            var t = (1 + (float)Math.Sqrt(5)) / 2;
            float[] v = { -1, t, 0, 1, t, 0, -1, -t, 0, 1, -t, 0, 0, -1, t, 0, 1, t, 0, -1, -t, 0, 1, -t, t, 0, -1, t, 0, 1, -t, 0, -1, -t, 0, 1 };
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var o = new List<Corner>();
            (float x, float y, float z) Unit((float x, float y, float z) p)
            {
                var l = (float)Math.Sqrt(p.x * p.x + p.y * p.y + p.z * p.z);
                return (p.x / l, p.y / l, p.z / l);
            }
            (float x, float y, float z) Half((float x, float y, float z) a, (float x, float y, float z) b) => Unit((a.x + b.x, a.y + b.y, a.z + b.z));
            void Tri((float x, float y, float z) a, (float x, float y, float z) b, (float x, float y, float z) c, int left)
            {
                if (left > 0)
                {
                    var (ab, bc, ca) = (Half(a, b), Half(b, c), Half(c, a));
                    Tri(a, ab, ca, left - 1);
                    Tri(ab, b, bc, left - 1);
                    Tri(ca, bc, c, left - 1);
                    Tri(ab, bc, ca, left - 1);
                    return;
                }
                foreach (var p in new[] { a, b, c }) o.Add(new Corner(p.x * r, p.y * r, p.z * r, p.x, p.y, p.z));
            }
            (float, float, float) V(int i) => Unit((v[i * 3], v[i * 3 + 1], v[i * 3 + 2]));
            for (var i = 0; i < f.Length; i += 3) Tri(V(f[i]), V(f[i + 1]), V(f[i + 2]), split);
            return o;
        }
    }
}
