using System.Linq;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>
    /// Rinomanza del Lord, a gradi come il livello di un clan: ogni grado sblocca più warlock e più zone.
    /// Si guadagna con le imprese (Sigilli, conquiste, scontri, reliquie, vittorie) e non si azzera con l'Era.
    /// </summary>
    public sealed partial class Simulation
    {
        public int OwnedZones(Lord lord) => State.Map.Regions.Count(r => r.OwnerLordId == lord.Id);

        /// <summary>Grado che serve per prendere questo tipo di luogo.</summary>
        public static int TierFor(Region r) => Balance.At(Balance.Current.tierForCategory, (int)r.Category);

        /// <summary>Può prendere un'altra zona al suo grado (e, se indicato, proprio questo luogo)?</summary>
        public bool HasZoneRoom(Lord lord, Region r = null) =>
            lord != null && OwnedZones(lord) < lord.ZoneCap && (r == null || lord.RenownTier >= TierFor(r));

        public string ZoneCapError(Lord lord, Region r = null)
        {
            if (r != null && lord.RenownTier < TierFor(r))
                return $"Per prendere un {CategoryName(r.Category)} serve il grado {TierFor(r)} di Rinomanza ({TierName(TierFor(r))}); sei al {lord.RenownTier}.";
            return $"Al grado {lord.RenownTier} di Rinomanza puoi tenere {lord.ZoneCap} zone: serve più Rinomanza.";
        }

        public void GainRenown(Lord lord, int amount, string why)
        {
            if (lord == null || amount <= 0) return;
            var before = lord.RenownTier;
            lord.Renown += amount;
            if (lord.RenownTier > before)
            {
                var e = Emit("grado", null, null, lord.Id, $"grado {lord.RenownTier}: fino a {lord.Grip} warlock e {lord.ZoneCap} zone");
                e.Extra["motivo"] = why;
            }
        }

        public static string TierName(int tier) => tier switch
        {
            0 => "Sussurro",
            1 => "Diceria",
            2 => "Leggenda locale",
            3 => "Culto",
            4 => "Potenza",
            5 => "Flagello",
            _ => "Mito"
        };
    }
}
