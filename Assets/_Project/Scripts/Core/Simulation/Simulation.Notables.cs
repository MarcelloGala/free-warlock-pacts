using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Chi è un notabile: non va all'avventura, ma pesa sul suo luogo.</summary>
    public enum NotableKind
    {
        /// <summary>Signore di un castello o di un villaggio: la guarnigione lo ascolta.</summary>
        Signore,
        /// <summary>Vescovo di una città: la gente lo ascolta, l'influenza cresce.</summary>
        Vescovo,
        /// <summary>Mercante: soldi e voci, rende Potere ogni giorno.</summary>
        Mercante
    }

    /// <summary>
    /// Un notabile: persona legata a un luogo (signore, vescovo, mercante). Con un patto lavora per il suo Lord
    /// senza muoversi: non conta nella Presa, ma ogni notabile in più rende caro il successivo.
    /// </summary>
    public sealed class Notable
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Race { get; set; } = "";
        public NotableKind Kind { get; set; }
        public string RegionId { get; set; }
        /// <summary>Il Lord con cui ha il patto (null = libero).</summary>
        public string LordId { get; set; }
        /// <summary>Giorno del patto.</summary>
        public int SinceDay { get; set; }

        public string Title => Kind switch
        {
            NotableKind.Signore => "signore",
            NotableKind.Vescovo => "vescovo",
            _ => "mercante"
        };
    }

    public sealed partial class Simulation
    {
        /// <summary>I notabili del mondo: nelle capitali signore, vescovo e mercante; nelle città vescovo e mercante; nei castelli il signore; nei villaggi uno dei due.</summary>
        private void CreateNotables()
        {
            var used = new HashSet<string>(State.Heroes.Select(h => h.Name));
            foreach (var r in State.Map.Regions.OrderBy(r => r.Id))
            {
                var kinds = r.Category switch
                {
                    ZoneCategory.Capitale => new[] { NotableKind.Signore, NotableKind.Vescovo, NotableKind.Mercante },
                    ZoneCategory.Citta => new[] { NotableKind.Vescovo, NotableKind.Mercante },
                    ZoneCategory.Castello => new[] { NotableKind.Signore },
                    ZoneCategory.Villaggio => new[] { R.Chance(0.5) ? NotableKind.Signore : NotableKind.Mercante },
                    _ => new NotableKind[0]
                };
                foreach (var k in kinds)
                {
                    var person = State.HeroFactory.Create(r.Id, used);
                    used.Add(person.Name);
                    State.Notables.Add(new Notable { Id = "n" + (State.Notables.Count + 1), Name = person.Name, Race = r.Race ?? "", Kind = k, RegionId = r.Id });
                }
            }
        }

        public Notable Notable(string id) => State.Notables.FirstOrDefault(n => n.Id == id);
        public IEnumerable<Notable> NotablesOf(string lordId) => State.Notables.Where(n => n.LordId == lordId);
        public IEnumerable<Notable> NotablesAt(string regionId) => State.Notables.Where(n => n.RegionId == regionId);

        /// <summary>Prezzo di un patto con un notabile: per tipo, e cresce con quanti notabili il Lord ha già.</summary>
        public int NotableCost(Notable n, Lord lord = null)
        {
            var b = Balance.Current;
            lord ??= State.Player;
            var basePrice = Balance.At(b.notableCost, (int)n.Kind);
            if (State.Region(n.RegionId)?.Category == ZoneCategory.Capitale) basePrice += basePrice / 2;
            return basePrice + NotablesOf(lord.Id).Count() * b.notablePerOwned;
        }

        /// <summary>Che cosa fa per te, in una riga.</summary>
        public static string NotableEffect(Notable n)
        {
            var b = Balance.Current;
            return n.Kind switch
            {
                NotableKind.Signore => $"{Upkeep(n)}se il luogo è tuo la guarnigione vale +{b.notableLordDefense * 100:0}%; se no, ti apre le porte (difesa -{b.notableLordDefense * 100:0}%) e semina {b.notableLordInfluence} di influenza al giorno",
                NotableKind.Vescovo => $"{Upkeep(n)}+{b.bishopInfluence} di influenza al giorno sul luogo: a 100 si ribella e passa a te",
                _ => $"+{b.merchantIncome} Potere al giorno (+1 in città e capitali) e +{b.merchantInfluence} di influenza"
            };
        }

        private static string Upkeep(Notable n)
        {
            var u = Balance.At(Balance.Current.notableUpkeep, (int)n.Kind);
            return u > 0 ? $"costa {u} Potere al giorno; " : "";
        }

        public string PactNotable(string lordId, string notableId)
        {
            var lord = State.Lord(lordId);
            var n = Notable(notableId);
            if (lord == null || n == null) return "Non c'è.";
            if (n.LordId == lordId) return "Ha già un patto con te.";
            if (n.LordId != null) return "Ha già un patto con un altro Lord.";
            var b = Balance.Current;
            var need = Balance.At(b.tierForNotable, (int)n.Kind);
            if (lord.RenownTier < need) return $"Un {n.Title} ascolta solo un Lord di grado {need} ({TierName(need)}); sei al {lord.RenownTier}.";
            var cap = Balance.At(b.tierNotables, lord.RenownTier);
            if (NotablesOf(lord.Id).Count() >= cap) return $"Al grado {lord.RenownTier} puoi avere {cap} notabili: serve più Rinomanza.";
            var cost = NotableCost(n, lord);
            if (!lord.Spend(cost, "notabili")) return $"Servono {cost} Potere.";
            n.LordId = lordId;
            n.SinceDay = State.Day;
            var e = Emit("notabile", null, n.RegionId, lordId, $"{n.Title} {n.Name}");
            e.Extra["notabile"] = n.Name;
            e.Extra["ruolo"] = n.Title;
            return null;
        }

        /// <summary>Ogni giorno i notabili lavorano per il loro Lord.</summary>
        private void NotablesDay()
        {
            var b = Balance.Current;
            foreach (var n in State.Notables.Where(n => n.LordId != null))
            {
                var lord = State.Lord(n.LordId);
                var r = State.Region(n.RegionId);
                if (lord == null || r == null) { n.LordId = null; continue; }
                if (lord.InOblivion) continue;
                var upkeep = Balance.At(b.notableUpkeep, (int)n.Kind);
                if (upkeep > 0) lord.Spend(Math.Min(lord.Power, upkeep), "mantenimento_notabili");
                switch (n.Kind)
                {
                    case NotableKind.Mercante:
                        if (!MerchantPaused(n)) lord.Earn(b.merchantIncome + (r.Category == ZoneCategory.Citta || r.Category == ZoneCategory.Capitale ? 1 : 0), "notabili");
                        AddInfluence(r, lord.Id, b.merchantInfluence);
                        break;
                    case NotableKind.Vescovo:
                        AddInfluence(r, lord.Id, b.bishopInfluence);
                        break;
                    case NotableKind.Signore:
                        if (r.OwnerLordId != lord.Id) AddInfluence(r, lord.Id, b.notableLordInfluence);
                        break;
                }
            }
        }

        /// <summary>Influenza da un notabile: nei luoghi tuoi non serve, negli avamposti altrui cresce più piano.</summary>
        private void AddInfluence(Region r, string lordId, int amount)
        {
            if (amount <= 0 || r.OwnerLordId == lordId) return;
            var resist = r.OwnerLordId != null ? 1 + r.Fortification : 1;
            var gain = Math.Max(1, (int)Math.Round(amount * CoalitionInfluenceFactor(lordId) / resist));
            r.Influence[lordId] = Math.Min(100, r.InfluenceOf(lordId) + gain);
        }

        /// <summary>Quanto il signore del luogo cambia la difesa contro un Lord (1 = niente).</summary>
        private double NotableDefenseFactor(Region r, string attackerLordId)
        {
            var lordN = NotablesAt(r.Id).FirstOrDefault(n => n.Kind == NotableKind.Signore && n.LordId != null);
            if (lordN == null) return 1;
            var b = Balance.Current;
            if (attackerLordId != null && lordN.LordId == attackerLordId) return 1 - b.notableLordDefense;
            if (r.OwnerLordId != null && lordN.LordId == r.OwnerLordId) return 1 + b.notableLordDefense;
            return 1;
        }

        /// <summary>Chi conquista un luogo depone il signore che aveva il patto con un altro Lord.</summary>
        private void DeposeNotables(Region r, Lord conqueror)
        {
            foreach (var n in NotablesAt(r.Id).Where(n => n.Kind == NotableKind.Signore && n.LordId != null && n.LordId != conqueror.Id).ToList())
            {
                var e = Emit("deposto", null, r.Id, n.LordId, $"{n.Title} {n.Name}");
                e.Extra["notabile"] = n.Name;
                n.LordId = null;
            }
        }

        /// <summary>I Lord del computer stringono patti con i notabili dove servono: vicino ai loro Sigilli o nelle loro zone.</summary>
        private void AiNotable(Lord lord, int keep)
        {
            var seal = lord.Seals.FirstOrDefault(s => !s.Completed)?.RegionId;
            var pick = State.Notables.Where(n => n.LordId == null && lord.RenownTier >= Balance.At(Balance.Current.tierForNotable, (int)n.Kind))
                .OrderByDescending(n => State.Region(n.RegionId)?.OwnerLordId == lord.Id ? 2 : n.RegionId == seal ? 1 : 0)
                .ThenBy(n => NotableCost(n, lord)).ThenBy(n => n.Id).FirstOrDefault();
            if (pick != null && lord.Power - NotableCost(pick, lord) >= keep) PactNotable(lord.Id, pick.Id);
        }
    }
}
