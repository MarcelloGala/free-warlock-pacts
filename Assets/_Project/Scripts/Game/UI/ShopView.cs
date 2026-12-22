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
                ["patti"] = "Patti", ["benedizioni"] = "Benedizioni", ["missioni"] = "Missioni", ["evocazioni"] = "Evocazioni", ["sigilli"] = "Il tuo Disegno", ["opere"] = "Opere e corte"
            };
            Ui.Text(titles.TryGetValue(_game.ShopTab, out var t) ? t : "Negozio", "shop-title", _content);
            Ui.Text($"Il mondo è fermo mentre sei nel negozio. Hai {s.Player.Power} Potere, Presa {s.WarlocksOf(s.Player.Id).Count()}/{s.Player.Grip}.", "k", _content);

            switch (_game.ShopTab)
            {
                case "patti": Pacts(); break;
                case "benedizioni": Blessings(); break;
                case "missioni": Missions(); break;
                case "evocazioni": Summons(); break;
                case "sigilli": Seals(); break;
                case "opere": Works(); break;
            }
        }

        /// <summary>Opere del Lord, favori dei notabili e coalizioni dei regni: il tardo gioco.</summary>
        private void Works()
        {
            var s = _game.S;
            var sim = _game.Sim;
            var player = s.Player;
            var bal = Balance.Current;

            // Coalizioni.
            var against = sim.CoalitionAgainst(player.Id);
            if (against != null)
                Ui.Text($"I regni sono coalizzati contro di te dal giorno {against.SinceDay}: la prossima crociata (Forza {sim.CrusadeStrength(player)}) arriva il giorno {against.NextCrusadeDay} sulla tua zona più debole, e l'influenza ti cresce la metà. Torna sotto {bal.coalitionZones - 1} zone per scioglierla.", "blood wrap", _content);
            else
                Ui.Text($"Se arrivi a {bal.coalitionZones} zone i regni si coalizzano contro di te. Ora ne hai {sim.OwnedZones(player)}.", "k wrap", _content);
            foreach (var c in s.Coalitions.Where(c => c.LordId != player.Id))
                Ui.Text($"I regni sono coalizzati contro {s.Lord(c.LordId)?.Name} ({c.Crusades} crociate).", "k", _content);

            // Opere.
            Ui.Text("Opere del Lord", "panel-title", _content);
            var ready = sim.WorkReadyDay(player);
            Ui.Text($"Grandi gesti sul mondo, una alla volta (poi {bal.workCooldown} giorni di attesa). Si sbloccano al grado {bal.workMinTier}." + (s.Day < ready ? $" Prossima Opera dal giorno {ready}." : ""), "k wrap", _content);
            foreach (var kind in new[] { WorkKind.Eclissi, WorkKind.Sogno, WorkKind.Profezia, WorkKind.Carestia })
            {
                var box = Ui.El("brief", _content);
                Ui.Text($"{Simulation.WorkName(kind)} ({sim.WorkCost(kind)} Potere)", "brief-title gold", box);
                Ui.Text(Simulation.WorkText(kind), "k wrap", box);
                var err = sim.WorkError(player, kind);
                if (err != null) { Ui.Text(err, "k", box); continue; }
                var row = Ui.El("row-wrap", box);
                var k = kind;
                switch (kind)
                {
                    case WorkKind.Profezia:
                        Ui.Btn("Compi", () => _game.Act(Command.Work(k, null)), "btn--small btn--gold", row);
                        break;
                    case WorkKind.Carestia:
                        foreach (var rival in s.Rivals.Where(l => !l.InOblivion))
                        {
                            var rid = rival.Id;
                            Ui.Btn($"Su {rival.Name} ({sim.OwnedZones(rival)} zone)", () => _game.Act(Command.Work(k, rid)), "btn--small", row);
                        }
                        break;
                    case WorkKind.Eclissi:
                        // I luoghi che stai assediando, poi quelli dei rivali più vicini al tuo grado.
                        var targets = s.Sieges.Where(x => x.LordId == player.Id).Select(x => s.Region(x.RegionId))
                            .Concat(s.Map.Regions.Where(r => r.Inhabited && r.OwnerLordId != player.Id && sim.HasZoneRoom(player, r)).OrderBy(r => sim.Defense(r, player.Id)).Take(4))
                            .Where(r => r != null).Distinct().Take(6);
                        foreach (var r in targets)
                        {
                            var rid = r.Id;
                            Ui.Btn($"{r.Name} (difesa {sim.Defense(r, player.Id)})", () => _game.Act(Command.Work(k, rid)), "btn--small", row);
                        }
                        break;
                    case WorkKind.Sogno:
                        foreach (var g in s.Map.Regions.Where(r => r.Inhabited && r.OwnerLordId != player.Id).GroupBy(r => r.KingdomId))
                        {
                            var first = g.OrderBy(r => r.Id).First();
                            var name = s.Map.Kingdom(g.Key)?.Name ?? "Tutte le terre";
                            var rid = first.Id;
                            Ui.Btn($"{name} ({g.Count()} luoghi)", () => _game.Act(Command.Work(k, rid)), "btn--small", row);
                        }
                        break;
                }
            }

            // Favori dei notabili.
            Ui.Text("La tua corte", "panel-title", _content);
            var mine = sim.NotablesOf(player.Id).ToList();
            if (mine.Count == 0) { Ui.Text("Nessun notabile ha un patto con te: li trovi nella scheda Patti.", "k", _content); return; }
            var sieges = s.Sieges.Where(x => x.LordId == player.Id).ToList();
            foreach (var n in mine)
            {
                var box = Ui.El("brief", _content);
                var home = s.Region(n.RegionId);
                var cost = sim.FavorCost(n.Kind);
                Ui.Text($"{n.Name}, {n.Title} di {home?.Name}: {Simulation.FavorName(n.Kind)}" + (cost > 0 ? $" ({cost} Potere)" : " (gratis)"), "brief-title", box);
                Ui.Text(Simulation.FavorText(n.Kind), "k wrap", box);
                if (s.Day < sim.FavorReadyDay(n)) { Ui.Text($"Ti ha già aiutato: di nuovo dal giorno {sim.FavorReadyDay(n)}.", "k", box); continue; }
                var row = Ui.El("row-wrap", box);
                var nid = n.Id;
                if (n.Kind == NotableKind.Vescovo)
                {
                    foreach (var rival in s.Rivals.Where(l => !l.InOblivion))
                    {
                        var rid = rival.Id;
                        var b = Ui.Btn($"Contro {rival.Name}", () => _game.Act(Command.Favor(nid, rid)), "btn--small", row);
                        b.SetEnabled(player.Power >= cost);
                    }
                }
                else if (sieges.Count == 0) Ui.Text("Serve un tuo assedio in corso.", "k", box);
                else
                {
                    foreach (var siege in sieges)
                    {
                        var sid = siege.Id;
                        var b = Ui.Btn($"Per l'assedio di {s.Region(siege.RegionId)?.Name}", () => _game.Act(Command.Favor(nid, sid)), "btn--small", row);
                        b.SetEnabled(player.Power >= cost);
                    }
                }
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

            Notables();
        }

        /// <summary>Signori, vescovi e mercanti: non vanno all'avventura e non occupano la Presa, ma lavorano sul loro luogo.</summary>
        private void Notables()
        {
            var s = _game.S;
            var sim = _game.Sim;
            var player = s.Player;
            Ui.Text("Notabili", "panel-title", _content);
            var bal = Balance.Current;
            Ui.Text($"Signori, vescovi e mercanti: restano a casa e non occupano la Presa. Ogni notabile in più rende caro il successivo. Al grado {player.RenownTier} ne puoi avere {Balance.At(bal.tierNotables, player.RenownTier)}; il vescovo ascolta dal grado {bal.tierForNotable[1]}, il signore dal grado {bal.tierForNotable[0]}.", "k wrap", _content);
            foreach (var kind in new[] { NotableKind.Signore, NotableKind.Vescovo, NotableKind.Mercante })
            {
                var sample = s.Notables.FirstOrDefault(n => n.Kind == kind);
                if (sample != null) Ui.Text($"{char.ToUpper(sample.Title[0])}{sample.Title.Substring(1)}: {Simulation.NotableEffect(sample)}.", "k wrap", _content);
            }
            var mine = sim.NotablesOf(player.Id).ToList();
            foreach (var n in mine)
                Ui.Text($"✓ {n.Title} {n.Name} a {s.Region(n.RegionId)?.Name}", "acc", _content);
            // I liberi, prima quelli nei luoghi tuoi o dove hai influenza.
            var free = s.Notables.Where(n => n.LordId == null)
                .OrderByDescending(n => s.Region(n.RegionId)?.OwnerLordId == player.Id ? 1000 : s.Region(n.RegionId)?.InfluenceOf(player.Id) ?? 0)
                .ThenBy(n => sim.NotableCost(n)).ToList();
            foreach (var n in free)
            {
                var row = Ui.El("hero-row", _content);
                var r = s.Region(n.RegionId);
                Ui.Text($"{n.Name}, {n.Title} di {r?.Name} ({Simulation.CategoryName(r.Category)})", "grow", row);
                var id = n.Id;
                var cost = sim.NotableCost(n);
                var b = Ui.Btn($"Patto ({cost})", () => _game.Act(Command.PactNotable(id)), "btn--pri btn--small", row);
                b.SetEnabled(player.Power >= cost);
            }
            var theirs = s.Notables.Where(n => n.LordId != null && n.LordId != player.Id).ToList();
            if (theirs.Count > 0) Ui.Text($"Altri {theirs.Count} notabili hanno già un patto con un altro Lord.", "k", _content);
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
            Ui.Text($"{h.ClassName} liv. {h.Level} · {where}{(h.PartyId != null ? " · in missione" : "")}{bond}", "k", col);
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

        private string _investigator;

        /// <summary>Missioni da imporre: indagare in un luogo o recuperare una reliquia.</summary>
        private void Missions()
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
            if (_investigator != null && s.Hero(_investigator) is Core.Heroes.Hero spy && spy.Alive)
            {
                PlacePicker(spy);
                return;
            }
            _investigator = null;

            Ui.Text("Indagare", "panel-title", _content);
            Ui.Text("Imponi a un tuo warlock di andare in un luogo a fare domande per qualche giorno. Se lì qualcuno trama, è facile che lo scopra. È un ordine: lascia la compagnia e la sua Diffidenza sale.", "k wrap", _content);
            var spying = s.Parties.Where(p => p.Mission == MissionType.Indagine && p.LordId == s.Player.Id).ToList();
            foreach (var p in spying)
                Ui.Text($"{string.Join(", ", s.Members(p).Select(h => h.FirstName))} · {p.MissionText} · {(p.State == PartyState.Presidio ? "sul posto" : "in viaggio")}", "k", _content);
            var spies = s.WarlocksOf(s.Player.Id).Where(h => spying.All(p => !p.MemberIds.Contains(h.Id))).ToList();
            if (spies.Count == 0 && spying.Count == 0) Ui.Text("Non hai warlock da mandare.", "k", _content);
            var row = Ui.El("row-wrap", _content);
            foreach (var h in spies)
            {
                var hid = h.Id;
                var b = Ui.Btn($"Manda {h.FirstName} a indagare…", () => { _investigator = hid; Rebuild(); }, "btn--pri btn--small", row);
                b.SetEnabled(h.CanFight);
            }

            Ui.Text("Recuperare una reliquia", "panel-title", _content);
            Ui.Text("Le reliquie non si comprano: si conquistano. Puoi chiederne una da dove vuoi, a un party su cui hai abbastanza influenza. Paghi comunque, anche se rifiutano. Quelle che hai le trovi sotto il tuo nome, in basso a destra.", "k wrap", _content);
            var items = Ui.El("items", _content);
            foreach (var q in s.RelicQuests)
            {
                var item = Ui.El("item relic-quest", items);
                Ui.Text(q.Name, "item-title", item);
                // Il narratore riscrive la descrizione una volta sola; i numeri sotto restano quelli del gioco.
                var flavor = _game.Sim.Describe("missione:" + q.Id, "una missione per recuperare una reliquia", q.Name,
                    new System.Collections.Generic.Dictionary<string, object> { ["descrizione"] = q.Flavor, ["luogo"] = s.Region(q.RegionId)?.Name, ["reliquia"] = q.Item.EffectText });
                Ui.Text(flavor ?? q.Flavor, "k wrap", item);
                var rec = Simulation.RecommendedLevel(q.Difficulty);
                Ui.Text($"{s.Region(q.RegionId)?.Name} · pericolo {q.Difficulty} · livello consigliato {rec} · influenza richiesta {Simulation.RequiredInfluence(q)}", "k wrap", item);
                Ui.Text($"Reliquia {q.Item.KindLabel}. {q.Item.EffectText}", "k wrap acc", item);
                if (q.Item.State == RelicItemState.Scomparsa)
                {
                    Ui.Text($"Scomparsa nel nulla. Torna disponibile tra {System.Math.Max(1, q.ReturnDay - s.Day)} giorni.", "k", item);
                    continue;
                }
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

        /// <summary>Dove mandare a indagare: tutti i luoghi, dal più vicino.</summary>
        private void PlacePicker(Core.Heroes.Hero spy)
        {
            var s = _game.S;
            var head = Ui.El("row", _content);
            Ui.Text($"Dove mandi {spy.FirstName} a indagare?", "panel-title grow", head);
            Ui.Btn("Indietro", () => { _investigator = null; Rebuild(); }, "btn--small", head);
            foreach (var r in s.Map.Regions.OrderBy(r => s.Map.Path(spy.RegionId, r.Id).Count))
            {
                var line = Ui.El("hero-row", _content);
                var col = Ui.El("grow", line);
                var owner = s.Lord(r.OwnerLordId);
                Ui.Text(r.Name, null, col);
                Ui.Text($"{Simulation.CategoryName(r.Category)}" + (owner != null ? $" · di {owner.Name}" : "") + $" · {System.Math.Max(0, s.Map.Path(spy.RegionId, r.Id).Count - 1)} tappe", "k", col);
                var rid = r.Id;
                Ui.Btn("Indaga qui" + OrderUi.Hint(_game.Sim, spy, MissionType.Indagine), () =>
                {
                    _investigator = null;
                    OrderUi.Give(_game, Command.Investigate(spy.Id, rid), spy);
                    Rebuild();
                }, "btn--small btn--pri", line);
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
                var names = string.Join(", ", c.Members.Select(h => $"{h.FirstName} ({h.ClassName.ToLowerInvariant()} liv. {h.Level})"));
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

            Ui.Text("Scorte", "panel-title", _content);
            var cap = _game.Sim.EscortCap(player);
            Ui.Text($"Il mostro scelto segue un warlock e combatte al suo fianco in ogni scontro (e negli assedi). Costa {Balance.At(Balance.Current.escortUpkeep, kind.Index)} Potere al giorno; se non paghi se ne va il più caro. Al tuo grado: {cap} scorte per warlock. Mantenimento attuale: {_game.Sim.EscortUpkeep(player)} al giorno.", "k wrap", _content);
            foreach (var h in s.WarlocksOf(player.Id).ToList())
            {
                var row = Ui.El("hero-row", _content);
                var col = Ui.El("grow", row);
                var escorts = _game.Sim.EscortsOf(h.Id).ToList();
                Ui.Text($"{h.FirstName} liv. {h.Level} · scorte {escorts.Count}/{cap}", null, col);
                foreach (var m in escorts)
                {
                    var line = Ui.El("hero-row", col);
                    Ui.Text($"{m.Info.Name} · {Simulation.EscortUpkeepOf(m)} al giorno", "k grow", line);
                    var mid = m.Id;
                    Ui.Btn("Congeda", () => _game.Act(Command.Dismiss(mid)), "btn--small", line);
                }
                var hid = h.Id;
                if (escorts.Count < cap)
                    Ui.Btn($"Assolda {kind.Name} ({_game.Sim.SummonCost(player.Id, kind)})", () => _game.Act(Command.Escort(hid, kind.Index)), "btn--small btn--pri", row);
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
                Ui.Text($"{m.Info.Name} (Forza {m.Strength}) · {m.Task.ToString().ToLowerInvariant()}" + (m.Task == SummonTask.Scorta ? $" di {s.Hero(m.HeroId)?.FirstName}" : "") + $" a {s.Region(m.RegionId)?.Name}" + (m.UntilDay > 0 ? $" · fino al giorno {m.UntilDay}" : ""), "k", _content);
        }

        private void Seals()
        {
            var s = _game.S;
            var player = s.Player;
            Ui.Text($"{player.Name}: {player.DesignText}", "wrap", _content);
            var ritual = _game.Sim.RitualCost(player);
            Ui.Text($"Sigilli {player.SealsCompleted}/5. Con 5 Sigilli si apre il Rito Finale: serve il grado {Balance.Current.ritualMinTier} di Rinomanza (ora sei al {player.RenownTier}), costa {ritual} Potere e parte appena li hai. Un tuo warlock lo celebra e tutti i rivali gli mandano contro i Cacciatori.", "k wrap", _content);
            if (s.Ritual.HasValue && s.Ritual.Value.lordId == player.Id)
            {
                var hunters = _game.Sim.RitualHunters().Count;
                Ui.Text($"Il Rito è in corso: finisce il giorno {s.Ritual.Value.endDay}. Cacciatori in marcia: {hunters}.", "gold", _content);
                if (hunters > 0)
                {
                    var cost = _game.Sim.WardCost;
                    var wb = Ui.Btn($"Respingi una compagnia di Cacciatori ({cost})", () => _game.Act(Command.Ward()), "btn--gold btn--small", _content);
                    wb.SetEnabled(player.Power >= cost);
                }
            }
            else if (player.DesignComplete && player.RenownTier < Balance.Current.ritualMinTier)
                Ui.Text($"Hai i 5 Sigilli, ma il mondo non ti teme ancora abbastanza: mancano {Balance.Current.renownTiers[Balance.Current.ritualMinTier] - player.Renown} di Rinomanza.", "gold", _content);
            else if (player.DesignComplete && player.Power < ritual)
                Ui.Text($"Hai i 5 Sigilli: mancano {ritual - player.Power} Potere per il Rito.", "gold", _content);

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
                    var cost = Simulation.SealCost(player, seal);
                    var extra = (cost > 0 ? $" · {cost} Potere se accetta" : "") + (h.Pact.ObeysWithoutDistrust ? "" : " · +2 Diffidenza") + OrderUi.Hint(_game.Sim, h, MissionType.Sigillo);
                    var hero = h;
                    Ui.Btn($"Manda {h.FirstName}{extra}", () => OrderUi.Give(_game, Command.Seal(hid, sid), hero), "btn--small", row);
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
