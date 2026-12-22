using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    public sealed partial class Simulation
    {
        public const int HuntCooldownDays = 15;
        public const int ClashCooldownDays = 10;
        public const int AllianceDays = 30;
        public const int RitualDays = 10;
        public const int OblivionDays = 30;

        // ------------------------------------------------------------------ Minaccia

        /// <summary>Minaccia: Sigilli completati + livello dei 3 warlock migliori.</summary>
        public int ThreatScore(Lord lord) =>
            lord.SealsCompleted * 10 + (lord.Ascendant ? 15 : 0) + State.WarlocksOf(lord.Id).Select(h => h.Level).OrderByDescending(l => l).Take(3).Sum();

        public ThreatLevel ThreatLevelOf(Lord lord)
        {
            var active = State.Lords.Where(l => !l.InOblivion).ToList();
            if (lord.InOblivion || active.Count < 2) return ThreatLevel.Normale;
            var avg = active.Average(l => (double)ThreatScore(l));
            if (avg <= 0) return ThreatLevel.Normale;
            var ratio = ThreatScore(lord) / avg;
            return ratio >= 2 ? ThreatLevel.Braccato : ratio >= 1.5 ? ThreatLevel.Ostacolato : ratio >= 1.25 ? ThreatLevel.Osservato : ThreatLevel.Normale;
        }

        // ------------------------------------------------------------------ Sigilli e Rito

        private void SealProgress()
        {
            foreach (var lord in State.Lords.Where(l => !l.InOblivion))
            {
                foreach (var seal in lord.Seals.Where(s => !s.Completed))
                {
                    var present = State.WarlocksOf(lord.Id).FirstOrDefault(h => h.RegionId == seal.RegionId && seal.Qualifies(h)
                        && (h.PartyId == null || State.Party(h.PartyId)?.State == PartyState.Presidio));
                    if (present == null) continue;
                    if (++seal.Progress < SealQuest.DaysToComplete) continue;

                    seal.Completed = true;
                    lord.Earn(Balance.Current.sealReward, "sigillo");
                    GainRenown(lord, Balance.Current.renownSeal, "Sigillo");
                    if (Balance.Current.xpSeal > 0) GainXp(present, Balance.Current.xpSeal);
                    var region = State.Region(seal.RegionId);
                    region.Threat = Dice.Clamp(region.Threat + 20, 0, 100);
                    Emit("sigillo", new[] { present }, seal.RegionId, lord.Id, seal.Name);
                    OfferBoons(lord, "Sigillo: " + seal.Name);
                    if (lord.IsPlayer) GrudgeAgainstPlayer(10);
                    var party = State.Party(present.PartyId);
                    if (party != null && party.Mission == MissionType.Sigillo && party.SealId == seal.Id) Disband(party, "sigillo");
                    // I Sigilli contesi spariscono per i rivali che li volevano nella stessa città? No: restano, il conflitto è voluto.
                }
            }
        }

        private void CheckRitual(int day)
        {
            if (State.Ritual.HasValue)
            {
                var (lordId, partyId, endDay) = State.Ritual.Value;
                var lord = State.Lord(lordId);
                var party = State.Party(partyId);
                var celebrant = party == null ? null : State.Standing(party).FirstOrDefault();
                if (celebrant == null)
                {
                    State.Ritual = null;
                    // Il Rito fallito costa un Sigillo: va riconquistato.
                    var lost = lord.Seals.LastOrDefault(s => s.Completed);
                    if (lost != null) { lost.Completed = false; lost.Progress = 0; }
                    Emit("scontro", null, party?.TargetRegionId, lordId, $"il Rito di {lord.Name} è stato spezzato");
                    return;
                }
                if (day >= endDay) EndEra(lord);
                return;
            }

            // Con 5 Sigilli il Rito parte appena il Lord ha il Potere per pagarlo.
            var ready = State.Lords.FirstOrDefault(l => !l.InOblivion && l.DesignComplete && l.Power >= RitualCost(l) && l.RenownTier >= Balance.Current.ritualMinTier);
            if (ready == null) return;
            // Il celebrante: il warlock più forte libero, o richiamato da un'avventura (non da uno scontro o da un'altra missione).
            var best = State.WarlocksOf(ready.Id).Where(h => h.CanFight && (h.PartyId == null || IsOnAdventure(h)))
                .OrderByDescending(h => h.Level).FirstOrDefault();
            if (best == null) return;
            var old = State.Party(best.PartyId);
            if (old != null)
            {
                old.MemberIds.Remove(best.Id);
                best.PartyId = null;
                old.AddLog($"{best.Name} sente il richiamo del Rito e se ne va.");
                // In Racconto una compagnia senza warlock si scioglie.
                if (!State.Members(old).Any() || (State.Story && !State.Members(old).Any(h => h.IsWarlock))) Disband(old, "sciolta");
            }
            var place = ready.Seals.Last().RegionId;
            ready.Spend(RitualCost(ready), "rito");
            State.RitualWards = 0;
            var p = CreateParty(new[] { best }, place, MissionType.Rito, "celebrare il Rito Finale", ready.Id);
            State.Ritual = (ready.Id, p.Id, day + RitualDays + State.Map.Path(best.RegionId, place).Count * 2);
            Emit("rito", new[] { best }, place, ready.Id);
            // Tutti i rivali gli mandano contro i loro Cacciatori.
            foreach (var other in State.Lords.Where(l => l != ready && !l.InOblivion)) SendHunters(other, best, force: true);
        }

        private bool IsOnAdventure(Hero h)
        {
            var p = State.Party(h.PartyId);
            return p != null && p.Mission == MissionType.Avventura && p.State != PartyState.Battaglia && p.State != PartyState.Fermo;
        }

        private void EndEra(Lord winner)
        {
            State.Ritual = null;
            Emit("era", null, null, winner.Id);
            State.Era++;
            foreach (var lord in State.Lords)
            {
                lord.Ascendant = lord == winner;
                if (lord == winner) GainRenown(lord, Balance.Current.renownEra, "Era vinta");
                if (lord != winner) lord.Scars++;
                if (lord.IsPlayer) lord.Essence += lord == winner ? 10 : 3;
                lord.ResetEra();
            }
            foreach (var p in State.Parties.Where(p => p.Mission == MissionType.Rito).ToList()) Disband(p, "rito compiuto");
        }

        // ------------------------------------------------------------------ Oblio

        private void CheckOblivion(int day)
        {
            foreach (var lord in State.Lords)
            {
                if (lord.InOblivion)
                {
                    if (day < lord.OblivionUntilDay) continue;
                    lord.InOblivion = false;
                    lord.Power = 30;
                    Emit("ritorno", null, null, lord.Id);
                    continue;
                }
                if (State.WarlocksOf(lord.Id).Any() || lord.Power >= OfferCost(null, lord)) continue;

                lord.Scars++;
                Emit("oblio", null, null, lord.Id);
                // Cadere nell'Oblio costa l'ultimo Sigillo compiuto, non tutto il Disegno: vale per tutti i Lord.
                var lost = lord.Seals.LastOrDefault(s => s.Completed);
                if (lost != null) { lost.Completed = false; lost.Progress = 0; lost.Paid = false; }
                if (lord.IsPlayer)
                {
                    // Il giocatore non resta fermo un mese: torna subito, più debole.
                    lord.Power = 15;
                    Emit("ritorno", null, null, lord.Id);
                }
                else
                {
                    lord.InOblivion = true;
                    lord.OblivionUntilDay = day + OblivionDays;
                }
            }
        }

        /// <summary>Se un Lord ha più patti della sua Presa, il patto con meno Devozione si sfilaccia.</summary>
        private void FrayCheck()
        {
            foreach (var lord in State.Lords)
            {
                var warlocks = State.WarlocksOf(lord.Id).OrderBy(h => h.Pact.Devotion).ToList();
                var excess = warlocks.Count - lord.Grip;
                for (var i = 0; i < warlocks.Count; i++)
                {
                    var shouldFray = i < excess;
                    var bond = warlocks[i].Pact;
                    if (shouldFray && !bond.Frayed) bond.AddDistrust(5);
                    bond.Frayed = shouldFray;
                }
            }
        }

        // ------------------------------------------------------------------ IA dei Lord

        private void LordsAct(int day)
        {
            foreach (var lord in State.Rivals.Where(l => !l.InOblivion).ToList())
            {
                PursueSeal(lord);
                if (State.Ritual.HasValue && State.Ritual.Value.lordId == lord.Id)
                {
                    // Durante il suo Rito spende tutto per respingere i Cacciatori.
                    if (lord.Power >= WardCost) WardRitual(lord.Id);
                    continue;
                }
                // I patti con nuovi warlock non si fermano mai: senza warlock un Lord non fa niente.
                if (State.WarlocksOf(lord.Id).Count() < lord.Grip && lord.Power >= OfferCost(null, lord) + 5 && (lord.Power >= 3 * OfferCost(null, lord) || R.Chance(0.3))) AiNewPact(lord);
                // Con 5 Sigilli mette da parte il prezzo del Rito, e spende solo quello che avanza.
                if (lord.DesignComplete && lord.Power < RitualCost(lord) + Balance.Current.rivalGuardAbove) continue;
                GuardWithSurplus(lord);
                AiFortify(lord, Balance.Current.rivalGuardAbove);
                AiEscort(lord, Balance.Current.escortReserve);
                if (day % 5 == 0) AiNotable(lord, Balance.Current.rivalGuardAbove / 2);
                if (day % 5 == 2) AiLateGame(lord, Balance.Current.rivalGuardAbove);
            }

            // Bilanciamento dinamico: vale per tutti, giocatore compreso.
            foreach (var lord in State.Lords.Where(l => !l.InOblivion).ToList())
            {
                var level = ThreatLevelOf(lord);
                if (level >= ThreatLevel.Osservato) Tempt(lord);
                if (level >= ThreatLevel.Ostacolato)
                {
                    var nemesis = State.Lord(lord.NemesisId);
                    var target = State.WarlocksOf(lord.Id).Where(h => h.CanFight).OrderByDescending(h => h.Level).FirstOrDefault();
                    if (nemesis != null && !nemesis.InOblivion && target != null) SendHunters(nemesis, target);
                }
                if (level == ThreatLevel.Braccato) FormAlliance(lord, day);
            }

            // Le alleanze scadono.
            foreach (var lord in State.Lords)
                foreach (var k in lord.Alliances.Where(kv => kv.Value <= day).Select(kv => kv.Key).ToList())
                    lord.Alliances.Remove(k);

            // Tentazioni spontanee: Diffidenza 10+.
            foreach (var h in State.Alive.Where(h => h.IsWarlock && !h.IsHunter && h.Pact.AttractsTemptations && R.Chance(0.05)).ToList())
            {
                var tempter = State.Lords.Where(l => l.Id != h.Pact.LordId && !l.InOblivion).OrderBy(_ => R.NextDouble()).FirstOrDefault();
                if (tempter != null) StartTemptation(h, tempter);
            }
        }

        private void PursueSeal(Lord lord)
        {
            // Come il giocatore, guarda tutti i Sigilli che gli mancano e manda il warlock adatto più vicino.
            var free = State.WarlocksOf(lord.Id)
                // Può richiamare il warlock da un'avventura (non da uno scontro o da un'altra missione).
                .Where(h => h.CanFight && (h.PartyId == null || State.Party(h.PartyId) is Party pp && pp.Mission == MissionType.Avventura
                                                                 && pp.State != PartyState.Battaglia && pp.State != PartyState.Fermo))
                .ToList();
            var pick = lord.Seals.Where(s => !s.Completed && State.Parties.All(p => p.SealId != s.Id))
                .SelectMany(s => free.Where(s.Qualifies).Select(h => (seal: s, hero: h)))
                .OrderBy(x => State.Map.Path(x.hero.RegionId, x.seal.RegionId).Count)
                .FirstOrDefault();
            if (pick.seal == null) return;
            var seal = pick.seal;
            var candidate = pick.hero;
            if (candidate.RegionId == seal.RegionId && candidate.PartyId == null) return; // è già lì: il Sigillo avanza da solo
            if (lord.Power < SealCost(lord, seal)) return;
            var o = Ask(candidate, MissionType.Sigillo, seal.RegionId, $"compiere il Sigillo: {seal.Name}", seal.Id);
            if (!o.Refused) PaySeal(lord, seal);
        }

        /// <summary>Con troppo Potere fermo il rivale mette guardiani sulle sue zone, le più ricche per prime.</summary>
        private void GuardWithSurplus(Lord lord)
        {
            var above = Balance.Current.rivalGuardAbove;
            if (above <= 0 || lord.Power <= above) return;
            var zone = State.Map.Regions.Where(r => r.OwnerLordId == lord.Id && !GuardsAt(r.Id).Any(m => m.LordId == lord.Id) && SiegeAt(r.Id) == null)
                .OrderByDescending(ZoneIncome).ThenBy(r => r.Id).FirstOrDefault();
            if (zone == null) return;
            var kind = StrongestAffordable(lord, lord.Power - above);
            if (kind != null) SummonMonster(lord.Id, kind.Index, SummonTask.Guardia, zone.Id);
        }

        private void AiNewPact(Lord lord)
        {
            var seal = lord.Seals.FirstOrDefault(s => !s.Completed);
            // Sceglie il più esperto che può permettersi (un novellino muore al primo scontro), meglio se nato dove serve.
            var pool = State.Alive.Where(h => !h.IsWarlock && !h.Dying && !h.IsHunter && h.RenouncedLordId != lord.Id && OfferCost(h, lord) <= lord.Power)
                .OrderByDescending(h => IsCompanionCandidate(lord, h) ? 1 : 0)
                .ThenByDescending(h => seal != null && h.RegionId == seal.RegionId ? 1 : 0).ThenByDescending(h => h.Level).ThenBy(h => h.Id).ToList();
            var hero = pool.FirstOrDefault();
            if (hero == null || !lord.Spend(OfferCost(hero, lord), "patti")) return;
            Bind(hero, lord);
            CreatePrayer(hero, PrayerType.Voto, 3, "ha appena stretto il patto");
        }

        private void Tempt(Lord leader)
        {
            foreach (var h in State.WarlocksOf(leader.Id).Where(h => h.Pact.Distrust >= 5 && R.Chance(0.05)).ToList())
            {
                var tempter = State.Lords.Where(l => l != leader && !l.InOblivion).OrderBy(_ => R.NextDouble()).FirstOrDefault();
                if (tempter != null) StartTemptation(h, tempter);
            }
        }

        public void StartTemptation(Hero hero, Lord tempter)
        {
            if (State.Altar.HasPending(hero.Id, PrayerType.Tentazione)) return;
            Emit("tentazione", new[] { hero }, hero.RegionId, tempter.Id);
            CreatePrayer(hero, PrayerType.Tentazione, hero.Level, $"{tempter.Name} gli ha offerto un patto migliore", tempterLordId: tempter.Id);
        }

        private void FormAlliance(Lord target, int day)
        {
            var nemesis = State.Lord(target.NemesisId);
            var second = State.Lords.Where(l => l != target && l != nemesis && !l.InOblivion).OrderBy(_ => R.NextDouble()).FirstOrDefault();
            if (nemesis == null || second == null || nemesis.InOblivion || nemesis.Alliances.ContainsKey(second.Id)) return;
            nemesis.Alliances[second.Id] = day + AllianceDays;
            second.Alliances[nemesis.Id] = day + AllianceDays;
            var e = Emit("alleanza", null, null, nemesis.Id, second.Name);
            e.Extra["contro"] = target.Name;
            var prey = State.WarlocksOf(target.Id).Where(h => h.CanFight).OrderByDescending(h => h.Level).FirstOrDefault();
            if (prey != null) SendHunters(second, prey);
        }

        /// <summary>Un Lord manda un party di Cacciatori contro un warlock.</summary>
        public Party SendHunters(Lord hunter, Hero prey, bool force = false)
        {
            var preyLord = prey.Pact?.LordId;
            var key = hunter.Id + ">" + preyLord;
            if (!force && State.LastHuntDay.TryGetValue(key, out var last) && State.Day - last < HuntCooldownDays) return null;
            // Con più rivali la stessa preda non viene braccata da tutti insieme: una caccia alla volta per Lord.
            var anyKey = "*>" + preyLord;
            if (!force && State.LastHuntDay.TryGetValue(anyKey, out var lastAny) && State.Day - lastAny < HuntCooldownDays) return null;
            State.LastHuntDay[key] = State.Day;
            State.LastHuntDay[anyKey] = State.Day;

            // I Cacciatori sono nuovi avventurieri legati al Lord, del livello della preda. Non contano nella Presa.
            var start = State.Map.Places.OrderBy(_ => R.NextDouble()).First(r => r.Id != prey.RegionId);
            var members = new List<Hero>();
            for (var i = 0; i < 2; i++)
            {
                var h = SpawnHero(start.Id, silent: true);
                h.Pact = new PactBond(hunter.Id, State.Day, devotion: 8);
                h.IsHunter = true;
                while (h.Level < Math.Max(1, prey.Level - 2)) { h.Xp = Hero.XpForNextLevel(h.Level); h.TryLevelUp(); }
                h.HealFull();
                h.RestockPotions(PotionRules.Cap(h.Level));
                members.Add(h);
            }
            var p = CreateParty(members, prey.RegionId, MissionType.Cacciatori, $"dare la caccia a {prey.Name}", hunter.Id);
            p.TargetHeroId = prey.Id;
            p.TargetPartyId = prey.PartyId;
            var e = Emit("cacciatori", members, prey.RegionId, hunter.Id, prey.Name);
            e.Extra["preda"] = prey.Name;
            return p;
        }

        // ------------------------------------------------------------------ Incroci

        /// <summary>Il Lord a cui risponde una compagnia: il mandante, o il Lord della maggioranza dei warlock.</summary>
        public string Allegiance(Party p)
        {
            if (p.LordId != null) return p.LordId;
            return State.Members(p).Where(h => h.IsWarlock).GroupBy(h => h.Pact.LordId)
                .OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        }

        private string RegionOf(Party p) => State.Members(p).FirstOrDefault()?.RegionId ?? p.TargetRegionId;

        private void CheckCrossings(int day)
        {
            // Incroci scaduti: si risolvono da soli.
            foreach (var c in State.Crossings.Where(c => !c.Resolved && !c.Opened && day - c.StartDay >= Crossing.MaxWaitDays).ToList())
                AutoResolve(c);

            var candidates = State.Parties.Where(p => p.State != PartyState.Battaglia && p.State != PartyState.Fermo && p.State != PartyState.Finita).ToList();
            foreach (var a in candidates)
            {
                if (a.Mission == MissionType.Avventura) continue; // serve un motivo
                var lordA = Allegiance(a);
                foreach (var b in candidates)
                {
                    if (a == b || b.State == PartyState.Fermo || a.State == PartyState.Fermo) continue;
                    var lordB = Allegiance(b);
                    if (lordB == null || lordB == lordA || RegionOf(a) != RegionOf(b)) continue;
                    // I Cacciatori e gli Intercetta cercano una preda precisa; i Sigilli contesi bastano.
                    var motive = a.Mission == MissionType.Cacciatori ? b.MemberIds.Contains(a.TargetHeroId) || b.Id == a.TargetPartyId
                        : a.Mission == MissionType.Intercetta ? b.Id == a.TargetPartyId
                        : true;
                    if (!motive) continue;
                    var pair = string.CompareOrdinal(lordA, lordB) < 0 ? lordA + "|" + lordB : lordB + "|" + lordA;
                    if (State.LastClashDay.TryGetValue(pair, out var last) && day - last < ClashCooldownDays) continue;

                    State.LastClashDay[pair] = day;
                    var c = new Crossing(State.NewId("x"), a.Id, b.Id, lordA, lordB, RegionOf(a), day);
                    State.Crossings.Add(c);
                    a.State = PartyState.Fermo;
                    b.State = PartyState.Fermo;
                    a.CrossingId = c.Id;
                    b.CrossingId = c.Id;
                    var e = Emit("incrocio", State.Members(a).Concat(State.Members(b)), c.RegionId, lordA);
                    e.Extra["contro"] = State.Lord(lordB)?.Name;
                    break;
                }
            }
        }

        /// <summary>Il giocatore apre un Incrocio: parte lo scontro e lo si guarda dall'alto.</summary>
        public bool OpenCrossing(string crossingId)
        {
            var c = State.Crossing(crossingId);
            if (c == null || c.Resolved || c.Opened) return false;
            var a = State.Party(c.PartyAId);
            var b = State.Party(c.PartyBId);
            if (a == null || b == null) { c.Resolved = true; return false; }
            c.Opened = true;

            // Il party del giocatore (se c'è) sta a destra.
            var (mine, theirs) = Allegiance(b) == State.Player.Id ? (b, a) : (a, b);
            var battle = new Battle(R,
                SideOf(mine, BattleSide.Party),
                SideOf(theirs, BattleSide.Foes),
                Math.Max(mine.Danger, theirs.Danger));
            mine.OpponentPartyId = theirs.Id;
            theirs.OpponentPartyId = mine.Id;
            StartBattle(mine, battle);
            theirs.State = PartyState.Battaglia;
            theirs.Battle = battle;
            // Le suppliche del lato avversario passano dal suo Lord.
            battle.HeroDowned += (hero, by) =>
            {
                if (hero.PartyId == theirs.Id) OnHeroDowned(theirs, hero, by);
            };
            mine.AddLog($"Incrocio: {TemplateList(State.Members(theirs))} si fanno avanti.");
            State.FocusPartyId = mine.Id;
            return true;
        }

        private static string TemplateList(IEnumerable<Hero> hs) => Narration.TemplateNarrator.JoinNames(hs.Select(h => h.Name).ToList());

        /// <summary>Un Incrocio lasciato scadere si risolve da solo; le suppliche del giocatore restano senza risposta.</summary>
        public void AutoResolve(Crossing c)
        {
            if (!OpenCrossing(c.Id)) { c.Resolved = true; return; }
            State.FocusPartyId = null;
            var mine = State.Party(c.PartyAId)?.OpponentPartyId != null ? State.Party(c.PartyAId) : State.Party(c.PartyBId);
            for (var guard = 0; guard < 500 && mine?.Battle != null; guard++)
            {
                var b = mine.Battle;
                if (b.WaitingOnPleas)
                {
                    foreach (var pr in State.Altar.Open.Where(pr => pr.Type == PrayerType.Supplica && (pr.PartyId == c.PartyAId || pr.PartyId == c.PartyBId)).ToList())
                        Resolve(pr, PrayerAnswer.Taci, expiredCandle: true);
                    b.Recheck();
                    if (b.WaitingOnPleas) break;
                }
                BattleStep(mine);
            }
        }

        private void EndClash(Party p, bool won)
        {
            var other = State.Party(p.OpponentPartyId);
            var c = State.Crossing(p.CrossingId);
            if (c != null) c.Resolved = true;
            var winner = won ? p : other;
            var loser = won ? other : p;
            var winnerLord = winner == null ? null : State.Lord(Allegiance(winner));

            if (winner != null)
            {
                foreach (var h in State.Standing(winner).ToList()) GainXp(h, winner.Danger * 3 + 4);
                if (winnerLord != null) { winnerLord.ClashWinsAlive++; GainRenown(winnerLord, Balance.Current.renownClash, "Incrocio vinto"); }
                if (winnerLord?.IsPlayer == true && loser != null) AddGrudge(Allegiance(loser), 10);
                LootItems(winner, loser);
                if (loser != null) InterrogateAfterWin(winner, Allegiance(loser), 1.0);
            }

            // La preda è stata presa? I Cacciatori tornano a casa.
            var e = Emit("scontro", winner == null ? null : State.Standing(winner), c?.RegionId ?? p.TargetRegionId, winnerLord?.Id,
                winnerLord != null ? $"vince {winnerLord.Name}" : "nessun vincitore");
            e.Extra["vincitori"] = winner == null ? "nessuno" : TemplateList(State.Standing(winner));

            foreach (var party in new[] { p, other }.Where(x => x != null))
            {
                party.Battle = null;
                party.OpponentPartyId = null;
                party.CrossingId = null;
            }
            if (loser != null) Disband(loser, "sconfitta");
            if (winner != null)
            {
                if (winner.Mission == MissionType.Cacciatori || winner.Mission == MissionType.Intercetta) Disband(winner, "preda presa");
                else winner.State = winner.Mission == MissionType.Avventura ? PartyState.Viaggio : PartyState.Presidio;
            }
        }
    }
}
