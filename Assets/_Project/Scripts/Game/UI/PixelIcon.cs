using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Disegni in pixel art uno sopra l'altro, ingranditi di un numero intero di pixel dello schermo e allineati alla sua griglia:
    /// a qualunque risoluzione, anche a schermo intero, i pixel restano quadrati e netti.
    /// </summary>
    public sealed class PixelIcon : VisualElement
    {
        private struct Layer
        {
            public Texture2D Texture;
            public Rect Crop;
            public Color Tint;
        }

        private readonly List<Layer> _layers = new List<Layer>();
        private readonly float _width, _height;

        /// <param name="width">Quanto è grande il disegno, in pixel suoi. Gli strati più piccoli stanno al centro.</param>
        public PixelIcon(float width, float height, string classes = null, VisualElement parent = null)
        {
            (_width, _height) = (width, height);
            pickingMode = PickingMode.Ignore;
            Ui.AddClasses(this, classes);
            generateVisualContent += Draw;
            parent?.Add(this);
        }

        /// <summary>Quanti pixel dello schermo fa un'unità dell'interfaccia.</summary>
        public static float Density(VisualElement e)
        {
            var w = e?.panel?.visualTree.layout.width ?? 0f;
            return float.IsNaN(w) || w <= 0 ? 1 : Screen.width / w;
        }

        /// <summary>Quanto deve essere largo, in unità dell'interfaccia, un disegno da <paramref name="size"/> pixel per cadere giusto sui pixel dello schermo.</summary>
        /// <param name="most">Al massimo quanto si vorrebbe largo.</param>
        public static float Snap(VisualElement e, float size, float most)
        {
            var density = Density(e);
            return Mathf.Max(1, Mathf.Floor(most * density / size + 0.01f)) * size / density;
        }

        /// <summary>Un'immagine di Resources/UI/Pixel, per intero.</summary>
        public PixelIcon With(string name, Color? tint = null)
        {
            var t = Load(name);
            return t == null ? this : With(t, new Rect(0, 0, t.width, t.height), tint);
        }

        /// <param name="crop">In pixel della texture, dall'alto a sinistra.</param>
        public PixelIcon With(Texture2D texture, Rect crop, Color? tint = null)
        {
            if (texture != null) _layers.Add(new Layer { Texture = texture, Crop = crop, Tint = tint ?? Color.white });
            MarkDirtyRepaint();
            return this;
        }

        private static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

        public static Texture2D Load(string name)
        {
            if (Loaded.TryGetValue(name, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("UI/Pixel/" + name);
            if (t == null) Debug.LogWarning("[FWP] Manca l'immagine UI/Pixel/" + name);
            return Loaded[name] = t;
        }

        private void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (float.IsNaN(r.width) || r.width <= 0 || r.height <= 0) return;
            var density = Density(this);
            var times = Mathf.Max(1, Mathf.Floor(Mathf.Min(r.width / _width, r.height / _height) * density + 0.02f));
            var origin = worldBound.position;
            foreach (var l in _layers)
            {
                float w = l.Crop.width * times / density, h = l.Crop.height * times / density;
                // L'angolo cade su un pixel intero dello schermo.
                var x = Mathf.Round((origin.x + r.x + (r.width - w) / 2) * density) / density - origin.x;
                var y = Mathf.Round((origin.y + r.y + (r.height - h) / 2) * density) / density - origin.y;
                var uv = new Rect(l.Crop.x / l.Texture.width, 1 - l.Crop.yMax / l.Texture.height, l.Crop.width / l.Texture.width, l.Crop.height / l.Texture.height);
                SpriteElement.Quad(mgc, new Rect(x, y, w, h), l.Tint, l.Texture, uv);
            }
        }
    }

    /// <summary>
    /// Una cornice in pixel art dietro a quello che contiene: gli angoli ingranditi di un numero intero di pixel dello schermo, i lati allungati.
    /// L'immagine è fatta dei quattro angoli con un solo pixel in mezzo (tools/ui/pulisci_icone.py).
    /// </summary>
    public sealed class PixelFrame : VisualElement
    {
        private readonly float _scale;
        private string _image;

        /// <param name="scale">Quanto è grande un pixel del disegno, in unità dell'interfaccia; si arrotonda ai pixel dello schermo.</param>
        public PixelFrame(string image, float scale, string classes, VisualElement parent)
        {
            (_image, _scale) = (image, scale);
            Ui.AddClasses(this, classes);
            generateVisualContent += Draw;
            parent?.Add(this);
        }

        public string Image
        {
            set
            {
                _image = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext mgc)
        {
            var t = PixelIcon.Load("inventario/" + _image);
            float w = layout.width, h = layout.height;
            if (t == null || float.IsNaN(w) || w <= 0 || h <= 0) return;
            var density = PixelIcon.Density(this);
            var times = Mathf.Max(1, Mathf.Floor(_scale * density + 0.02f));
            var corner = (t.width - 1) / 2;
            var side = Mathf.Min(corner * times / density, Mathf.Min(w, h) / 2);
            var at = worldBound.position;
            float X(float x) => Mathf.Round((at.x + x) * density) / density - at.x;
            float Y(float y) => Mathf.Round((at.y + y) * density) / density - at.y;
            float[] xs = { X(0), X(side), X(w - side), X(w) }, ys = { Y(0), Y(side), Y(h - side), Y(h) };
            float[] cuts = { 0, corner / (float)t.width, (corner + 1f) / t.width, 1 };
            for (var i = 0; i < 3; i++)
            for (var j = 0; j < 3; j++)
            {
                if (xs[i + 1] <= xs[i] || ys[j + 1] <= ys[j]) continue;
                SpriteElement.Quad(mgc, Rect.MinMaxRect(xs[i], ys[j], xs[i + 1], ys[j + 1]), Color.white, t, Rect.MinMaxRect(cuts[i], 1 - cuts[j + 1], cuts[i + 1], 1 - cuts[j]));
            }
        }
    }
}
