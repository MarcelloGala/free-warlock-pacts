using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Quanto costa prendere un luogo: dai disabitati (poco) alle capitali (tantissimo).</summary>
    public enum ZoneCategory
    {
        Disabitato,
        Villaggio,
        Citta,
        Castello,
        Capitale
    }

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
        /// <summary>Accampamenti, capanne dei cacciatori, locande di strada: ci si ferma a riposare, non si conquistano e non sono mete di avventura.</summary>
        public bool IsRestStop => SiteType == "accampamento" || SiteType == "capanna" || SiteType == "locanda";
        /// <summary>Dove un party può fare un riposo lungo: luoghi abitati e soste.</summary>
        public bool CanRestHere => IsRestStop || (Inhabited && !Fallen);

        /// <summary>Bioma più diffuso nella sua provincia (mappa a celle), "" sulla mappa di prova.</summary>
        public string Biome { get; set; } = "";
        private RegionKind? _habitat;
        /// <summary>Che mostri ci si incontrano: per città e villaggi decide il paesaggio attorno, per rovine, cripte e grotte il luogo stesso.</summary>
        public RegionKind Habitat
        {
            get => _habitat ?? Kind;
            set => _habitat = value;
        }

        /// <summary>Il Lord che controlla il luogo (null = nessuno). Rende Potere ogni giorno.</summary>
        public string OwnerLordId { get; set; }
        /// <summary>Guarnigione attuale (difensori). Dopo una conquista riparte bassa e ricresce.</summary>
        public int Garrison { get; set; } = -1;
        /// <summary>Livello di potenziamento dell'avamposto (0-3): più mura, più difensori, più resistenza all'influenza.</summary>
        public int Fortification { get; set; }
        /// <summary>Influenza di ogni Lord sul luogo, 0-100. A 100 il luogo si ribella e passa a lui.</summary>
        public Dictionary<string, int> Influence { get; } = new Dictionary<string, int>();

        public ZoneCategory Category
        {
            get
            {
                switch (SiteType)
                {
                    case "capitale": return ZoneCategory.Capitale;
                    case "castello": return ZoneCategory.Castello;
                    case "citta": return ZoneCategory.Citta;
                    case "villaggio":
                    case "porto": return ZoneCategory.Villaggio;
                    case "rovine":
                    case "dungeon":
                    case "caverna":
                    case "accampamento":
                    case "capanna":
                    case "locanda": return ZoneCategory.Disabitato;
                }
                // Mappa di prova senza tipo di luogo: si deduce dal paesaggio.
                switch (Kind)
                {
                    case RegionKind.Citta: return ZoneCategory.Citta;
                    case RegionKind.Valle:
                    case RegionKind.Porto: return ZoneCategory.Villaggio;
                    default: return ZoneCategory.Disabitato;
                }
            }
        }

        public bool Inhabited => Category != ZoneCategory.Disabitato;

        public int InfluenceOf(string lordId) => lordId != null && Influence.TryGetValue(lordId, out var v) ? v : 0;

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
