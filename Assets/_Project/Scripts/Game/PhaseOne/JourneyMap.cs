using System;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// La mappa fra un capitolo e l'altro: un pezzo di quella vera, coperto di nebbia dove Fosco non è ancora stato.
    /// Il puntino cammina da solo; si va avanti con un clic.
    /// </summary>
    public sealed class JourneyMap : VisualElement
    {
        private const int W = 80, H = 72;
        private const float Delay = 0.5f, Travel = 3.2f;
        /// <summary>Le tappe della strada, in pixel della mappa. La prima è la rovina, la nona Gormash, poi il bosco, e tornando indietro i pascoli.</summary>
        private static readonly Vector2[] Stops =
        {
            new Vector2(36, 12), new Vector2(36, 20), new Vector2(34, 28), new Vector2(31, 36), new Vector2(31, 43), new Vector2(28, 51), new Vector2(29, 58), new Vector2(35, 61), new Vector2(42, 62), new Vector2(37, 66), new Vector2(31, 69),
            new Vector2(37, 66), new Vector2(42, 62), new Vector2(46, 65), new Vector2(51, 67)
        };

        private readonly VisualElement _marks, _fogElement, _walker;
        private readonly PixelCrop _ruin, _town;
        private readonly Color32[] _fogPixels = new Color32[W * H];
        private Texture2D _land, _icons, _fog;
        private float _from, _to, _at, _time;

        public JourneyMap(VisualElement parent)
        {
            AddToClassList("f1-map-sheet");
            pickingMode = PickingMode.Ignore;
            _marks = Ui.El("f1-fill", this);
            _marks.generateVisualContent += DrawTrail;
            _ruin = new PixelCrop("f1-map-icon", this);
            _town = new PixelCrop("f1-map-icon", this);
            _fogElement = Ui.El("f1-fill", this);
            _fogElement.generateVisualContent += c =>
            {
                if (_fog != null) SpriteElement.Quad(c, _fogElement.contentRect, Color.white, _fog, new Rect(0, 0, 1, 1));
            };
            _walker = Ui.El("f1-fill", this);
            _walker.generateVisualContent += DrawWalker;
            foreach (var e in Children()) e.pickingMode = PickingMode.Ignore;
            parent.Add(this);
        }

        /// <summary>Fa partire il viaggio fra due tappe.</summary>
        public void Begin(int from, int to)
        {
            if (_land == null)
            {
                _land = PixelCrop.LoadPng("mappa");
                _icons = PixelCrop.LoadPng("mappa-luoghi");
                style.backgroundImage = new StyleBackground(_land);
            }
            if (_fog == null)
                _fog = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            (_from, _to, _at, _time) = (from, to, from, 0);
            Icon(_ruin, 0, Stops[0] - new Vector2(8, 13), true);
            Icon(_town, 16, Stops[8] - new Vector2(8, 12), to >= 8);
            Fog();
        }

        private void Icon(PixelCrop e, int x, Vector2 at, bool on)
        {
            e.Set(_icons, new Rect(x, 0, 16, 16), false, Color.white);
            e.style.left = Length.Percent(at.x / W * 100);
            e.style.top = Length.Percent(at.y / H * 100);
            Ui.SetVisible(e, on);
        }

        public void Tick()
        {
            _time += Time.deltaTime;
            var at = Mathf.Lerp(_from, _to, (_time - Delay) / Travel);
            if (Mathf.Abs(at - _at) > 0.01f || at >= _to && _at < _to)
            {
                _at = at;
                Fog();
                _marks.MarkDirtyRepaint();
            }
            _walker.MarkDirtyRepaint();
        }

        private static Vector2 Where(float k)
        {
            var i = Mathf.Min(Stops.Length - 2, (int)k);
            return Vector2.Lerp(Stops[i], Stops[i + 1], k - i);
        }

        /// <summary>Nera ovunque tranne attorno alla strada già fatta.</summary>
        private void Fog()
        {
            for (var y = 0; y < H; y++)
            for (var x = 0; x < W; x++)
            {
                var clear = 1f;
                var here = new Vector2(x + 0.5f, y + 0.5f);
                for (var q = 0f; q <= _at + 0.01f && clear > 0.01f; q += 0.25f)
                {
                    var r = q < 0.1f ? 9 : 8;
                    var k = ((here - Where(q)).magnitude - 2) / (r - 2);
                    clear *= 1 - (k <= 0 ? 1 : k < 0.6f ? Mathf.Lerp(1, 0.8f, k / 0.6f) : k < 1 ? Mathf.Lerp(0.8f, 0, (k - 0.6f) / 0.4f) : 0);
                }
                _fogPixels[(H - 1 - y) * W + x] = new Color32(13, 10, 20, (byte)(clear * 255));
            }
            _fog.SetPixels32(_fogPixels);
            _fog.Apply(false);
            _fogElement.MarkDirtyRepaint();
        }

        private void DrawTrail(MeshGenerationContext c)
        {
            var s = _marks.contentRect.width / W;
            for (var q = 0f; q < _at; q += 0.28f)
            {
                var p = Where(q);
                SpriteElement.Quad(c, new Rect((Mathf.Round(p.x) + 0.16f) * s, (Mathf.Round(p.y) + 0.16f) * s, 0.68f * s, 0.68f * s), new Color32(42, 20, 32, 255), null, default);
            }
        }

        private void DrawWalker(MeshGenerationContext c)
        {
            var s = _walker.contentRect.width / W;
            var p = (Where(_at) + Vector2.one * 0.5f) * s;
            var top = new Vector2(p.x + Mathf.Sin(_time * 1.4f) * 6, 0);
            var half = new Vector2(1.3f, 0);
            SpriteElement.Shape(c, new Color32(199, 155, 255, 255), top - half, top + half, p + half, p - half);
            var dot = new Vector2[16];
            for (var i = 0; i < dot.Length; i++)
            {
                var a = i * Mathf.PI * 2 / dot.Length;
                dot[i] = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ((2 + Mathf.Sin(_time * 6.2f) * 0.5f) * s / 1.6f);
            }
            SpriteElement.Shape(c, new Color32(227, 204, 255, 255), dot);
        }
    }
}
