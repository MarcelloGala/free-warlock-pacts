using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    public sealed partial class Simulation
    {
        private static readonly string[] RoadLines =
        {
            "Quanto manca per {R}?", "Dicono che a {R} ci sia {M}.", "Spero che la paga valga la fatica.",
            "Questa strada non mi piace per niente.", "Stanotte facciamo i turni di guardia. Io per ultimo."
        };

        private static readonly string[] PactLines =
        {
            "A volte lo sento. Il mio patrono. Mi guarda anche adesso.", "Il patto pizzica, stanotte. Vuol dire che qualcosa si avvicina.",
            "Non chiedetemi da dove viene la mia forza."
        };

        private static readonly string[] Replies =
        {
            "Taci e cammina.", "Ne abbiamo già parlato.", "Interessante. No, davvero.", "Se lo dici tu.",
            "Ricordamelo quando saremo vivi.", "Ah. Bene.", "Anch'io ho paura, se può consolarti."
        };

        /// <summary>Gli avventurieri liberi si mettono insieme a caso e partono per un'avventura.</summary>
        private void FormParty()
        {
            var idle = State.Alive.Where(h => h.PartyId == null && !h.IsHunter && !h.IsCommoner && !h.Dying && h.Hp >= h.MaxHp * 0.7f).ToList();
            if (State.Story)
            {
                // Racconto: partono solo le compagnie guidate da un warlock (il tuo o quello del rivale).
                foreach (var w in idle.Where(h => h.IsWarlock).ToList())
                    if (R.Chance(0.6)) StoryParty(w, idle);
                return;
            }
            if (idle.Count < 2 || !R.Chance(0.45)) return;
            R.Shuffle(idle);
            var members = idle.Take(Math.Min(idle.Count, 2 + R.Range(0, 3))).ToList();

            // Le regioni più minacciate attirano di più.
            var weighted = State.Map.Places.SelectMany(r => Enumerable.Repeat(r, 1 + r.Threat / 15)).ToList();
            var target = R.Pick(weighted);
            var from = members[0].RegionId;
            if (target.Id == from) target = R.Pick(State.Map.Places.Where(r => r.Id != from).ToList());

            var p = CreateParty(members, target.Id, MissionType.Avventura, R.Pick(AdventureKinds));
            var e = Emit("partenza", members, target.Id, null, p.MissionText);
            e.Extra["nemico"] = p.ExpectedEnemy.ToLowerInvariant();
            e.Extra["pericolo"] = p.Danger;
        }

        public Party CreateParty(IReadOnlyList<Hero> members, string targetRegionId, MissionType mission, string missionText, string lordId = null)
        {
            var from = members[0].RegionId;
            var start = State.Region(from);
            var target = State.Region(targetRegionId);
            var p = new Party(State.NewId("p"))
            {
                TargetRegionId = targetRegionId,
                Path = State.Map.Path(from, targetRegionId),
                X = start.X,
                Y = start.Y,
                Mission = mission,
                MissionText = missionText,
                LordId = lordId,
                StartDay = State.Day,
                EncountersTotal = mission == MissionType.Avventura ? 2 + (R.Chance(0.4) ? 1 : 0) : 1,
            };
            p.Danger = Danger(State, target, members);
            p.ExpectedEnemy = ExpectedEnemy(target, members);
            foreach (var h in members)
            {
                h.PartyId = p.Id;
                p.MemberIds.Add(h.Id);
            }
            if (p.Path.Count == 0) p.Path = new List<string> { from };
            State.Parties.Add(p);
            p.AddLog($"Partono da {start.Name} verso {target.Name}: {missionText}.");
            return p;
        }

        private void StepParty(Party p, bool focus)
        {
            if (DisbandIfLeaderless(p)) return;
            if (p.CampfireReason != null && p.State != PartyState.Battaglia)
            {
                TryCampfire(p, p.CampfireReason);
                p.CampfireReason = null;
            }
            p.LocalTick++;
            TalkStep(p);

            switch (p.State)
            {
                case PartyState.Viaggio:
                    p.TripTicks++;
                    Travel(p, focus);
                    break;
                case PartyState.Pausa:
                    if (--p.Wait <= 0) StartBattle(p);
                    break;
                case PartyState.Battaglia:
                    // Fuori dal focus le battaglie vanno a metà velocità, così restano guardabili.
                    if (focus || p.LocalTick % 2 == 0) BattleStep(p);
                    break;
                case PartyState.Presidio:
                    if (p.Mission == MissionType.Indagine && --p.Wait <= 0) FinishInvestigation(p);
                    break;
                case PartyState.Fermo:
                    break;
            }
        }

        private void Travel(Party p, bool focus)
        {
            // Riposo lungo in una sosta o in un paese lungo la strada.
            if (p.RestTicks > 0)
            {
                if (--p.RestTicks > 0) return;
                foreach (var h in State.Members(p).Where(h => !h.Dying && h.Hp > 0)) h.Hp = h.MaxHp;
                if (SellsPotions(State.Region(p.RestingAt)))
                    foreach (var h in State.Members(p)) h.RestockPotions(Balance.Current.potionRestock);
                p.AddLog($"Ripartono da {State.Region(p.RestingAt)?.Name} riposati.");
                p.RestingAt = null;
                return;
            }
            var next = p.NextStopId;
            if (next == null)
            {
                Arrive(p);
                return;
            }

            var target = State.Region(next);
            var dx = target.X - p.X;
            var dy = target.Y - p.Y;
            var dist = (float)Math.Sqrt(dx * dx + dy * dy);
            var speed = focus ? FocusTravelSpeed : TravelSpeed;
            if (dist <= speed)
            {
                p.X = target.X;
                p.Y = target.Y;
                p.Segment++;
                foreach (var h in State.Members(p)) h.RegionId = next;
                // Tappa intermedia: se sono feriti e lì si può dormire, si fermano per un riposo lungo.
                if (p.NextStopId != null && target.CanRestHere && NeedsLongRest(p))
                {
                    p.RestTicks = Math.Max(1, (int)Math.Round(Calendar.TicksPerDay * Balance.Current.longRestDays));
                    p.RestingAt = next;
                    p.AddLog($"Si fermano a riposare a {target.Name}.");
                }
            }
            else
            {
                p.X += dx / dist * speed;
                p.Y += dy / dist * speed;
            }
        }

        private void Arrive(Party p)
        {
            var region = State.Region(p.TargetRegionId);
            if (p.TripTicks >= Balance.Current.campfireLongTrip * Calendar.TicksPerDay) p.CampfireReason ??= "viaggio";
            p.TripTicks = 0;
            if (p.Mission != MissionType.Cacciatori && p.Mission != MissionType.Intercetta && GuardsBlock(p)) return;
            switch (p.Mission)
            {
                case MissionType.Assedio:
                    SiegeArrived(p);
                    break;
                case MissionType.Consegna:
                    DeliveryArrived(p);
                    break;
                case MissionType.Indagine:
                    InvestigationArrived(p);
                    break;
                case MissionType.Sigillo:
                case MissionType.Rito:
                    p.State = PartyState.Presidio;
                    p.AddLog($"Arrivati a {region.Name}. Restano a presidiare.");
                    break;
                case MissionType.Cacciatori:
                case MissionType.Intercetta:
                    var prey = State.Party(p.TargetPartyId) ?? State.Party(State.Hero(p.TargetHeroId)?.PartyId);
                    if (prey != null && prey.State != PartyState.Finita && prey.TargetRegionId != p.TargetRegionId)
                    {
                        // La preda si è spostata: inseguila.
                        var where = State.Members(prey).FirstOrDefault()?.RegionId ?? prey.TargetRegionId;
                        // Un gruppo senza membri vivi è ancora dove è appena arrivato.
                        var here = State.Members(p).FirstOrDefault()?.RegionId ?? p.TargetRegionId;
                        p.TargetRegionId = where;
                        p.Path = State.Map.Path(here, where);
                        p.Segment = 0;
                        if (p.Path.Count <= 1) p.State = PartyState.Presidio;
                        return;
                    }
                    p.State = PartyState.Presidio;
                    p.AddLog($"Arrivati a {region.Name}. Cercano la preda.");
                    break;
                default:
                    p.State = PartyState.Pausa;
                    p.Wait = 3;
                    p.AddLog($"Arrivati a {region.Name}. Si preparano.");
                    break;
            }
        }

        private void StartBattle(Party p)
        {
            var region = State.Region(p.TargetRegionId);
            var levels = State.Standing(p).Select(h => h.Level).DefaultIfEmpty(1).ToList();
            var quest = p.Mission == MissionType.Reliquia ? State.RelicQuests.FirstOrDefault(q => q.Id == p.RelicQuestId) : null;
            Encounter enc;
            if (quest != null && quest.Guardians.Count > 0)
            {
                // Le reliquie hanno guardiani fissi: più vale la reliquia, più sono forti.
                enc = Encounters.Preset(levels, quest.Guardians.ToArray());
                p.Danger = quest.Difficulty;
            }
            else
            {
                // Le avventure pescano dalla pool: facili e medie spesso, difficili ogni tanto, letali di rado.
                var d = Encounters.PickDifficulty(R, Balance.Current.encounterWeights, region.Threat + (region.Fallen ? 25 : 0), Balance.Current.encounterLethalMax);
                d = Encounters.Soften(d, HpFraction(p));
                enc = Encounters.Build(R, levels, d, region.Habitat);
                p.Danger = DangerOf(levels, d);
            }
            p.Difficulty = enc.Difficulty;
            var foes = Encounters.Spawn(enc, p.Danger);
            StartBattle(p, new Battle(R, SideOf(p, BattleSide.Party), foes, p.Danger));
            p.AddLog($"Scontro {p.EncountersDone + 1}/{p.EncountersTotal} ({DifficultyName(enc.Difficulty)}): {Narration.TemplateNarrator.JoinNames(foes.Select(f => f.Name).ToList())}!");
        }

        /// <summary>Qualcuno è ferito abbastanza da meritare una notte di riposo (chi è a terra aspetta le preghiere, non il letto).</summary>
        private bool NeedsLongRest(Party p) =>
            State.Members(p).Any(h => !h.Dying && h.Hp > 0 && h.Hp < h.MaxHp * Balance.Current.longRestBelow);

        /// <summary>Quanta vita ha ancora il gruppo, da 0 a 1.</summary>
        private double HpFraction(Party p)
        {
            var members = State.Members(p).ToList();
            var max = members.Sum(h => h.MaxHp);
            return max > 0 ? (double)members.Sum(h => Math.Max(0, h.Hp)) / max : 0;
        }

        /// <summary>Chi è conciato male non cerca altri guai: qualcuno a terra o morto, o meno di metà dei PF del gruppo.</summary>
        private bool TooHurtToGoOn(Party p) =>
            State.Members(p).Any(h => h.Dying || h.Hp <= 0) || p.MemberIds.Any(id => State.Hero(id)?.Alive == false) || HpFraction(p) < 0.5;

        public static string DifficultyName(EncounterDifficulty d) => d switch
        {
            EncounterDifficulty.Facile => "facile",
            EncounterDifficulty.Media => "medio",
            EncounterDifficulty.Difficile => "difficile",
            _ => "letale"
        };

        /// <summary>Il Pericolo (premi, esperienza, tributo) di uno scontro: livello medio del gruppo più quanto è duro.</summary>
        public static int DangerOf(IReadOnlyList<int> levels, EncounterDifficulty d)
        {
            var avg = (int)Math.Round(levels.DefaultIfEmpty(1).Average());
            var bonus = d switch { EncounterDifficulty.Facile => -1, EncounterDifficulty.Media => 0, EncounterDifficulty.Difficile => 1, _ => 3 };
            return Math.Max(1, avg - 1 + bonus);
        }

        /// <summary>Chi si aspettano di incontrare: un mostro tipico del luogo, all'altezza del gruppo.</summary>
        private string ExpectedEnemy(Region target, IEnumerable<Hero> members)
        {
            var level = (int)Math.Round(members.Select(h => h.Level).DefaultIfEmpty(1).Average());
            var pool = Encounters.PoolFor(target?.Habitat).Where(m => m.Cr <= Math.Max(0.25, level - 1) && m.Cr >= Math.Max(0, level - 4)).ToList();
            if (pool.Count == 0) pool = Encounters.PoolFor(target?.Habitat);
            return R.Pick(pool).Name;
        }

        private void StartBattle(Party p, Battle battle)
        {
            p.Battle = battle;
            p.Graces.Clear();
            p.State = PartyState.Battaglia;
            p.Talk = null;
            // Ogni battaglia comincia in automatico: chi vuole andare a passi lo spegne.
            if (p.Id == State.FocusPartyId) State.AutoBattle = true;
            battle.HeroDowned += (hero, by) => OnHeroDowned(p, hero, by);
            battle.HeroKilled += (hero, by) =>
            {
                p.AddLog($"{hero.Name} muore.");
                Kill(hero, "morte", by?.Name);
            };
        }

        private void OnHeroDowned(Party p, Hero hero, Combatant by)
        {
            p.AddLog($"{hero.Name} è a terra e invoca il suo Lord!");
            hero.Remember(new Memory(State.Day, $"quasi ucciso da {by?.Name ?? "un nemico"}", Tag.Fuga, Tag.Vendetta));
            var prayer = CreatePrayer(hero, PrayerType.Supplica, hero.Level, $"è a terra davanti a {by?.Name ?? "un nemico"}");
            if (prayer != null) prayer.PartyId = p.Id;
            var e = Emit("supplica", new[] { hero }, hero.RegionId, hero.Pact?.LordId);
            e.Extra["nemico"] = by?.Name ?? "un nemico";
            if (State.FocusPartyId == p.Id) p.AddLog("La battaglia si ferma: aspettano la risposta.");
        }

        private void BattleStep(Party p)
        {
            var b = p.Battle;
            if (b == null) return;
            if (b.Outcome == BattleOutcome.Ongoing && !b.WaitingOnPleas)
            {
                var action = b.Step();
                if (action != null) p.AddLog(action.Text);
                // Chi è già stato rialzato da un compagno (cura o pozione) non ha più bisogno del Lord: la Supplica si spegne.
                foreach (var plea in State.Altar.Open.Where(x => x.Type == PrayerType.Supplica && x.PartyId == p.Id && State.Hero(x.HeroId)?.Dying == false).ToList())
                    State.Altar.Remove(plea);
            }

            if (b.Outcome != BattleOutcome.Ongoing) SettleEscorts(b);
            if (b.Outcome == BattleOutcome.PartyWon)
            {
                var wereDown = b.PartySide.Where(c => c.IsHero && c.Hero.Alive && c.Hero.Hp <= 1 && c.Hero.PartyId == p.Id).Select(c => c.Hero).ToList();
                BondAfterWin(p, wereDown);
                // Una battaglia importante: qualcuno è finito a terra o è morto, agguato o guardiani, scontro tra compagnie, nemico più forte del solito.
                var avg = State.Members(p).Select(h => (double)h.Level).DefaultIfEmpty(1).Average();
                if (wereDown.Count > 0 || b.PartySide.Any(c => c.IsHero && !c.Hero.Alive) || p.Special != SpecialFight.Nessuno
                    || p.OpponentPartyId != null || p.Danger >= avg + Balance.Current.campfireBattleDanger)
                    p.CampfireReason = "battaglia";
            }
            switch (b.Outcome)
            {
                case BattleOutcome.PartyWon:
                    if (p.Special != SpecialFight.Nessuno) EndSummonFight(p, won: true);
                    else if (p.OpponentPartyId != null) EndClash(p, won: true);
                    else WinBattle(p);
                    break;
                case BattleOutcome.FoesWon:
                    if (p.Special != SpecialFight.Nessuno) EndSummonFight(p, won: false);
                    else if (p.OpponentPartyId != null) EndClash(p, won: false);
                    else LoseBattle(p);
                    break;
            }
        }

        private void WinBattle(Party p)
        {
            p.EncountersDone++;
            p.Battle = null;
            var standing = State.Standing(p).ToList();
            foreach (var h in standing)
            {
                h.Remember(new Memory(State.Day, $"ha vinto contro {p.ExpectedEnemy}", Tag.Danno));
                GainXp(h, p.Danger * Balance.Current.xpVictoryPerDanger + Balance.Current.xpVictoryBase);
            }
            p.AddLog($"Vittoria! ({p.EncountersDone}/{p.EncountersTotal})");
            LootPotion(p, standing);
            // Racconto: senza più il warlock che la guidava, la compagnia torna a casa.
            if (State.Story && p.Mission == MissionType.Avventura && !standing.Any(h => h.IsWarlock))
            {
                p.AddLog("Senza chi li guidava, nessuno ha più voglia di proseguire.");
                Disband(p, "sciolta");
                return;
            }
            if (p.EncountersDone < p.EncountersTotal)
            {
                if (TooHurtToGoOn(p))
                {
                    // Non combattono se non sono in grado: tornano indietro con quello che hanno già vinto.
                    p.AddLog("Sono troppo malconci per proseguire: tornano indietro.");
                    p.EncountersTotal = p.EncountersDone;
                }
                else
                {
                    // Riposo breve prima del prossimo scontro.
                    foreach (var h in standing) h.Hp = Math.Min(h.MaxHp, h.Hp + (int)Math.Ceiling(h.MaxHp * Balance.Current.shortRestHeal));
                    p.State = PartyState.Pausa;
                    p.Wait = Calendar.TicksPerDay / 2;
                    return;
                }
            }

            var region = State.Region(p.TargetRegionId);
            region.Threat = Dice.Clamp(region.Threat - 15 - p.Danger, 0, 100);

            // Tributo: chi ha un patto versa Potere al suo Lord.
            var tributeByLord = new Dictionary<string, int>();
            foreach (var h in standing.Where(h => h.IsWarlock && !h.Pact.Frayed))
            {
                var t = (int)Math.Ceiling((1 + h.Pact.Cards.Count / Balance.Current.tributeCardsDivisor) * p.Danger / Balance.Current.tributeDangerDivisor * h.Pact.TributeMultiplier * ItemTribute(h) * (Has(h.Pact.LordId, Boon.Decima) ? 1.25f : 1f));
                tributeByLord[h.Pact.LordId] = tributeByLord.TryGetValue(h.Pact.LordId, out var acc) ? acc + t : t;
            }
            foreach (var kv in tributeByLord) State.Lord(kv.Key).Earn(kv.Value, "tributo_vittoria");

            foreach (var lordId in standing.Where(h => h.IsWarlock && !h.IsHunter).Select(h => h.Pact.LordId).Distinct().ToList())
                GainRenown(State.Lord(lordId), p.Danger / Balance.Current.renownVictoryDivisor, "vittoria");
            var e = Emit("vittoria", standing, region.Id, null, p.MissionText);
            e.Extra["tributo"] = tributeByLord.TryGetValue(State.Player.Id, out var mine) ? mine : 0;

            if (region.Fallen && region.Threat < 50)
            {
                region.Fallen = false;
                Emit("liberazione", standing, region.Id);
            }
            if (p.Mission == MissionType.Reliquia) RelicWon(p, standing);
            // Un warlock ambizioso pianta lo stendardo del suo Lord su un luogo disabitato che ha ripulito.
            var ambitious = standing.FirstOrDefault(h => h.IsWarlock && h.Pact.Cards.Count >= 3 && h.Level >= 4 && !region.Inhabited && !region.IsRestStop && region.OwnerLordId == null
                && HasZoneRoom(State.Lord(h.Pact.LordId), region) && R.Chance(0.3));
            if (ambitious != null)
            {
                region.Threat = 0;
                Conquer(region, State.Lord(ambitious.Pact.LordId), "il suo warlock vi ha piantato lo stendardo", ambitious);
            }
            Disband(p, "vittoria");
        }

        /// <summary>Le pozioni si comprano solo nei luoghi abitati e in piedi, non nei bivacchi lungo la strada.</summary>
        private static bool SellsPotions(Region r) => r != null && r.Inhabited && !r.Fallen;

        /// <summary>Ogni tanto i nemici ne avevano una addosso: più erano pericolosi, migliore è.</summary>
        private void LootPotion(Party p, IReadOnlyList<Hero> standing)
        {
            if (!R.Chance(Balance.Current.potionLoot)) return;
            // La prende chi ne ha meno.
            var finder = standing.Where(h => h.PotionCount < PotionRules.Cap(h.Level)).OrderBy(h => h.PotionCount).FirstOrDefault();
            if (finder == null) return;
            var kind = PotionRules.ForLevel(p.Danger + 1);
            finder.AddPotion(kind);
            p.AddLog($"{finder.FirstName} trova una {PotionRules.Name(kind)}.");
        }

        private void LoseBattle(Party p)
        {
            var region = State.Region(p.TargetRegionId);
            region.Threat = Dice.Clamp(region.Threat + 10, 0, 100);
            if (!State.Members(p).Any()) Emit("sterminio", null, region.Id);
            p.AddLog("La compagnia è stata sconfitta.");
            if (p.Mission == MissionType.Reliquia)
                foreach (var h in State.Members(p).Where(h => h.IsWarlock)) h.AddStress(3);
            // I sopravvissuti (fuggiti o a 0 PF senza essere morti) tornano a casa malconci.
            foreach (var h in State.Members(p)) h.Hp = Math.Max(1, h.Hp);
            Disband(p, "sconfitta");
        }

        /// <summary>Racconto: se il warlock è morto fuori dalla battaglia, la compagnia senza guida torna a casa.</summary>
        private bool DisbandIfLeaderless(Party p)
        {
            if (p == null || !State.Story || p.Mission != MissionType.Avventura || p.State == PartyState.Battaglia) return false;
            if (!State.Parties.Contains(p) || State.Members(p).Any(h => h.IsWarlock)) return false;
            p.AddLog("Senza chi li guidava, nessuno ha più voglia di proseguire.");
            Disband(p, "sciolta");
            return true;
        }

        public void Disband(Party p, string outcome)
        {
            // Missione finita (bene o male): l'ultima sera insieme.
            if (CampfireOutcomes.Contains(outcome)) TryCampfire(p, outcome == "sconfitta" ? "sconfitta" : "missione");
            foreach (var h in State.Members(p).ToList())
            {
                h.PartyId = null;
                h.Resolve = 0;
                // I Cacciatori tornano nell'ombra da cui sono venuti.
                if (h.IsHunter) Vanish(h);
            }
            p.State = PartyState.Finita;
            p.Outcome = outcome;
            p.Battle = null;
            State.Parties.Remove(p);
            State.RecentlyFinished.Insert(0, p);
            if (State.RecentlyFinished.Count > 5) State.RecentlyFinished.RemoveAt(5);
            if (State.FocusPartyId == p.Id) State.FocusPartyId = null;
        }

        private static readonly HashSet<string> CampfireOutcomes = new HashSet<string>
            { "vittoria", "sconfitta", "consegna", "conquista", "indagine conclusa", "rito compiuto" };

        private void Vanish(Hero hero)
        {
            foreach (var item in Items.Where(i => i.HolderHeroId == hero.Id && i.State == RelicItemState.Portata).ToList()) LoseTrack(item, hero);
            hero.Die();
            State.Heroes.Remove(hero);
        }

        private void TalkStep(Party p)
        {
            if (p.Talk.HasValue && p.LocalTick > p.Talk.Value.until) p.Talk = null;
            if (p.Talk != null || p.State == PartyState.Battaglia || !R.Chance(0.08)) return;

            var speakers = State.Standing(p).ToList();
            if (speakers.Count == 0) return;
            R.Shuffle(speakers);
            var a = speakers[0];
            string line;
            if (R.Chance(0.4)) line = HeroFactory.QuirkLine(a);
            else if (a.IsWarlock && R.Chance(0.4)) line = R.Pick(PactLines);
            else
                line = R.Pick(RoadLines).Replace("{R}", State.Region(p.TargetRegionId).Name).Replace("{M}", p.ExpectedEnemy?.ToLowerInvariant() ?? "qualcosa");
            p.Talk = (a.Id, line, p.LocalTick + 5);
            p.AddLog($"{a.FirstName}: «{line}»");
            if (speakers.Count > 1 && R.Chance(0.5)) p.AddLog($"{speakers[1].FirstName}: «{R.Pick(Replies)}»");
        }

        // ------------------------------------------------------------------ briefing

        public string Risk(Party p)
        {
            var ms = State.Standing(p).ToList();
            if (ms.Count == 0) return "mortale";
            var power = ms.Average(h => h.Level + (h.Pact?.Cards.Count ?? 0) + 2f * h.Hp / h.MaxHp) + ms.Count;
            var x = power - p.Danger * 1.6f;
            return x > 6 ? "basso" : x > 2 ? "medio" : x > -2 ? "alto" : "mortale";
        }

        public int DaysToArrival(Party p)
        {
            if (p.State != PartyState.Viaggio) return 0;
            float dist = 0;
            float x = p.X, y = p.Y;
            for (var i = p.Segment + 1; i < p.Path.Count; i++)
            {
                var n = State.Region(p.Path[i]);
                dist += (float)Math.Sqrt((n.X - x) * (n.X - x) + (n.Y - y) * (n.Y - y));
                x = n.X;
                y = n.Y;
            }
            return Math.Max(1, (int)Math.Ceiling(dist / (TravelSpeed * Calendar.TicksPerDay)));
        }

        /// <summary>I fatti del briefing di una compagnia (anche per l'LLM).</summary>
        public Dictionary<string, object> BriefFacts(Party p) => new Dictionary<string, object>
        {
            ["compagnia"] = State.Members(p).Select(Facts).ToList(),
            ["missione"] = p.MissionText,
            ["meta"] = State.Region(p.TargetRegionId).Name,
            ["stato"] = p.State.ToString().ToLowerInvariant(),
            ["prossima_tappa"] = p.NextStopId != null ? State.Region(p.NextStopId).Name : null,
            ["giorni_di_viaggio"] = DaysToArrival(p),
            ["scontri"] = $"{p.EncountersDone}/{p.EncountersTotal}",
            ["nemico_atteso"] = p.ExpectedEnemy,
            ["rischio"] = Risk(p),
            ["a_terra"] = State.Members(p).Where(h => h.Dying).Select(h => h.Name).ToList()
        };
    }
}
