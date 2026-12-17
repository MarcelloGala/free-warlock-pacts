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
        private string _blessTarget;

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
                Ui.Btn("Revoca (+3)", () => _game.Act(() => _game.Sim.Revoke(id)), "btn--bad btn--small", row);
            }

            Ui.Text("Avventurieri liberi", "panel-title", _content);
            Ui.Text("Offrire un patto costa Potere e uno slot di Presa. La Presa cresce col Potere guadagnato nell'Era, coi Sigilli e con gli scontri vinti.", "k", _content);
            foreach (var h in s.Alive.Where(h => !h.IsWarlock && !h.IsHunter).OrderByDescending(h => h.Level))
            {
                var row = HeroRow(h);
                var id = h.Id;
                if (h.RenouncedLordId == player.Id) { Ui.Text("ti ha rinnegato", "k blood", row); continue; }
                var b = Ui.Btn($"Offri patto ({_game.Sim.OfferCost(h)})", () => _game.Act(() => _game.Sim.OfferPact(id)), "btn--pri btn--small", row);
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
            var mine = s.WarlocksOf(s.Player.Id).ToList();
            if (mine.Count == 0)
            {
                Ui.Text("Le benedizioni funzionano solo sui tuoi warlock, e non ne hai.", "k", _content);
                return;
            }
            if (_blessTarget == null || mine.All(h => h.Id != _blessTarget)) _blessTarget = _game.SelectedHeroId != null && mine.Any(h => h.Id == _game.SelectedHeroId) ? _game.SelectedHeroId : mine[0].Id;

            Ui.Text("Su chi:", "k", _content);
            var targets = Ui.El("row-wrap", _content);
            foreach (var h in mine)
            {
                var id = h.Id;
                Ui.Btn(h.FirstName, () => { _blessTarget = id; Rebuild(); }, id == _blessTarget ? "btn--on" : null, targets);
            }

            var items = Ui.El("items", _content);
            foreach (var (b, name, desc) in new[]
                     {
                         (Blessing.Cura, "Cura divina", "Riporta i PF al massimo."),
                         (Blessing.Furia, "Furia", "+3 ai tiri per colpire per un po'."),
                         (Blessing.Scudo, "Scudo d'ombra", "+3 alla classe armatura per un po'."),
                         (Blessing.Calma, "Sussurro nel sonno", "-5 Diffidenza.")
                     })
            {
                var item = Ui.El("item", items);
                Ui.Text(name, "item-title", item);
                Ui.Text(desc, "k", item);
                var cost = Simulation.BlessingCost(b);
                var target = _blessTarget;
                var btn = Ui.Btn($"{cost} Potere", () => _game.Act(() => _game.Sim.Bless(target, b)), "btn--pri", item);
                btn.SetEnabled(s.Player.Power >= cost);
            }
        }

        private void Relics()
        {
            var s = _game.S;
            var items = Ui.El("items", _content);
            foreach (var (relic, name, desc, max) in Simulation.RelicInfo)
            {
                var level = s.Relics[relic];
                var item = Ui.El("item", items);
                Ui.Text(name, "item-title", item);
                Ui.Text(desc, "k", item);
                Ui.Text($"Livello {level}/{max}", "k", item);
                var cost = _game.Sim.RelicCost(relic);
                var r = relic;
                var btn = Ui.Btn(level >= max ? "Al massimo" : $"{cost} Potere", () => _game.Act(() => _game.Sim.BuyRelic(r)), "btn--pri", item);
                btn.SetEnabled(level < max && s.Player.Power >= cost);
            }
        }

        private void Summons()
        {
            var s = _game.S;
            var items = Ui.El("items", _content);
            var item = Ui.El("item", items);
            Ui.Text("Richiamo", "item-title", item);
            Ui.Text("Un nuovo avventuriero risponde alla tua voce in una città, già legato da un patto. Serve Presa libera.", "k", item);
            var btn = Ui.Btn($"{Simulation.SummonCost} Potere", () => _game.Act(() => _game.Sim.Summon()), "btn--pri", item);
            btn.SetEnabled(s.Player.Power >= Simulation.SummonCost && _game.Sim.FreeGrip(s.Player) > 0);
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
                    Ui.Btn($"Manda {h.FirstName}{extra}", () => _game.Act(() => _game.Sim.OrderToSeal(hid, sid)), "btn--small", row);
                }
                var rid = seal.RegionId;
                Ui.Btn("Patto locale: vai alla locanda", () => { _game.Sim.LocalCandidates(rid); _game.ShowInn(rid); }, "btn--small btn--gold", row);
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
