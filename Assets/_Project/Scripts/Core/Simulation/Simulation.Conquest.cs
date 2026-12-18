using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Cosa fa un mostro evocato.</summary>
    public enum SummonTask
    {
        /// <summary>Attacca un party in viaggio.</summary>
        Agguato,
        /// <summary>Presidia una zona: chi arriva da un altro Lord deve batterlo.</summary>
        Guardia,
        /// <summary>Alza l'Influenza del Lord in un luogo abitato.</summary>
        Influenza,
        /// <summary>Rinforzo di un assedio.</summary>
        Assedio
    }

    /// <summary>Un mostro del mondo del Lord: costo, Forza e com'è fatto in battaglia.</summary>
    public sealed class SummonKind
    {
        public int Index { get; }
        public string Name { get; }
        public int Cost { get; }
        public int Strength { get; }
        /// <summary>Indice in <see cref="MonsterTemplate.All"/> e quanti ne compaiono in battaglia.</summary>
        public int Template { get; }
        public int Count { get; }

        public SummonKind(int index, string name, int cost, int strength, int template, int count)
        {
            Index = index;
            Name = name;
            Cost = cost;
            Strength = strength;
            Template = template;
            Count = count;
        }

        public static readonly IReadOnlyList<SummonKind> All = new[]
        {
            new SummonKind(0, "Sciame di goblin", 6, 8, 0, 3),
            new SummonKind(1, "Branco di lupi", 8, 11, 1, 3),
            new SummonKind(2, "Ghoul affamati", 12, 18, 3, 2),
            new SummonKind(3, "Troll", 20, 32, 4, 1),
            new SummonKind(4, "Viverna", 30, 50, 6, 1),
            new SummonKind(5, "Negromante", 40, 65, 7, 1),
            new SummonKind(6, "Lich", 60, 100, 8, 1),
        };

        public static SummonKind Get(int index) => index >= 0 && index < All.Count ? All[index] : null;
    }

    /// <summary>Un mostro evocato e in servizio.</summary>
    public sealed class Summoned
    {
        public string Id { get; set; }
        public int Kind { get; set; }
        public string LordId { get; set; }
        public SummonTask Task { get; set; }
        public string RegionId { get; set; }
        public string SiegeId { get; set; }
        /// <summary>Forza rimasta (cala con le perdite).</summary>
        public int Strength { get; set; }
        /// <summary>Giorno in cui torna nel suo mondo (0 = finché serve).</summary>
        public int UntilDay { get; set; }

        public SummonKind Info => SummonKind.Get(Kind);
    }

    /// <summary>Un assedio stile Total War: provviste che calano, macchine d'assedio, assalto o sortita.</summary>
    public sealed class Siege
    {
        public string Id { get; set; }
        public string LordId { get; set; }
        public string HeroId { get; set; }
        public string PartyId { get; set; }
        public string RegionId { get; set; }
        public bool Arrived { get; set; }
        public int Days { get; set; }
        public int Supplies { get; set; }
        public int Equipment { get; set; }
    }

    /// <summary>Esito di uno scontro d'assedio (per il messaggio alla UI).</summary>
    public sealed class SiegeResult
    {
        public bool Won { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }
        public string Text { get; set; }
    }

    public sealed partial class Simulation
    {
        public const int GuardDays = 30;
        public const int InfluenceDays = 20;
        public const int PillageDays = 5;

        // ------------------------------------------------------------------ zone

        public static int Walls(Region r) => r.Category switch
        {
            ZoneCategory.Citta => 1,
            ZoneCategory.Castello => 2,
            ZoneCategory.Capitale => 3,
            _ => 0
        };

        public static int ZoneIncome(Region r) => r.Category switch
        {
            ZoneCategory.Disabitato => 1,
            ZoneCategory.Villaggio => 2,
            ZoneCategory.Citta => 4,
            ZoneCategory.Castello => 3,
            _ => 8
        };

        /// <summary>Guarnigione piena. Nei luoghi disabitati liberi sono i mostri che ci vivono: dipende dal Pericolo.</summary>
        public static int BaseGarrison(Region r) => r.Category switch
        {
            ZoneCategory.Disabitato => r.OwnerLordId == null ? 8 + r.Threat / 2 : 8,
            ZoneCategory.Villaggio => 25,
            ZoneCategory.Citta => 60,
            ZoneCategory.Castello => 70,
            _ => 140
        };

        public static int Garrison(Region r)
        {
            if (r.Category == ZoneCategory.Disabitato && r.OwnerLordId == null) return BaseGarrison(r);
            return r.Garrison < 0 ? BaseGarrison(r) : r.Garrison;
        }

        public static string CategoryName(ZoneCategory c) => c switch
        {
            ZoneCategory.Disabitato => "luogo disabitato",
            ZoneCategory.Villaggio => "villaggio",
            ZoneCategory.Citta => "città",
            ZoneCategory.Castello => "castello",
            _ => "capitale del regno"
        };

        public IEnumerable<Summoned> GuardsAt(string regionId) => State.Summons.Where(m => m.Task == SummonTask.Guardia && m.RegionId == regionId);

        /// <summary>La difesa di un luogo contro un Lord: guarnigione con le mura, guardiani del padrone, meno l'Influenza dell'attaccante.</summary>
        public int Defense(Region r, string attackerLordId)
        {
            var guards = GuardsAt(r.Id).Where(m => m.LordId != attackerLordId && (r.OwnerLordId == null || m.LordId == r.OwnerLordId)).Sum(m => m.Strength);
            var raw = Garrison(r) * (1 + 0.25 * Walls(r)) * (r.OwnerLordId != null && Has(r.OwnerLordId, Boon.Mura) ? 1.25 : 1) + guards;
            var discount = 1 - Math.Min(100, r.InfluenceOf(attackerLordId)) / 200.0;
            return (int)Math.Round(raw * discount);
        }

        public static int HeroForce(Hero h)
        {
            if (h == null || !h.Alive) return 0;
            var force = 6 * h.Level + 4 * (h.Pact?.Cards.Count ?? 0) + 2 * (h.Pact?.Marks.Count ?? 0);
            return h.Dying ? force / 4 : force;
        }

        public int AttackForce(Siege s) =>
            HeroForce(State.Hero(s.HeroId)) + State.Summons.Where(m => m.SiegeId == s.Id).Sum(m => m.Strength);

        /// <summary>Probabilità di vincere uno scontro risolto in automatico: A² / (A² + D²).</summary>
        public static double WinChance(int attack, int defense)
        {
            if (attack <= 0) return 0;
            if (defense <= 0) return 1;
            double a = attack, d = defense;
            return a * a / (a * a + d * d);
        }

        public Siege SiegeAt(string regionId) => State.Sieges.FirstOrDefault(s => s.RegionId == regionId);
        public bool CanAssault(Siege s) => s.Arrived && s.Equipment >= Walls(State.Region(s.RegionId));

        public string LordOfParty(Party p) =>
            p.LordId ?? State.Members(p).FirstOrDefault(h => h.IsWarlock && !h.IsHunter)?.Pact.LordId;

        private void Conquer(Region r, Lord lord, string how, Hero hero = null)
        {
            var old = State.Lord(r.OwnerLordId);
            if (lord.IsPlayer) { if (old != null) AddGrudge(old.Id, 15); else GrudgeAgainstPlayer(4); }
            // Chi perde la zona perde anche i suoi guardiani lì.
            State.Summons.RemoveAll(m => m.Task == SummonTask.Guardia && m.RegionId == r.Id && m.LordId != lord.Id);
            r.OwnerLordId = lord.Id;
            StealItems(r, lord);
            r.Garrison = Math.Max(1, BaseGarrison(r) / 4);
            r.Influence.Remove(lord.Id);
            if (r.Category == ZoneCategory.Disabitato) r.Threat = Math.Max(0, r.Threat - 20);
            var e = Emit("conquista", hero != null ? new[] { hero } : null, r.Id, lord.Id, how);
            if (old != null) e.Extra["vecchio_padrone"] = old.Name;
            e.Extra["luogo"] = CategoryName(r.Category);
            OfferBoons(lord, "conquista di " + r.Name);
        }

        // ------------------------------------------------------------------ evocazioni

        private Summoned NewSummon(Lord lord, SummonKind kind, SummonTask task, string regionId, int days)
        {
            var m = new Summoned
            {
                Id = State.NewId("ev"),
                Kind = kind.Index,
                LordId = lord.Id,
                Task = task,
                RegionId = regionId,
                Strength = Has(lord.Id, Boon.Carne) ? (int)Math.Round(kind.Strength * 1.25) : kind.Strength,
                UntilDay = days > 0 ? State.Day + (task == SummonTask.Guardia && Has(lord.Id, Boon.Eterni) ? days * 2 : days) : 0
            };
            State.Summons.Add(m);
            return m;
        }

        /// <summary>Evoca un mostro per un compito. <paramref name="target"/> è un party (Agguato), una regione (Guardia, Influenza) o un assedio (Assedio).</summary>
        public string SummonMonster(string lordId, int kindIndex, SummonTask task, string target)
        {
            var lord = State.Lord(lordId);
            var kind = SummonKind.Get(kindIndex);
            if (lord == null || kind == null) return "Mostro sconosciuto.";
            var cost = SummonCost(lord.Id, kind);
            if (lord.Power < cost) return $"Servono {cost} Potere.";

            switch (task)
            {
                case SummonTask.Agguato:
                {
                    var p = State.Party(target);
                    if (p == null) return "Quel party non c'è più.";
                    if (LordOfParty(p) == lord.Id) return "È un tuo party.";
                    if (p.State != PartyState.Viaggio && p.State != PartyState.Pausa && p.State != PartyState.Presidio) return "Ora non si può: è già impegnato.";
                    lord.Spend(cost);
                    var m = NewSummon(lord, kind, task, State.Members(p).FirstOrDefault()?.RegionId ?? p.TargetRegionId, 0);
                    StartSummonFight(p, new[] { m }, SpecialFight.Agguato);
                    var e = Emit("agguato", State.Members(p).ToList(), m.RegionId, lord.Id);
                    e.Extra["nemico"] = kind.Name.ToLowerInvariant();
                    return null;
                }
                case SummonTask.Guardia:
                {
                    var r = State.Region(target);
                    if (r == null) return "Luogo sconosciuto.";
                    if (r.OwnerLordId != null && r.OwnerLordId != lord.Id) return "La zona è di un altro Lord: prima va presa.";
                    lord.Spend(cost);
                    NewSummon(lord, kind, task, r.Id, GuardDays);
                    if (lord.IsPlayer || r.OwnerLordId == State.Player.Id) Emit("guardia", null, r.Id, lord.Id, kind.Name.ToLowerInvariant());
                    return null;
                }
                case SummonTask.Influenza:
                {
                    var r = State.Region(target);
                    if (r == null) return "Luogo sconosciuto.";
                    if (!r.Inhabited) return "Qui non vive nessuno da spaventare o convertire.";
                    if (r.OwnerLordId == lord.Id) return "È già tua.";
                    lord.Spend(cost);
                    NewSummon(lord, kind, task, r.Id, InfluenceDays);
                    if (lord.IsPlayer || r.OwnerLordId == State.Player.Id) Emit("influenza", null, r.Id, lord.Id, kind.Name.ToLowerInvariant());
                    return null;
                }
                case SummonTask.Assedio:
                {
                    var s = State.Sieges.FirstOrDefault(x => x.Id == target);
                    if (s == null || s.LordId != lord.Id) return "Assedio non trovato.";
                    lord.Spend(cost);
                    var m = NewSummon(lord, kind, task, s.RegionId, 0);
                    m.SiegeId = s.Id;
                    return null;
                }
            }
            return "Compito sconosciuto.";
        }

        /// <summary>Reclama un luogo disabitato con i soli mostri: la loro Forza deve superare la difesa.</summary>
        public string Claim(string lordId, string regionId, int kindIndex)
        {
            var lord = State.Lord(lordId);
            var kind = SummonKind.Get(kindIndex);
            var r = State.Region(regionId);
            if (lord == null || kind == null || r == null) return "Non valido.";
            if (r.Inhabited) return "Un luogo abitato si prende solo con un assedio.";
            if (r.OwnerLordId == lord.Id) return "È già tua.";
            if (SiegeAt(r.Id) != null) return "C'è un assedio in corso.";
            var defense = Defense(r, lord.Id);
            if (kind.Strength <= defense) return $"Serve una Forza superiore a {defense}.";
            var cost = SummonCost(lord.Id, kind);
            if (!lord.Spend(cost)) return $"Servono {cost} Potere.";
            Conquer(r, lord, "reclamata dai mostri");
            var m = NewSummon(lord, kind, SummonTask.Guardia, r.Id, GuardDays);
            m.Strength = Math.Max(1, kind.Strength - defense / 2);
            return null;
        }

        // ------------------------------------------------------------------ scontri con i mostri evocati

        private void StartSummonFight(Party p, IList<Summoned> monsters, SpecialFight kind)
        {
            p.Special = kind;
            p.ResumeState = p.State;
            p.SpecialSummonIds.Clear();
            p.SpecialSummonIds.AddRange(monsters.Select(m => m.Id));
            var foes = new List<Combatant>();
            var n = 0;
            foreach (var m in monsters)
            {
                var info = m.Info;
                var t = MonsterTemplate.All[info.Template];
                var danger = Math.Max(1, (int)Math.Round(info.Template * 1.3));
                for (var i = 0; i < info.Count; i++)
                    foes.Add(Combatant.ForMonster("s" + n++, info.Count > 1 ? $"{t.Name} {(char)('A' + i)}" : t.Name, t, danger));
            }
            var level = (int)Math.Round(State.Members(p).Select(h => (double)h.Level).DefaultIfEmpty(1).Average());
            var battle = new Battle(R, State.Standing(p).Select(h => Combatant.ForHero(h, BattleSide.Party)), foes, Math.Max(level, 1));
            StartBattle(p, battle);
            p.AddLog(kind == SpecialFight.Agguato
                ? $"Agguato! {Narration.TemplateNarrator.JoinNames(foes.Select(f => f.Name).ToList())} sbucano dal nulla."
                : $"Guardiani! {Narration.TemplateNarrator.JoinNames(foes.Select(f => f.Name).ToList())} sbarrano la strada.");
        }

        /// <summary>Fine di un agguato o di uno scontro coi guardiani. Ritorna vero se la compagnia continua.</summary>
        private void EndSummonFight(Party p, bool won)
        {
            var kind = p.Special;
            p.Special = SpecialFight.Nessuno;
            p.Battle = null;
            State.Summons.RemoveAll(m => p.SpecialSummonIds.Contains(m.Id));
            p.SpecialSummonIds.Clear();
            if (!won)
            {
                LoseBattle(p);
                return;
            }
            foreach (var h in State.Standing(p)) GainXp(h, 6);
            p.AddLog(kind == SpecialFight.Agguato ? "Respinto l'agguato. Si riparte." : "I guardiani sono caduti.");
            p.State = kind == SpecialFight.Agguato ? p.ResumeState : PartyState.Viaggio;
            if (kind == SpecialFight.Guardia) Arrive(p);
        }

        /// <summary>Guardiani di un altro Lord nel luogo d'arrivo: vanno battuti prima della missione.</summary>
        private bool GuardsBlock(Party p)
        {
            var lordId = LordOfParty(p);
            var guards = GuardsAt(p.TargetRegionId).Where(m => m.LordId != lordId).ToList();
            if (guards.Count == 0) return false;
            StartSummonFight(p, guards, SpecialFight.Guardia);
            return true;
        }

        // ------------------------------------------------------------------ assedi

        /// <summary>Un warlock lascia il party e va ad assediare un luogo abitato.</summary>
        public string StartSiege(string lordId, string heroId, string regionId)
        {
            var lord = State.Lord(lordId);
            var hero = State.Hero(heroId);
            var r = State.Region(regionId);
            if (lord == null || r == null) return "Non valido.";
            if (hero?.Pact == null || hero.Pact.LordId != lord.Id) return "Non è un tuo warlock.";
            if (!r.Inhabited) return "Un luogo disabitato si reclama con i mostri, senza assedio.";
            if (r.OwnerLordId == lord.Id) return "È già tua.";
            if (SiegeAt(r.Id) != null) return "Qualcuno lo sta già assediando.";
            if (State.Sieges.Any(s => s.HeroId == heroId)) return "Sta già assediando un altro luogo.";
            if (!hero.CanFight) return "Non è in condizione di combattere.";
            if (State.Party(hero.PartyId)?.State == PartyState.Battaglia) return "Sta combattendo: aspetta la fine dello scontro.";

            var siege = new Siege
            {
                Id = State.NewId("as"),
                LordId = lord.Id,
                HeroId = hero.Id,
                RegionId = r.Id,
                Supplies = Math.Max(0, 2 + 2 * Walls(r) + (r.Category == ZoneCategory.Capitale ? 3 : 0) - (Has(lord.Id, Boon.Carestia) ? 2 : 0))
            };
            State.Sieges.Add(siege);
            var p = Order(hero, r.Id, MissionType.Assedio, $"assediare {r.Name}", null);
            siege.PartyId = p.Id;
            return null;
        }

        private void SiegeArrived(Party p)
        {
            var siege = State.Sieges.FirstOrDefault(s => s.PartyId == p.Id);
            var region = State.Region(p.TargetRegionId);
            p.State = PartyState.Presidio;
            if (siege == null) return;
            siege.Arrived = true;
            p.AddLog($"Arrivati a {region.Name}. Inizia l'assedio.");
            Emit("assedio", State.Members(p).ToList(), region.Id, siege.LordId, region.Name);
        }

        public string Assault(string lordId, string siegeId) => Assault(lordId, siegeId, out _);

        public string Assault(string lordId, string siegeId, out SiegeResult result)
        {
            result = null;
            var s = State.Sieges.FirstOrDefault(x => x.Id == siegeId);
            if (s == null || s.LordId != lordId) return "Assedio non trovato.";
            if (!s.Arrived) return "Il warlock non è ancora arrivato.";
            var walls = Walls(State.Region(s.RegionId));
            if (s.Equipment < walls) return $"Servono {walls} macchine d'assedio per le mura (ne hai {s.Equipment}).";
            result = ResolveSiege(s, sortie: false);
            return null;
        }

        public string LiftSiege(string lordId, string siegeId)
        {
            var s = State.Sieges.FirstOrDefault(x => x.Id == siegeId);
            if (s == null || s.LordId != lordId) return "Assedio non trovato.";
            EndSiege(s, "assedio tolto");
            return null;
        }

        private void EndSiege(Siege s, string outcome)
        {
            State.Sieges.Remove(s);
            State.Summons.RemoveAll(m => m.SiegeId == s.Id && m.Task == SummonTask.Assedio);
            var p = State.Party(s.PartyId);
            if (p != null && p.State != PartyState.Finita) Disband(p, outcome);
        }

        private SiegeResult ResolveSiege(Siege s, bool sortie)
        {
            var r = State.Region(s.RegionId);
            var lord = State.Lord(s.LordId);
            var hero = State.Hero(s.HeroId);
            var attack = AttackForce(s);
            var defense = Defense(r, s.LordId);
            var won = R.NextDouble() < WinChance(attack, defense);
            var result = new SiegeResult { Won = won, Attack = attack, Defense = defense };
            var heroes = hero != null ? new[] { hero } : null;

            if (won)
            {
                // Perdite proporzionali alla forza dei difensori.
                var lossShare = Math.Min(0.9, 0.5 * defense / Math.Max(1.0, attack));
                LoseSummonStrength(s, (int)Math.Round(State.Summons.Where(m => m.SiegeId == s.Id).Sum(m => m.Strength) * lossShare));
                if (hero != null)
                {
                    hero.Hp = Math.Max(1, hero.Hp - (int)Math.Round(hero.MaxHp * lossShare * 0.5));
                    hero.AddStress(2);
                    GainXp(hero, 10 + 5 * (int)r.Category);
                }
                var survivors = State.Summons.Where(m => m.SiegeId == s.Id).ToList();
                Conquer(r, lord, sortie ? "la sortita è fallita e le porte sono cadute" : "presa d'assalto", hero);
                foreach (var m in survivors)
                {
                    m.Task = SummonTask.Guardia;
                    m.SiegeId = null;
                    m.UntilDay = State.Day + GuardDays;
                }
                var loot = ZoneIncome(r) * PillageDays;
                lord.Earn(loot);
                result.Text = $"{r.Name} è tua. Saccheggio: {loot} Potere.";
                State.Sieges.Remove(s);
                var p = State.Party(s.PartyId);
                if (p != null) Disband(p, "conquista");
            }
            else
            {
                var lossShare = Math.Min(0.9, 0.5 * attack / Math.Max(1.0, defense));
                if (r.Category != ZoneCategory.Disabitato || r.OwnerLordId != null)
                    r.Garrison = Math.Max(1, Garrison(r) - (int)Math.Round(Garrison(r) * lossShare));
                if (hero != null)
                {
                    hero.Hp = Math.Max(1, hero.Hp / 3);
                    hero.AddStress(4);
                }
                var e = Emit("assalto_fallito", heroes, r.Id, lord.Id, r.Name);
                e.Extra["luogo"] = CategoryName(r.Category);
                result.Text = sortie ? $"I difensori di {r.Name} escono e spezzano l'assedio." : $"L'assalto a {r.Name} fallisce.";
                EndSiege(s, "assedio respinto");
            }
            return result;
        }

        private void LoseSummonStrength(Siege s, int amount)
        {
            foreach (var m in State.Summons.Where(x => x.SiegeId == s.Id).OrderBy(x => x.Strength).ToList())
            {
                if (amount <= 0) break;
                var take = Math.Min(amount, m.Strength);
                m.Strength -= take;
                amount -= take;
                if (m.Strength <= 0) State.Summons.Remove(m);
            }
        }

        // ------------------------------------------------------------------ giorno

        private void ConquestDay()
        {
            var day = State.Day;

            // Rendita e guarnigioni.
            foreach (var r in State.Map.Regions)
            {
                if (r.OwnerLordId != null)
                {
                    var owner = State.Lord(r.OwnerLordId);
                    if (owner == null) r.OwnerLordId = null;
                    else if (!owner.InOblivion) owner.Earn(ZoneIncome(r));
                }
                if (SiegeAt(r.Id)?.Arrived == true) continue;
                var full = BaseGarrison(r);
                var now = Garrison(r);
                if (now < full) r.Garrison = Math.Min(full, now + Math.Max(1, full / 20));
            }

            // I mostri tornano nel loro mondo.
            State.Summons.RemoveAll(m => m.UntilDay > 0 && m.UntilDay <= day);

            // Influenza: cresce dove c'è un mostro a seminarla, altrimenti cala.
            foreach (var r in State.Map.Regions)
            {
                var spreading = State.Summons.Where(m => m.Task == SummonTask.Influenza && m.RegionId == r.Id).GroupBy(m => m.LordId).ToDictionary(g => g.Key, g => g.Sum(m => m.Strength));
                foreach (var lordId in r.Influence.Keys.Concat(spreading.Keys).Distinct().ToList())
                {
                    var v = r.InfluenceOf(lordId);
                    v = spreading.TryGetValue(lordId, out var str) ? v + (int)Math.Ceiling(str / 6.0 * (Has(lordId, Boon.Sussurri) ? 1.5 : 1)) : v - 1;
                    v = Math.Max(0, Math.Min(100, v));
                    if (v == 0) r.Influence.Remove(lordId);
                    else r.Influence[lordId] = v;
                    if (v >= 100 && r.OwnerLordId != lordId && SiegeAt(r.Id) == null && State.Lord(lordId) is Lord l)
                    {
                        State.Summons.RemoveAll(m => m.Task == SummonTask.Influenza && m.RegionId == r.Id && m.LordId == lordId);
                        Conquer(r, l, "si è ribellata e ora ti venera");
                    }
                }
            }

            // Assedi.
            foreach (var s in State.Sieges.ToList())
            {
                var hero = State.Hero(s.HeroId);
                var p = State.Party(s.PartyId);
                if (hero == null || !hero.Alive || p == null || p.State == PartyState.Finita)
                {
                    EndSiege(s, "assedio abbandonato");
                    continue;
                }
                if (!s.Arrived) continue;
                var r = State.Region(s.RegionId);
                s.Days++;
                s.Equipment = Math.Min(Walls(r), s.Equipment + (Has(s.LordId, Boon.Ariete) ? 2 : 1));
                if (s.Supplies > 0) s.Supplies--;
                else r.Garrison = Math.Max(0, Garrison(r) - Math.Max(1, Garrison(r) / 10));

                if (Garrison(r) <= 0)
                {
                    // La fame apre le porte.
                    ResolveSiege(s, sortie: false);
                    continue;
                }
                var attack = AttackForce(s);
                var defense = Defense(r, s.LordId);
                if (defense > attack * 1.5 && R.Chance(0.3))
                {
                    ResolveSiege(s, sortie: true);
                    continue;
                }
                var lord = State.Lord(s.LordId);
                if (lord != null && !lord.IsPlayer && CanAssault(s) && (WinChance(attack, defense) >= 0.55 || s.Days >= 20))
                    ResolveSiege(s, sortie: false);
            }
        }

        // ------------------------------------------------------------------ IA dei Lord rivali

        private void RivalConquest(Lord lord)
        {
            if (!R.Chance(0.08)) return;
            var affordable = SummonKind.All.Where(k => SummonCost(lord.Id, k) <= lord.Power / 2).ToList();
            if (affordable.Count == 0) return;
            var player = State.Player;
            var roll = R.NextDouble();

            if (roll < 0.25)
            {
                // Disturba: un guardiano dove ti serve (Sigillo o reliquia).
                var spots = player.Seals.Where(x => !x.Completed).Select(x => x.RegionId)
                    .Concat(State.RelicQuests.Where(q => !q.Completed).Select(q => q.RegionId))
                    .Where(id => State.Region(id)?.OwnerLordId == null || State.Region(id).OwnerLordId == lord.Id)
                    .Where(id => !GuardsAt(id).Any(m => m.LordId == lord.Id)).ToList();
                if (spots.Count > 0) SummonMonster(lord.Id, R.Pick(affordable).Index, SummonTask.Guardia, R.Pick(spots));
                return;
            }
            if (roll < 0.4)
            {
                var prey = State.Parties.Where(p => LordOfParty(p) == player.Id && p.State == PartyState.Viaggio && p.Special == SpecialFight.Nessuno).ToList();
                if (prey.Count > 0) SummonMonster(lord.Id, affordable.Last().Index, SummonTask.Agguato, R.Pick(prey).Id);
                return;
            }
            if (roll < 0.7)
            {
                var strongest = affordable.Last();
                var ruins = State.Map.Regions.Where(r => !r.Inhabited && r.OwnerLordId != lord.Id && SiegeAt(r.Id) == null && Defense(r, lord.Id) < strongest.Strength).ToList();
                if (ruins.Count == 0) return;
                // Le rovine con reliquie custodite da altri fanno gola più di tutte.
                var target = ruins.FirstOrDefault(r => Items.Any(i => i.State == RelicItemState.Custodita && i.RegionId == r.Id)) ?? R.Pick(ruins);
                var kind = affordable.First(k => k.Strength > Defense(target, lord.Id));
                Claim(lord.Id, target.Id, kind.Index);
                return;
            }
            if (roll < 0.85)
            {
                var towns = State.Map.Regions.Where(r => r.Inhabited && r.OwnerLordId != lord.Id && r.Category <= ZoneCategory.Citta).ToList();
                if (towns.Count > 0) SummonMonster(lord.Id, affordable[0].Index, SummonTask.Influenza, R.Pick(towns).Id);
                return;
            }

            // Assedio: un warlock libero e un villaggio alla sua portata.
            var warlock = State.WarlocksOf(lord.Id).Where(h => h.PartyId == null && h.CanFight && State.Sieges.All(s => s.HeroId != h.Id)).OrderByDescending(h => h.Level).FirstOrDefault();
            if (warlock == null) return;
            var budget = lord.Power / 2;
            var targets = State.Map.Regions
                .Where(r => r.Inhabited && r.OwnerLordId != lord.Id && SiegeAt(r.Id) == null && r.Category <= ZoneCategory.Citta)
                .Where(r => Defense(r, lord.Id) < HeroForce(warlock) + budget * 1.5)
                .ToList();
            if (targets.Count == 0) return;
            var town = R.Pick(targets);
            if (StartSiege(lord.Id, warlock.Id, town.Id) != null) return;
            var siege = SiegeAt(town.Id);
            while (siege != null && AttackForce(siege) < Defense(town, lord.Id) * 1.2)
            {
                var k = SummonKind.All.Where(x => SummonCost(lord.Id, x) <= lord.Power / 2).LastOrDefault();
                if (k == null || SummonMonster(lord.Id, k.Index, SummonTask.Assedio, siege.Id) != null) break;
            }
        }
    }
}
