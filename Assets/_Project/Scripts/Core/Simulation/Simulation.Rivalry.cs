using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Le mosse che un Lord rivale prepara: le stesse possibilità del giocatore.</summary>
    public enum SchemeKind
    {
        /// <summary>Mostri evocati su una compagnia in viaggio.</summary>
        Agguato,
        /// <summary>Un luogo abitato, assediato dal suo warlock con i mostri.</summary>
        Assedio,
        /// <summary>Una rovina reclamata con i mostri.</summary>
        Presa,
        /// <summary>Un mostro a seminare il suo nome in una città.</summary>
        Influenza,
        /// <summary>Una sfida per una reliquia, chiesta a un gruppo su cui ha influenza.</summary>
        Reliquia,
        /// <summary>Una reliquia di un altro Lord: intercetta chi la porta o prende la rovina dove è custodita.</summary>
        Furto,
        /// <summary>Il suo warlock va a cercare quello di un altro Lord: Incrocio.</summary>
        Caccia,
        /// <summary>Un mostro di guardia in un suo luogo.</summary>
        Guardia
    }

    /// <summary>
    /// Un complotto di un Lord rivale: lo prepara in segreto per qualche giorno, poi lo mette in atto.
    /// Il giocatore lo vede solo se uno dei suoi personaggi lo scopre (in avventura o indagando).
    /// </summary>
    public sealed class RivalScheme
    {
        public string Id { get; set; }
        public string LordId { get; set; }
        public SchemeKind Kind { get; set; }
        /// <summary>Compagnia, zona, reliquia o sfida presa di mira.</summary>
        public string TargetId { get; set; }
        /// <summary>Per le reliquie richieste: il gruppo a cui la chiede.</summary>
        public string HelperId { get; set; }
        public string RegionId { get; set; }
        public int StartDay { get; set; }
        public int ExecuteDay { get; set; }
        /// <summary>Cosa vuole fare, in terza persona ("vuole prendersi Palude di Brago").</summary>
        public string Text { get; set; }
        /// <summary>A cosa gli serve ("per il Sigillo: Il Fango che Parla").</summary>
        public string Purpose { get; set; }
        public bool Done { get; set; }
        public string Outcome { get; set; }
        public bool Discovered { get; set; }
        public string DiscoveredBy { get; set; }
        public int DiscoveredDay { get; set; }

        public string KindLabel => Kind switch
        {
            SchemeKind.Agguato => "Agguato",
            SchemeKind.Assedio => "Assedio",
            SchemeKind.Presa => "Presa di una rovina",
            SchemeKind.Influenza => "Influenza",
            SchemeKind.Reliquia => "Reliquia",
            SchemeKind.Furto => "Furto",
            SchemeKind.Guardia => "Guardia",
            _ => "Caccia"
        };
    }

    public sealed partial class Simulation
    {
        /// <summary>Quante mosse prepara insieme: più Potere ha, più ne regge.</summary>
        private static int MaxSchemesFor(Lord lord) =>
            Math.Min(Balance.Current.rivalSchemesMax, Balance.Current.rivalSchemesBase + lord.Power / Math.Max(1, Balance.Current.rivalSchemesPowerStep));
        /// <summary>Se il bersaglio non è pronto, il complotto aspetta al massimo questi giorni prima di cadere.</summary>
        public const int SchemePatienceDays = 4;
        public const int HuntDays = 20;

        public IEnumerable<RivalScheme> ActiveSchemes => State.Schemes.Where(s => !s.Done);
        /// <summary>I complotti in corso che i tuoi personaggi hanno scoperto.</summary>
        public IEnumerable<RivalScheme> DiscoveredSchemes => ActiveSchemes.Where(s => s.Discovered);

        /// <summary>Il rivale ti serba rancore: ogni tuo successo lo rende più ostile verso di te.</summary>
        private void AddGrudge(string lordId, int amount)
        {
            var lord = State.Lord(lordId);
            if (lord == null || lord.IsPlayer) return;
            lord.Grudge = Math.Max(0, Math.Min(100, lord.Grudge + amount));
        }

        private void GrudgeAgainstPlayer(int amount)
        {
            foreach (var l in State.Rivals) AddGrudge(l.Id, amount);
        }

        /// <summary>Ogni giorno: i rivali preparano e mettono in atto i loro complotti, i tuoi personaggi possono scoprirli.</summary>
        private void RivalryDay(int day)
        {
            if (day % 3 == 0) GrudgeAgainstPlayer(1);

            foreach (var s in ActiveSchemes.Where(s => day >= s.ExecuteDay).ToList()) Execute(s, day);
            KeepHunting(day);

            foreach (var lord in State.Rivals.Where(l => !l.InOblivion))
            {
                if (ActiveSchemes.Count(s => s.LordId == lord.Id) >= MaxSchemesFor(lord)) continue;
                if (!R.Chance(Balance.Current.rivalSchemeChance)) continue;
                Plan(lord, day);
            }

            Overhear();
        }

        private Hero FreeRivalWarlock(Lord lord) =>
            State.WarlocksOf(lord.Id).Where(h => h.CanFight && !h.IsHunter && State.Party(h.PartyId)?.State != PartyState.Battaglia
                                                   && State.Party(h.PartyId)?.Mission != MissionType.Intercetta
                                                   // Chi lavora a un Sigillo non viene distolto: è il suo obiettivo principale.
                                                   && State.Party(h.PartyId)?.Mission != MissionType.Sigillo
                                                   && State.Sieges.All(x => x.HeroId != h.Id))
                .OrderByDescending(h => h.Level).FirstOrDefault();

        private SummonKind StrongestAffordable(Lord lord, int budget) =>
            SummonKind.All.Where(k => SummonCost(lord.Id, k) <= budget).OrderByDescending(k => k.Strength).FirstOrDefault();

        /// <summary>
        /// Sceglie la prossima mossa pensando ai suoi obiettivi: il Sigillo che gli manca, il Potere che gli serve,
        /// le reliquie, e chi gli sta tra i piedi. Usa gli stessi strumenti del giocatore.
        /// </summary>
        private void Plan(Lord lord, int day)
        {
            var options = new List<(RivalScheme s, int weight)>();
            var warlock = FreeRivalWarlock(lord);
            // Se il suo warlock può già compiere un Sigillo, non lo spreca in assedi o reliquie: ci pensa PursueSeal.
            if (warlock != null && lord.Seals.Any(x => !x.Completed && x.Qualifies(warlock))) warlock = null;
            var seal = lord.Seals.FirstOrDefault(x => !x.Completed);
            var sealRegion = seal == null ? null : State.Region(seal.RegionId);
            var forSeal = seal == null ? null : "per il Sigillo: " + seal.Name;
            var strongest = StrongestAffordable(lord, lord.Power);

            void Add(SchemeKind kind, string target, string region, string text, string purpose, int weight, string helper = null)
            {
                if (weight <= 0 || region == null) return;
                if (ActiveSchemes.Any(x => x.Kind == kind && x.TargetId == target)) return;
                options.Add((new RivalScheme { Kind = kind, TargetId = target, RegionId = region, Text = text, Purpose = purpose, HelperId = helper }, weight));
            }

            // 1. Il Sigillo: il luogo deve essere suo o almeno libero, e nessuno deve arrivarci prima.
            if (sealRegion != null && SiegeAt(sealRegion.Id) == null)
            {
                if (sealRegion.OwnerLordId != null && sealRegion.OwnerLordId != lord.Id)
                {
                    if (!sealRegion.Inhabited && strongest != null && strongest.Strength > Defense(sealRegion, lord.Id))
                        Add(SchemeKind.Presa, sealRegion.Id, sealRegion.Id, $"vuole prendersi {sealRegion.Name}", forSeal, 6);
                    else if (sealRegion.Inhabited && warlock != null)
                        Add(SchemeKind.Assedio, sealRegion.Id, sealRegion.Id, $"vuole assediare {sealRegion.Name}", forSeal, 5);
                }
                else if (sealRegion.Inhabited && sealRegion.OwnerLordId == null && sealRegion.InfluenceOf(lord.Id) < 60
                         && SummonKind.All.Any(k => SummonCost(lord.Id, k) <= lord.Power))
                    Add(SchemeKind.Influenza, sealRegion.Id, sealRegion.Id, $"vuole che {sealRegion.Name} preghi lui", forSeal, 2);

                foreach (var p in State.Parties.Where(p => p.State != PartyState.Finita && LordOfParty(p) is string other && other != lord.Id
                                                          && (p.TargetRegionId == sealRegion.Id || RegionOf(p) == sealRegion.Id)))
                {
                    var names = TemplateList(State.Members(p));
                    if (p.State == PartyState.Viaggio && strongest != null)
                        Add(SchemeKind.Agguato, p.Id, p.TargetRegionId, $"vuole fermare {names} prima che arrivino a {sealRegion.Name}", forSeal, 4);
                    var theirWarlock = State.Members(p).FirstOrDefault(h => h.IsWarlock);
                    if (warlock != null && theirWarlock != null)
                        Add(SchemeKind.Caccia, p.Id, sealRegion.Id, $"vuole togliere di mezzo {theirWarlock.FirstName}", forSeal, 3);
                }
            }

            // Il luogo del Sigillo, una volta suo, va difeso.
            if (sealRegion != null && sealRegion.OwnerLordId == lord.Id && !GuardsAt(sealRegion.Id).Any(m => m.LordId == lord.Id) && strongest != null)
                Add(SchemeKind.Guardia, sealRegion.Id, sealRegion.Id, $"vuole mettere un guardiano a {sealRegion.Name}", forSeal, 3);

            // 2. Il Potere: rovine che rendono, e con tanto Potere anche villaggi e città.
            if (strongest != null)
            {
                var ruin = State.Map.Regions.Where(r => !r.Inhabited && r.OwnerLordId != lord.Id && SiegeAt(r.Id) == null && Defense(r, lord.Id) < strongest.Strength)
                    .OrderBy(r => r.OwnerLordId == null ? 0 : 1).ThenBy(r => Defense(r, lord.Id)).FirstOrDefault();
                if (ruin != null) Add(SchemeKind.Presa, ruin.Id, ruin.Id, $"vuole prendersi {ruin.Name}", "per avere più Potere", 3);
            }
            if (warlock != null && lord.Power >= 80)
            {
                var town = State.Map.Regions.Where(r => r.Inhabited && r.OwnerLordId != lord.Id && SiegeAt(r.Id) == null && r.Category <= ZoneCategory.Citta)
                    .Where(r => Defense(r, lord.Id) < HeroForce(warlock) + lord.Power / 2 * 1.5)
                    .OrderByDescending(r => ZoneIncome(r)).ThenBy(r => Defense(r, lord.Id)).FirstOrDefault();
                if (town != null) Add(SchemeKind.Assedio, town.Id, town.Id, $"vuole assediare {town.Name}", "per allargare il suo dominio", 2 + lord.Power / 150);
            }

            // 3. Le reliquie: le chiede a un gruppo su cui ha abbastanza influenza, come fai tu.
            var candidates = RelicCandidates(lord.Id).Where(c => c.Busy == null).ToList();
            foreach (var q in State.RelicQuests.Where(q => !q.Completed && State.Parties.All(p => p.RelicQuestId != q.Id)).OrderBy(q => q.Difficulty))
            {
                var c = candidates.FirstOrDefault(x => x.Influence >= RequiredInfluence(q) && RequestCost(x, q) <= lord.Power);
                if (c == null) continue;
                Add(SchemeKind.Reliquia, q.Id, q.RegionId, $"vuole {q.Item?.Name ?? q.Name}", "per rafforzare i suoi patti", 2, c.TargetId);
                break;
            }

            // 4. Le reliquie degli altri e i conti in sospeso.
            if (warlock != null)
            {
                foreach (var i in Items.Where(i => i.LordId != null && i.LordId != lord.Id && (i.State == RelicItemState.Portata || i.State == RelicItemState.Custodita)))
                {
                    var hostility = State.Lord(i.LordId)?.IsPlayer == true ? lord.Grudge / 25 : 0;
                    var holder = State.Hero(i.HolderHeroId);
                    if (i.State == RelicItemState.Portata && holder?.PartyId != null)
                        Add(SchemeKind.Furto, i.Id, holder.RegionId, $"vuole strappare {i.Name} a {holder.FirstName}", "per rafforzare i suoi patti", 2 + hostility);
                    else if (i.State == RelicItemState.Custodita)
                        Add(SchemeKind.Furto, i.Id, i.RegionId, $"vuole {i.Name}, custodita a {State.Region(i.RegionId)?.Name}", "per rafforzare i suoi patti", 1 + hostility);
                }
                if (lord.Grudge >= 40)
                {
                    var prey = State.Parties.Where(p => p.State != PartyState.Finita && LordOfParty(p) == State.Player.Id && State.Members(p).Any(h => h.IsWarlock))
                        .OrderByDescending(p => State.Members(p).Max(h => h.Level)).FirstOrDefault();
                    if (prey != null)
                        Add(SchemeKind.Caccia, prey.Id, RegionOf(prey), $"vuole togliere di mezzo {State.Members(prey).First(h => h.IsWarlock).FirstName}", "per vendetta", lord.Grudge / 25);
                }
            }

            if (options.Count == 0) return;
            var bag = options.SelectMany(o => Enumerable.Repeat(o.s, o.weight)).ToList();
            var s = R.Pick(bag);
            s.Id = State.NewId("tr");
            s.LordId = lord.Id;
            s.StartDay = day;
            s.ExecuteDay = day + PrepDays(s.Kind);
            State.Schemes.Add(s);
        }

        private int PrepDays(SchemeKind kind) => kind switch
        {
            SchemeKind.Agguato => 1 + R.Range(0, 3),
            SchemeKind.Influenza => 1 + R.Range(0, 2),
            SchemeKind.Reliquia => 1 + R.Range(0, 2),
            SchemeKind.Caccia => 1 + R.Range(0, 3),
            _ => 2 + R.Range(0, 4)
        };

        /// <summary>Il complotto scatta. Se il bersaglio non è pronto aspetta un po', poi cade.</summary>
        private void Execute(RivalScheme s, int day)
        {
            var lord = State.Lord(s.LordId);
            var outcome = lord == null || lord.InOblivion ? "il Lord è sparito" : Try(s, lord);
            if (outcome == null)
            {
                s.Done = true;
                s.Outcome = "eseguito";
                return;
            }
            if (outcome == "aspetta" && day - s.ExecuteDay < SchemePatienceDays) return;
            s.Done = true;
            s.Outcome = outcome == "aspetta" ? "il bersaglio gli è sfuggito" : outcome;
            if (!s.Discovered) return;
            var e = Emit("trama_fallita", null, s.RegionId, s.LordId, s.Text);
            e.Extra["motivo"] = s.Outcome;
        }

        /// <summary>Null se riuscito, "aspetta" se va rimandato, altrimenti il motivo del fallimento.</summary>
        private string Try(RivalScheme s, Lord lord)
        {
            switch (s.Kind)
            {
                case SchemeKind.Agguato:
                {
                    var p = State.Party(s.TargetId);
                    if (p == null || p.State == PartyState.Finita) return "la compagnia non c'è più";
                    if (p.State != PartyState.Viaggio || p.Special != SpecialFight.Nessuno) return "aspetta";
                    var kind = SummonKind.All.Where(k => SummonCost(lord.Id, k) <= lord.Power).OrderByDescending(k => k.Strength)
                        .FirstOrDefault(k => k.Strength <= Math.Max(8, State.Standing(p).Sum(HeroForce)));
                    kind ??= SummonKind.All.FirstOrDefault(k => SummonCost(lord.Id, k) <= lord.Power);
                    if (kind == null) return "non ha abbastanza Potere";
                    return SummonMonster(lord.Id, kind.Index, SummonTask.Agguato, p.Id) == null ? null : "aspetta";
                }
                case SchemeKind.Presa:
                    return TakeRuin(lord, State.Region(s.TargetId));
                case SchemeKind.Assedio:
                {
                    var r = State.Region(s.TargetId);
                    if (r == null || r.OwnerLordId == lord.Id) return "il luogo è già suo";
                    if (SiegeAt(r.Id) != null) return "aspetta";
                    var warlock = FreeRivalWarlock(lord);
                    if (warlock == null || StartSiege(lord.Id, warlock.Id, r.Id) != null) return "aspetta";
                    var siege = SiegeAt(r.Id);
                    while (siege != null && AttackForce(siege) < Defense(r, lord.Id) * 1.2)
                    {
                        var k = SummonKind.All.Where(x => SummonCost(lord.Id, x) <= lord.Power / 2).LastOrDefault();
                        if (k == null || SummonMonster(lord.Id, k.Index, SummonTask.Assedio, siege.Id) != null) break;
                    }
                    return null;
                }
                case SchemeKind.Influenza:
                {
                    var r = State.Region(s.TargetId);
                    if (r == null || r.OwnerLordId == lord.Id) return "il luogo è già suo";
                    var kind = SummonKind.All.FirstOrDefault(k => SummonCost(lord.Id, k) <= lord.Power);
                    if (kind == null) return "non ha abbastanza Potere";
                    return SummonMonster(lord.Id, kind.Index, SummonTask.Influenza, r.Id) == null ? null : "non ha abbastanza Potere";
                }
                case SchemeKind.Guardia:
                {
                    var r = State.Region(s.TargetId);
                    if (r == null || r.OwnerLordId != lord.Id) return "il luogo non è più suo";
                    var kind = StrongestAffordable(lord, lord.Power / 2) ?? SummonKind.All.FirstOrDefault(k => SummonCost(lord.Id, k) <= lord.Power);
                    if (kind == null) return "non ha abbastanza Potere";
                    return SummonMonster(lord.Id, kind.Index, SummonTask.Guardia, r.Id) == null ? null : "non ha abbastanza Potere";
                }
                case SchemeKind.Reliquia:
                {
                    var result = RequestRelic(s.TargetId, s.HelperId, lord);
                    if (result.Error != null) return "aspetta";
                    return result.Refused ? "chi doveva prenderla si è rifiutato" : null;
                }
                case SchemeKind.Furto:
                {
                    var item = Item(s.TargetId);
                    if (item == null || item.LordId == null || item.LordId == lord.Id) return "la reliquia ha cambiato mani";
                    if (item.State == RelicItemState.Custodita) return TakeRuin(lord, State.Region(item.RegionId));
                    var holder = State.Hero(item.HolderHeroId);
                    var prey = State.Party(holder?.PartyId);
                    if (prey == null) return "aspetta";
                    return SendHunt(lord, prey, $"strappare {item.Name} a {holder.FirstName}");
                }
                default:
                {
                    var prey = State.Party(s.TargetId);
                    if (prey == null || prey.State == PartyState.Finita) return "la compagnia non c'è più";
                    if (!State.Members(prey).Any(h => h.IsWarlock)) return "il warlock non c'è più";
                    return SendHunt(lord, prey, $"affrontare {State.Members(prey).First(h => h.IsWarlock).FirstName}");
                }
            }
        }

        private string TakeRuin(Lord lord, Region r)
        {
            if (r == null || r.OwnerLordId == lord.Id) return "il luogo è già suo";
            if (SiegeAt(r.Id) != null) return "aspetta";
            var kind = SummonKind.All.Where(k => SummonCost(lord.Id, k) <= lord.Power).OrderBy(k => k.Strength)
                .FirstOrDefault(k => k.Strength > Defense(r, lord.Id));
            if (kind == null) return "le difese hanno retto";
            return Claim(lord.Id, r.Id, kind.Index) == null ? null : "le difese hanno retto";
        }

        /// <summary>Il warlock del rivale parte per intercettare una compagnia: quando la raggiunge nasce un Incrocio.</summary>
        private string SendHunt(Lord lord, Party prey, string text)
        {
            var warlock = FreeRivalWarlock(lord);
            if (warlock == null) return "aspetta";
            // Va ad aspettarli dove sono diretti: lì si fermano a combattere, ed è lì che li trova.
            var where = prey.State == PartyState.Viaggio ? prey.TargetRegionId : RegionOf(prey);
            var o = Ask(warlock, MissionType.Intercetta, where, text);
            if (o.Refused) return "il suo warlock ha rifiutato";
            var p = o.Party;
            p.TargetPartyId = prey.Id;
            p.TargetHeroId = State.Members(prey).FirstOrDefault(h => h.IsWarlock)?.Id;
            if (State.Members(p).First().RegionId == where) p.State = PartyState.Presidio;
            return null;
        }

        /// <summary>I cacciatori dei rivali seguono la preda anche quando cambia compagnia; dopo un po' si stancano.</summary>
        private void KeepHunting(int day)
        {
            foreach (var p in State.Parties.Where(p => p.Mission == MissionType.Intercetta && State.Lord(p.LordId)?.IsPlayer == false).ToList())
            {
                if (p.State == PartyState.Battaglia || p.State == PartyState.Fermo) continue;
                var prey = State.Party(p.TargetPartyId);
                if (prey == null || prey.State == PartyState.Finita)
                {
                    prey = State.Party(State.Hero(p.TargetHeroId)?.PartyId);
                    if (prey != null) p.TargetPartyId = prey.Id;
                }
                if (prey == null || day - p.StartDay > HuntDays)
                {
                    p.AddLog("La preda è sfuggita. Tornano indietro.");
                    Disband(p, "caccia fallita");
                }
            }
        }

        // ------------------------------------------------------------------ scoperta dei complotti

        /// <summary>Dove un complotto lascia tracce: il luogo preso di mira e dove si muovono i suoi mostri e i suoi warlock in missione.</summary>
        private HashSet<string> SchemeTraces(RivalScheme s)
        {
            var set = new HashSet<string> { s.RegionId };
            var target = State.Party(s.TargetId);
            if (target != null) set.Add(RegionOf(target));
            foreach (var m in State.Summons.Where(m => m.LordId == s.LordId)) set.Add(m.RegionId);
            foreach (var p in State.Parties.Where(p => p.LordId == s.LordId && p.Mission != MissionType.Avventura)) set.Add(RegionOf(p));
            return set;
        }

        private static double CuriosityBonus(IEnumerable<Hero> members) => 0.08 * members.Count(h => h.Traits.Contains(Trait.Curioso));

        /// <summary>
        /// In avventura, i tuoi personaggi possono scoprire per caso un complotto: se passano dove lascia tracce,
        /// o se sono loro il bersaglio. I curiosi ci arrivano più facilmente.
        /// </summary>
        private void Overhear()
        {
            var player = State.Player;
            var hidden = ActiveSchemes.Where(s => !s.Discovered && s.LordId != player.Id).ToList();
            if (hidden.Count == 0) return;
            foreach (var p in State.Parties.Where(p => p.State != PartyState.Finita && p.Mission != MissionType.Indagine && LordOfParty(p) == player.Id))
            {
                var members = State.Standing(p).ToList();
                if (members.Count == 0) continue;
                var here = RegionOf(p);
                foreach (var s in hidden.Where(s => !s.Discovered))
                {
                    var targeted = s.TargetId == p.Id;
                    if (!targeted && !SchemeTraces(s).Contains(here)) continue;
                    if (R.Chance(0.06 + CuriosityBonus(members) + (targeted ? 0.06 : 0))) Discover(s, Finder(members));
                }
            }
        }

        private Hero Finder(IReadOnlyList<Hero> members) => members.FirstOrDefault(h => h.Traits.Contains(Trait.Curioso)) ?? R.Pick(members);

        /// <summary>Dopo aver battuto i mostri o il warlock di un Lord, i tuoi possono scoprire cosa sta tramando.</summary>
        private void InterrogateAfterWin(Party p, string enemyLordId, double chance)
        {
            if (p == null || enemyLordId == null || LordOfParty(p) != State.Player.Id) return;
            var members = State.Standing(p).ToList();
            if (members.Count == 0) return;
            foreach (var s in ActiveSchemes.Where(s => !s.Discovered && s.LordId == enemyLordId).ToList())
                if (R.Chance(chance)) Discover(s, Finder(members));
        }

        private void Discover(RivalScheme s, Hero finder)
        {
            s.Discovered = true;
            s.DiscoveredBy = finder.Name;
            s.DiscoveredDay = State.Day;
            var e = Emit("complotto", new[] { finder }, s.RegionId, s.LordId, s.Text);
            e.Extra["scopo"] = s.Purpose;
        }

        // ------------------------------------------------------------------ missione: indagare

        public const int InvestigateDays = 2;

        /// <summary>Imponi a un tuo warlock di andare a indagare in un luogo. È un ordine: costa Diffidenza come gli altri.</summary>
        public string OrderInvestigate(string heroId, string regionId)
        {
            var hero = State.Hero(heroId);
            var r = State.Region(regionId);
            if (hero?.Pact == null || hero.Pact.LordId != State.Player.Id) return "Non è un tuo warlock.";
            if (r == null) return "Luogo sconosciuto.";
            if (!hero.CanFight) return $"{hero.FirstName} non è in condizione di viaggiare.";
            var current = State.Party(hero.PartyId);
            if (current?.State == PartyState.Battaglia || current?.State == PartyState.Fermo) return "Sta combattendo: aspetta la fine dello scontro.";
            if (current?.Mission == MissionType.Assedio || current?.Mission == MissionType.Consegna || current?.Mission == MissionType.Reliquia)
                return "È già in missione per te.";
            var o = Ask(hero, MissionType.Indagine, r.Id, $"indagare a {r.Name}");
            LastOrder = o;
            if (o.Refused) return null;
            if (State.Members(o.Party).First().RegionId == r.Id) InvestigationArrived(o.Party);
            return null;
        }

        /// <summary>Arrivati: restano qualche giorno a fare domande.</summary>
        private void InvestigationArrived(Party p)
        {
            p.State = PartyState.Presidio;
            p.Wait = InvestigateDays * Calendar.TicksPerDay;
            p.AddLog($"Arrivati a {State.Region(p.TargetRegionId)?.Name}. Fanno domande, ascoltano, frugano.");
        }

        /// <summary>Fine dell'indagine: chi indaga di proposito trova quasi sempre le tracce che ci sono.</summary>
        private void FinishInvestigation(Party p)
        {
            var members = State.Standing(p).ToList();
            var here = p.TargetRegionId;
            var found = 0;
            if (members.Count > 0)
            {
                foreach (var s in ActiveSchemes.Where(s => !s.Discovered && s.LordId != State.Player.Id).ToList())
                {
                    var traces = SchemeTraces(s);
                    var chance = traces.Contains(here) ? 0.75 + CuriosityBonus(members)
                        : traces.Any(t => State.Map.Path(here, t).Count <= 2) ? 0.25 + CuriosityBonus(members) : 0;
                    if (chance > 0 && R.Chance(chance))
                    {
                        Discover(s, Finder(members));
                        found++;
                    }
                }
            }
            if (found == 0)
                Emit("indagine_vuota", members, here, State.Player.Id, $"indagare a {State.Region(here)?.Name}");
            p.AddLog(found == 0 ? "Nessuna traccia. Tornano indietro." : "Hanno scoperto qualcosa. Tornano indietro.");
            Disband(p, "indagine conclusa");
        }

        /// <summary>Dopo un Incrocio: il vincitore si prende le reliquie che i vinti portavano addosso.</summary>
        private void LootItems(Party winner, Party loser)
        {
            if (winner == null || loser == null) return;
            var taker = State.Standing(winner).FirstOrDefault(h => h.IsWarlock);
            if (taker == null) return;
            var loserIds = new HashSet<string>(loser.MemberIds);
            foreach (var item in Items.Where(i => i.State == RelicItemState.Portata && i.HolderHeroId != null && loserIds.Contains(i.HolderHeroId)).ToList())
            {
                var oldLord = item.LordId;
                TakeItem(item, taker);
                if (loser.ItemId == item.Id) loser.ItemId = null;
                var e = Emit("furto", new[] { taker }, RegionOf(winner), taker.Pact.LordId, item.Name);
                if (oldLord == State.Player.Id) e.Tone = Events.EventTone.Dark;
            }
        }
    }
}
