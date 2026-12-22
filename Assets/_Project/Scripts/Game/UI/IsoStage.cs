using System.Collections.Generic;
using FreeWarlockPacts.Core.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    public enum SceneKind
    {
        Locanda,
        Viaggio,
        Campo,
        Battaglia
    }

    /// <summary>Il "palco" isometrico a 45°: pavimento a rombo, oggetti di scena e attori (sprite) sopra.</summary>
    public sealed class IsoStage : VisualElement
    {
        public SceneKind Scene { get; set; }
        public RegionKind Kind { get; set; } = RegionKind.Valle;
        private float _scroll;

        // Scena di viaggio: un sentiero senza fine (vedi TravelScenery) che scorre sotto la compagnia, a pezzi di 16 celle.
        /// <summary>Il pezzo k del sentiero, se è pronto (lo chiede se manca). Null: si disegna il palco di prima.</summary>
        public System.Func<int, (Texture2D back, Texture2D front)?> Chunk { get; set; }
        /// <summary>Strato sopra gli attori: chi la manda in primo piano (BringToFront) dopo averli aggiunti.</summary>
        public readonly VisualElement Front = new VisualElement();
        /// <summary>Quanta strada ha fatto la compagnia (in celle): la scena ci tende piano.</summary>
        public float StripU { get; set; }
        private float _shownU = float.NaN;
        /// <summary>Gli ultimi pezzi disegnati, per colonna: se cambia il bioma si vedono finché non è pronto il nuovo (mai buchi).</summary>
        private readonly Dictionary<int, (Texture2D back, Texture2D front)> _shown = new Dictionary<int, (Texture2D, Texture2D)>();
        /// <summary>Battaglia: il paesaggio del posto a tutto palco e gli oggetti davanti al campo (null: scacchiera di prima).</summary>
        public Texture2D BackdropTex { get; set; }
        public Texture2D BackdropFrontTex { get; set; }
        public bool HasBackdrop => Scene == SceneKind.Battaglia && BackdropTex != null;
        public bool HasStrip => Scene == SceneKind.Viaggio && Chunk != null;
        /// <summary>La scena la disegna il diorama 3D, dentro <see cref="View3D"/>: qui sotto resta solo il fondo scuro.</summary>
        public bool In3D { get; set; }
        /// <summary>Il riquadro con l'immagine della telecamera 3D, sotto agli attori.</summary>
        public readonly VisualElement View3D = new VisualElement();
        /// <summary>La strada mostrata adesso (in celle): segue <see cref="StripU"/> senza scatti.</summary>
        public float ShownU => float.IsNaN(_shownU) ? StripU : _shownU;
        private float StripScale => contentRect.height / (TravelScenery.Rows * (float)DetailPainter.Scale);

        /// <summary>Punto fisso sullo schermo: <paramref name="du"/> celle dal centro, riga <paramref name="v"/> (la compagnia sta ferma, scorre la mappa).</summary>
        public Vector2 StripFixed(float du, float v)
        {
            var k = StripScale * DetailPainter.Scale;
            return new Vector2(contentRect.width * 0.5f + du * k, v * k);
        }

        private static readonly Dictionary<RegionKind, (Color floor, Color edge, Color prop)> Palette = new Dictionary<RegionKind, (Color, Color, Color)>
        {
            [RegionKind.Valle] = (Ui.Hex("#4f7a3a"), Ui.Hex("#3a5a2a"), Ui.Hex("#2f5a32")),
            [RegionKind.Cripta] = (Ui.Hex("#4a4458"), Ui.Hex("#34303f"), Ui.Hex("#6a6278")),
            [RegionKind.Porto] = (Ui.Hex("#8a7a5a"), Ui.Hex("#3f6f98"), Ui.Hex("#5a4a3a")),
            [RegionKind.Bosco] = (Ui.Hex("#2f5a32"), Ui.Hex("#1f3f22"), Ui.Hex("#1f4a26")),
            [RegionKind.Citta] = (Ui.Hex("#8a8070"), Ui.Hex("#6a6050"), Ui.Hex("#a08a6a")),
            [RegionKind.Monti] = (Ui.Hex("#7a7a86"), Ui.Hex("#5a5a66"), Ui.Hex("#9a9aa6")),
            [RegionKind.Palude] = (Ui.Hex("#4a5a32"), Ui.Hex("#34422a"), Ui.Hex("#6a7a4a")),
            [RegionKind.Rovine] = (Ui.Hex("#7a6a5a"), Ui.Hex("#5a4a3a"), Ui.Hex("#9a8a7a")),
        };

        public IsoStage()
        {
            AddToClassList("iso-stage");
            generateVisualContent += Draw;
            View3D.pickingMode = PickingMode.Ignore;
            View3D.style.position = Position.Absolute;
            View3D.style.left = 0; View3D.style.top = 0; View3D.style.right = 0; View3D.style.bottom = 0;
            View3D.style.display = DisplayStyle.None;
            Add(View3D);
            Front.pickingMode = PickingMode.Ignore;
            Front.style.position = Position.Absolute;
            Front.style.left = 0; Front.style.top = 0; Front.style.right = 0; Front.style.bottom = 0;
            Front.generateVisualContent += DrawFront;
            Add(Front);
            // Gli attori vanno ripiazzati quando il palco prende la sua misura vera (il primo layout può essere 0).
            RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (HasSize && e.oldRect.size != e.newRect.size) Resized?.Invoke();
            });
        }

        /// <summary>Scatta quando il palco cambia dimensione: chi ci mette attori deve ripiazzarli.</summary>
        public event System.Action Resized;

        public bool HasSize => !float.IsNaN(contentRect.width) && !float.IsNaN(contentRect.height) && contentRect.width > 1 && contentRect.height > 1;

        public void Tick(float dt)
        {
            if (Scene != SceneKind.Viaggio) return;
            if (Chunk != null || In3D)
            {
                // Salto grande (si entra nella scena): si va subito lì; se no si scorre al passo della compagnia.
                if (float.IsNaN(_shownU) || Mathf.Abs(StripU - _shownU) > 6f) _shownU = StripU;
                else _shownU = Mathf.MoveTowards(_shownU, StripU, Mathf.Max(0.3f, Mathf.Abs(StripU - _shownU) * 1.5f) * dt);
                if (In3D) return;
                MarkDirtyRepaint();
                Front.MarkDirtyRepaint();
                return;
            }
            _scroll = (_scroll + dt * 0.06f) % 1f;
            MarkDirtyRepaint();
        }

        /// <summary>Punto sullo schermo per coordinate di griglia (0..1, 0..1) del rombo.</summary>
        public Vector2 Iso(float gx, float gy)
        {
            var r = contentRect;
            var cx = r.width / 2f;
            var cy = r.height * 0.22f;
            var halfW = r.width * 0.46f;
            var halfH = r.height * 0.36f;
            return new Vector2(cx + (gx - gy) * halfW, cy + (gx + gy) * halfH);
        }

        private void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (r.width <= 0) return;
            if (In3D)
            {
                Poly(mgc, new[] { new Vector2(0, 0), new Vector2(r.width, 0), new Vector2(r.width, r.height), new Vector2(0, r.height) }, Ui.Hex("#171a22"));
                return;
            }
            var (floor, edge, prop) = Palette[Kind];
            if (HasStrip)
            {
                DrawStrip(mgc);
                return;
            }
            if (HasBackdrop)
            {
                DrawBackdrop(mgc);
                return;
            }

            // Cielo scuro dietro.
            Poly(mgc, new[] { new Vector2(0, 0), new Vector2(r.width, 0), new Vector2(r.width, r.height), new Vector2(0, r.height) }, Ui.Hex("#171a22"));
            // Pavimento a rombo con un bordo.
            Poly(mgc, new[] { Iso(0, 0), Iso(1, 0), Iso(1, 1), Iso(0, 1) }, edge);
            var inset = 0.02f;
            Poly(mgc, new[] { Iso(inset, inset), Iso(1 - inset, inset), Iso(1 - inset, 1 - inset), Iso(inset, 1 - inset) }, floor);
            // Piastrelle leggere.
            var tile = Color.Lerp(floor, Color.black, 0.12f);
            for (var i = 1; i < 8; i++)
            {
                var t = i / 8f;
                Line(mgc, Iso(t, 0.02f), Iso(t, 0.98f), 1f, tile);
                Line(mgc, Iso(0.02f, t), Iso(0.98f, t), 1f, tile);
            }

            switch (Scene)
            {
                case SceneKind.Locanda:
                    Box(mgc, 0.42f, 0.42f, 0.16f, 0.16f, 22f, Ui.Hex("#6a4a2a"));
                    Box(mgc, 0.1f, 0.05f, 0.25f, 0.08f, 60f, Ui.Hex("#5a3a22")); // bancone
                    break;
                case SceneKind.Viaggio:
                    // Alberi e rocce che scorrono: sembra di camminare.
                    for (var i = 0; i < 6; i++)
                    {
                        var t = (i / 6f + _scroll) % 1f;
                        Tree(mgc, Iso(0.08f, t), prop);
                        Tree(mgc, Iso(0.92f, (t + 0.5f) % 1f), prop);
                    }
                    break;
                case SceneKind.Battaglia:
                    // Scacchiera leggera: le caselle da 1,5 metri della griglia di battaglia.
                    var dark = Color.Lerp(floor, Color.black, 0.08f);
                    for (var x = 0; x < 8; x++)
                        for (var y = 0; y < 8; y++)
                            if ((x + y) % 2 == 0)
                                Poly(mgc, new[] { Iso(x / 8f, y / 8f), Iso((x + 1) / 8f, y / 8f), Iso((x + 1) / 8f, (y + 1) / 8f), Iso(x / 8f, (y + 1) / 8f) }, dark);
                    for (var i = 1; i < 8; i++)
                    {
                        Line(mgc, Iso(i / 8f, 0.02f), Iso(i / 8f, 0.98f), 1f, tile);
                        Line(mgc, Iso(0.02f, i / 8f), Iso(0.98f, i / 8f), 1f, tile);
                    }
                    break;
                case SceneKind.Campo:
                    Box(mgc, 0.46f, 0.46f, 0.08f, 0.08f, 6f, Ui.Hex("#d07a2a")); // fuoco
                    break;
            }
        }

        private void DrawStrip(MeshGenerationContext mgc)
        {
            var r = contentRect;
            Poly(mgc, new[] { new Vector2(0, 0), new Vector2(r.width, 0), new Vector2(r.width, r.height), new Vector2(0, r.height) }, Ui.Hex("#2a3020"));
            StripLayer(mgc, false);
        }

        private void DrawBackdrop(MeshGenerationContext mgc)
        {
            var r = contentRect;
            MeshDraw.Quad(mgc, new Rect(0, 0, r.width, r.height), Color.white, BackdropTex, new Rect(0, 0, 1, 1));
            // Il campo: caselle a scacchi appena accennate, righe sottili e il bordo chiaro, sopra il terreno.
            var dark = new Color(0f, 0f, 0f, 0.15f);
            var light = new Color(1f, 1f, 1f, 0.04f);
            for (var x = 0; x < 8; x++)
                for (var y = 0; y < 8; y++)
                    Poly(mgc, new[] { Iso(x / 8f, y / 8f), Iso((x + 1) / 8f, y / 8f), Iso((x + 1) / 8f, (y + 1) / 8f), Iso(x / 8f, (y + 1) / 8f) }, (x + y) % 2 == 0 ? dark : light);
            var line = new Color(0.08f, 0.06f, 0.04f, 0.28f);
            for (var i = 0; i <= 8; i++)
            {
                Line(mgc, Iso(i / 8f, 0f), Iso(i / 8f, 1f), 1f, line);
                Line(mgc, Iso(0f, i / 8f), Iso(1f, i / 8f), 1f, line);
            }
            var edge = new Color(0.94f, 0.86f, 0.67f, 0.43f);
            Line(mgc, Iso(0, 0), Iso(1, 0), 2f, edge);
            Line(mgc, Iso(1, 0), Iso(1, 1), 2f, edge);
            Line(mgc, Iso(1, 1), Iso(0, 1), 2f, edge);
            Line(mgc, Iso(0, 1), Iso(0, 0), 2f, edge);
        }

        private void DrawFront(MeshGenerationContext mgc)
        {
            if (HasBackdrop)
            {
                if (BackdropFrontTex != null)
                    MeshDraw.Quad(mgc, new Rect(0, 0, contentRect.width, contentRect.height), Color.white, BackdropFrontTex, new Rect(0, 0, 1, 1));
                return;
            }
            if (!HasStrip) return;
            StripLayer(mgc, true);
        }

        /// <summary>Uno strato del sentiero: i pezzi a schermo (e uno in più avanti, che si prepari per tempo).</summary>
        private void StripLayer(MeshGenerationContext mgc, bool front)
        {
            var r = contentRect;
            var at = float.IsNaN(_shownU) ? StripU : _shownU;
            var cell = StripScale * DetailPainter.Scale;
            var side = TravelScenery.Chunk * cell;
            var first = Mathf.FloorToInt((at - r.width * 0.5f / cell) / TravelScenery.Chunk);
            var last = Mathf.FloorToInt((at + r.width * 0.5f / cell) / TravelScenery.Chunk) + 1;
            var h = TravelScenery.Rows * cell;
            for (var k = first; k <= last; k++)
            {
                if (!front)
                {
                    var got = Chunk(k);
                    if (got.HasValue) _shown[k] = got.Value;
                }
                if (!_shown.TryGetValue(k, out var t)) continue;
                var x = r.width * 0.5f + (k * TravelScenery.Chunk - at) * cell;
                // un pixel in più per non lasciare righe tra un pezzo e l'altro
                MeshDraw.Quad(mgc, new Rect(x, 0, side + 1f, h), Color.white, front ? t.front : t.back, new Rect(0, 0, 1, 1));
            }
            if (!front)
                foreach (var k in new List<int>(_shown.Keys))
                    if (k < first - 2 || k > last + 2) _shown.Remove(k);
        }

        private void Tree(MeshGenerationContext mgc, Vector2 p, Color color)
        {
            Poly(mgc, new[] { new Vector2(p.x - 4, p.y), new Vector2(p.x - 4, p.y - 26), new Vector2(p.x + 4, p.y - 26), new Vector2(p.x + 4, p.y) }, Ui.Hex("#5a3a22"));
            Poly(mgc, new[] { new Vector2(p.x - 26, p.y - 22), new Vector2(p.x, p.y - 86), new Vector2(p.x + 26, p.y - 22) }, color);
        }

        private void Box(MeshGenerationContext mgc, float x, float y, float w, float d, float h, Color c)
        {
            var a = Iso(x, y); var b = Iso(x + w, y); var cc = Iso(x + w, y + d); var dd = Iso(x, y + d);
            var up = new Vector2(0, -h);
            Poly(mgc, new[] { dd, cc, cc + up, dd + up }, Color.Lerp(c, Color.black, 0.3f));
            Poly(mgc, new[] { b, cc, cc + up, b + up }, Color.Lerp(c, Color.black, 0.15f));
            Poly(mgc, new[] { a + up, b + up, cc + up, dd + up }, c);
        }

        /// <summary>Poligono convesso a ventaglio; l'ordine dei vertici viene sistemato per il senso orario.</summary>
        private static void Poly(MeshGenerationContext mgc, Vector2[] pts, Color color)
        {
            var area = 0f;
            for (var i = 0; i < pts.Length; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Length];
                area += a.x * b.y - b.x * a.y;
            }
            // Con y verso il basso, area positiva = senso orario sullo schermo.
            if (area < 0) System.Array.Reverse(pts);

            var mesh = mgc.Allocate(pts.Length, (pts.Length - 2) * 3);
            foreach (var p in pts) mesh.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = color });
            for (var i = 1; i < pts.Length - 1; i++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)i);
                mesh.SetNextIndex((ushort)(i + 1));
            }
        }

        private static void Line(MeshGenerationContext mgc, Vector2 a, Vector2 b, float width, Color color)
        {
            var dir = (b - a).normalized;
            var n = new Vector2(-dir.y, dir.x) * (width / 2f);
            Poly(mgc, new[] { a + n, b + n, b - n, a - n }, color);
        }
    }
}
