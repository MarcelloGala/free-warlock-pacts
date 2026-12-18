namespace FreeWarlockPacts.Core.World
{
    public enum RegionKind
    {
        Valle,
        Cripta,
        Porto,
        Bosco,
        Citta,
        Monti,
        Palude,
        Rovine
    }

    /// <summary>Un luogo della mappa. Coordinate in "unità mappa" (la UI le scala).</summary>
    public sealed class Region
    {
        public string Id { get; }
        public string Name { get; }
        public RegionKind Kind { get; }
        public float X { get; }
        public float Y { get; }

        /// <summary>Pericolo 0-100. A 100 la regione cade.</summary>
        public int Threat { get; set; }
        public bool Fallen { get; set; }

        /// <summary>Tipo di luogo sulla mappa del mondo: capitale, citta, porto, castello, rovine, dungeon, caverna, villaggio.</summary>
        public string SiteType { get; set; } = "";
        /// <summary>Regno (0 = terre selvagge) e razza che ci vive.</summary>
        public string KingdomId { get; set; } = "";
        public string Race { get; set; } = "";
        public bool IsCapital => SiteType == "capitale";

        /// <summary>Warlock che se n'è proclamato signore (rende Potere ogni giorno).</summary>
        public string OwnerHeroId { get; set; }

        public Region(string id, string name, RegionKind kind, float x, float y)
        {
            Id = id;
            Name = name;
            Kind = kind;
            X = x;
            Y = y;
        }

        public override string ToString() => Name;
    }
}
