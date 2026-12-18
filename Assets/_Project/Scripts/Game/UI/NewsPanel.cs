using System.Linq;
using FreeWarlockPacts.Core.Events;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>In alto a destra: Briefing delle compagnie, Cronaca degli eventi, stato dei Lord rivali.</summary>
    public sealed class NewsPanel
    {
        public VisualElement Root { get; }
        private readonly VisualElement _tabs;
        private readonly ScrollView _feed;
        private GameController _game;
        private string _tab = "briefing";
        private int _lastEventId = -1;
        private string _lastTab;

        public NewsPanel()
        {
            Root = Ui.El("panel grow");
            Root.style.flexDirection = FlexDirection.Column;
            _tabs = Ui.El("tabs", Root);
            _feed = new ScrollView();
            _feed.AddToClassList("feed");
            Root.Add(_feed);
        }

        public void Bind(GameController game)
        {
            _game = game;
            _lastEventId = -1;
            BuildTabs();
        }

        private void BuildTabs()
        {
            _tabs.Clear();
            foreach (var (id, label) in new[] { ("briefing", "Briefing"), ("cronaca", "Cronaca"), ("rivali", "Lord") })
            {
                var tabId = id;
                var b = Ui.Btn(label, () => { _tab = tabId; BuildTabs(); Refresh(); }, _tab == id ? "btn--on" : null, _tabs);
                b.name = id;
            }
        }

        public void Refresh()
        {
            if (_game == null) return;
            switch (_tab)
            {
                case "briefing": Briefing(); break;
                case "cronaca": Chronicle(); break;
                default: Lords(); break;
            }
            _lastTab = _tab;
        }

        private void Briefing()
        {
            var s = _game.S;
            var c = _feed.contentContainer;
            c.Clear();

            // Le trame del rivale: annunciate, con il tempo che resta per reagire.
            foreach (var x in _game.Sim.ActiveSchemes)
            {
                var rival = s.Lord(x.LordId);
                var box = Ui.El("brief", c);
                box.style.borderLeftWidth = 3;
                box.style.borderLeftColor = Ui.Hex(rival?.ColorHex ?? "#a33");
                var days = x.ExecuteDay - s.Day;
                Ui.Text($"{x.KindLabel} in arrivo · {(days > 0 ? $"tra {days} giorni" : "ora")}", "brief-title blood", box);
                Ui.Text($"{rival?.Name} {x.Text}.", "wrap", box);
                Ui.Text(SchemeHint(x.Kind), "k", box);
            }

            foreach (var x in s.Crossings.Where(x => !x.Resolved && !x.Opened))
            {
                var box = Ui.El("brief", c);
                box.style.borderLeftWidth = 3;
                box.style.borderLeftColor = Ui.Blood;
                var a = s.Lord(x.LordAId);
                var b = s.Lord(x.LordBId);
                Ui.Text($"Incrocio a {s.Region(x.RegionId).Name}", "brief-title blood", box);
                Ui.Text($"{a?.Name} contro {b?.Name}. Si risolve da solo tra {Crossing.MaxWaitDays - (s.Day - x.StartDay)} giorni.", "k", box);
                var row = Ui.El("row", box);
                var id = x.Id;
                Ui.Btn("Apri e guarda", () => { if (_game.Act(Command.OpenCrossing(id))) _game.FocusParty(s.FocusPartyId); }, "btn--bad btn--small", row);
            }

            foreach (var p in s.Parties.OrderBy(p => _game.Sim.Allegiance(p) == s.Player.Id ? 0 : 1))
            {
                var members = s.Members(p).ToList();
                if (members.Count == 0) continue;
                var box = Ui.El("brief", c);
                var lord = s.Lord(_game.Sim.Allegiance(p));
                var title = Ui.Text($"{TitleFor(p)} · {s.Region(p.TargetRegionId).Name}", "brief-title", box);
                if (lord != null) title.style.color = Ui.Hex(lord.ColorHex);
                Ui.Text(string.Join(", ", members.Select(h => h.Name + (h.IsWarlock ? " ◆" : ""))), "k", box);
                var state = p.State switch
                {
                    PartyState.Viaggio => $"In viaggio{(p.NextStopId != null && p.NextStopId != p.TargetRegionId ? ", prossima tappa " + s.Region(p.NextStopId).Name : "")}. Arrivo tra circa {_game.Sim.DaysToArrival(p)} giorni.",
                    PartyState.Battaglia => p.Battle != null ? $"Combattono: {string.Join(", ", p.Battle.FoeSide.Where(f => f.Standing).Select(f => f.Name))}." : "Combattono.",
                    PartyState.Pausa => $"Si preparano allo scontro {p.EncountersDone + 1} di {p.EncountersTotal}.",
                    PartyState.Fermo => "Fermi in un Incrocio.",
                    PartyState.Presidio => "Presidiano il luogo.",
                    _ => ""
                };
                Ui.Text(state, "wrap", box);
                var risk = _game.Sim.Risk(p);
                var riskRow = Ui.El("row", box);
                Ui.Text("Rischio ", "k", riskRow);
                Ui.Text(risk, "risk-" + risk, riskRow);
                var avg = (int)System.Math.Round(members.Select(h => h.Level).DefaultIfEmpty(1).Average());
                var rec = Simulation.RecommendedLevel(p.Danger);
                Ui.Text($" · pericolo {p.Danger}, liv. consigliato {rec} (loro {avg})", avg < rec ? "blood" : "k", riskRow);
                var down = members.Where(h => h.Dying).Select(h => h.FirstName).ToList();
                if (down.Count > 0) Ui.Text(" · a terra: " + string.Join(", ", down), "blood", riskRow);
                if (p.Talk.HasValue)
                {
                    var speaker = s.Hero(p.Talk.Value.heroId);
                    Ui.Text($"{speaker?.FirstName}: «{p.Talk.Value.text}»", "k", box);
                }
                var id = p.Id;
                Ui.Btn("Concentrati", () => _game.FocusParty(id), "btn--small", box);
            }

            var idle = s.Alive.Where(h => h.PartyId == null && !h.IsHunter).ToList();
            if (idle.Count > 0)
            {
                var box = Ui.El("brief", c);
                Ui.Text("A riposo", "brief-title", box);
                Ui.Text(string.Join(", ", idle.Select(h => $"{h.FirstName} ({s.Region(h.RegionId)?.Name})")), "k", box);
            }
        }

        private static string TitleFor(Party p) => p.Mission switch
        {
            MissionType.Sigillo => "Sigillo",
            MissionType.Cacciatori => "Cacciatori",
            MissionType.Intercetta => "Intercetta",
            MissionType.Rito => "Rito Finale",
            _ => p.MissionText
        };

        private void Chronicle()
        {
            var s = _game.S;
            var last = s.Events.LastOrDefault();
            var lastId = last?.Id ?? -1;
            // Ricostruisci se arrivano eventi nuovi o se il narratore ha finito qualche testo.
            if (lastId == _lastEventId && _lastTab == _tab && s.Events.Skip(s.Events.Count - 10).All(e => e.Text != null)) return;
            _lastEventId = lastId;

            var c = _feed.contentContainer;
            c.Clear();
            foreach (var e in s.Events.AsEnumerable().Reverse().Take(80))
            {
                var box = Ui.El("ev", c);
                box.EnableInClassList("ev--dark", e.Tone == EventTone.Dark);
                box.EnableInClassList("ev--gold", e.Tone == EventTone.Gold);
                Ui.Text($"Giorno {e.Day}", "ev-day", box);
                var text = e.Hidden ? "?? (un tuo warlock non ti dice tutto)" : e.Text ?? "…";
                Ui.Text(text, "ev-text", box);
                if (!e.Hidden && e.Extra.TryGetValue("segno", out var sign) && sign != null) Ui.Text(sign.ToString(), "k", box);
            }
        }

        private static string SchemeHint(SchemeKind kind) => kind switch
        {
            SchemeKind.Agguato => "Puoi lasciarli andare incontro ai mostri, o tenerti pronto a rispondere alle suppliche.",
            SchemeKind.Assedio => "Lascia un guardiano nella zona (Evocazioni) per alzare la difesa.",
            SchemeKind.Furto => "Consegna o custodisci la reliquia prima che arrivino, oppure difendila.",
            _ => "Quando si incontrano nasce un Incrocio: potrai aprirlo e guardare lo scontro dall'alto."
        };

        private void Lords()
        {
            var s = _game.S;
            var c = _feed.contentContainer;
            c.Clear();
            foreach (var lord in s.Lords)
            {
                var box = Ui.El("brief", c);
                var title = Ui.Text(lord.Name + (lord.IsPlayer ? " (tu)" : "") + (lord.Ascendant ? " · Ascendente" : ""), "brief-title", box);
                title.style.color = Ui.Hex(lord.ColorHex);
                var level = _game.Sim.ThreatLevelOf(lord);
                Ui.Text($"{lord.Impulse}. Minaccia {_game.Sim.ThreatScore(lord)} ({LevelText(level)}).", "k", box);
                Ui.Text($"Sigilli {lord.SealsCompleted}/5 · warlock {s.WarlocksOf(lord.Id).Count()}/{lord.Grip} · Cicatrici {lord.Scars}{(lord.InOblivion ? " · nell'Oblio" : "")}", "k", box);
                if (!lord.IsPlayer) Ui.Text($"Rancore verso di te: {lord.Grudge}/100{(lord.Grudge >= 60 ? " · ti vuole morto" : lord.Grudge >= 30 ? " · ti tiene d'occhio" : "")}", lord.Grudge >= 60 ? "blood" : "k", box);
                if (lord.Alliances.Count > 0) Ui.Text("Patto tra Lord con: " + string.Join(", ", lord.Alliances.Keys.Select(k => s.Lord(k)?.Name)), "blood", box);
                if (s.Ritual.HasValue && s.Ritual.Value.lordId == lord.Id) Ui.Text($"Sta celebrando il Rito Finale! Finisce il giorno {s.Ritual.Value.endDay}.", "gold", box);
            }
        }

        public static string LevelText(ThreatLevel l) => l switch
        {
            ThreatLevel.Osservato => "osservato",
            ThreatLevel.Ostacolato => "ostacolato",
            ThreatLevel.Braccato => "braccato",
            _ => "nella media"
        };
    }
}
