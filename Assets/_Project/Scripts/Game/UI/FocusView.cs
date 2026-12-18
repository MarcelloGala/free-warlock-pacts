using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Zoom su una compagnia: scena isometrica (viaggio, campo o battaglia in diagonale: nemici a sinistra,
    /// party a destra). Il resto del mondo è fermo finché non torni alla mappa.
    /// </summary>
    public sealed class FocusView
    {
        public VisualElement Root { get; }
        private readonly Label _title;
        private readonly Label _subtitle;
        private readonly IsoStage _stage;
        private readonly Label _bubble;
        private readonly VisualElement _members;
        private readonly ScrollView _log;
        private readonly VisualElement _controls;
        private readonly Dictionary<string, Actor> _actors = new Dictionary<string, Actor>();
        private GameController _game;
        private BattleAction _lastSeenAction;
        private string _partyId;
        private int _logCount = -1;

        public FocusView()
        {
            Root = Ui.El("focus");
            var left = Ui.El("focus-left", Root);
            var head = Ui.El("focus-head", left);
            var titles = Ui.El("grow", head);
            _title = Ui.Text("", "brief-title", titles);
            _subtitle = Ui.Text("", "k", titles);
            Ui.Btn("Torna alla mappa", () => _game.ShowMap(), "btn--pri", head);

            _stage = new IsoStage();
            _stage.Resized += () => { if (_game != null && _partyId != null && _game.S.FocusPartyId == _partyId) Refresh(); };
            left.Add(_stage);
            _bubble = Ui.Text("", "bubble", _stage);
            _bubble.pickingMode = PickingMode.Ignore;

            var side = Ui.El("focus-side", Root);
            Ui.Text("Compagnia", "panel-title", side);
            _members = Ui.El(null, side);
            _controls = Ui.El("ctl-row", side);
            Ui.Text("Diario", "panel-title", side);
            _log = new ScrollView();
            _log.AddToClassList("log");
            side.Add(_log);
        }

        public void Bind(GameController game)
        {
            _game = game;
            Clear();
        }

        private void Clear()
        {
            foreach (var a in _actors.Values) a.Remove();
            _actors.Clear();
            _lastSeenAction = null;
            _logCount = -1;
        }

        public void Enter()
        {
            Clear();
            _partyId = _game.S.FocusPartyId;
            Refresh();
        }

        public void Refresh()
        {
            var s = _game.S;
            var p = s.Party(s.FocusPartyId);
            if (p == null) return;
            if (p.Id != _partyId) Enter();

            var members = s.Members(p).ToList();
            var region = s.Region(p.TargetRegionId);
            var lord = s.Lord(_game.Sim.Allegiance(p));
            _title.text = $"{p.MissionText} · {region.Name}";
            _subtitle.text = $"{(lord != null ? lord.Name + " · " : "")}{StateText(p)} · rischio {_game.Sim.Risk(p)} · pericolo {p.Danger}, liv. consigliato {Simulation.RecommendedLevel(p.Danger)}";

            _stage.Kind = s.Region(members.FirstOrDefault()?.RegionId ?? p.TargetRegionId).Kind;
            _stage.Scene = p.State == PartyState.Battaglia ? SceneKind.Battaglia : p.State == PartyState.Viaggio ? SceneKind.Viaggio : SceneKind.Campo;
            _stage.MarkDirtyRepaint();

            LayoutActors(p, members);
            BuildMembers(members);
            BuildControls(p);
            BuildLog(p);
        }

        private static string StateText(Party p) => p.State switch
        {
            PartyState.Viaggio => "in viaggio",
            PartyState.Battaglia => $"battaglia, round {p.Battle?.Round}",
            PartyState.Pausa => $"si preparano allo scontro {p.EncountersDone + 1}/{p.EncountersTotal}",
            PartyState.Fermo => "Incrocio: si fronteggiano",
            PartyState.Presidio => "presidiano il luogo",
            _ => p.State.ToString()
        };

        private void LayoutActors(Party p, List<Hero> members)
        {
            var battle = p.Battle;
            var seen = new HashSet<string>();

            if (battle != null)
            {
                Place(battle.PartySide, true, seen);
                Place(battle.FoeSide, false, seen);
                ReactToAction(battle);
            }
            else
            {
                for (var i = 0; i < members.Count; i++)
                {
                    var h = members[i];
                    var a = GetActor(h.Id, h.Name);
                    SetupHero(a, h, onRight: true);
                    a.BaseAnim = p.State == PartyState.Viaggio ? "walk" : "idle";
                    // In fila in diagonale lungo la strada.
                    a.Place(_stage.Iso(0.35f + i * 0.1f, 0.62f - i * 0.1f));
                    seen.Add(h.Id);
                }
            }

            foreach (var gone in _actors.Keys.Where(k => !seen.Contains(k)).ToList())
            {
                _actors[gone].Remove();
                _actors.Remove(gone);
            }

            // Fumetto di chi parla.
            var talk = p.Talk;
            var speaker = talk.HasValue && _actors.TryGetValue(talk.Value.heroId, out var sp) ? sp : null;
            Ui.SetVisible(_bubble, speaker != null);
            if (speaker != null)
            {
                _bubble.text = talk.Value.text;
                _bubble.style.left = speaker.Sprite.style.left;
                _bubble.style.top = speaker.Sprite.style.top;
                _bubble.BringToFront();
            }
        }

        private void Place(IReadOnlyList<Combatant> side, bool right, HashSet<string> seen)
        {
            for (var i = 0; i < side.Count; i++)
            {
                var c = side[i];
                var a = GetActor(c.Id + (right ? "" : "#foe"), c.Name, big: c.Monster != null && (c.Monster.Name == "Troll" || c.Monster.Name.StartsWith("Drago")));
                if (c.IsHero) SetupHero(a, c.Hero, right);
                else
                {
                    a.Key = SpriteLibrary.KeyForMonster(c.Monster.Name);
                    a.Tint = SpriteLibrary.MonsterTint(c.Monster.Name);
                    a.Fallback = Ui.Hex(c.Monster.ColorHex);
                    a.Flip = !SpriteLibrary.FacesRight(a.Key); // a sinistra guardano verso destra
                    a.Dead = c.Hp <= 0;
                    a.Down = false;
                }
                a.BaseAnim = "idle";
                a.SetHp(c.Hp, c.MaxHp);
                // Diagonale: party in basso a destra, nemici in alto a sinistra.
                var pos = right ? _stage.Iso(0.55f + i * 0.04f, 0.78f - i * 0.16f) : _stage.Iso(0.2f + i * 0.16f, 0.45f - i * 0.04f);
                a.Place(pos);
                seen.Add(a.Id);
            }
        }

        private void SetupHero(Actor a, Hero h, bool onRight)
        {
            a.Key = SpriteLibrary.KeyForHero(h.Class.Name);
            a.Tint = SpriteLibrary.TintFor(h.Class.Name);
            a.Fallback = Ui.Hex(h.Class.ColorHex);
            a.Flip = onRight ? SpriteLibrary.FacesRight(a.Key) : !SpriteLibrary.FacesRight(a.Key);
            a.Dead = !h.Alive;
            a.Down = h.Dying;
            a.SetHp(h.Hp, h.MaxHp);
            var lord = h.Pact != null ? _game.S.Lord(h.Pact.LordId) : null;
            a.Name.text = h.FirstName + (h.IsWarlock ? " ◆" : "") + (h.Dying ? " (a terra)" : "");
            a.Name.style.color = lord != null ? Ui.Hex(lord.ColorHex) : new Color(0.9f, 0.9f, 0.9f);
        }

        private Actor GetActor(string id, string name, bool big = false)
        {
            if (_actors.TryGetValue(id, out var a)) return a;
            var heroId = id.Replace("#foe", "");
            a = new Actor(id, _stage, () => { if (_game.S.Hero(heroId) != null) _game.SelectHero(heroId); }, big);
            a.Name.text = name;
            _actors[id] = a;
            return a;
        }

        private Actor Find(Battle b, string combatantId)
        {
            var c = b.Find(combatantId);
            if (c == null) return null;
            var key = c.Side == BattleSide.Party ? c.Id : c.Id + "#foe";
            return _actors.TryGetValue(key, out var a) ? a : null;
        }

        private void ReactToAction(Battle b)
        {
            var action = b.LastAction;
            if (action == null || action == _lastSeenAction) return;
            _lastSeenAction = action;
            var actor = Find(b, action.ActorId);
            var actorC = b.Find(action.ActorId);
            var casts = actorC != null && actorC.IsHero && (actorC.Hero.Class.Role == CombatRole.Caster || actorC.Hero.Class.Role == CombatRole.Healer);
            actor?.Flash(casts ? "cast" : "attack", 0.6f);
            foreach (var hit in action.Hits)
            {
                var target = Find(b, hit.TargetId);
                if (target == null) continue;
                switch (hit.Kind)
                {
                    case HitKind.Miss: target.ShowDamage("mancato", "dmg--miss"); break;
                    case HitKind.Heal: target.ShowDamage("+" + hit.Value, "dmg--heal"); break;
                    case HitKind.Buff: target.ShowDamage("♪", "dmg--heal"); break;
                    default:
                        target.ShowDamage((hit.Kind == HitKind.Crit ? "CRITICO " : "") + hit.Value, null);
                        target.Flash("hit", 0.4f);
                        break;
                }
            }
        }

        private void BuildMembers(List<Hero> members)
        {
            _members.Clear();
            foreach (var h in members)
            {
                var row = Ui.El("hero-row", _members);
                var col = Ui.El("grow", row);
                var lord = h.Pact != null ? _game.S.Lord(h.Pact.LordId) : null;
                var name = Ui.Text($"{h.Name}{(h.IsWarlock ? " ◆" : "")}", null, col);
                if (lord != null) name.style.color = Ui.Hex(lord.ColorHex);
                Ui.Text($"{h.Class.Name} liv. {h.Level} · PF {h.Hp}/{h.MaxHp}{(h.Dying ? " · a terra" : "")}", "k", col);
                Ui.Bar((float)h.Hp / h.MaxHp, h.Dying ? Ui.Blood : Ui.Hp, null, col);
                var id = h.Id;
                Ui.Btn("Scheda", () => _game.SelectHero(id), "btn--small", row);
            }
        }

        private void BuildControls(Party p)
        {
            _controls.Clear();
            var s = _game.S;
            if (p.State == PartyState.Battaglia)
            {
                var waiting = p.Battle != null && p.Battle.WaitingOnPleas;
                var step = Ui.Btn("Avanti", () => _game.Act(Command.BattleStep()), "btn--pri", _controls);
                step.SetEnabled(!s.AutoBattle && !waiting);
                Ui.Btn(s.AutoBattle ? "Automatico: sì" : "Automatico: no", () => _game.Act(Command.AutoBattle(!s.AutoBattle)), null, _controls);
                if (waiting) Ui.Text("La battaglia è ferma: qualcuno è a terra e prega. Guarda l'Altare.", "k", _controls);
            }
            var crossing = s.Crossing(p.CrossingId);
            if (crossing != null && !crossing.Opened && !crossing.Resolved)
            {
                var left = Crossing.MaxWaitDays - (s.Day - crossing.StartDay);
                Ui.Btn($"Apri lo scontro ({left} giorni)", () => _game.Act(Command.OpenCrossing(crossing.Id)), "btn--bad", _controls);
            }
        }

        private void BuildLog(Party p)
        {
            if (p.Log.Count == _logCount && p.Log.Count < 40) return;
            _logCount = p.Log.Count;
            _log.Clear();
            foreach (var line in p.Log.Skip(System.Math.Max(0, p.Log.Count - 16)).Reverse())
                Ui.Text(line, "log-line", _log);
        }

        public void Animate()
        {
            _stage.Tick(Time.deltaTime);
            foreach (var a in _actors.Values) a.Animate();
        }
    }
}
