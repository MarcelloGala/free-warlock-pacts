using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Disegna un frame di una striscia di sprite pixel art dentro la UI. Se manca lo sprite disegna una sagoma colorata.
    /// </summary>
    public sealed class SpriteElement : VisualElement
    {
        private string _key;
        private string _anim = "idle";
        private float _animStart;
        private bool _flip;
        private Color _tint = Color.white;
        private Color _fallback = Color.gray;
        private int _lastFrame = -1;

        public string Key => _key;

        /// <summary>Se falso non disegna niente ma si può cliccare lo stesso (lo sprite lo mostra la scena 3D).</summary>
        public bool Drawn { get; set; } = true;

        /// <summary>La striscia e il frame da mostrare adesso, per chi disegna lo sprite altrove. Null se manca.</summary>
        public SpriteLibrary.Strip Current(out int frame, out bool flip, out Color tint)
        {
            var strip = _key == null ? null : SpriteLibrary.Get(_key, _anim);
            frame = strip == null ? 0 : CurrentFrame(strip);
            flip = _flip;
            tint = _tint;
            return strip;
        }

        public SpriteElement()
        {
            pickingMode = PickingMode.Position;
            generateVisualContent += Draw;
            AddToClassList("sprite");
        }

        public void Set(string key, string anim, bool flip, Color tint, Color fallback)
        {
            if (_key != key || _anim != anim) _animStart = Time.time;
            _key = key;
            _anim = anim;
            _flip = flip;
            _tint = tint;
            _fallback = fallback;
            MarkDirtyRepaint();
        }

        /// <summary>Da chiamare ogni frame: ridisegna solo se cambia il frame dell'animazione.</summary>
        public void Animate()
        {
            var strip = SpriteLibrary.Get(_key, _anim);
            if (strip == null) return;
            var frame = CurrentFrame(strip);
            if (frame == _lastFrame) return;
            _lastFrame = frame;
            MarkDirtyRepaint();
        }

        private int CurrentFrame(SpriteLibrary.Strip strip)
        {
            var f = (int)((Time.time - _animStart) * strip.Fps);
            return strip.Loop ? f % strip.Frames : Mathf.Min(f, strip.Frames - 1);
        }

        private void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (r.width <= 0 || r.height <= 0 || !Drawn) return;
            var strip = _key == null ? null : SpriteLibrary.Get(_key, _anim);

            if (strip == null)
            {
                Quad(mgc, new Rect(r.width * 0.25f, r.height * 0.2f, r.width * 0.5f, r.height * 0.8f), _fallback, null, default);
                return;
            }

            var frame = CurrentFrame(strip);
            var u0 = (float)frame / strip.Frames;
            var u1 = (float)(frame + 1) / strip.Frames;
            if (_flip) (u0, u1) = (u1, u0);

            // Pixel art: mantieni le proporzioni del frame, con i piedi (non il bordo del frame) sul fondo, al centro.
            var scale = Mathf.Min(r.width / strip.Width, r.height / strip.Height);
            var w = strip.Width * scale;
            var h = strip.Height * scale;
            var rect = new Rect((r.width - w) / 2f, r.height - h + strip.Foot * scale, w, h);
            Quad(mgc, rect, _tint, strip.Texture, new Rect(u0, 0, u1 - u0, 1));
        }

        /// <summary>Una forma piena e convessa, con i vertici in senso orario sullo schermo.</summary>
        internal static void Shape(MeshGenerationContext mgc, Color color, params Vector2[] points)
        {
            var mesh = mgc.Allocate(points.Length, (points.Length - 2) * 3);
            foreach (var p in points) mesh.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = color });
            for (var i = 2; i < points.Length; i++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(i - 1));
                mesh.SetNextIndex((ushort)i);
            }
        }

        internal static void Quad(MeshGenerationContext mgc, Rect rect, Color color, Texture2D texture, Rect uv)
        {
            var mesh = mgc.Allocate(4, 6, texture);
            // Se la texture finisce nell'atlante dinamico, le UV vanno rimappate nella sua regione.
            var reg = texture != null ? mesh.uvRegion : new Rect(0, 0, 1, 1);
            uv = new Rect(reg.x + uv.x * reg.width, reg.y + uv.y * reg.height, uv.width * reg.width, uv.height * reg.height);
            // UI Toolkit: y verso il basso; la texture ha v=0 in basso.
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMin, rect.yMax, Vertex.nearZ), tint = color, uv = new Vector2(uv.xMin, uv.yMin) });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMin, rect.yMin, Vertex.nearZ), tint = color, uv = new Vector2(uv.xMin, uv.yMax) });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMax, rect.yMin, Vertex.nearZ), tint = color, uv = new Vector2(uv.xMax, uv.yMax) });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMax, rect.yMax, Vertex.nearZ), tint = color, uv = new Vector2(uv.xMax, uv.yMin) });
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(1);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(3);
            mesh.SetNextIndex(0);
        }
    }
}
