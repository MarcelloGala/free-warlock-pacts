using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Il negozio del Lord. Il mondo è fermo mentre sei qui.</summary>
    public sealed class ShopView
    {
        public VisualElement Root { get; }
        private readonly VisualElement _content;
        private GameController _game;

        public ShopView()
        {
            var scroll = new ScrollView();
            Root = scroll;
            _content = Ui.El("shop", scroll.contentContainer);
        }

        public void Bind(GameController game) => _game = game;

        public void Refresh() => Rebuild();

        public void Rebuild()
        {
            if (_game == null) return;
            _content.Clear();
            var s = _game.S;
            var titles = new System.Collections.Generic.Dictionary<string, string>
            {
                ["patti"] = "Patti", ["benedizioni"] = "Benedizioni", ["reliquie"] = "Reliquie", ["evocazioni"] = "Evocazioni", ["sigilli"] = "Il tuo Disegno"
            };
            Ui.Text(titles.TryGetValue(_game.ShopTab, out var t) ? t : "Negozio", "shop-title", _content);
            Ui.Text($"Il mondo è fermo mentre sei nel negozio. Hai {s.Player.Power} Potere, Presa {s.WarlocksOf(s.Player.Id).Count()}/{s.Player.Grip}.", "k", _content);

            switch (_game.ShopTab)
            {
                case "patti": Pacts(); break;
                case "benedizioni": Blessings(); break;
                case "reliquie": Relics(); break;
                case "evocazioni": Summons(); break;
                case "sigilli": Seals(); break;
            }
        }

        private void Pacts()
        {
            var s = _game.S;
            var player = s.Player;
            Ui.Text("I tuoi warlock", "panel-title", _content);
            foreach (var h in s.WarlocksOf(player.Id).OrderByDescending(h => h.Level))
            {
                var row = HeroRow(h);
                var id = h.Id;
                Ui.Btn("Revoca (+3)", () => _game.Act(Command.Revoke(id)), "btn--bad btn--small", row);
            }

            Ui.Text("Avventurieri liberi", "panel-title", _content);
            Ui.Text("Offrire un patto costa Potere e uno slot di Presa. La Presa cresce col Potere guadagnato nell'Era, coi Sigilli e con gli scontri vinti.", "k", _content);
            foreach (var h in s.Alive.Where(h => !h.IsWarlock && !h.IsHunter).OrderByDescending(h => h.Level))
            {
                var row = HeroRow(h);
                var id = h.Id;
                if (h.RenouncedLordId == player.Id) { Ui.Text("ti ha rinnegato", "k blood", row); continue; }
                var b = Ui.Btn($"Offri patto ({_game.Sim.OfferCost(h)})", () => _game.Act(Command.Offer(id)), "btn--pri btn--small", row);
                b.SetEnabled(player.Power >= _game.Sim.OfferCost(h) && _game.Sim.FreeGrip(player) > 0);
            }
        }

        private VisualElement HeroRow(Hero h)
        {
            var row = Ui.El("hero-row", _content);
            var col = Ui.El("grow", row);
            var lord = h.Pact != null ? _game.S.Lord(h.Pact.LordId) : null;
            var name = Ui.Text(h.Name, null, col);
            if (lord != null) name.style.color = Ui.Hex(lord.ColorHex);
            var where = _game.S.Region(h.RegionId)?.Name;
            var bond = h.Pact != null ? $" · Devozione {h.Pact.Devotion}, Diffidenza {h.Pact.Distrust}{(h.Pact.Frayed ? ", sfilacciato" : "")}" : "";
            Ui.Text($"{h.Class.Name} liv. {h.Level} · {where}{(h.PartyId != null ? " · in missione" : "")}{bond}", "k", col);
            var id = h.Id;
            Ui.Btn(h.PartyId != null ? "Segui ▶" : "Vai ▶", () => _game.GoToHero(id), "btn--small btn--gold", row);
            Ui.Btn("Scheda", () => _game.SelectHero(id), "btn--small", row);
            return row;
        }

        private void Blessings()
        {
            var s = _game.S;
            var player = s.Player;
            Ui.Text("Ogni Sigillo compiuto e ogni luogo conquistato ti offre 3 carte: ne tieni una, per sempre.", "k wrap", _content);
            foreach (var offer in s.BoonOffers.Where(o => o.LordId == player.Id).ToList())
            {
                Ui.Text("Scegli un dono · " + offer.Reason, "panel-title", _content);
                var items = Ui.El("items", _content);
                for (var i = 0; i < offer.Options.Count; i++)
                {
                    var boon = Boon.Get(offer.Options[i]);
                    var card = Ui.El("item boon-card", items);
                    Ui.Text(boon.Name, "item-title", card);
                    Ui.Text(boon.Text, "k wrap", card);
                    var oid = offer.Id;
                    var idx = i;
                    Ui.Btn("Prendi", () => _game.Act(Command.ChooseBoon(oid, idx)), "btn--pri", card);
                }
            }
            Ui.Text("I tuoi doni", "panel-title", _content);
            if (player.Boons.Count == 0) Ui.Text("Ancora nessuno. Compi un Sigillo o conquista un luogo.", "k", _content);
            foreach (var id in player.Boons)
            {
                var boon = Boon.Get(id);
                var box = Ui.El("brief", _content);
                Ui.Text(boon.Name, "brief-title gold", box);
                Ui.Text(boon.Text, "k wrap", box);
            }
        }

        private string _pickQuest;

        private void Relics()
        {
            var s = _game.S;
            var sim = _game.Sim;
            var q0 = _pickQuest != null ? s.RelicQuest(_pickQuest) : null;
            if (q0 != null && !q0.Completed)
            {
                PartyPicker(q0);
                return;
            }
            _pickQuest = null;
            Ui.Text("Le reliquie non si comprano: si conquistano. Puoi chiederne una da dove vuoi, a un party su cui hai abbastanza influenza. Paghi comunque, anche se rifiutano. Alcune si indossano, altre vanno riportate a te o custodite in una tua rovina.", "k wrap", _content);
            ConquestUi.MyRelics(_game, _content);
            Ui.Text("Le sfide", "panel-title", _content);
            var items = Ui.El("items", _content);
            foreach (var q in s.RelicQuests)
            {
                var item = Ui.El("item relic-quest", items);
                Ui.Text(q.Name, "item-title", item);
                Ui.Text(q.Flavor, "k wrap", item);
                var rec = Simulation.RecommendedLevel(q.Difficulty);
                Ui.Text($"{s.Region(q.RegionId)?.Name} · pericolo {q.Difficulty} · livello consigliato {rec} · influenza richiesta {Simulation.RequiredInfluence(q)}", "k wrap", item);
                Ui.Text($"Reliquia {q.Item.KindLabel}. {q.Item.EffectText}", "k wrap acc", item);
                if (q.Completed)
                {
                    var by = s.Lord(q.CompletedByLordId);
                    Ui.Text(by != null && by.IsPlayer ? "Conquistata." : $"Presa da {by?.Name ?? "qualcun altro"}.", by != null && by.IsPlayer ? "gold" : "blood", item);
                    continue;
                }
                var going = s.Parties.FirstOrDefault(p => p.RelicQuestId == q.Id);
                if (going != null)
                {
                    Ui.Text($"Ci sta andando: {string.Join(", ", s.Members(going).Select(h => h.FirstName))}.", "k", item);
                    continue;
                }
                var qid = q.Id;
                Ui.Btn("Richiedi la sfida…", () => { _pickQuest = qid; Rebuild(); }, "btn--pri", item);
            }
        }

        /// <summary>La schermata dei party: a chi chiedere la reliquia, in base all'influenza.</summary>
        private void PartyPicker(RelicQuest q)
        {
            var s = _game.S;
            var sim = _game.Sim;
            var need = Simulation.RequiredInfluence(q);
            var head = Ui.El("row", _content);
            Ui.Text($"Chi mandi a prendere «{q.Name}»? ({s.Region(q.RegionId)?.Name}, livello consigliato {Simulation.RecommendedLevel(q.Difficulty)}, influenza richiesta {need})", "panel-title grow", head);
            Ui.Btn("Indietro", () => { _pickQuest = null; Rebuild(); }, "btn--small", head);
            Ui.Text("L'influenza su un party viene dal legame col tuo warlock (Devozione e Dominio, meno Diffidenza) o dall'Influenza che hai nel luogo dove si trova.", "k wrap", _content);
            var list = sim.RelicCandidates(s.Player.Id);
            if (list.Count == 0) Ui.Text("Nessun party in giro, adesso.", "k", _content);
            foreach (var c in list)
            {
                var box = Ui.El("brief", _content);
                var enough = c.Influence >= need;
                var names = string.Join(", ", c.Members.Select(h => $"{h.FirstName} ({h.Class.Name.ToLowerInvariant()} liv. {h.Level})"));
                Ui.Text(names, "brief-title" + (c.Warlock != null ? " gold" : ""), box);
                var party = s.Party(c.TargetId);
                Ui.Text((party != null ? $"{party.MissionText} · " : "da solo, ") + $"a {s.Region(c.RegionId)?.Name}" + (c.Warlock != null ? $" · con il tuo warlock {c.Warlock.FirstName} (Stress {c.Warlock.Stress})" : " · nessun patto con te"), "k wrap", box);
                var avg = c.Members.Average(h => h.Level);
                Ui.Bar(c.Influence / 100f, enough ? Ui.Accent : Ui.Blood, null, box);
                Ui.Text($"Influenza {c.Influence}/{need}" + (avg < Simulation.RecommendedLevel(q.Difficulty) ? " · sotto il livello consigliato" : ""), enough ? "k" : "k blood", box);
                if (c.Busy != null)
                {
                    Ui.Text("Adesso no: " + c.Busy + ".", "k", box);
                    continue;
                }
                if (!enough) continue;
                var cost = sim.RequestCost(c, q);
                var refuse = (int)System.Math.Round(sim.RequestRefusalChance(c, q) * 100);
                Ui.Text($"Rischio di rifiuto {refuse}%" + (c.Warlock != null ? ": se rifiuta, decidi tu se marchiarlo." : "."), refuse >= 50 ? "blood" : "k", box);
                var qid = q.Id;
                var tid = c.TargetId;
                var btn = Ui.Btn($"Manda loro ({cost} Potere)", () => Request(qid, tid), "btn--bad", box);
                btn.SetEnabled(s.Player.Power >= cost);
            }
        }

        private void Request(string questId, string targetId)
        {
            _pickQuest = null;
            if (!_game.Act(Command.Force(questId, targetId))) return;
            var r = _game.Session.LastForce;
            if (r == null) return;
            _game.Toast(r.Refused ? $"Rifiutano: «{r.Line}»" : $"Accettano: «{r.Line}»");
        }

        private void Summons()
        {
            var s = _game.S;
            var player = s.Player;
            Ui.Text("Evochi i mostri del tuo mondo. Ognuno ha una Forza: conta negli agguati, nelle guardie, negli assedi. Per reclamare un luogo, presidiarlo, seminare influenza o assediarlo, clicca il luogo sulla mappa.", "k wrap", _content);
            ConquestUi.MonsterPicker(_game, _content);
            var kind = ConquestUi.Chosen(_game);

            Ui.Text("Agguato", "panel-title", _content);
            var prey = s.Parties.Where(p => _game.Sim.Allegiance(p) != player.Id && p.Special == SpecialFight.Nessuno
                && (p.State == PartyState.Viaggio || p.State == PartyState.Pausa || p.State == PartyState.Presidio)).ToList();
            if (prey.Count == 0) Ui.Text("Nessun party altrui da attaccare, adesso.", "k", _content);
            foreach (var p in prey)
            {
                var row = Ui.El("hero-row", _content);
                var col = Ui.El("grow", row);
                var lord = s.Lord(_game.Sim.Allegiance(p));
                var name = Ui.Text(string.Join(", ", s.Members(p).Select(h => $"{h.FirstName} liv. {h.Level}")), null, col);
                if (lord != null) name.style.color = Ui.Hex(lord.ColorHex);
                Ui.Text($"{p.MissionText} · verso {s.Region(p.TargetRegionId)?.Name}" + (lord != null ? $" · di {lord.Name}" : ""), "k", col);
                var pid = p.Id;
                Ui.Btn($"{kind.Name} ({_game.Sim.SummonCost(player.Id, kind)})", () => _game.Act(Command.Summon(kind.Index, SummonTask.Agguato, pid)), "btn--small btn--bad", row);
            }

            Ui.Text("Assedi", "panel-title", _content);
            if (s.Sieges.Count == 0) Ui.Text("Nessun assedio in corso. Clicca una città o un villaggio sulla mappa per assediarlo con un tuo warlock.", "k wrap", _content);
            foreach (var siege in s.Sieges.ToList()) ConquestUi.SiegePanel(_game, siege, _content);

            Ui.Text("Le tue zone", "panel-title", _content);
            var zones = s.Map.Regions.Where(r => r.OwnerLordId == player.Id).ToList();
            if (zones.Count == 0) Ui.Text("Non controlli ancora nessun luogo.", "k", _content);
            foreach (var r in zones)
            {
                var row = Ui.El("hero-row", _content);
                var col = Ui.El("grow", row);
                Ui.Text($"{r.Name} · {Simulation.CategoryName(r.Category)}", null, col);
                Ui.Text($"+{Simulation.ZoneIncome(r)} Potere al giorno · guarnigione {Simulation.Garrison(r)} · difesa {_game.Sim.Defense(r, null)}", "k", col);
                var rid = r.Id;
                Ui.Btn("Vai", () => _game.ShowInn(rid), "btn--small btn--gold", row);
            }

            Ui.Text("I tuoi mostri", "panel-title", _content);
            var mine = s.Summons.Where(m => m.LordId == player.Id).ToList();
            if (mine.Count == 0) Ui.Text("Nessun mostro in servizio.", "k", _content);
            foreach (var m in mine)
                Ui.Text($"{m.Info.Name} (Forza {m.Strength}) · {m.Task.ToString().ToLowerInvariant()} a {s.Region(m.RegionId)?.Name}" + (m.UntilDay > 0 ? $" · fino al giorno {m.UntilDay}" : ""), "k", _content);
        }

        private void Seals()
        {
            var s = _game.S;
            var player = s.Player;
            Ui.Text($"{player.Name}: {player.DesignText}", "wrap", _content);
            Ui.Text($"Sigilli {player.SealsCompleted}/5. Con 5 Sigilli si apre il Rito Finale: un tuo warlock lo celebra e tutti i rivali gli mandano contro i Cacciatori.", "k", _content);

            foreach (var seal in player.Seals)
            {
                var box = Ui.El("brief", _content);
                var region = s.Region(seal.RegionId);
                Ui.Text((seal.Completed ? "✓ " : "◆ ") + seal.Name, "brief-title" + (seal.Completed ? " acc" : " gold"), box);
                Ui.Text($"{region.Name} · serve un tuo warlock nato qui o con: {string.Join(", ", seal.RequiredTags)} · {seal.Progress}/{Core.Lords.SealQuest.DaysToComplete} giorni", "k", box);
                if (seal.Completed) continue;

                // Due strade: forzare un warlock (Diffidenza) o un patto nuovo sul posto (Potere + Presa).
                var row = Ui.El("row-wrap", box);
                foreach (var h in s.WarlocksOf(player.Id).Where(seal.Qualifies))
                {
                    var hid = h.Id;
                    var sid = seal.Id;
                    var extra = h.Pact.ObeysWithoutDistrust ? "" : " (+2 Diffidenza)";
                    Ui.Btn($"Manda {h.FirstName}{extra}", () => _game.Act(Command.Seal(hid, sid)), "btn--small", row);
                }
                var rid = seal.RegionId;
                Ui.Btn("Patto locale: vai alla locanda", () => { _game.Act(Command.Local(rid)); _game.ShowInn(rid); }, "btn--small btn--gold", row);
            }

            Ui.Text("I Lord rivali", "panel-title", _content);
            foreach (var rival in s.Rivals)
            {
                var box = Ui.El("brief", _content);
                var title = Ui.Text($"{rival.Name} · {rival.Impulse}", "brief-title", box);
                title.style.color = Ui.Hex(rival.ColorHex);
                Ui.Text(rival.DesignText, "k", box);
                Ui.Text($"Sigilli {rival.SealsCompleted}/5 · nemesi: {s.Lord(rival.NemesisId)?.Name}{(rival.InOblivion ? " · nell'Oblio" : "")}", "k", box);
            }
        }
    }
}
