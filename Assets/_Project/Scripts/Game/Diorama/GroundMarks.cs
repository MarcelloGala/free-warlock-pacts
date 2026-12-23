using System;
using UnityEngine;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Il foglio trasparente sopra il pavimento: ci si disegnano area di movimento, strada e bersagli. Coordinate di gioco (x, d).</summary>
    public sealed class GroundMarks
    {
        private const int Scale = 24;
        public readonly Texture2D Texture;
        private readonly Color32[] _px;
        private readonly int _w, _h;
        private readonly float _x0, _d0;
        private bool _dirty = true, _clean;

        public GroundMarks(float x0, float x1, float d0, float d1)
        {
            _x0 = x0;
            _d0 = d0;
            _w = Mathf.RoundToInt((x1 - x0) * Scale);
            _h = Mathf.RoundToInt((d1 - d0) * Scale);
            _px = new Color32[_w * _h];
            Texture = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        }

        public void Clear()
        {
            if (_clean) return;
            Array.Clear(_px, 0, _px.Length);
            _clean = _dirty = true;
        }

        /// <summary>Manda alla scheda video quello che è cambiato (una volta per frame).</summary>
        public void Upload()
        {
            if (!_dirty) return;
            _dirty = false;
            Texture.SetPixelData(_px, 0);
            Texture.Apply(false, false);
        }

        private void Dot(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= _w || y >= _h) return;
            _px[(_h - 1 - y) * _w + x] = c; // la riga 0 della texture è in basso
            _dirty = true;
            _clean = false;
        }

        public void Fill(float x0, float d0, float x1, float d1, Color32 c)
        {
            int ax = Mathf.RoundToInt((x0 - _x0) * Scale), bx = Mathf.RoundToInt((x1 - _x0) * Scale);
            int ay = Mathf.RoundToInt((d0 - _d0) * Scale), by = Mathf.RoundToInt((d1 - _d0) * Scale);
            for (var y = ay; y < by; y++)
            for (var x = ax; x < bx; x++)
                Dot(x, y, c);
        }

        /// <param name="dash">Lunghezza dei tratti in unità; 0 = linea continua.</param>
        public void Line(float x0, float d0, float x1, float d1, Color32 c, float width = 0.08f, float dash = 0)
        {
            var length = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (d1 - d0) * (d1 - d0));
            var steps = Mathf.Max(1, Mathf.CeilToInt(length * Scale));
            var r = Mathf.Max(0, Mathf.RoundToInt(width * Scale / 2f));
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (float)steps;
                if (dash > 0 && (int)(t * length / dash) % 2 == 1) continue;
                int x = Mathf.RoundToInt((x0 + (x1 - x0) * t - _x0) * Scale), y = Mathf.RoundToInt((d0 + (d1 - d0) * t - _d0) * Scale);
                for (var j = -r; j <= r; j++)
                for (var k = -r; k <= r; k++)
                    Dot(x + k, y + j, c);
            }
        }

        public void Ring(float x, float d, float radius, Color32 c, float width = 0.08f)
        {
            const int n = 48;
            for (var i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
                Line(x + Mathf.Cos(a) * radius, d + Mathf.Sin(a) * radius, x + Mathf.Cos(b) * radius, d + Mathf.Sin(b) * radius, c, width);
            }
        }

        public void Disc(float x, float d, float radius, Color32 c)
        {
            int cx = Mathf.RoundToInt((x - _x0) * Scale), cy = Mathf.RoundToInt((d - _d0) * Scale), r = Mathf.RoundToInt(radius * Scale);
            for (var j = -r; j <= r; j++)
            for (var i = -r; i <= r; i++)
                if (i * i + j * j <= r * r) Dot(cx + i, cy + j, c);
        }
    }
}
