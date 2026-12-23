using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un punto sul pavimento: x da sinistra a destra, d verso chi guarda. Un'unità = 1,5 metri.</summary>
    public readonly struct Spot
    {
        public readonly float X, D;

        public Spot(float x, float d)
        {
            X = x;
            D = d;
        }

        public float To(Spot o) => (float)Math.Sqrt((X - o.X) * (X - o.X) + (D - o.D) * (D - o.D));
        public Spot Toward(Spot o, float t) => new Spot(X + (o.X - X) * t, D + (o.D - D) * t);
    }

    /// <summary>Un rettangolo sul pavimento.</summary>
    public readonly struct Area
    {
        public readonly float X0, X1, D0, D1;

        public Area(float x0, float x1, float d0, float d1)
        {
            X0 = x0;
            X1 = x1;
            D0 = d0;
            D1 = d1;
        }

        public bool Has(Spot p, float margin = 0) => p.X > X0 - margin && p.X < X1 + margin && p.D > D0 - margin && p.D < D1 + margin;
    }

    /// <summary>Un cerchio sul pavimento, con un'altezza se serve (colonne, lampadario).</summary>
    public readonly struct Disc
    {
        public readonly Spot At;
        public readonly float R, Height;

        public Disc(float x, float d, float r, float height = 0)
        {
            At = new Spot(x, d);
            R = r;
            Height = height;
        }
    }

    /// <summary>
    /// Il luogo di uno scontro: misure, altezze e tutto quello che si può usare (fossa, ragnatela, lampadario, colonne).
    /// La scena 3D si costruisce da questi stessi numeri, così quello che si vede è quello che conta.
    /// </summary>
    public sealed class Arena
    {
        public Area Room;
        public Area Pit;
        public Area Dais;
        public float DaisHeight;
        public Area Steps;
        public float StepsHeight;
        public Disc Web;
        public Disc Lamp;
        public Disc Cocoon;
        public IReadOnlyList<Disc> Columns = Array.Empty<Disc>();

        /// <summary>La cripta dei Resti di Gorrok, come nella prova giocabile approvata.</summary>
        public static readonly Arena Crypt = new Arena
        {
            Room = new Area(-9, 9, -5, 5),
            Pit = new Area(2, 5, -3.4f, -1),
            Dais = new Area(-9, -4.6f, -5, -1.6f),
            DaisHeight = 0.8f,
            Steps = new Area(-4.6f, -3.85f, -3.7f, -2.1f),
            StepsHeight = 0.4f,
            Web = new Disc(3.4f, 2.6f, 1.25f),
            Lamp = new Disc(0.4f, 1.7f, 1.5f, 3.7f),
            Cocoon = new Disc(-6.9f, -4.2f, 0.75f),
            Columns = new[] { new Disc(-2.4f, -3, 0.42f, 4.4f), new Disc(0.2f, -0.9f, 0.42f, 1.35f), new Disc(6.6f, -0.6f, 0.42f, 4.4f), new Disc(-1.2f, 3.9f, 0.42f, 0.9f) }
        };

        public bool InPit(Spot p) => Pit.Has(p);

        public float Height(Spot p)
        {
            if (p.X < Dais.X1 && p.D < Dais.D1) return DaisHeight;
            return p.X < Steps.X1 && p.X >= Steps.X0 && p.D > Steps.D0 && p.D < Steps.D1 ? StepsHeight : 0;
        }

        /// <summary>Dove non si può stare in piedi: muri, colonne, bozzolo e bordo della fossa.</summary>
        public bool Blocked(Spot p)
        {
            if (p.X < Room.X0 + 0.35f || p.X > Room.X1 - 0.35f || p.D < Room.D0 + 0.55f || p.D > Room.D1 - 0.3f) return true;
            if (Pit.Has(p, 0.2f) || p.To(Cocoon.At) < Cocoon.R) return true;
            foreach (var c in Columns)
                if (p.To(c.At) < c.R + 0.3f) return true;
            return false;
        }

        public bool InWeb(Spot p) => p.To(Web.At) < Web.R - 0.15f;

        /// <summary>C'è una colonna in mezzo tra i due.</summary>
        public bool Covered(Spot a, Spot b)
        {
            float dx = b.X - a.X, dd = b.D - a.D, l = dx * dx + dd * dd;
            if (l <= 0) return false;
            foreach (var c in Columns)
            {
                var t = ((c.At.X - a.X) * dx + (c.At.D - a.D) * dd) / l;
                if (t > 0.05f && t < 0.95f && a.Toward(b, t).To(c.At) < c.R) return true;
            }
            return false;
        }
    }
}
