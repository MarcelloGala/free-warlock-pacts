using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Un party (o un warlock da solo) a cui si può chiedere una reliquia, con l'influenza che ci hai sopra.</summary>
    public sealed class RelicCandidate
    {
        /// <summary>Id del party, o dell'eroe se è da solo.</summary>
        public string TargetId { get; set; }
        public List<Hero> Members { get; } = new List<Hero>();
        /// <summary>Il tuo warlock nel gruppo, se c'è: è lui che può rifiutare e ricevere un marchio.</summary>
        public Hero Warlock { get; set; }
        public string RegionId { get; set; }
        public int Influence { get; set; }
        public string Busy { get; set; }
    }

    public sealed partial class Simulation
    {
        /// <summary>Influenza che serve su un party per chiedergli una reliquia: cresce con il Pericolo.</summary>
        public static int RequiredInfluence(RelicQuest q) => 15 + q.Difficulty * 5;

        /// <summary>
        /// Quanta presa ha il Lord su un gruppo: il legame con un suo warlock (Devozione, Dominio, meno Diffidenza)
        /// oppure la sua Influenza nel luogo dove si trova il gruppo (100 se il luogo è suo, contato 60).
        /// </summary>
        public int GroupInfluence(string lordId, IEnumerable<Hero> members, string regionId)
        {
            var best = 0;
            foreach (var h in members.Where(h => h.Pact != null && h.Pact.LordId == lordId && !h.IsHunter))
                best = Math.Max(best, 40 + 2 * h.Pact.Devotion + 4 * h.Pact.Dominion - h.Pact.Distrust);
            var r = State.Region(regionId);
            if (r != null) best = Math.Max(best, r.OwnerLordId == lordId ? 60 : r.InfluenceOf(lordId));
            return Dice.Clamp(best, 0, 100);
        }

        /// <summary>Tutti i gruppi a cui si potrebbe chiedere una reliquia, con il motivo se ora non si può.</summary>
        public List<RelicCandidate> RelicCandidates(string lordId)
        {
            var list = new List<RelicCandidate>();
            foreach (var p in State.Parties)
            {
                var members = State.Members(p).ToList();
                if (members.Count == 0 || members.Any(h => h.IsHunter)) continue;
                // I warlock di un altro Lord non prendono ordini da te.
                if (members.Any(h => h.Pact != null && h.Pact.LordId != lordId)) continue;
                var c = new RelicCandidate { TargetId = p.Id, RegionId = members[0].RegionId };
                c.Members.AddRange(members);
                c.Warlock = members.FirstOrDefault(h => h.Pact?.LordId == lordId);
                c.Influence = GroupInfluence(lordId, members, c.RegionId);
                if (p.State == PartyState.Battaglia || p.State == PartyState.Fermo || p.Special != SpecialFight.Nessuno) c.Busy = "sta combattendo";
                else if (p.Mission == MissionType.Reliquia || p.Mission == MissionType.Assedio || p.Mission == MissionType.Consegna || p.Mission == MissionType.Rito)
                    c.Busy = "è già in missione per te";
                list.Add(c);
            }
            foreach (var h in State.WarlocksOf(lordId).Where(h => h.PartyId == null))
            {
                var c = new RelicCandidate { TargetId = h.Id, RegionId = h.RegionId, Warlock = h };
                c.Members.Add(h);
                c.Influence = GroupInfluence(lordId, c.Members, h.RegionId);
                if (!h.CanFight) c.Busy = "non è in condizione di combattere";
                list.Add(c);
            }
            return list.OrderByDescending(c => c.Influence).ToList();
        }

        public double RequestRefusalChance(RelicCandidate c, RelicQuest q)
        {
            if (c.Warlock != null) return RefusalChance(c.Warlock, q);
            return Math.Max(0.05, Math.Min(0.9, 0.35 - (c.Influence - RequiredInfluence(q)) / 100.0));
        }

        public int RequestCost(RelicCandidate c, RelicQuest q) => ForceCost(q, c.Warlock);

        /// <summary>
        /// Chiede una reliquia a un party (o a un tuo warlock da solo), ovunque sia. Serve abbastanza influenza.
        /// Il tuo warlock può rifiutare (marchio o perdono); un party senza patto può solo dire di no.
        /// </summary>
        public ForceResult RequestRelic(string questId, string targetId, Lord lord = null)
        {
            lord ??= State.Player;
            var q = State.RelicQuest(questId);
            if (q == null || q.Completed) return new ForceResult { Error = "Questa reliquia è già stata presa." };
            if (State.Parties.Any(p => p.RelicQuestId == q.Id)) return new ForceResult { Error = "Qualcuno ci sta già provando." };
            var c = RelicCandidates(lord.Id).FirstOrDefault(x => x.TargetId == targetId);
            if (c == null) return new ForceResult { Error = "Quel gruppo non prende ordini da te." };
            if (c.Busy != null) return new ForceResult { Error = $"Adesso no: {c.Busy}." };
            var need = RequiredInfluence(q);
            if (c.Influence < need) return new ForceResult { Error = $"Serve influenza {need} su di loro (ne hai {c.Influence})." };
            var cost = RequestCost(c, q);
            if (!lord.Spend(cost, "reliquia_imposta")) return new ForceResult { Error = $"Servono {cost} Potere." };

            if (R.Chance(RequestRefusalChance(c, q)))
            {
                if (c.Warlock != null) return Refuse(c.Warlock, q, lord);
                var line = R.Pick(HiredRefuseLines);
                var e = Emit("rifiuto", new[] { c.Members[0] }, c.RegionId, lord.Id, q.Name);
                e.Extra["battuta"] = line;
                return new ForceResult { Refused = true, Line = line };
            }

            var speaker = c.Warlock ?? c.Members[0];
            var accept = c.Warlock != null ? R.Pick(AcceptLines[c.Warlock.Attitude]) : R.Pick(HiredAcceptLines);
            c.Warlock?.AddStress(1 + q.Difficulty / 3);
            SendToRelic(c, q, lord);
            var ok = Emit("sfida", new[] { speaker }, c.RegionId, lord.Id, q.Name);
            ok.Extra["battuta"] = accept;
            return new ForceResult { Line = accept };
        }

        private void SendToRelic(RelicCandidate c, RelicQuest q, Lord lord)
        {
            var party = State.Party(c.TargetId);
            if (party == null)
            {
                var locals = State.Alive.Where(h => h != c.Warlock && h.RegionId == c.RegionId && h.PartyId == null && !h.IsWarlock && !h.IsCommoner && !h.IsHunter && h.CanFight).Take(2).ToList();
                var members = new List<Hero> { c.Warlock };
                members.AddRange(locals);
                party = CreateParty(members, q.RegionId, MissionType.Reliquia, $"conquistare {q.Name}", lord.Id);
            }
            else
            {
                party.AddLog($"{c.Members[0].FirstName} legge un messaggio arrivato dal nulla. «Cambio di programma.»");
                party.Mission = MissionType.Reliquia;
                party.MissionText = $"conquistare {q.Name}";
                party.LordId = lord.Id;
                party.TargetRegionId = q.RegionId;
                party.Path = State.Map.Path(c.RegionId, q.RegionId);
                if (party.Path.Count == 0) party.Path = new List<string> { c.RegionId };
                party.Segment = 0;
                party.EncountersDone = 0;
                party.SealId = null;
                party.State = PartyState.Viaggio;
            }
            party.RelicQuestId = q.Id;
            party.EncountersTotal = 1;
            party.Danger = q.Difficulty;
            party.ExpectedEnemy = MonsterTemplate.ById(q.Guardians.FirstOrDefault() ?? "")?.Name ?? MonsterTemplate.All[MonsterTemplate.TierFor(q.Difficulty)].Name;
            party.AddLog($"Sfida della reliquia: {q.Name}. Pericolo {q.Difficulty}, livello consigliato {RecommendedLevel(q.Difficulty)}.");
        }

        /// <summary>Un party senza tuoi warlock ha vinto una reliquia per te: arriva a te come può.</summary>
        private void ItemWithoutHolder(RelicItem item, Lord lord)
        {
            item.LordId = lord.Id;
            var best = State.WarlocksOf(lord.Id).Where(h => h.CanFight).OrderByDescending(h => h.Level).FirstOrDefault();
            var ruin = State.Map.Regions.FirstOrDefault(r => CanGuardAt(lord.Id, r));
            switch (item.Kind)
            {
                case RelicItemKind.DaRiportare:
                    item.State = RelicItemState.Portata;
                    CompleteDelivery(item, State.RelicQuest(item.QuestId).RegionId);
                    return;
                case RelicItemKind.DaCustodire when ruin != null:
                    item.State = RelicItemState.Portata;
                    PlaceItem(item, ruin);
                    return;
            }
            if (best != null) TakeItem(item, best);
            else
            {
                // Nessuno a cui darla: torna al suo posto.
                item.LordId = null;
                var q = State.RelicQuest(item.QuestId);
                q.Completed = false;
                q.CompletedByLordId = null;
            }
        }

        private static readonly string[] HiredRefuseLines =
        {
            "Una voce nella testa ci chiede di andare a morire? No, grazie.", "Il messaggio era anonimo. Lo abbiamo usato per accendere il fuoco.",
            "Non lavoriamo per chi non si fa vedere in faccia."
        };

        private static readonly string[] HiredAcceptLines =
        {
            "Una voce dice che c'è un tesoro. Le voci non mentono mai, giusto?", "Paga bene, chiunque tu sia.", "Va bene, ma il bottino lo dividiamo noi."
        };
    }
}
