using System.Collections.Generic;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Uno che dorme nel suo letto, visto di lato, disegnato a pixel: letto e coperta sono codice, la testa è quella dello sprite steso a terra. Gli altri
    /// pezzi del corpo stanno sotto la coperta, così non si vedono armi né vestiti da giorno.
    /// </summary>
    public sealed class SleeperBed : VisualElement
    {
        /// <summary>Quanto è grande il disegno, in pixel suoi.</summary>
        private const int Wide = 112, Tall = 54;

        /// <summary>Dov'è la testa nell'ultimo frame, dall'alto a sinistra, e se guarda a destra (allora si specchia: il cuscino è a sinistra).</summary>
        private static readonly Dictionary<string, (Rect head, bool flip)> Heads = new Dictionary<string, (Rect, bool)>
        {
            ["popolano-dragonidi-f"] = (Box(46, 42, 68, 59), true), ["popolano-dragonidi-m"] = (Box(43, 38, 68, 59), true), ["popolano-elfi-f"] = (Box(13, 29, 27, 40), false), ["popolano-elfi-m"] = (Box(18, 33, 33, 47), false),
            ["popolano-gnomi-f"] = (Box(38, 35, 64, 60), true), ["popolano-gnomi-m"] = (Box(9, 21, 33, 36), false), ["popolano-halfling-f"] = (Box(12, 26, 28, 39), false), ["popolano-halfling-m"] = (Box(18, 29, 38, 44), false),
            ["popolano-nani-f"] = (Box(17, 30, 36, 43), false), ["popolano-nani-m"] = (Box(15, 34, 35, 48), false), ["popolano-orchi-f"] = (Box(41, 41, 55, 58), true), ["popolano-orchi-m"] = (Box(39, 39, 54, 59), true),
            ["popolano-tiefling-f"] = (Box(41, 45, 62, 59), true), ["popolano-tiefling-m"] = (Box(43, 41, 66, 59), true), ["popolano-umani-f"] = (Box(18, 36, 32, 47), false), ["popolano-umani-m"] = (Box(17, 33, 30, 43), false)
        };

        /// <summary>I colori delle coperte: scuro, chiaro.</summary>
        private static readonly (Color32 dark, Color32 light)[] Blankets =
        {
            (new Color32(140, 47, 58, 255), new Color32(168, 67, 75, 255)), (new Color32(78, 122, 74, 255), new Color32(105, 154, 92, 255)), (new Color32(168, 116, 44, 255), new Color32(201, 147, 63, 255)),
            (new Color32(62, 88, 140, 255), new Color32(88, 118, 176, 255)), (new Color32(104, 68, 130, 255), new Color32(134, 94, 162, 255))
        };

        private static readonly Color32 Wood = new Color32(93, 59, 42, 255), WoodLight = new Color32(138, 98, 64, 255), Sheet = new Color32(207, 196, 220, 255), Pillow = new Color32(239, 230, 255, 255), Fold = new Color32(169, 156, 192, 255);

        private string _who;
        private int _blanket, _breath, _toss;

        private static Rect Box(int x0, int y0, int x1, int y1) => new Rect(x0, y0, x1 - x0, y1 - y0);

        public SleeperBed() => generateVisualContent += Draw;

        /// <param name="seed">Per la coperta: a ognuno sempre la sua.</param>
        public void Set(string sprite, int seed)
        {
            (_who, _blanket) = (sprite, Mathf.Abs(seed) % Blankets.Length);
            MarkDirtyRepaint();
        }

        /// <summary>Respira piano; con la paura in fretta, e si agita.</summary>
        public void Breathe(float time, int fear)
        {
            var breath = Mathf.Sin(time * (1.5f + fear * 0.9f)) > 0 ? 1 : 0;
            var toss = fear < 2 ? 0 : Mathf.RoundToInt(Mathf.Sin(time * (4 + fear * 3)) * (fear - 1) * 0.6f);
            if (breath == _breath && toss == _toss) return;
            (_breath, _toss) = (breath, toss);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            var u = Mathf.Min(r.width / Wide, r.height / Tall);
            if (!(u > 0)) return;
            float x0 = (r.width - Wide * u) / 2, y0 = r.height - Tall * u;
            void Fill(float x, float y, float w, float h, Color c) => SpriteElement.Quad(mgc, new Rect(x0 + x * u, y0 + y * u, w * u, h * u), c, null, default);

            const int bed = 38;
            Fill(3, bed + 14, 108, 2, new Color(0.05f, 0.02f, 0.09f, 0.5f));
            Fill(3, bed - 20, 6, 36, Wood);
            Fill(4, bed - 20, 2, 36, WoodLight);
            Fill(104, bed - 8, 6, 24, Wood);
            Fill(6, bed, 100, 11, Wood);
            Fill(6, bed, 100, 2, WoodLight);
            Fill(9, bed - 5, 95, 5, Sheet);
            Fill(10, bed - 11, 30, 7, Pillow);
            Fill(11, bed - 5, 28, 1, Fold);

            var strip = _who == null ? null : SpriteLibrary.Get(_who, "death");
            var width = 20f;
            if (strip != null && Heads.TryGetValue(_who, out var h))
            {
                width = h.head.width;
                float left = (strip.Frames - 1) * strip.Width + h.head.x, all = strip.Texture.width;
                var uv = new Rect(left / all, 1 - h.head.yMax / strip.Height, width / all, h.head.height / strip.Height);
                if (h.flip) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
                SpriteElement.Quad(mgc, new Rect(x0 + (14 + _toss) * u, y0 + (bed - 7 - h.head.height) * u, width * u, h.head.height * u), Color.white, strip.Texture, uv);
            }

            // La coperta: una colonna alla volta, alta sulla spalla e sui piedi.
            var (dark, light) = Blankets[_blanket];
            var from = 14 + width - 5;
            for (var x = from; x < 103; x++)
            {
                var k = (x - from) / (103 - from);
                var top = 8 + 9 * Mathf.Sin(Mathf.Min(1, k * 4.5f) * Mathf.PI / 2) * (1 - 0.55f * k) + (k > 0.8f && k < 0.95f ? 3 : 0) + (k > 0.05f && k < 0.45f ? _breath : 0);
                var up = Mathf.Round(top);
                Fill(x, bed - up, 1.02f, up + 7, dark);
                Fill(x, bed - up, 1.02f, x < from + 4 ? up + 7 : 1, light);
            }
            for (var i = 0; i < 4; i++) Fill(from + 14 + i * 14, bed - 5 + i % 2 * 5, 6, 2, light);
        }
    }

    /// <summary>La stanza di chi dorme, di notte: muro, finestra con la luna, pavimento. Con la paura si fa scura e rossa.</summary>
    public sealed class DreamRoom : VisualElement
    {
        private int _fear;

        public DreamRoom() => generateVisualContent += Draw;

        public void Set(int fear)
        {
            if (_fear == fear) return;
            _fear = fear;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (!(r.width > 0) || !(r.height > 0)) return;
            const float u = 5;
            int w = Mathf.CeilToInt(r.width / u), h = Mathf.CeilToInt(r.height / u), floor = Mathf.RoundToInt(h * 0.56f);
            var night = new Color(0.16f, 0.02f, 0.07f);
            Color Tone(byte a, byte b, byte c) => Color.Lerp(new Color32(a, b, c, 255), night, _fear * 0.15f);
            void Fill(float x, float y, float wide, float tall, Color c) => SpriteElement.Quad(mgc, new Rect(x * u, y * u, wide * u, tall * u), c, null, default);

            Fill(0, 0, w, h, Tone(35, 33, 63));
            for (int y = 0, row = 0; y < floor; y += 10, row++)
            for (var x = -(row % 2) * 11; x < w; x += 22)
                if ((x * 7 + row * 13) % 5 != 0) Fill(Mathf.Max(0, x), y, x < 0 ? 21 + x : 21, 9, Tone(43, 41, 80));
            Fill(0, floor, w, h - floor, Tone(59, 36, 56));
            for (var y = floor; y < h; y += 7) Fill(0, y, w, 1, Tone(42, 24, 41));
            Fill(0, floor - 3, w, 3, Tone(31, 21, 48));
            Fill(0, 0, w, 3, Tone(31, 21, 48));

            const int fx = 30, fy = 14;
            Fill(fx - 4, fy - 4, 48, 54, Tone(27, 18, 38));
            Fill(fx, fy, 40, 46, Tone(66, 99, 168));
            Fill(fx, fy + 28, 40, 18, Tone(91, 131, 196));
            foreach (var (x, y) in new[] { (5, 8), (30, 5), (34, 24), (10, 33), (22, 38) }) Fill(fx + x, fy + y, 1, 1, Tone(255, 255, 255));
            // La luna, a righe: più larga in mezzo.
            for (var y = -7; y <= 7; y++)
            {
                var half = Mathf.Round(Mathf.Sqrt(56 - y * y));
                Fill(fx + 21 - half, fy + 15 + y, half * 2, 1, Tone(253, 243, 207));
            }
            Fill(fx + 19, fy, 2, 46, Tone(27, 18, 38));
            Fill(fx, fy + 23, 40, 2, Tone(27, 18, 38));
            Fill(fx - 6, fy + 50, 52, 3, Tone(74, 48, 68));
            SpriteElement.Shape(mgc, new Color(0.66f, 0.78f, 1, 0.1f - _fear * 0.02f), new Vector2(fx, fy) * u, new Vector2(fx + 40, fy) * u, new Vector2(w * 0.55f, h) * u, new Vector2(w * 0.26f, h) * u);
            // La paura entra dai bordi.
            for (var i = 0; i < _fear * 3; i++)
            {
                var c = new Color(0.04f, 0, 0.05f, 0.16f);
                Fill(0, 0, 4 + i * 4, h, c);
                Fill(w - 4 - i * 4, 0, 4 + i * 4, h, c);
                Fill(0, 0, w, 2 + i * 2, c);
            }
        }
    }

    /// <summary>I fili del sogno: da chi dorme a ogni nome che gli galleggia intorno.</summary>
    public sealed class DreamThreads : VisualElement
    {
        private List<Vector2> _to = new List<Vector2>();

        public DreamThreads() => generateVisualContent += Draw;

        /// <param name="to">Dove arrivano, da 0 a 1 nella scena.</param>
        public void Set(List<Vector2> to)
        {
            _to = to;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (!(r.width > 0) || !(r.height > 0)) return;
            // Dalla testa sul cuscino (il letto sta in mezzo, in basso).
            var from = new Vector2(r.width / 2 - 140, r.height - 100);
            foreach (var t in _to)
            {
                var to = new Vector2(t.x * r.width, t.y * r.height);
                var mid = new Vector2((from.x + to.x) / 2, Mathf.Min(from.y, to.y) - 40);
                var last = from;
                for (var i = 1; i <= 14; i++)
                {
                    var k = i / 14f;
                    var p = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, to, k), k);
                    var side = p - last;
                    side = new Vector2(-side.y, side.x) / Mathf.Max(0.01f, side.magnitude);
                    SpriteElement.Shape(mgc, new Color(0.94f, 0.9f, 1, 0.4f), last - side, p - side, p + side, last + side);
                    last = p;
                }
            }
        }
    }
}
