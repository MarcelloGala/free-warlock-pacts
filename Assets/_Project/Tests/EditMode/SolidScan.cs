using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;

namespace FreeWarlockPacts.Tests
{
    /// <summary>
    /// Le cose piene di un luogo (casse, muri, recinti, tronchi), lette dalle forme del suo file. È lento e serve solo a scrivere e controllare
    /// le mappe di <see cref="Standing"/>: le usa <see cref="StandingTests"/>.
    /// </summary>
    public sealed class SolidScan
    {
        /// <summary>Quanto spazio prende uno in piedi: ai lati, dietro e davanti. Davanti di più, perché una cassa lì lo taglia a metà.</summary>
        public const float Side = 0.35f, Behind = 0.2f, Front = 0.45f;
        /// <summary>Conta quello che sta tra il ginocchio e la testa: erba e gradini non danno fastidio, e i ciuffi più alti arrivano a 60 cm.</summary>
        private const float Low = 0.6f, High = 1.3f;
        private const float Cell = 0.1f;

        private static readonly (float, float)[] Around = { (0.15f, 0), (-0.15f, 0), (0, 0.15f), (0, -0.15f) };

        /// <summary>Le celle piene, con la parte a cui appartengono: "" = non si toglie mai.</summary>
        private readonly Dictionary<(int x, int d), List<string>> _full = new Dictionary<(int, int), List<string>>();

        public SolidScan(PlaceModel model, Func<Spot, float> height)
        {
            var frames = new Func<(float x, float y, float d), (float x, float y, float d)>[model.Nodes.Count];
            for (var i = 0; i < frames.Length; i++)
            {
                var n = model.Nodes[i];
                var up = n.Parent < 0 ? null : frames[n.Parent];
                frames[i] = p =>
                {
                    var q = Turn(n.Rotation, (p.x * n.Scale[0], p.y * n.Scale[1], p.d * n.Scale[2]));
                    q = (q.x + n.Position[0], q.y + n.Position[1], q.d + n.Position[2]);
                    return up == null ? q : up(q);
                };
            }
            foreach (var p in model.Pieces)
            {
                var kind = model.Materials[p.Material].Kind;
                if (kind != PlaceModel.Kind.Lit && kind != PlaceModel.Kind.Cutout) continue;
                var part = PartOf(model, p.Node);
                for (var i = 0; i + 2 < p.Count; i += 3)
                {
                    var t = new (float x, float y, float d)[3];
                    for (var k = 0; k < 3; k++)
                    {
                        var j = (i + k) * 3;
                        t[k] = (p.Positions[j], p.Positions[j + 1], p.Positions[j + 2]);
                        if (p.Node >= 0) t[k] = frames[p.Node](t[k]);
                    }
                    Fill(t, part, height);
                }
            }
            // Di un albero conta il tronco; cespugli e sassi alti quanto una persona contano per intero.
            foreach (var p in model.Plants)
            {
                var tall = p.Top * p.Scale;
                if (tall < 0.8f) continue;
                var half = p.Width * p.Scale * (tall > 2 ? 0.12f : 0.35f);
                for (var x = -half; x <= half; x += Cell / 2) Mark(p.X + x, p.D, "");
            }
        }

        /// <summary>La parte più in alto che contiene questa: è quella che si mostra e si nasconde.</summary>
        private static string PartOf(PlaceModel m, int node)
        {
            if (node < 0) return "";
            while (m.Nodes[node].Parent >= 0) node = m.Nodes[node].Parent;
            return m.Nodes[node].Name;
        }

        private static (float x, float y, float d) Turn(float[] q, (float x, float y, float d) v)
        {
            float tx = 2 * (q[1] * v.d - q[2] * v.y), ty = 2 * (q[2] * v.x - q[0] * v.d), td = 2 * (q[0] * v.y - q[1] * v.x);
            return (v.x + q[3] * tx + q[1] * td - q[2] * ty, v.y + q[3] * ty + q[2] * tx - q[0] * td, v.d + q[3] * td + q[0] * ty - q[1] * tx);
        }

        private void Fill((float x, float y, float d)[] t, string part, Func<Spot, float> height)
        {
            float Far(int a, int b) => (float)Math.Sqrt((t[a].x - t[b].x) * (t[a].x - t[b].x) + (t[a].y - t[b].y) * (t[a].y - t[b].y) + (t[a].d - t[b].d) * (t[a].d - t[b].d));
            var size = Math.Max(Far(0, 1), Math.Max(Far(1, 2), Far(0, 2)));
            float top = Math.Max(t[0].y, Math.Max(t[1].y, t[2].y)), bottom = Math.Min(t[0].y, Math.Min(t[1].y, t[2].y));
            // Quasi tutto è pavimento, o tetto: si scarta subito.
            var middle = height(new Spot((t[0].x + t[1].x + t[2].x) / 3, (t[0].d + t[1].d + t[2].d) / 3));
            if (size < 1.5f && (top < middle + 0.1f || bottom > middle + High + 1)) return;
            var steps = Math.Max(1, (int)Math.Ceiling(size / (Cell * 0.8f)));
            for (var i = 0; i <= steps; i++)
            for (var j = 0; j <= steps - i; j++)
            {
                float u = i / (float)steps, v = j / (float)steps, w = 1 - u - v;
                float x = t[0].x * w + t[1].x * u + t[2].x * v, y = t[0].y * w + t[1].y * u + t[2].y * v, d = t[0].d * w + t[1].d * u + t[2].d * v;
                // Il bordo di una pedana non è un muro per chi ci sta sopra: conta la parte più alta lì intorno.
                var floor = height(new Spot(x, d));
                foreach (var (ox, od) in Around) floor = Math.Max(floor, height(new Spot(x + ox, d + od)));
                var over = y - floor;
                if (over > Low && over < High) Mark(x, d, part);
            }
        }

        private void Mark(float x, float d, string part)
        {
            var key = ((int)Math.Floor(x / Cell), (int)Math.Floor(d / Cell));
            if (!_full.TryGetValue(key, out var parts)) _full[key] = parts = new List<string>();
            if (!parts.Contains(part)) parts.Add(part);
        }

        /// <summary>Uno in piedi qui sarebbe dentro qualcosa.</summary>
        /// <param name="counts">Le parti che contano; quello che non si muove conta sempre.</param>
        public bool Inside(Spot p, Func<string, bool> counts)
        {
            for (var x = (int)Math.Floor((p.X - Side) / Cell); x <= (int)Math.Floor((p.X + Side) / Cell); x++)
            for (var d = (int)Math.Floor((p.D - Behind) / Cell); d <= (int)Math.Floor((p.D + Front) / Cell); d++)
                if (_full.TryGetValue((x, d), out var parts) && parts.Any(q => q.Length == 0 || counts(q))) return true;
            return false;
        }
    }
}
