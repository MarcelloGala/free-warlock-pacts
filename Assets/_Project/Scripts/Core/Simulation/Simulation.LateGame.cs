using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Le grandi azioni del Lord sul mondo.</summary>
    public enum WorkKind
    {
        /// <summary>Le difese di una regione crollano contro di te per qualche giorno.</summary>
        Eclissi,
        /// <summary>Influenza in tutti i luoghi abitati di un regno.</summary>
        Sogno,
        /// <summary>Svela le trame dei rivali in corso.</summary>
        Profezia,
        /// <summary>Le zone di un Lord rivale rendono la metà per qualche giorno.</summary>
        Carestia
    }

    /// <summary>Un'Opera in corso (Eclissi, Carestia).</summary>
    public sealed class ActiveWork
    {
        public WorkKind Kind { get; set; }
        public string LordId { get; set; }
        /// <summary>Regione (Eclissi) o Lord colpito (Carestia).</summary>
        public string TargetId { get; set; }
        public int UntilDay { get; set; }
    }

    /// <summary>La coalizione dei regni contro un Lord diventato troppo grande.</summary>
    public sealed class Coalition
    {
        public string LordId { get; set; }
        public int SinceDay { get; set; }
        public int NextCrusadeDay { get; set; }
        public int Crusades { get; set; }
    }

    /// <summary>
    /// Tardo gioco: le Opere del Lord, i favori dei notabili e il mondo che reagisce ai Lord troppo grandi.
    /// Valgono per tutti i Lord, rivali compresi.
    /// </summary>
    public sealed partial class Simulation
    {
        // ------------------------------------------------------------------ Opere del Lord

        public static string WorkName(WorkKind k) => k switch
        {
            WorkKind.Eclissi => "Eclissi",
            WorkKind.Sogno => "Sogno collettivo",
            WorkKind.Profezia => "Profezia",
            _ => "Carestia"
        };

        public static string WorkText(WorkKind k)
        {
            var b = Balance.Current;
            return k switch
            {
                WorkKind.Eclissi => $"Il sole si spegne su una regione: per {b.eclipseDays} giorni le sue difese contro di te valgono la metà.",
                WorkKind.Sogno => $"Tutto un regno sogna di te: +{b.dreamInfluence} Influenza in ogni suo luogo abitato.",
                WorkKind.Profezia => "Un veggente parla nel sonno: svela tutte le trame dei rivali in corso.",
                _ => $"I raccolti di un Lord rivale marciscono: per {b.famineDays} giorni le sue zone rendono la metà."
            };
        }

        public int WorkCost(WorkKind k) => Balance.At(Balance.Current.workCost, (int)k);

        /// <summary>Giorno da cui il Lord può compiere la prossima Opera (una alla volta).</summary>
        public int WorkReadyDay(Lord lord) => State.Cooldowns.TryGetValue("opera:" + lord.Id, out var d) ? d : 0;

        public string WorkError(Lord lord, WorkKind k)
        {
            var b = Balance.Current;
            if (lord.RenownTier < b.workMinTier) return $"Le Opere si sbloccano al grado {b.workMinTier} ({TierName(b.workMinTier)}).";
            if (State.Day < WorkReadyDay(lord)) return $"La prossima Opera dal giorno {WorkReadyDay(lord)}.";
            if (lord.Power < WorkCost(k)) return $"Servono {WorkCost(k)} Potere.";
            return null;
        }

        /// <summary>Compie un'Opera. target: regione (Eclissi, Sogno: il regno di quella regione), Lord (Carestia), niente (Profezia).</summary>
        public string DoWork(string lordId, WorkKind k, string target)
        {
            var lord = State.Lord(lordId);
            if (lord == null) return "Lord sconosciuto.";
            var err = WorkError(lord, k);
            if (err != null) return err;
            var b = Balance.Current;
            switch (k)
            {
                case WorkKind.Eclissi:
                {
                    var r = State.Region(target);
                    if (r == null) return "Luogo sconosciuto.";
                    if (r.OwnerLordId == lord.Id) return "È già tua.";
                    lord.Spend(WorkCost(k), "opere");
                    State.Works.Add(new ActiveWork { Kind = k, LordId = lord.Id, TargetId = r.Id, UntilDay = State.Day + b.eclipseDays });
                    Emit("eclissi", null, r.Id, lord.Id);
                    break;
                }
                case WorkKind.Sogno:
                {
                    var r = State.Region(target);
                    if (r == null) return "Scegli un luogo di un regno.";
                    var places = State.Map.Regions.Where(x => x.KingdomId == r.KingdomId && x.Inhabited && x.OwnerLordId != lord.Id).ToList();
                    if (places.Count == 0) return "In quel regno non c'è nessuno da far sognare.";
                    lord.Spend(WorkCost(k), "opere");
                    foreach (var x in places) AddInfluence(x, lord.Id, b.dreamInfluence);
                    Emit("sogno", null, r.Id, lord.Id);
                    break;
                }
                case WorkKind.Profezia:
                {
                    lord.Spend(WorkCost(k), "opere");
                    var found = 0;
                    foreach (var s in State.Schemes.Where(s => !s.Done && !s.Discovered && s.LordId != lord.Id))
                    {
                        s.Discovered = true;
                        s.DiscoveredBy = "profezia";
                        s.DiscoveredDay = State.Day;
                        found++;
                    }
                    Emit("profezia", null, null, lord.Id, found == 0 ? "nessuna trama in corso" : $"{found} trame svelate");
                    break;
                }
                case WorkKind.Carestia:
                {
                    var victim = State.Lord(target);
                    if (victim == null || victim == lord || victim.InOblivion) return "Scegli un Lord rivale.";
                    lord.Spend(WorkCost(k), "opere");
                    State.Works.Add(new ActiveWork { Kind = k, LordId = lord.Id, TargetId = victim.Id, UntilDay = State.Day + b.famineDays });
                    Emit("carestia", null, null, lord.Id, victim.Name);
                    break;
                }
            }
            State.Cooldowns["opera:" + lord.Id] = State.Day + b.workCooldown;
            return null;
        }

        /// <summary>Un'Eclissi di <paramref name="attackerLordId"/> sulla regione dimezza la sua difesa contro di lui.</summary>
        private double EclipseFactor(Region r, string attackerLordId) =>
            attackerLordId != null && State.Works.Any(w => w.Kind == WorkKind.Eclissi && w.TargetId == r.Id && w.LordId == attackerLordId)
                ? 1 - Balance.Current.eclipseDefense : 1;

        /// <summary>Le zone di un Lord colpito dalla Carestia rendono meno.</summary>
        private double FamineFactor(Lord owner) =>
            State.Works.Any(w => w.Kind == WorkKind.Carestia && w.TargetId == owner.Id) ? Balance.Current.famineFactor : 1;

        public bool UnderFamine(Lord lord) => State.Works.Any(w => w.Kind == WorkKind.Carestia && w.TargetId == lord.Id);
        public IEnumerable<ActiveWork> EclipsesBy(string lordId) => State.Works.Where(w => w.Kind == WorkKind.Eclissi && w.LordId == lordId);

        // ------------------------------------------------------------------ favori dei notabili

        public static string FavorName(NotableKind k) => k switch
        {
            NotableKind.Signore => "Leva di uomini",
            NotableKind.Vescovo => "Crociata",
            _ => "Finanzia l'assedio"
        };

        public static string FavorText(NotableKind k)
        {
            var b = Balance.Current;
            return k switch
            {
                NotableKind.Signore => $"I suoi uomini si uniscono al tuo assedio nel suo regno: +{b.favorLevy} Forza.",
                NotableKind.Vescovo => "Bandisce una crociata contro un Lord rivale: nel suo regno le zone di quel Lord perdono metà della guarnigione e lui perde Influenza.",
                _ => $"Paga macchine d'assedio per il tuo assedio in corso (+{b.favorFinance} attrezzatura). Per {b.favorMerchantPause} giorni non ti versa la sua rendita."
            };
        }

        public int FavorCost(NotableKind k) => Balance.At(Balance.Current.favorCost, (int)k);

        public int FavorReadyDay(Notable n) => State.Cooldowns.TryGetValue("favore:" + n.Id, out var d) ? d : 0;

        /// <summary>Chiede il favore a un tuo notabile. target: l'assedio (signore, mercante) o il Lord da colpire (vescovo).</summary>
        public string AskFavor(string lordId, string notableId, string target)
        {
            var lord = State.Lord(lordId);
            var n = State.Notables.FirstOrDefault(x => x.Id == notableId);
            if (lord == null || n == null || n.LordId != lord.Id) return "Non è un tuo notabile.";
            if (State.Day < FavorReadyDay(n)) return $"Ti ha già aiutato: di nuovo dal giorno {FavorReadyDay(n)}.";
            var cost = FavorCost(n.Kind);
            if (lord.Power < cost) return $"Servono {cost} Potere.";
            var b = Balance.Current;
            var home = State.Region(n.RegionId);
            switch (n.Kind)
            {
                case NotableKind.Signore:
                {
                    var s = State.Sieges.FirstOrDefault(x => x.Id == target && x.LordId == lord.Id);
                    if (s == null) return "Serve un tuo assedio in corso.";
                    if (State.Region(s.RegionId)?.KingdomId != home?.KingdomId) return "I suoi uomini combattono solo nel suo regno.";
                    s.Levy += b.favorLevy;
                    break;
                }
                case NotableKind.Mercante:
                {
                    var s = State.Sieges.FirstOrDefault(x => x.Id == target && x.LordId == lord.Id);
                    if (s == null) return "Serve un tuo assedio in corso.";
                    s.Equipment += b.favorFinance;
                    State.Cooldowns["pausa:" + n.Id] = State.Day + b.favorMerchantPause;
                    break;
                }
                case NotableKind.Vescovo:
                {
                    var victim = State.Lord(target);
                    if (victim == null || victim == lord) return "Scegli un Lord rivale.";
                    var zones = State.Map.Regions.Where(r => r.KingdomId == home?.KingdomId).ToList();
                    if (!zones.Any(r => r.OwnerLordId == victim.Id || r.InfluenceOf(victim.Id) > 0)) return $"{victim.Name} non ha niente nel regno del vescovo.";
                    foreach (var r in zones)
                    {
                        if (r.OwnerLordId == victim.Id) r.Garrison = Math.Max(1, Garrison(r) / 2);
                        if (r.InfluenceOf(victim.Id) > 0) r.Influence[victim.Id] = Math.Max(0, r.InfluenceOf(victim.Id) - b.favorCrusadeInfluence);
                    }
                    Emit("crociata", null, n.RegionId, lord.Id, victim.Name);
                    break;
                }
            }
            if (cost > 0) lord.Spend(cost, "favori");
            State.Cooldowns["favore:" + n.Id] = State.Day + b.favorCooldown;
            return null;
        }

        /// <summary>Il mercante che ha finanziato un assedio non versa la rendita per qualche giorno.</summary>
        private bool MerchantPaused(Notable n) => State.Cooldowns.TryGetValue("pausa:" + n.Id, out var d) && State.Day < d;

        // ------------------------------------------------------------------ il mondo reagisce

        public Coalition CoalitionAgainst(string lordId) => State.Coalitions.FirstOrDefault(c => c.LordId == lordId);

        /// <summary>Quante zone fanno scattare la coalizione dei regni.</summary>
        public static int CoalitionThreshold => Balance.Current.coalitionZones;

        /// <summary>Forza della prossima crociata dei regni contro il Lord.</summary>
        public int CrusadeStrength(Lord lord) =>
            Balance.Current.coalitionBase + Balance.Current.coalitionPerZone * OwnedZones(lord);

        private void WorldReacts(int day)
        {
            var b = Balance.Current;
            State.Works.RemoveAll(w => w.UntilDay <= day);
            foreach (var lord in State.Lords.ToList())
            {
                var zones = OwnedZones(lord);
                var c = CoalitionAgainst(lord.Id);
                if (c == null)
                {
                    if (zones < b.coalitionZones || lord.InOblivion) continue;
                    c = new Coalition { LordId = lord.Id, SinceDay = day, NextCrusadeDay = day + b.coalitionEvery };
                    State.Coalitions.Add(c);
                    Emit("coalizione", null, null, lord.Id);
                    continue;
                }
                if (zones < b.coalitionZones - 1 || lord.InOblivion)
                {
                    State.Coalitions.Remove(c);
                    Emit("coalizione_sciolta", null, null, lord.Id);
                    continue;
                }
                if (day < c.NextCrusadeDay) continue;
                c.NextCrusadeDay = day + b.coalitionEvery;
                c.Crusades++;
                var target = State.Map.Regions.Where(r => r.OwnerLordId == lord.Id && SiegeAt(r.Id) == null)
                    .OrderBy(r => Defense(r, null)).ThenBy(r => r.Id).FirstOrDefault();
                if (target == null) continue;
                var attack = CrusadeStrength(lord);
                var defense = Defense(target, null);
                if (R.Chance(WinChance(defense, attack)))
                {
                    target.Garrison = Math.Max(1, (int)(Garrison(target) * 0.7));
                    GainRenown(lord, b.renownCrusadeRepelled, "crociata respinta");
                    Emit("crociata_respinta", null, target.Id, lord.Id);
                }
                else
                {
                    State.Summons.RemoveAll(m => m.Task == SummonTask.Guardia && m.RegionId == target.Id);
                    target.OwnerLordId = null;
                    target.Fortification = 0;
                    target.Garrison = Math.Max(1, BaseGarrison(target) / 2);
                    target.Influence.Remove(lord.Id);
                    Emit("crociata_vinta", null, target.Id, lord.Id);
                }
            }
        }

        /// <summary>Sotto coalizione, le città chiudono le porte: l'influenza cresce la metà.</summary>
        private double CoalitionInfluenceFactor(string lordId) =>
            lordId != null && CoalitionAgainst(lordId) != null ? Balance.Current.coalitionInfluence : 1;

        // ------------------------------------------------------------------ IA

        /// <summary>Le IA usano Opere e favori con le stesse regole del giocatore.</summary>
        private void AiLateGame(Lord lord, int reserve)
        {
            var b = Balance.Current;
            // Favori: con un assedio in corso chiedono aiuto a signori e mercanti; i vescovi colpiscono il Lord più grande.
            var siege = State.Sieges.FirstOrDefault(s => s.LordId == lord.Id);
            foreach (var n in State.Notables.Where(n => n.LordId == lord.Id && State.Day >= FavorReadyDay(n)).ToList())
            {
                if (lord.Power - FavorCost(n.Kind) < reserve / 2) break;
                if (n.Kind == NotableKind.Vescovo)
                {
                    var kingdom = State.Region(n.RegionId)?.KingdomId;
                    var victim = State.Lords.Where(l => l != lord && !l.InOblivion)
                        .Select(l => (l, n: State.Map.Regions.Count(r => r.KingdomId == kingdom && r.OwnerLordId == l.Id)))
                        .Where(x => x.n > 0).OrderByDescending(x => x.n).ThenBy(x => x.l.Id).Select(x => x.l).FirstOrDefault();
                    if (victim != null) AskFavor(lord.Id, n.Id, victim.Id);
                }
                else if (siege != null) AskFavor(lord.Id, n.Id, siege.Id);
            }

            if (lord.RenownTier < b.workMinTier || State.Day < WorkReadyDay(lord)) return;
            // Carestia contro il Lord con più zone, se ne ha almeno 3.
            var big = State.Lords.Where(l => l != lord && !l.InOblivion && !UnderFamine(l)).OrderByDescending(OwnedZones).ThenBy(l => l.Id).FirstOrDefault();
            if (big != null && OwnedZones(big) >= 3 && lord.Power - WorkCost(WorkKind.Carestia) >= reserve)
            {
                DoWork(lord.Id, WorkKind.Carestia, big.Id);
                return;
            }
            // Eclissi sul proprio assedio.
            if (siege != null && lord.Power - WorkCost(WorkKind.Eclissi) >= reserve && !EclipsesBy(lord.Id).Any(w => w.TargetId == siege.RegionId))
            {
                DoWork(lord.Id, WorkKind.Eclissi, siege.RegionId);
                return;
            }
            // Sogno nel regno dove ha più influenza.
            if (lord.Power - WorkCost(WorkKind.Sogno) >= reserve * 2)
            {
                var r = State.Map.Regions.Where(x => x.Inhabited && x.OwnerLordId != lord.Id)
                    .OrderByDescending(x => x.InfluenceOf(lord.Id)).ThenBy(x => x.Id).FirstOrDefault();
                if (r != null) DoWork(lord.Id, WorkKind.Sogno, r.Id);
            }
        }
    }
}
