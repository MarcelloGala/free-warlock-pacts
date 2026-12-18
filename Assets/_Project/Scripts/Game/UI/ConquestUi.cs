using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Pezzi di interfaccia per evocazioni, zone, assedi e reliquie (usati dal negozio e dalla locanda).</summary>
    public static class ConquestUi
    {
        /// <summary>Riga di scelta del mostro da evocare.</summary>
        public static void MonsterPicker(GameController game, VisualElement parent)
        {
            var row = Ui.El("row-wrap", parent);
            foreach (var k in SummonKind.All)
            {
                var idx = k.Index;
                var cost = game.Sim.SummonCost(game.S.Player.Id, k);
                var b = Ui.Btn($"{k.Name} · {cost} Potere · Forza {k.Strength}", () => { game.SummonChoice = idx; game.MarkDirty(); },
                    "btn--small" + (game.SummonChoice == idx ? " btn--on" : ""), row);
                b.SetEnabled(game.S.Player.Power >= cost);
            }
        }

        public static SummonKind Chosen(GameController game) => SummonKind.Get(game.SummonChoice) ?? SummonKind.All[0];

        /// <summary>Il pannello di una zona: padrone, difesa, influenza, guardiani e le azioni possibili.</summary>
        public static void ZonePanel(GameController game, string regionId, VisualElement parent)
        {
            var s = game.S;
            var sim = game.Sim;
            var player = s.Player;
            var r = s.Region(regionId);
            if (r == null) return;
            var box = Ui.El("brief", parent);
            var owner = s.Lord(r.OwnerLordId);
            var title = Ui.Text($"{r.Name} · {Simulation.CategoryName(r.Category)}" + (owner != null ? $" · di {owner.Name}" : " · libera"), "brief-title", box);
            if (owner != null) title.style.color = Ui.Hex(owner.ColorHex);
            var defense = sim.Defense(r, player.Id);
            Ui.Text($"Guarnigione {Simulation.Garrison(r)} · mura {Simulation.Walls(r)} · difesa contro di te {defense} · rende {Simulation.ZoneIncome(r)} Potere al giorno", "k wrap", box);
            var influence = r.Influence.Where(kv => kv.Value > 0).Select(kv => $"{s.Lord(kv.Key)?.Name} {kv.Value}").ToList();
            if (influence.Count > 0) Ui.Text("Influenza: " + string.Join(", ", influence), "k wrap", box);
            var guards = sim.GuardsAt(r.Id).ToList();
            foreach (var g in guards)
                Ui.Text($"Di guardia: {g.Info.Name} (Forza {g.Strength}) per {s.Lord(g.LordId)?.Name}" + (g.UntilDay > 0 ? $", fino al giorno {g.UntilDay}" : ""), "k wrap", box);
            foreach (var m in s.Summons.Where(m => m.Task == SummonTask.Influenza && m.RegionId == r.Id))
                Ui.Text($"Semina influenza: {m.Info.Name} di {s.Lord(m.LordId)?.Name}", "k wrap", box);

            var siege = sim.SiegeAt(r.Id);
            if (siege != null)
            {
                SiegePanel(game, siege, box);
                return;
            }
            if (r.OwnerLordId == player.Id)
            {
                Ui.Text("È tua. Puoi lasciarci un mostro di guardia.", "k", box);
                MonsterPicker(game, box);
                var k = Chosen(game);
                Ui.Btn($"Metti di guardia: {k.Name} ({game.Sim.SummonCost(player.Id, k)})", () => game.Act(Command.Summon(k.Index, SummonTask.Guardia, r.Id)), "btn--small btn--pri", box);
                return;
            }

            MonsterPicker(game, box);
            var kind = Chosen(game);
            var actions = Ui.El("row-wrap", box);
            if (!r.Inhabited)
            {
                var ok = kind.Strength > defense;
                var claim = Ui.Btn($"Reclama con {kind.Name} ({game.Sim.SummonCost(player.Id, kind)})", () => game.Act(Command.Claim(r.Id, kind.Index)), "btn--small btn--gold", actions);
                claim.SetEnabled(ok && player.Power >= game.Sim.SummonCost(player.Id, kind));
                if (!ok) Ui.Text($"Per reclamarla serve Forza oltre {defense}.", "k", box);
            }
            else
            {
                Ui.Btn($"Semina influenza: {kind.Name} ({game.Sim.SummonCost(player.Id, kind)})", () => game.Act(Command.Summon(kind.Index, SummonTask.Influenza, r.Id)), "btn--small", actions);
            }
            if (r.OwnerLordId == null)
                Ui.Btn($"Metti di guardia: {kind.Name} ({game.Sim.SummonCost(player.Id, kind)})", () => game.Act(Command.Summon(kind.Index, SummonTask.Guardia, r.Id)), "btn--small", actions);

            if (r.Inhabited)
            {
                var warlocks = s.WarlocksOf(player.Id).Where(h => h.CanFight).ToList();
                if (warlocks.Count == 0) Ui.Text("Per assediarla serve un tuo warlock in forze.", "k", box);
                foreach (var h in warlocks)
                {
                    var hid = h.Id;
                    var chance = (int)System.Math.Round(Simulation.WinChance(Simulation.HeroForce(h), defense) * 100);
                    Ui.Btn($"Assedia con {h.FirstName} (Forza {Simulation.HeroForce(h)}, da solo {chance}%)", () => game.Act(Command.Siege(hid, r.Id)), "btn--small btn--bad", box);
                }
            }
        }

        public static void SiegePanel(GameController game, Siege siege, VisualElement parent)
        {
            var s = game.S;
            var sim = game.Sim;
            var r = s.Region(siege.RegionId);
            var lord = s.Lord(siege.LordId);
            var hero = s.Hero(siege.HeroId);
            var mine = siege.LordId == s.Player.Id;
            var box = Ui.El("brief", parent);
            Ui.Text($"Assedio di {r.Name}: {hero?.FirstName} per {lord?.Name}", "brief-title " + (mine ? "gold" : "blood"), box);
            if (!siege.Arrived)
            {
                Ui.Text($"{hero?.FirstName} è in marcia verso {r.Name}.", "k", box);
                if (mine) Ui.Btn("Annulla", () => game.Act(Command.Lift(siege.Id)), "btn--small", box);
                return;
            }
            var attack = sim.AttackForce(siege);
            var defense = sim.Defense(r, siege.LordId);
            var chance = (int)System.Math.Round(Simulation.WinChance(attack, defense) * 100);
            Ui.Text($"Giorno {siege.Days} · attacco {attack} contro difesa {defense} · vittoria {chance}%", "wrap", box);
            Ui.Text($"Provviste {siege.Supplies} giorni (poi la guarnigione cala del 10% al giorno) · macchine d'assedio {siege.Equipment}/{Simulation.Walls(r)}", "k wrap", box);
            foreach (var m in s.Summons.Where(m => m.SiegeId == siege.Id))
                Ui.Text($"Rinforzo: {m.Info.Name} (Forza {m.Strength})", "k", box);
            if (!mine) return;

            MonsterPicker(game, box);
            var k = Chosen(game);
            var player = s.Player;
            var row = Ui.El("row-wrap", box);
            Ui.Btn($"Rinforza: {k.Name} ({game.Sim.SummonCost(player.Id, k)})", () => game.Act(Command.Summon(k.Index, SummonTask.Assedio, siege.Id)), "btn--small btn--pri", row);
            var assault = Ui.Btn("Assalto!", () =>
            {
                if (game.Act(Command.Assault(siege.Id)) && game.Session.LastSiege != null) game.Toast(game.Session.LastSiege.Text);
            }, "btn--small btn--bad", row);
            assault.SetEnabled(sim.CanAssault(siege));
            Ui.Btn("Togli l'assedio", () => game.Act(Command.Lift(siege.Id)), "btn--small", row);
        }

        /// <summary>Le reliquie in mano al giocatore, con le azioni per consegnarle o custodirle.</summary>
        public static void MyRelics(GameController game, VisualElement parent)
        {
            var s = game.S;
            var sim = game.Sim;
            var player = s.Player;
            var mine = sim.ItemsOf(player.Id).ToList();
            Ui.Text("Le tue reliquie", "panel-title", parent);
            if (mine.Count == 0) Ui.Text("Nessuna, per ora.", "k", parent);
            foreach (var item in mine)
            {
                var box = Ui.El("brief", parent);
                Ui.Text($"{item.Name} · {item.KindLabel}", "brief-title gold", box);
                Ui.Text(item.EffectText, "k wrap", box);
                var holder = s.Hero(item.HolderHeroId);
                switch (item.State)
                {
                    case RelicItemState.Consegnata:
                        Ui.Text("Consegnata: il suo potere è tuo per sempre.", "acc", box);
                        break;
                    case RelicItemState.Custodita:
                        var at = s.Region(item.RegionId);
                        var safe = at?.OwnerLordId == player.Id;
                        Ui.Text(safe ? $"Custodita a {at?.Name}." : $"Custodita a {at?.Name}, ma la rovina non è più tua!", safe ? "acc" : "blood", box);
                        break;
                    default:
                        if (item.Kind == RelicItemKind.DaIndossare)
                        {
                            Ui.Text($"La indossa {holder?.FirstName}.", "acc", box);
                            break;
                        }
                        var sending = s.Parties.Any(p => p.ItemId == item.Id);
                        Ui.Text(sending ? $"{holder?.FirstName} la sta portando a destinazione." : $"Ce l'ha {holder?.FirstName}, che aspetta ordini.", "k", box);
                        if (sending || holder == null) break;
                        var places = s.Map.Regions
                            .Where(r => item.Kind == RelicItemKind.DaRiportare ? sim.CanDeliverAt(player.Id, r) : Simulation.CanGuardAt(player.Id, r))
                            .OrderBy(r => s.Map.Path(holder.RegionId, r.Id).Count).Take(4).ToList();
                        if (places.Count == 0)
                            Ui.Text(item.Kind == RelicItemKind.DaRiportare
                                ? $"Serve un luogo tuo o dove hai almeno {Simulation.DeliveryInfluence} di Influenza (evoca un mostro per seminarla)."
                                : "Serve una rovina tua: reclamane una con un'evocazione.", "k wrap", box);
                        var row = Ui.El("row-wrap", box);
                        foreach (var r in places)
                        {
                            var rid = r.Id;
                            var iid = item.Id;
                            Ui.Btn((item.Kind == RelicItemKind.DaRiportare ? "Consegna a " : "Custodisci a ") + r.Name, () => game.Act(Command.SendItem(iid, rid)), "btn--small btn--pri", row);
                        }
                        break;
                }
            }
        }
    }
}
