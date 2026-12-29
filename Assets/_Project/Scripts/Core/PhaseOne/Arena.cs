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
        /// <summary>Il luogo, come lo chiamano <see cref="Standing"/> e il gioco.</summary>
        public string Place = "";
        public Area Room;
        public Area Pit;
        public Area Dais;
        public float DaisHeight;
        public Area Steps;
        public float StepsHeight;
        public Disc Web;
        public Disc Lamp;
        public Disc Cocoon;
        /// <summary>Il punto che le inquadrature dello scontro tengono al centro.</summary>
        public Spot Middle;
        public IReadOnlyList<Disc> Columns = Array.Empty<Disc>();
        /// <summary>La cosa appesa che si può far cadere, per le scritte.</summary>
        public string LampName = "il lampadario", LampFalls = "Il lampadario crolla", LampMisses = "sul pavimento vuoto";

        /// <summary>La cripta dei Resti di Gorrok, come nella prova giocabile approvata.</summary>
        public static readonly Arena Crypt = new Arena
        {
            Place = "cripta",
            Room = new Area(-9, 9, -5, 5),
            Pit = new Area(2, 5, -3.4f, -1),
            Dais = new Area(-9, -4.6f, -5, -1.6f),
            DaisHeight = 0.8f,
            Steps = new Area(-4.6f, -3.85f, -3.7f, -2.1f),
            StepsHeight = 0.4f,
            Web = new Disc(3.4f, 2.6f, 1.25f),
            Lamp = new Disc(0.4f, 1.7f, 1.5f, 2.7f),
            Cocoon = new Disc(-6.9f, -4.2f, 0.75f),
            Columns = new[] { new Disc(-2.4f, -3, 0.42f, 4.4f), new Disc(0.2f, -0.9f, 0.42f, 1.35f), new Disc(6.6f, -0.6f, 0.42f, 4.4f), new Disc(-1.2f, 3.9f, 0.42f, 0.9f) }
        };

        /// <summary>
        /// La radura sulla strada per Gormash: gli stessi elementi della cripta (roccia da cui tirare, crepaccio, ragnatela, qualcosa da far cadere).
        /// </summary>
        public static readonly Arena Road = new Arena
        {
            Place = "strada",
            Room = new Area(-9, 9, -5, 5),
            Pit = new Area(3.5f, 6.5f, 1.8f, 3.8f),
            Dais = new Area(-9, -4.6f, -6.3f, -1.6f),
            DaisHeight = 0.8f,
            Steps = new Area(-4.6f, -3.85f, -3.7f, -2.1f),
            StepsHeight = 0.4f,
            Web = new Disc(0.6f, -2.9f, 1.25f),
            Lamp = new Disc(3.4f, -0.9f, 1.5f, 2.4f),
            Cocoon = new Disc(-99, -99, 0),
            Columns = new[] { new Disc(-1.8f, 0.2f, 0.42f, 0.8f), new Disc(1.9f, 2.9f, 0.42f, 0.9f), new Disc(6.9f, -1.9f, 0.4f, 4.4f), new Disc(-3.4f, 3.7f, 0.42f, 0.75f) },
            LampName = "il vespaio", LampFalls = "Il vespaio crolla", LampMisses = "dove non c’è nessuno"
        };

        /// <summary>
        /// La radura della capanna nel bosco: la veranda da cui tirare, la fossa per i lupi, una trappola di tronchi appesa a un ramo.
        /// </summary>
        public static readonly Arena Woods = new Arena
        {
            Place = "bosco",
            Room = new Area(-9, 9, -5, 5),
            Pit = new Area(-5, -2, 1.9f, 3.9f),
            Dais = new Area(4.6f, 9, -6.3f, -1.8f),
            DaisHeight = 0.5f,
            Steps = new Area(3.85f, 4.6f, -3.8f, -2.2f),
            StepsHeight = 0.25f,
            Web = new Disc(-1.2f, -3, 1.25f),
            Lamp = new Disc(1.6f, -0.2f, 1.5f, 2.3f),
            Cocoon = new Disc(-99, -99, 0),
            Columns = new[] { new Disc(-3.9f, -1.7f, 0.42f, 4.4f), new Disc(2.9f, 3, 0.42f, 0.8f), new Disc(6.4f, 1.4f, 0.42f, 0.9f), new Disc(-6.9f, -3.6f, 0.4f, 4.4f) },
            LampName = "la trappola di tronchi", LampFalls = "La trappola di tronchi crolla", LampMisses = "sull’erba vuota"
        };

        /// <summary>
        /// I pascoli davanti alla tana: una roccia da cui tirare, una ragnatela, la rete di sassi che i pastori hanno appeso all'albero morto. Niente fossa:
        /// un'orsa non ci cadrebbe.
        /// </summary>
        public static readonly Arena Pastures = new Arena
        {
            Place = "pascoli",
            Room = new Area(-9, 9, -5, 5),
            Dais = new Area(-9, -4.6f, -6.3f, -1.6f),
            DaisHeight = 0.8f,
            Steps = new Area(-4.6f, -3.85f, -3.7f, -2.1f),
            StepsHeight = 0.4f,
            Web = new Disc(-1.9f, -2.9f, 1.25f),
            Lamp = new Disc(1.6f, -0.4f, 1.5f, 2.4f),
            Cocoon = new Disc(-99, -99, 0),
            Pit = new Area(98, 98, 98, 98),
            Columns = new[] { new Disc(1.2f, -4, 0.4f, 4.4f), new Disc(-1.9f, 2.7f, 0.42f, 0.8f), new Disc(3.9f, -2.2f, 0.42f, 0.9f), new Disc(5.2f, 3.3f, 0.42f, 0.75f) },
            LampName = "la rete di sassi", LampFalls = "La rete di sassi crolla", LampMisses = "sull’erba vuota"
        };

        /// <summary>
        /// Il santuario vecchio, di notte: la pedana dell'altare a destra, la scala crollata che scende nel buio, le colonne spezzate, e una campana
        /// appesa all'ultimo arco rimasto.
        /// </summary>
        public static readonly Arena Shrine = new Arena
        {
            Place = "santuario",
            Room = new Area(-9, 9, -5, 5),
            Pit = new Area(-2.4f, 0.6f, -4.2f, -2.2f),
            Dais = new Area(4, 9, -6.3f, -1.8f),
            DaisHeight = 0.6f,
            Steps = new Area(3.25f, 4, -3.8f, -2.2f),
            StepsHeight = 0.3f,
            Web = new Disc(-5.8f, -2.9f, 1.25f),
            Lamp = new Disc(2.1f, 0.9f, 1.5f, 2.4f),
            Cocoon = new Disc(-99, -99, 0),
            Columns = new[] { new Disc(-3.6f, -1.1f, 0.45f, 4.4f), new Disc(1.4f, -1.5f, 0.45f, 1.2f), new Disc(5, 1.7f, 0.45f, 0.9f), new Disc(7.7f, 0.9f, 0.42f, 4.4f), new Disc(-2.4f, 3.9f, 0.42f, 0.8f), new Disc(7.1f, -4.3f, 0.6f, 0.9f) },
            LampName = "la campana", LampFalls = "La campana crolla", LampMisses = "sulla pietra vuota"
        };

        /// <summary>
        /// Davanti alla porta di Gormash: il fosso con i pali, il terrapieno da cui tirano le guardie, i carri da usare come riparo, e una gabbia
        /// appesa a un palo.
        /// </summary>
        public static readonly Arena Gate = new Arena
        {
            Place = "porta",
            Room = new Area(-9, 9, -5, 5),
            Pit = new Area(-5.6f, -2.6f, -4, -2.1f),
            Dais = new Area(4.6f, 9, -5.6f, -1.8f),
            DaisHeight = 0.6f,
            Steps = new Area(3.85f, 4.6f, -3.8f, -2.2f),
            StepsHeight = 0.3f,
            Web = new Disc(-6.6f, 2.7f, 1.25f),
            Lamp = new Disc(2.2f, 0.6f, 1.5f, 2.4f),
            Cocoon = new Disc(-99, -99, 0),
            Columns = new[] { new Disc(-2.1f, 0.5f, 0.5f, 0.9f), new Disc(3.6f, 3.1f, 0.45f, 0.85f), new Disc(6.3f, 1.2f, 0.42f, 0.9f), new Disc(-4.6f, 3.9f, 0.42f, 0.8f) },
            LampName = "la gabbia", LampFalls = "La gabbia crolla", LampMisses = "sulla terra battuta"
        };

        /// <summary>
        /// La piazza di Gormash, quella vera (vedi <see cref="TownMap"/>): il pozzo è una fossa stretta, il braciere e le barricate fanno da riparo, e la
        /// campana d'allarme si può tirare giù.
        /// </summary>
        public static readonly Arena Square = new Arena
        {
            Place = "piazza",
            Room = new Area(-9, 9, -0.6f, 7.2f),
            Pit = new Area(0.6f, 1.9f, 1.1f, 2.4f),
            Web = new Disc(98, 98, 1),
            Lamp = new Disc(4.6f, 3.6f, 1.5f, 2.6f),
            Cocoon = new Disc(-99, -99, 0),
            Columns = new[] { new Disc(-3.2f, 3.6f, 0.6f, 0.9f), new Disc(-0.6f, 5.6f, 0.55f, 0.8f), new Disc(6, 2.4f, 0.5f, 0.9f), new Disc(5.6f, 6, 0.45f, 0.8f) },
            LampName = "la campana d’allarme", LampFalls = "La campana crolla", LampMisses = "sulle pietre della piazza",
            Middle = new Spot(0, 3.3f)
        };

        /// <summary>La casa del capo: il trono sulla pedana, il tavolo, i sacchi di radici, e un lampadario di ossa.</summary>
        public static readonly Arena Hall = new Arena
        {
            Place = "salone",
            Room = new Area(-6.4f, 6.4f, -4.4f, 4.3f),
            Pit = new Area(98, 98, 98, 98),
            Dais = new Area(-2.3f, 2.3f, -4.4f, -2.1f),
            DaisHeight = 0.24f,
            Web = new Disc(98, 98, 1),
            Lamp = new Disc(-1.6f, 0.6f, 1.4f, 2.7f),
            Cocoon = new Disc(0, -3.5f, 1),
            Columns = new[]
            {
                new Disc(-3.2f, -2.6f, 0.35f, 1.1f), new Disc(3.2f, -2.6f, 0.35f, 1.1f), new Disc(-5.1f, 0.5f, 0.65f, 0.9f), new Disc(-4, 0.5f, 0.65f, 0.9f),
                new Disc(4.5f, -0.9f, 0.7f, 1.2f), new Disc(5.5f, -0.5f, 0.8f, 1.2f), new Disc(4.9f, 0.8f, 0.6f, 0.9f)
            },
            LampName = "il lampadario di ossa", LampFalls = "Il lampadario di ossa crolla", LampMisses = "sulle assi del pavimento"
        };

        /// <summary>
        /// La piazzetta di un paesino: la cisterna scoperta in cui si cade, il palco di assi a destra, la campana appesa al palo, e quello che la gente
        /// lascia in giro da usare come riparo.
        /// </summary>
        public static readonly Arena Village = new Arena
        {
            Place = "paesino",
            Room = new Area(-9, 9, -5, 5),
            Pit = new Area(-1.4f, 0.8f, -4.1f, -2.3f),
            Dais = new Area(5, 9, -5.4f, -2),
            DaisHeight = 0.6f,
            Steps = new Area(4.25f, 5, -4, -2.6f),
            StepsHeight = 0.3f,
            Web = new Disc(-6.8f, -2.8f, 1.25f),
            Lamp = new Disc(2, 1.2f, 1.5f, 2.4f),
            Cocoon = new Disc(-99, -99, 0),
            Columns = new[] { new Disc(-1.2f, 2.9f, 0.8f, 0.8f), new Disc(0.4f, 0.1f, 0.45f, 0.85f), new Disc(6.6f, 1.4f, 0.45f, 0.9f), new Disc(-6.2f, 0.6f, 0.5f, 0.9f) },
            LampName = "la campana", LampFalls = "La campana crolla", LampMisses = "sulla terra battuta"
        };

        /// <summary>
        /// Sotto le mura di Altamura: la porta grande in mezzo, il fossato a sinistra, il terrapieno degli arcieri a destra, i pezzi di pietra caduti da usare
        /// come riparo, e il cesto con cui tirano su la spesa.
        /// </summary>
        public static readonly Arena Walls = new Arena
        {
            Place = "mura",
            Room = new Area(-9, 9, -5, 5),
            Pit = new Area(-6.8f, -3.6f, -1.4f, 0.4f),
            Dais = new Area(4.6f, 9, -5.4f, -1.8f),
            DaisHeight = 0.6f,
            Steps = new Area(3.85f, 4.6f, -3.8f, -2.2f),
            StepsHeight = 0.3f,
            Web = new Disc(98, 98, 1),
            Lamp = new Disc(2.4f, 0.4f, 1.5f, 2.6f),
            Cocoon = new Disc(-99, -99, 0),
            Columns = new[] { new Disc(-2.4f, -0.4f, 0.55f, 0.9f), new Disc(4.4f, 2.8f, 0.5f, 0.9f), new Disc(6.6f, 0.8f, 0.5f, 0.85f), new Disc(-5.2f, 3.2f, 0.5f, 0.8f) },
            LampName = "il cesto della spesa", LampFalls = "Il cesto della spesa crolla", LampMisses = "sull’erba vuota"
        };

        /// <summary>La sala del trono di Altamura: il trono in fondo sulla pedana, quattro colonne, il tavolo per dodici da una parte, e il lampadario di ferro.</summary>
        public static readonly Arena Throne = new Arena
        {
            Place = "trono",
            Room = new Area(-8, 8, -4.8f, 4.6f),
            Pit = new Area(98, 98, 98, 98),
            Dais = new Area(-2.6f, 2.6f, -4.8f, -3),
            DaisHeight = 0.3f,
            Web = new Disc(98, 98, 1),
            Lamp = new Disc(0, 0.9f, 1.5f, 3),
            Cocoon = new Disc(0, -4, 0.9f),
            Columns = new[]
            {
                new Disc(-4.4f, -2.8f, 0.4f, 4.4f), new Disc(4.4f, -2.8f, 0.4f, 4.4f), new Disc(-4.4f, 2.8f, 0.4f, 1.2f), new Disc(4.4f, 2.8f, 0.4f, 1.2f),
                new Disc(6, -1.2f, 0.65f, 0.9f), new Disc(6, -0.2f, 0.65f, 0.9f), new Disc(6, 0.8f, 0.65f, 0.9f)
            },
            LampName = "il lampadario di ferro", LampFalls = "Il lampadario di ferro crolla", LampMisses = "sul pavimento"
        };

        /// <summary>Le regole del pavimento di un luogo, per nome; null dove non si combatte.</summary>
        public static Arena Of(string place) => place switch
        {
            "cripta" => Crypt, "strada" => Road, "bosco" => Woods, "pascoli" => Pastures, "santuario" => Shrine, "porta" => Gate, "piazza" => Square, "salone" => Hall, "paesino" => Village, "mura" => Walls, "trono" => Throne, "sogno" => Dream, _ => null
        };

        /// <summary>Il sogno: un piano vuoto.</summary>
        public static readonly Arena Dream = new Arena
        {
            Room = new Area(-9, 9, -5, 5), Web = new Disc(98, 98, 1), Lamp = new Disc(98, 98, 1, 3), Cocoon = new Disc(-99, -99, 0)
        };

        public bool InPit(Spot p) => Pit.Has(p);

        public float Height(Spot p)
        {
            if (p.X > Dais.X0 && p.X < Dais.X1 && p.D > Dais.D0 && p.D < Dais.D1) return DaisHeight;
            return p.X < Steps.X1 && p.X >= Steps.X0 && p.D > Steps.D0 && p.D < Steps.D1 ? StepsHeight : 0;
        }

        /// <summary>Dove non si può stare in piedi: muri, colonne, bozzolo e bordo della fossa.</summary>
        public bool Blocked(Spot p)
        {
            if (p.X < Room.X0 + 0.35f || p.X > Room.X1 - 0.35f || p.D < Room.D0 + 0.55f || p.D > Room.D1 - 0.3f) return true;
            if (Pit.Has(p, 0.2f) || p.To(Cocoon.At) < Cocoon.R) return true;
            foreach (var c in Columns)
                if (p.To(c.At) < c.R + 0.3f) return true;
            return Standing.Inside(Place, p);
        }

        /// <summary>La strada tra due punti senza passare dentro le cose né cadere nella fossa.</summary>
        public List<Spot> Route(Spot from, Spot to) => Standing.Route(Place, from, to, p => !Pit.Has(p, 0.2f));

        /// <summary>Il posto libero più vicino a quello voluto, alla stessa altezza. Chi arriva da lontano parte da fuori della stanza, e resta fuori.</summary>
        public Spot Stand(Spot want, IEnumerable<Spot> others) =>
            Standing.Clear(Place, want, others, p => Room.Has(p) == Room.Has(want) && Math.Abs(Height(p) - Height(want)) < 0.01f && (!Room.Has(p) || !Blocked(p)));

        public bool InWeb(Spot p) => p.To(Web.At) < Web.R - 0.15f;

        /// <summary>C'è una colonna in mezzo tra i due.</summary>
        /// <param name="peek">Chi sa tirare dal riparo: le colonne più vicine di così non gli danno fastidio.</param>
        public bool Covered(Spot a, Spot b, float peek = 0)
        {
            float dx = b.X - a.X, dd = b.D - a.D, l = dx * dx + dd * dd;
            if (l <= 0) return false;
            foreach (var c in Columns)
            {
                if (peek > 0 && a.To(c.At) < c.R + peek) continue;
                var t = ((c.At.X - a.X) * dx + (c.At.D - a.D) * dd) / l;
                if (t > 0.05f && t < 0.95f && a.Toward(b, t).To(c.At) < c.R) return true;
            }
            return false;
        }
    }
}
