using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Qualcosa dentro una casa: dove ci si ferma, dove sta il cartellino e cosa c'è scritto sul bottone.</summary>
    public sealed class RoomSpot
    {
        public string Id, Name;
        public Spot Door;
        public Spot3 Sign;
        public string Use;
    }

    /// <summary>L'interno di una casa: chi ci abita, cosa si può guardare e dove si cammina.</summary>
    public sealed class TownRoom
    {
        /// <summary>Come il <see cref="TownPlace"/> da cui si entra, e come il file in Resources/Luoghi.</summary>
        public string Id;
        /// <summary>Dov'è chi sta qui, a parole.</summary>
        public string Where;
        public float Width;
        public string Host;
        /// <summary>Dove sta chi abita qui quando Fosco è dentro, e quanto è alta la sua pedana.</summary>
        public Spot HostAt;
        public float HostHeight;
        /// <summary>Dove si trova Fosco appena entrato.</summary>
        public Spot Enter;
        /// <summary>Il primo è chi abita qui, l'ultimo l'uscita (<see cref="TownRooms.Exit"/>).</summary>
        public RoomSpot[] Spots;
        public TownMap Map;

        public RoomSpot Find(string id) => Spots.First(s => s.Id == id);
        public string HostSpot => Spots[0].Id;
    }

    /// <summary>
    /// Le case di Gormash in cui si entra. Le stanze si costruiscono in tools/luoghi/sorgente (interni.js, e citta.js per la locanda):
    /// i mobili di qui sono gli stessi di là, e se se ne sposta uno va spostato da tutte e due le parti.
    /// </summary>
    public static class TownRooms
    {
        public const string Exit = "esci";

        public static readonly IReadOnlyList<TownRoom> All = new[]
        {
            Room("locanda", "in locanda", 13, 8.4f, "oste", new Spot(-3.4f, -2.8f), 0.5f, new Spot(0, 2),
                new[]
                {
                    new Area(-6.4f, -2.2f, -2.4f, -1.6f), new Area(0.2f, 3, -4, -3), new Area(-3.1f, -1.7f, 1, 2.2f), new Area(3, 4.4f, 0.9f, 2.1f), new Area(0.9f, 2.3f, -1.3f, -0.1f),
                    new Area(4.4f, 6.4f, -4, 0.3f), new Area(-6.4f, -5.4f, 0.3f, 1.5f), new Area(-3.8f, -3.1f, 1.2f, 1.9f), new Area(4.4f, 4.9f, 1.5f, 2.3f)
                },
                At("oste", "Oste", -4, -1.1f, -3.4f, 2.75f, -2.7f, "Parla: Oste"),
                At("mercante", "Mercante", -1.5f, 2.3f, -3.1f, 1.9f, 1.5f, "Parla: Mercante"),
                At("viandante", "Viandante", 2.6f, 2.5f, 4, 1.9f, 2.1f, "Parla: Viandante"),
                At("camino", "Camino", 1.6f, -2.3f, 1.6f, 2.9f, -3.4f, "Guarda il camino"),
                At("scale", "Stanze", 5.2f, 0.9f, 5.4f, 2.4f, -1.6f, "Guarda le scale"),
                At(Exit, "Esci", 0, 3.5f, 2.3f, 0.2f, 3.3f, "Esci dalla locanda")),

            Room("fabbro", "dal fabbro", 11, 8, "fabbro", new Spot(1.35f, -1.1f), 0, new Spot(0, 2.2f),
                new[]
                {
                    new Area(-2.3f, 2.1f, -4, -2.2f), new Area(-0.6f, 0.6f, -1.3f, -0.5f), new Area(-5.4f, -2.5f, -4, -3.1f), new Area(2.8f, 5.4f, -3.2f, -2),
                    new Area(-4.3f, -3.1f, 0.9f, 1.7f), new Area(-5.4f, -4.4f, -1.4f, -0.6f), new Area(3.7f, 5.5f, 0.7f, 2.3f)
                },
                At("da-fabbro", "Fabbro", -1.1f, -0.7f, 1.35f, 2.15f, -1.1f, "Parla: Fabbro"),
                At("armi", "Spade", -3.4f, -2.4f, -3.9f, 2.5f, -3.5f, "Guarda le spade"),
                At("elmi", "Elmi", 3.4f, -1.3f, 4.1f, 1.8f, -2.6f, "Guarda gli elmi"),
                At("forgia", "Forgia", -0.9f, -1.8f, 0.4f, 3.2f, -3, "Guarda la forgia"),
                At(Exit, "Esci", 0, 3.3f, 2.2f, 0.2f, 3.1f, "Esci dal fabbro")),

            Room("erborista", "dall’erborista", 10, 7.6f, "erborista", new Spot(0, -2.4f), 0.5f, new Spot(0, 2),
                new[]
                {
                    new Area(-1.6f, 1.6f, -2.1f, -1.1f), new Area(1.9f, 4.7f, -3.8f, -3), new Area(-4.7f, -1.9f, -3.8f, -2.8f), new Area(-3.7f, -2.3f, 0.3f, 1.7f), new Area(2.4f, 4, 0.2f, 1.8f),
                    new Area(1.7f, 2.3f, 1, 1.6f), new Area(4, 4.8f, -2, -1.2f), new Area(-4.9f, -4.1f, -1, -0.2f), new Area(4.1f, 4.9f, 1.8f, 2.6f), new Area(-4.9f, -4.1f, 2.2f, 3)
                },
                At("da-erborista", "Erborista", -0.5f, -0.7f, 0, 2.75f, -2.4f, "Parla: Erborista"),
                At("pozioni", "Pozioni", 3.1f, -2.2f, 3.3f, 3.6f, -3.3f, "Guarda le pozioni"),
                At("barattoli", "Altre cose", -3.1f, -2, -3.3f, 3.6f, -3.3f, "Guarda le altre cose"),
                At("calderone", "Calderone", -1.7f, 1.2f, -3, 1.8f, 1, "Guarda il calderone"),
                At(Exit, "Esci", 0, 3.1f, 2.2f, 0.2f, 2.9f, "Esci dall’erborista")),

            Room("capo", "dal capo", 13, 8.4f, "capo", new Spot(1.5f, -1.5f), 0, new Spot(0, 2.4f),
                new[]
                {
                    new Area(-2.4f, 2.4f, -4.2f, -2.1f), new Area(-3.8f, -2.7f, -3.2f, -2), new Area(2.7f, 3.8f, -3.2f, -2), new Area(-5.8f, -3.2f, -0.1f, 1.1f), new Area(-4.8f, -4.2f, -0.9f, -0.4f),
                    new Area(3.7f, 6.4f, -1.6f, 1.6f)
                },
                At("da-capo", "Capo", -0.4f, -1.3f, 1.5f, 2.2f, -1.5f, "Parla: Capo"),
                At("trono", "Trono", 0, -1.7f, 0, 3.9f, -3.3f, "Guarda il trono"),
                At("registro", "Registro", -4.4f, 1.6f, -4.5f, 1.7f, 0.5f, "Leggi il registro"),
                At("radici", "Sacchi", 3.2f, 0.2f, 5, 2.3f, -0.4f, "Guarda i sacchi"),
                At(Exit, "Esci", 0, 3.5f, 2.3f, 0.2f, 3.3f, "Esci dal capo")),

            Room("mulino", "al mulino", 10, 8, "mugnaio", new Spot(0, -0.4f), 0, new Spot(-0.6f, 2.3f),
                new[]
                {
                    new Area(0.1f, 3.1f, -3.6f, -0.5f), new Area(-4.8f, -3, -3.8f, -1.1f), new Area(-3, -2.1f, -3.7f, -2.9f), new Area(2.3f, 4.9f, -1.3f, 1.2f), new Area(3.9f, 4.8f, -3.8f, -2.6f),
                    new Area(-4.8f, -3, 0.7f, 1.7f), new Area(-2.9f, -2.3f, 1.1f, 1.7f), new Area(-4.9f, -4.1f, -0.8f, 0)
                },
                At("da-mugnaio", "Mugnaio", -1.6f, -0.2f, 0, 2.2f, -0.4f, "Parla: Mugnaio"),
                At("macina", "Macina", 1.3f, 0.2f, 1.6f, 3, -1.9f, "Guarda la macina"),
                At("letto", "Letto", -2.4f, -1.9f, -3.9f, 1.9f, -2.6f, "Guarda il letto"),
                At("cane", "Sacchi", 2.6f, 1.7f, 3.7f, 2.3f, 0, "Guarda dietro i sacchi"),
                At(Exit, "Esci", 0, 3.3f, 2.2f, 0.2f, 3.1f, "Esci dal mulino")),

            Room("ortolana", "dall’ortolana", 9, 7, "ortolana", new Spot(-0.3f, -1.2f), 0, new Spot(0, 2),
                new[]
                {
                    new Area(-4, -1.2f, -3.5f, -2.1f), new Area(2.7f, 4.3f, -3.3f, -0.7f), new Area(1.8f, 2.6f, -3.3f, -2.5f), new Area(-0.4f, 1.4f, -0.8f, 1), new Area(-0.9f, -0.3f, 0.2f, 0.8f),
                    new Area(1.2f, 1.8f, 0.2f, 0.8f), new Area(-4.2f, -2.3f, 0.1f, 2.2f), new Area(3.7f, 4.3f, 1, 1.8f)
                },
                At("da-ortolana", "Ortolana", -1.6f, -0.9f, -0.3f, 2.1f, -1.2f, "Parla: Ortolana"),
                At("zuppa", "Zuppa", -2.4f, -1.4f, -2.6f, 2.8f, -2.8f, "Guarda nella pentola"),
                At("cavoli", "Cavoli", -1.8f, 1.6f, -3.3f, 1.8f, 1.1f, "Guarda i cavoli"),
                At(Exit, "Esci", 0.2f, 2.9f, 2.2f, 0.2f, 2.6f, "Esci dall’ortolana"))
        };

        private static TownRoom Room(string id, string where, float width, float depth, string host, Spot hostAt, float hostHeight, Spot enter, Area[] furniture, params RoomSpot[] spots) =>
            new TownRoom
            {
                Id = id, Where = where, Width = width, Host = host, HostAt = hostAt, HostHeight = hostHeight, Enter = enter, Spots = spots,
                Map = TownMap.Indoors(id, new Area(-width / 2 + 0.4f, width / 2 - 0.4f, -depth / 2 + 0.6f, depth / 2 - 0.4f),
                    // Nemmeno chi abita qui si attraversa.
                    furniture.Append(new Area(hostAt.X - 0.25f, hostAt.X + 0.25f, hostAt.D - 0.2f, hostAt.D + 0.2f)).ToArray())
            };

        private static RoomSpot At(string id, string name, float x, float d, float sx, float sy, float sd, string use) =>
            new RoomSpot { Id = id, Name = name, Door = new Spot(x, d), Sign = new Spot3(sx, sy, sd), Use = use };

        /// <summary>L'interno con questo nome, o null: la bacheca e il santuario sono all'aperto.</summary>
        public static TownRoom Find(string id) => All.FirstOrDefault(r => r.Id == id);
        /// <summary>La casa in cui qualcuno abita, o null.</summary>
        public static TownRoom Of(string host) => All.FirstOrDefault(r => r.Host == host);
    }
}
