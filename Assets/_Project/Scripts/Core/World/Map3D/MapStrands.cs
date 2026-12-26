using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Un mucchio di fili di luce da disegnare in questo frame: due estremi, spessore e colore.</summary>
    public sealed class MapStrands
    {
        public const int Stride = 10;
        public float[] Data = new float[4096 * Stride];
        public int Count { get; private set; }

        public void Clear() => Count = 0;

        public void Add(float ax, float ay, float ad, float bx, float by, float bd, float width, float r, float g, float b)
        {
            var o = Count * Stride;
            if (o + Stride > Data.Length) Array.Resize(ref Data, Data.Length * 2);
            (Data[o], Data[o + 1], Data[o + 2], Data[o + 3], Data[o + 4], Data[o + 5]) = (ax, ay, ad, bx, by, bd);
            (Data[o + 6], Data[o + 7], Data[o + 8], Data[o + 9]) = (width, r, g, b);
            Count++;
        }
    }

    /// <summary>
    /// Il filo che uno legato alla patrona si lascia dietro: mostra la strada che ha fatto davvero. Oltre una certa lunghezza la coda sbiadisce.
    /// </summary>
    public sealed class MapTrail
    {
        /// <summary>Quanta strada resta segnata, e ogni quanto si appoggia il filo.</summary>
        public const float Long = 160 * MapLand.Grow, Gap = 0.55f;
        private readonly List<float> _x = new List<float>(), _y = new List<float>(), _d = new List<float>();
        public int Count => _x.Count;
        public (float x, float y, float d) this[int i] => (_x[i], _y[i], _d[i]);

        public void Clear()
        {
            _x.Clear();
            _y.Clear();
            _d.Clear();
        }

        /// <summary>È arrivato qui. Se il salto è troppo lungo non ci è arrivato camminando: il filo ricomincia.</summary>
        public void Reach(float x, float y, float d)
        {
            if (Count > 0)
            {
                var far = MapLand.Dist(x - _x[Count - 1], d - _d[Count - 1]);
                if (far > 6) Clear();
                else if (far < Gap * 0.9f) return;
            }
            _x.Add(x);
            _y.Add(y);
            _d.Add(d);
            var over = Count - (int)(Long / Gap);
            if (over < 40) return;
            _x.RemoveRange(0, over);
            _y.RemoveRange(0, over);
            _d.RemoveRange(0, over);
        }

        /// <summary>La strada già fatta di un viaggio che si trova a metà (partita appena ripresa).</summary>
        public void Follow(IReadOnlyList<MapLand.Way> ways, float run)
        {
            Clear();
            foreach (var w in ways)
            {
                for (float s = 0; s <= Math.Min(run, w.Length); s += Gap)
                {
                    var (x, y, d, _) = w.At(s);
                    Reach(x, y, d);
                }
                run -= w.Length;
                if (run <= 0) return;
            }
        }

        /// <summary>
        /// Disegna il filo fino a chi lo tira. <paramref name="web"/>: 0 = steso a terra nel plastico, 1 = sospeso, che ondeggia e brilla, nella Tela.
        /// </summary>
        public void Draw(MapStrands to, float x, float y, float d, float t, float web, float r, float g, float b)
        {
            if (Count == 0) return;
            var tail = MapLand.Dist(x - _x[Count - 1], d - _d[Count - 1]);
            float px = 0, py = 0, pd = 0;
            for (var i = 0; i <= Count; i++)
            {
                var last = i == Count;
                float ax = last ? x : _x[i], ay = last ? y : _y[i], ad = last ? d : _d[i], behind = last ? 0 : tail + (Count - 1 - i) * Gap;
                int before = Math.Max(0, Math.Min(i, Count) - 1), after = Math.Min(Count - 1, i + 1);
                float u = (after > before ? _x[after] - _x[before] : 0), v = (after > before ? _d[after] - _d[before] : 1), l = Math.Max(1e-3f, MapLand.Dist(u, v));
                var sway = ((float)Math.Sin(behind * 1.5f - t * 5) * 0.3f * (float)Math.Exp(-behind / 7) * Math.Min(1, behind / 1.2f) + (float)Math.Sin(behind * 0.7f + t) * 0.05f) * web;
                ax -= v / l * sway;
                ad += u / l * sway - 0.16f * (1 - web);
                ay += 0.07f + web * 0.55f * Math.Min(1, behind / 2 + 0.4f);
                if (i > 0)
                {
                    var pulse = ((behind + t * 7) % 16 + 16) % 16 - 8;
                    float glow = (float)Math.Exp(-pulse * pulse * 1.2f) * 0.9f, f = 0.32f + 0.68f * (float)Math.Exp(-behind / (16 * (1 + web * (MapLand.Grow - 1))));
                    // Gli ultimi passi della coda svaniscono.
                    f *= Math.Min(1, (Long - behind) / (40 * MapLand.Grow));
                    if (f > 0.01f) to.Add(px, py, pd, ax, ay, ad, 0.03f + web * 0.03f + glow * 0.03f, r * (f + glow), g * (f + glow), b * (f + glow));
                }
                (px, py, pd) = (ax, ay, ad);
            }
        }
    }
}
