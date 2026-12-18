using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Cosa trama un Lord rivale contro di te.</summary>
    public enum SchemeKind
    {
        /// <summary>Mostri evocati piombano su una tua compagnia in viaggio.</summary>
        Agguato,
        /// <summary>Il suo warlock, con i mostri, assedia una tua zona.</summary>
        Assedio,
        /// <summary>Vuole una tua reliquia: intercetta chi la porta o prende la rovina dove la custodisci.</summary>
        Furto,
        /// <summary>Il suo warlock va a cercare il tuo: Incrocio, da guardare dall'alto.</summary>
        Caccia
    }

    /// <summary>
    /// Una trama del rivale: annunciata qualche giorno prima, così hai il tempo di reagire
    /// (spostare la compagnia, lasciare un guardiano, consegnare la reliquia).
    /// </summary>
    public sealed class RivalScheme
    {
        public string Id { get; set; }
        public string LordId { get; set; }
        public SchemeKind Kind { get; set; }
        /// <summary>Compagnia, zona o reliquia presa di mira.</summary>
        public string TargetId { get; set; }
        public string RegionId { get; set; }
        public int StartDay { get; set; }
        public int ExecuteDay { get; set; }
        public string Text { get; set; }
        public bool Done { get; set; }
        public string Outcome { get; set; }

        public string KindLabel => Kind switch
        {
            SchemeKind.Agguato => "Agguato",
            SchemeKind.Assedio => "Assedio",
            SchemeKind.Furto => "Furto",
            _ => "Caccia"
        };
    }

    public sealed partial class Simulation
    {
        /// <summary>Prima di questo giorno il rivale si limita a osservarti.</summary>
        public const int SchemeGraceDays = 8;
        public const int SchemeWarningDays = 4;
        /// <summary>Se il bersaglio non è pronto, la trama aspetta al massimo questi giorni prima di cadere.</summary>
        public const int SchemePatienceDays = 4;

        public IEnumerable<RivalScheme> ActiveSchemes => State.Schemes.Where(s => !s.Done);

        /// <summary>Il rivale ti serba rancore: ogni tuo successo lo rende più aggressivo.</summary>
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

        /// <summary>Ogni giorno: il rancore sale piano, i rivali tramano e le trame scattano.</summary>
        private void RivalryDay(int day)
        {
            if (day % 3 == 0) GrudgeAgainstPlayer(1);

            foreach (var s in ActiveSchemes.Where(s => day >= s.ExecuteDay).ToList()) Execute(s, day);
            KeepHunting(day);

            if (day < SchemeGraceDays) return;
            foreach (var lord in State.Rivals.Where(l => !l.InOblivion))
            {
                if (ActiveSchemes.Any(s => s.LordId == lord.Id)) continue;
                // Un suo cacciatore è ancora in giro: prima vediamo come va.
                if (State.Parties.Any(p => p.Mission == MissionType.Intercetta && p.LordId == lord.Id)) continue;
                if (!R.Chance(0.05 + lord.Grudge / 600.0)) continue;
                Plan(lord, day);
            }
        }

        private Hero FreeRivalWarlock(Lord lord) =>
            State.WarlocksOf(lord.Id).Where(h => h.CanFight && !h.IsHunter && State.Party(h.PartyId)?.State != PartyState.Battaglia
                                                   && State.Sieges.All(x => x.HeroId != h.Id))
                .OrderByDescending(h => h.Level).FirstOrDefault();

        private List<Party> PlayerParties(Func<Party, bool> filter = null) =>
            State.Parties.Where(p => LordOfParty(p) == State.Player.Id && p.State != PartyState.Finita && p.Special == SpecialFight.Nessuno
                                     && (filter == null || filter(p))).ToList();

        /// <summary>Sceglie una trama tra quelle possibili ora e la annuncia.</summary>
        private void Plan(Lord lord, int day)
        {
            var player = State.Player;
            var options = new List<(SchemeKind kind, string target, string region, string text, int weight)>();
            var warlock = FreeRivalWarlock(lord);

            var travelling = PlayerParties(p => p.State == PartyState.Viaggio || p.State == PartyState.Pausa);
            if (travelling.Count > 0 && SummonKind.All.Any(k => SummonCost(lord.Id, k) <= lord.Power))
            {
                var p = R.Pick(travelling);
                options.Add((SchemeKind.Agguato, p.Id, p.TargetRegionId,
                    $"prepara un agguato contro {TemplateList(State.Members(p))} sulla strada per {State.Region(p.TargetRegionId)?.Name}", 3));
            }

            // Le tue zone: le rovine si prendono con i mostri, i luoghi abitati con un assedio guidato dal suo warlock.
            var zones = State.Map.Regions.Where(r => r.OwnerLordId == player.Id && SiegeAt(r.Id) == null && (warlock != null || !r.Inhabited)).ToList();
            if (zones.Count > 0)
            {
                var z = zones.OrderBy(r => Defense(r, lord.Id)).First();
                var how = z.Inhabited ? $"{warlock.FirstName} raduna mostri per l'assedio" : "manderà i suoi mostri a prendersela";
                options.Add((SchemeKind.Assedio, z.Id, z.Id, $"vuole strapparti {z.Name}: {how}", 3 + lord.Grudge / 25));
            }

            if (warlock != null)
            {
                var carried = Items.Where(i => i.LordId == player.Id && i.State == RelicItemState.Portata && State.Hero(i.HolderHeroId)?.PartyId != null).ToList();
                var guarded = Items.Where(i => i.LordId == player.Id && i.State == RelicItemState.Custodita).ToList();
                if (carried.Count > 0)
                {
                    var i = R.Pick(carried);
                    var holder = State.Hero(i.HolderHeroId);
                    options.Add((SchemeKind.Furto, i.Id, holder.RegionId, $"ha messo gli occhi su {i.Name}: {warlock.FirstName} darà la caccia a {holder.FirstName} per prendersela", 4));
                }
                else if (guarded.Count > 0)
                {
                    var i = R.Pick(guarded);
                    options.Add((SchemeKind.Furto, i.Id, i.RegionId, $"vuole {i.Name}: manderà i suoi mostri a prendere {State.Region(i.RegionId)?.Name}", 3));
                }

                var mine = PlayerParties(p => State.Members(p).Any(h => h.IsWarlock));
                if (mine.Count > 0 && lord.Grudge >= 20)
                {
                    var p = R.Pick(mine);
                    var target = State.Members(p).First(h => h.IsWarlock);
                    options.Add((SchemeKind.Caccia, p.Id, target.RegionId, $"è stufo di {target.FirstName}: {warlock.FirstName} parte per affrontarlo", 2 + lord.Grudge / 30));
                }
            }

            if (options.Count == 0) return;
            var bag = options.SelectMany(o => Enumerable.Repeat(o, Math.Max(1, o.weight))).ToList();
            var pick = R.Pick(bag);
            var s = new RivalScheme
            {
                Id = State.NewId("tr"),
                LordId = lord.Id,
                Kind = pick.kind,
                TargetId = pick.target,
                RegionId = pick.region,
                StartDay = day,
                ExecuteDay = day + 2 + R.Range(0, SchemeWarningDays - 1),
                Text = pick.text
            };
            State.Schemes.Add(s);
            var e = Emit("trama", null, s.RegionId, lord.Id, s.Text);
            e.Extra["giorni"] = s.ExecuteDay - day;
        }

        /// <summary>La trama scatta. Se il bersaglio non è pronto aspetta un po', poi cade.</summary>
        private void Execute(RivalScheme s, int day)
        {
            var lord = State.Lord(s.LordId);
            var outcome = lord == null || lord.InOblivion ? "il rivale è sparito" : Try(s, lord);
            if (outcome == null)
            {
                s.Done = true;
                s.Outcome = "eseguita";
                return;
            }
            if (outcome == "aspetta" && day - s.ExecuteDay < SchemePatienceDays) return;
            s.Done = true;
            s.Outcome = outcome == "aspetta" ? "il bersaglio è sfuggito" : outcome;
            var e = Emit("trama_fallita", null, s.RegionId, s.LordId, s.Text);
            e.Extra["motivo"] = s.Outcome;
        }

        /// <summary>Null se riuscita, "aspetta" se va rimandata, altrimenti il motivo del fallimento.</summary>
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
                    kind = kind ?? SummonKind.All.FirstOrDefault(k => SummonCost(lord.Id, k) <= lord.Power);
                    if (kind == null) return "non ha abbastanza Potere";
                    return SummonMonster(lord.Id, kind.Index, SummonTask.Agguato, p.Id) == null ? null : "aspetta";
                }
                case SchemeKind.Assedio:
                {
                    var r = State.Region(s.TargetId);
                    if (r == null || r.OwnerLordId != State.Player.Id) return "la zona non è più tua";
                    if (SiegeAt(r.Id) != null) return "aspetta";
                    if (!r.Inhabited)
                    {
                        var monster = SummonKind.All.Where(k => SummonCost(lord.Id, k) <= lord.Power).OrderBy(k => k.Strength)
                            .FirstOrDefault(k => k.Strength > Defense(r, lord.Id));
                        if (monster == null) return "le tue difese l'hanno scoraggiato";
                        return Claim(lord.Id, r.Id, monster.Index) == null ? null : "le tue difese l'hanno scoraggiato";
                    }
                    var warlock = FreeRivalWarlock(lord);
                    if (warlock == null) return "aspetta";
                    if (StartSiege(lord.Id, warlock.Id, r.Id) != null) return "aspetta";
                    var siege = SiegeAt(r.Id);
                    while (siege != null && AttackForce(siege) < Defense(r, lord.Id) * 1.2)
                    {
                        var k = SummonKind.All.Where(x => SummonCost(lord.Id, x) <= lord.Power / 2).LastOrDefault();
                        if (k == null || SummonMonster(lord.Id, k.Index, SummonTask.Assedio, siege.Id) != null) break;
                    }
                    return null;
                }
                case SchemeKind.Furto:
                {
                    var item = Item(s.TargetId);
                    if (item == null || item.LordId != State.Player.Id) return "la reliquia non è più tua";
                    if (item.State == RelicItemState.Custodita)
                    {
                        var ruin = State.Region(item.RegionId);
                        if (ruin == null || SiegeAt(ruin.Id) != null) return "aspetta";
                        var kind = SummonKind.All.Where(k => SummonCost(lord.Id, k) <= lord.Power).OrderBy(k => k.Strength)
                            .FirstOrDefault(k => k.Strength > Defense(ruin, lord.Id));
                        if (kind == null) return "le difese della rovina reggono";
                        return Claim(lord.Id, ruin.Id, kind.Index) == null ? null : "le difese della rovina reggono";
                    }
                    var holder = State.Hero(item.HolderHeroId);
                    var prey = State.Party(holder?.PartyId);
                    if (prey == null) return "aspetta";
                    return SendHunt(lord, prey, $"strappare {item.Name} a {holder.FirstName}");
                }
                default:
                {
                    var prey = State.Party(s.TargetId);
                    if (prey == null || prey.State == PartyState.Finita) return "la compagnia non c'è più";
                    var target = State.Members(prey).FirstOrDefault(h => h.IsWarlock);
                    if (target == null) return "il tuo warlock non c'è più";
                    return SendHunt(lord, prey, $"affrontare {target.FirstName}");
                }
            }
        }

        /// <summary>Il warlock del rivale parte per intercettare una tua compagnia: quando la raggiunge nasce un Incrocio.</summary>
        private string SendHunt(Lord lord, Party prey, string text)
        {
            var warlock = FreeRivalWarlock(lord);
            if (warlock == null) return "aspetta";
            // Va ad aspettarli dove sono diretti: lì si fermano a combattere, ed è lì che li trova.
            var where = prey.State == PartyState.Viaggio ? prey.TargetRegionId : State.Members(prey).FirstOrDefault()?.RegionId ?? prey.TargetRegionId;
            var p = Order(warlock, where, MissionType.Intercetta, text, null);
            p.TargetPartyId = prey.Id;
            p.TargetHeroId = State.Members(prey).FirstOrDefault(h => h.IsWarlock && h.Pact.LordId == State.Player.Id)?.Id;
            if (State.Members(p).First().RegionId == where) p.State = PartyState.Presidio;
            Emit("caccia", new[] { warlock }, where, lord.Id, text);
            return null;
        }

        public const int HuntDays = 20;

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
                e.Extra["reliquia"] = item.Name;
                if (oldLord == State.Player.Id) e.Tone = Events.EventTone.Dark;
            }
        }
    }
}
