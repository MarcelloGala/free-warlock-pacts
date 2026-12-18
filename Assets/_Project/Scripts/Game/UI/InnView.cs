using FreeWarlockPacts.Core.Simulation;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>La locanda di una regione: chi riposa, chiacchiere, e la possibilità di offrire un patto. Mondo fermo.</summary>
    public sealed class InnView
    {
        public VisualElement Root { get; }
        private readonly Label _title;
        private readonly Label _subtitle;
        private readonly IsoStage _stage;
        private readonly Label _bubble;
        private readonly VisualElement _list;
        private readonly Dictionary<string, Actor> _actors = new Dictionary<string, Actor>();
        private GameController _game;
        private float _nextLine;
        private string _region;

        public InnView()
        {
            Root = Ui.El("focus");
            var left = Ui.El("focus-left", Root);
            var head = Ui.El("focus-head", left);
            var titles = Ui.El("grow", head);
            _title = Ui.Text("", "brief-title", titles);
            _subtitle = Ui.Text("", "k", titles);
            Ui.Btn("Torna alla mappa", () => _game.ShowMap(), "btn--pri", head);
            _stage = new IsoStage { Scene = SceneKind.Locanda };
            _stage.Resized += () => { if (_game != null && _region != null) Refresh(); };
            left.Add(_stage);
            _bubble = Ui.Text("", "bubble", _stage);
            _bubble.pickingMode = PickingMode.Ignore;
            Ui.SetVisible(_bubble, false);

            var side = Ui.El("focus-side", Root);
            var scroll = new ScrollView();
            scroll.AddToClassList("grow");
            side.Add(scroll);
            _list = scroll.contentContainer;
        }

        public void Bind(GameController game) => _game = game;

        public void Enter()
        {
            foreach (var a in _actors.Values) a.Remove();
            _actors.Clear();
            _region = _game.InnRegionId;
            Refresh();
        }

        private List<Hero> Guests() => _game.S.Alive.Where(h => h.RegionId == _region && h.PartyId == null && !h.IsHunter).ToList();

        public void Refresh()
        {
            var s = _game.S;
            var region = s.Region(_region);
            if (region == null) return;
            _title.text = $"Locanda · {region.Name}";
            _subtitle.text = $"pericolo {region.Threat}{(region.Fallen ? ", regione caduta" : "")}{(region.OwnerLordId != null ? ", di " + s.Lord(region.OwnerLordId)?.Name : "")}";
            _stage.Kind = region.Kind;
            _stage.MarkDirtyRepaint();

            var guests = Guests();
            var seen = new HashSet<string>();
            for (var i = 0; i < guests.Count; i++)
            {
                var h = guests[i];
                if (!_actors.TryGetValue(h.Id, out var a))
                {
                    var id = h.Id;
                    a = new Actor(h.Id, _stage, () => _game.SelectHero(id));
                    _actors[h.Id] = a;
                }
                a.Key = SpriteLibrary.KeyForHero(h.Class.Name);
                a.Tint = SpriteLibrary.TintFor(h.Class.Name);
                a.Fallback = Ui.Hex(h.Class.ColorHex);
                a.BaseAnim = "sit";
                a.Flip = i % 2 == 1;
                a.SetHp(h.Hp, h.MaxHp);
                a.Name.text = h.FirstName + (h.IsWarlock ? " ◆" : "");
                var angle = i * Mathf.PI * 2f / Mathf.Max(1, guests.Count);
                a.Place(_stage.Iso(0.5f + Mathf.Cos(angle) * 0.2f, 0.5f + Mathf.Sin(angle) * 0.2f));
                seen.Add(h.Id);
            }
            foreach (var gone in _actors.Keys.Where(k => !seen.Contains(k)).ToList())
            {
                _actors[gone].Remove();
                _actors.Remove(gone);
            }

            BuildList(guests);
        }

        private void BuildList(List<Hero> guests)
        {
            var s = _game.S;
            var player = s.Player;
            _list.Clear();
            Ui.Text($"Presa {s.WarlocksOf(player.Id).Count()}/{player.Grip} · {player.Power} Potere", "k", _list);

            ConquestUi.ZonePanel(_game, _region, _list);

            foreach (var seal in player.Seals.Where(x => x.RegionId == _region && !x.Completed))
            {
                var box = Ui.El("brief", _list);
                Ui.Text("Sigillo qui: " + seal.Name, "brief-title gold", box);
                Ui.Text($"Serve un tuo warlock nato qui{(seal.RequiredTags.Count > 0 ? " o con: " + string.Join(", ", seal.RequiredTags) : "")}. Progresso {seal.Progress}/{Core.Lords.SealQuest.DaysToComplete} giorni.", "k", box);
                Ui.Btn("Cerca candidati per un patto locale", () => _game.Act(Command.Local(_region)), null, box);
            }

            if (guests.Count == 0) Ui.Text("La locanda è vuota.", "k", _list);
            foreach (var h in guests)
            {
                var row = Ui.El("hero-row", _list);
                var col = Ui.El("grow", row);
                var lord = h.Pact != null ? s.Lord(h.Pact.LordId) : null;
                var name = Ui.Text(h.Name + (h.IsWarlock ? " ◆" : ""), null, col);
                if (lord != null) name.style.color = Ui.Hex(lord.ColorHex);
                Ui.Text($"{h.Class.Name} liv. {h.Level} · {h.Quirk}", "k", col);
                if (lord != null) Ui.Text("patto con " + lord.Name, "k", col);
                var id = h.Id;
                Ui.Btn("Scheda", () => _game.SelectHero(id), "btn--small", row);
                if (!h.IsWarlock && h.RenouncedLordId != player.Id)
                {
                    var b = Ui.Btn($"Patto ({_game.Sim.OfferCost(h)})", () => _game.Act(Command.Offer(id)), "btn--small btn--pri", row);
                    b.SetEnabled(player.Power >= _game.Sim.OfferCost(h) && _game.Sim.FreeGrip(player) > 0);
                }
            }
        }

        public void Animate()
        {
            foreach (var a in _actors.Values) a.Animate();

            // Chiacchiere da locanda (template; con l'LLM attivo resta questo per non intasarlo).
            if (Time.time < _nextLine || _actors.Count == 0) return;
            _nextLine = Time.time + 4f;
            var guests = Guests();
            if (guests.Count == 0) return;
            var h = guests[Random.Range(0, guests.Count)];
            var lines = new[] { "Oste! Un altro boccale.", "Qualcuno ha sentito cosa succede in giro?", "Domani si riparte. Forse dopodomani.", "Questo stufato ha un sapore strano. Mi piace.", "Chi paga stasera? Non guardate me.", HeroFactory.QuirkLine(h) };
            _bubble.text = h.FirstName + ": " + lines[Random.Range(0, lines.Length)];
            if (_actors.TryGetValue(h.Id, out var speaker))
            {
                _bubble.style.left = speaker.Sprite.style.left;
                _bubble.style.top = speaker.Sprite.style.top;
            }
            Ui.SetVisible(_bubble, true);
            _bubble.BringToFront();
        }
    }
}
