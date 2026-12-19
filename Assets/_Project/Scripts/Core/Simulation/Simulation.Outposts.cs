using System;
using System.Linq;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>
    /// Spese del tardo gioco: potenziare gli avamposti (le zone che possiedi) e il prezzo del Rito Finale,
    /// con la possibilità di respingere i Cacciatori mentre il Rito è in corso. Valgono per tutti i Lord.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Prezzo del prossimo livello di un avamposto, o -1 se è già al massimo.</summary>
        public int OutpostCost(Region r)
        {
            var b = Balance.Current;
            if (r == null || r.Fortification >= b.outpostMaxLevel) return -1;
            return Balance.At(b.outpostCost, (int)r.Category) * (r.Fortification + 1);
        }

        public string Fortify(string lordId, string regionId)
        {
            var lord = State.Lord(lordId);
            var r = State.Region(regionId);
            if (lord == null || r == null) return "Luogo sconosciuto.";
            if (r.OwnerLordId != lord.Id) return "Non è un tuo avamposto.";
            if (SiegeAt(r.Id) != null) return "Sotto assedio non si costruisce.";
            var cost = OutpostCost(r);
            if (cost < 0) return "È già potenziato al massimo.";
            if (!lord.Spend(cost, "avamposti")) return $"Servono {cost} Potere.";
            r.Fortification++;
            // I nuovi difensori arrivano subito.
            r.Garrison = Math.Max(Garrison(r), BaseGarrison(r));
            var e = Emit("avamposto", null, r.Id, lord.Id, $"livello {r.Fortification}");
            e.Extra["luogo"] = CategoryName(r.Category);
            return null;
        }

        /// <summary>I Lord del computer potenziano gli avamposti che rendono di più, con il Potere che avanza.</summary>
        private void AiFortify(Lord lord, int keep)
        {
            // Non si lega a mura che non può mantenere: il mantenimento degli avamposti resta sotto un terzo della rendita delle zone.
            var zoneIncome = State.Map.Regions.Where(r => r.OwnerLordId == lord.Id).Sum(ZoneIncome);
            if ((OutpostUpkeep(lord) + Balance.Current.outpostUpkeep) * 3 > zoneIncome) return;
            var zone = State.Map.Regions.Where(r => r.OwnerLordId == lord.Id && SiegeAt(r.Id) == null && OutpostCost(r) > 0)
                .OrderByDescending(ZoneIncome).ThenBy(r => r.Fortification).ThenBy(r => r.Id).FirstOrDefault();
            if (zone != null && lord.Power - OutpostCost(zone) >= keep) Fortify(lord.Id, zone.Id);
        }

        // ------------------------------------------------------------------ Rito Finale

        public int RitualCost(Lord lord) => Balance.Current.ritualCost;

        /// <summary>Prezzo per respingere la prossima compagnia di Cacciatori durante il Rito.</summary>
        public int WardCost => Balance.Current.ritualWardCost + State.RitualWards * Balance.Current.ritualWardStep;

        /// <summary>Le compagnie di Cacciatori in marcia contro chi celebra il Rito.</summary>
        public System.Collections.Generic.List<Party> RitualHunters()
        {
            if (!State.Ritual.HasValue) return new System.Collections.Generic.List<Party>();
            var party = State.Party(State.Ritual.Value.partyId);
            var celebrant = party == null ? null : State.Standing(party).FirstOrDefault();
            return State.Parties.Where(p => p.Mission == MissionType.Cacciatori && celebrant != null && p.TargetHeroId == celebrant.Id).ToList();
        }

        /// <summary>Spendi Potere per disperdere una compagnia di Cacciatori che va contro il tuo Rito.</summary>
        public string WardRitual(string lordId)
        {
            var lord = State.Lord(lordId);
            if (lord == null || !State.Ritual.HasValue || State.Ritual.Value.lordId != lordId) return "Non stai celebrando il Rito.";
            var hunt = RitualHunters().FirstOrDefault(p => p.State != PartyState.Battaglia);
            if (hunt == null) return "Nessun Cacciatore in marcia.";
            var cost = WardCost;
            if (!lord.Spend(cost, "rito")) return $"Servono {cost} Potere.";
            State.RitualWards++;
            var leader = State.Members(hunt).FirstOrDefault();
            Emit("velo", leader != null ? new[] { leader } : null, leader?.RegionId, lord.Id, "i Cacciatori si perdono nella nebbia");
            Disband(hunt, "respinti dal Rito");
            return null;
        }
    }
}
