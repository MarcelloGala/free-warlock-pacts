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
            var (floor, edge, prop) = Palette[Kind];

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
