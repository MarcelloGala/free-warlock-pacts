using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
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
        private readonly VisualElement _initiative;
        private readonly Label _banner;
        private readonly List<Fx> _fx = new List<Fx>();
        private bool _snap;

        /// <summary>Un effetto che vola sul palco: proiettile o esplosione.</summary>
        private sealed class Fx
        {
            public VisualElement El;
            public Vector2 From, To;
            public float Start, Duration;
            public bool Burst;
        }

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
            _stage.Resized += () =>
            {
                if (_game == null || _partyId == null || _game.S.FocusPartyId != _partyId) return;
                _snap = true;
                Refresh();
                _snap = false;
            };
            left.Add(_stage);
            _bubble = Ui.Text("", "bubble", _stage);
            _bubble.pickingMode = PickingMode.Ignore;
            _initiative = Ui.El("initiative", _stage);
            _initiative.pickingMode = PickingMode.Ignore;
            _banner = Ui.Text("", "battle-banner", _stage);
            _banner.pickingMode = PickingMode.Ignore;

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
            foreach (var f in _fx) f.El.RemoveFromHierarchy();
            _fx.Clear();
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
            UpdateStrip(p);
            Update3D(p);
            UpdateBackdrop(p);
            _stage.MarkDirtyRepaint();
            _stage.Front.MarkDirtyRepaint();

            LayoutActors(p, members);
            BuildMembers(members);
            BuildControls(p);
            BuildLog(p);
        }

        private string _walkParty;
        private Vector2 _walkLast;
        private float _walked;

        /// <summary>
        /// In viaggio: dietro la compagnia un sentiero senza fine con il paesaggio del bioma in cui si trova (vedi TravelScenery),
        /// che scorre di quanta strada fanno sulla mappa. Cambia solo il bioma, mai la scena: niente stacchi tra un tratto e l'altro.
        /// </summary>
        private void UpdateStrip(Party p)
        {
            var s = _game.S;
            var g = WorldAssets.Grid;
            _sceneryKey = null;
            if (p.State != PartyState.Viaggio || p.Battle != null || g == null || s.Map.Width <= 0)
            {
                _stage.Chunk = null;
                return;
            }
            var c = s.Map.Width / g.W; // unità di mappa per cella
            var here = new Vector2(p.X / c, p.Y / c);
            if (_walkParty == p.Id)
            {
                var d = Vector2.Distance(here, _walkLast);
                if (d < 5f) _walked += SmoothWalk.WholeSteps(d, Simulation.FocusTravelSpeed / c);
            }
            _walkParty = p.Id;
            _walkLast = here;
            int cx = Mathf.FloorToInt(here.x), cy = Mathf.FloorToInt(here.y);
            var key = WorldAssets.SceneryKey(cx, cy);
            if (key == null)
            {
                _stage.Chunk = null;
                return;
            }
            _sceneryKey = key;
            _cellX = cx;
            _cellY = cy;
            _stage.Chunk = k => WorldAssets.TravelChunk(key, cx, cy, k);
            _stage.StripU = _walked;
        }

        /// <summary>Cella della mappa dove si trova la compagnia in viaggio e chiave del suo paesaggio (null: non è in viaggio).</summary>
        private string _sceneryKey;
        private int _cellX, _cellY;
        private readonly List<Actor> _walkers = new List<Actor>();

        /// <summary>Unità del diorama per cella di mappa: la strada scorre veloce come nella scena 2D.</summary>
        private const float UnitsPerCell = 0.72f;
        private const float WalkerGap = 1.6f;

#if FWP_URP
        private Scene3D.DioramaRig _rig;
        private bool _rigTried;
        private readonly List<Scene3D.DioramaRig.Figure> _figures = new List<Scene3D.DioramaRig.Figure>();
#endif

        /// <summary>In viaggio, se si può e se il giocatore non ha scelto la grafica 2D, la scena la disegna il diorama 3D.</summary>
        private void Update3D(Party p)
        {
            var on = false;
#if FWP_URP
            if (_sceneryKey != null && _game.OptScenes != SceneQuality.Piatta)
            {
                if (_rig == null && !_rigTried)
                {
                    _rigTried = true;
                    _rig = Scene3D.DioramaRig.Create();
                }
                on = _rig != null;
            }
#endif
            _stage.In3D = on;
            if (on) _stage.Chunk = null;
            else _stage.View3D.style.display = DisplayStyle.None;
        }

        /// <summary>Un frame della scena 3D: strada, personaggi (con i frame scelti dagli attori) e i nomi sotto i loro piedi.</summary>
        private void Animate3D()
        {
#if FWP_URP
            if (!_stage.In3D || _rig == null || _sceneryKey == null || !_stage.HasSize) return;
            var size = _stage.contentRect.size;
            var root = _stage.panel?.visualTree.layout.width ?? 0f;
            var pixels = root > 0 ? Screen.width / root : 1f;
            var x = _stage.ShownU * UnitsPerCell;
            _figures.Clear();
            for (var i = 0; i < _walkers.Count; i++)
            {
                var strip = _walkers[i].Sprite.Current(out var frame, out var flip, out var tint);
                _figures.Add(new Scene3D.DioramaRig.Figure
                {
                    Strip = strip, Frame = frame, Flip = flip, Tint = tint,
                    Offset = ((_walkers.Count - 1) * 0.5f - i) * WalkerGap, Side = i % 2 == 0 ? -0.1f : 0.15f
                });
            }
            int cx = _cellX, cy = _cellY; // copiati: il paesaggio si costruisce su un altro thread
            _rig.Tick(_sceneryKey, () => WorldAssets.Diorama(cx, cy), x, Mathf.RoundToInt(size.x * pixels), Mathf.RoundToInt(size.y * pixels),
                _game.OptScenes == SceneQuality.Alta, _figures);
            var ready = _rig.Ready;
            _stage.View3D.style.display = ready ? DisplayStyle.Flex : DisplayStyle.None;
            if (!ready) return;
            if (_shownOutput != _rig.Output)
            {
                _shownOutput = _rig.Output;
                _stage.View3D.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(_shownOutput));
            }
            for (var i = 0; i < _walkers.Count; i++)
            {
                var at = _rig.Project(x, _figures[i].Offset, _figures[i].Side);
                _walkers[i].Place(new Vector2(at.x * size.x, at.y * size.y));
            }
#endif
        }

        private RenderTexture _shownOutput;

        private bool _backdropPending;

        /// <summary>In battaglia: il paesaggio della cella dove si combatte, con gli oggetti fuori dal campo (si dipinge in background).</summary>
        private void UpdateBackdrop(Party p)
        {
            _stage.BackdropTex = null;
            _stage.BackdropFrontTex = null;
            _backdropPending = false;
            var g = WorldAssets.Grid;
            var s = _game.S;
            if (p.Battle == null || g == null || s.Map.Width <= 0 || !_stage.HasSize) return;
            var c = s.Map.Width / g.W;
            var aspect = _stage.contentRect.width / _stage.contentRect.height;
            var (tex, front) = WorldAssets.Backdrop(Mathf.FloorToInt(p.X / c), Mathf.FloorToInt(p.Y / c), aspect);
            if (tex == null)
            {
                _backdropPending = true;
                return;
            }
            _stage.BackdropTex = tex;
            _stage.BackdropFrontTex = front;
        }

        private static string StateText(Party p) => p.State switch
        {
            PartyState.Viaggio when p.RestTicks > 0 => "riposano",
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
            _walkers.Clear();
            // Turni e cronaca dei dadi solo durante uno scontro: finito quello non restano sulla locanda o sul sentiero.
            _initiative.style.display = battle != null ? DisplayStyle.Flex : DisplayStyle.None;
            _banner.style.display = battle != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (battle == null)
            {
                _initiative.Clear();
                _banner.text = "";
            }

            if (battle != null)
            {
                ReactToAction(battle);
                Place(battle.PartySide, battle.FoeSide, true, seen);
                Place(battle.FoeSide, battle.PartySide, false, seen);
                BattleHud(battle);
            }
            else
            {
                for (var i = 0; i < members.Count; i++)
                {
                    var h = members[i];
                    var a = GetActor(h.Id, h.Name);
                    SetupHero(a, h, onRight: true);
                    a.BaseAnim = p.State == PartyState.Viaggio && p.RestTicks <= 0 ? "walk" : "idle";
                    a.Turned = false;
                    a.WalkLeft = false; // la scena scorre indietro: la fila cammina verso destra
                    a.SetIn3D(_stage.In3D);
                    if (_stage.In3D)
                        _walkers.Add(a); // il posto a schermo lo dà la telecamera 3D, a ogni frame
                    else if (_stage.HasStrip)
                        // In fila sul sentiero, il primo davanti; la mappa scorre sotto di loro.
                        a.Place(_stage.StripFixed(1.6f - i * 1.5f, TravelScenery.PathRow + (i % 2 == 0 ? -0.1f : 0.25f)));
                    else
                        // In fila in diagonale lungo la strada.
                        a.Place(_stage.Iso(0.35f + i * 0.1f, 0.62f - i * 0.1f));
                    a.Status.text = "";
                    a.SetActive(false);
                    seen.Add(h.Id);
                }
            }

            foreach (var gone in _actors.Keys.Where(k => !seen.Contains(k)).ToList())
            {
                _actors[gone].Remove();
                _actors.Remove(gone);
            }
            // Gli oggetti davanti al sentiero coprono i personaggi (chi ha la base più in basso sta davanti); fumetti e barre restano sopra tutto.
            _stage.Front.BringToFront();
            _bubble.BringToFront();
            _initiative.BringToFront();
            _banner.BringToFront();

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

        /// <summary>Guarda verso il nemico vivo più vicino (in caselle); senza nemici, verso il centro del campo. Vero = a sinistra sullo schermo.</summary>
        private bool FacesLeft(Combatant c, IReadOnlyList<Combatant> foes)
        {
            Combatant best = null;
            var bestD = int.MaxValue;
            foreach (var f in foes)
            {
                if (f.Hp <= 0 || f.Fled) continue;
                var d = System.Math.Max(System.Math.Abs(f.X - c.X), System.Math.Abs(f.Y - c.Y)) * 100 + System.Math.Abs(f.X - c.X) + System.Math.Abs(f.Y - c.Y);
                if (d < bestD) { bestD = d; best = f; }
            }
            var me = Cell(c.X, c.Y).x;
            var there = best != null ? Cell(best.X, best.Y).x : _stage.Iso(0.5f, 0.5f).x;
            if (Mathf.Abs(there - me) < 1f) return me > _stage.Iso(0.5f, 0.5f).x; // in colonna: verso il centro
            return there < me;
        }

        private void Place(IReadOnlyList<Combatant> side, IReadOnlyList<Combatant> foes, bool right, HashSet<string> seen)
        {
            for (var i = 0; i < side.Count; i++)
            {
                var c = side[i];
                var a = GetActor(c.Id + (right ? "" : "#foe"), c.Name, big: c.Monster != null && (c.Monster.IsBig || c.Monster.Name == "Troll" || c.Monster.Name.StartsWith("Drago")));
                if (c.IsHero) SetupHero(a, c.Hero, right);
                else
                {
                    a.Key = SpriteLibrary.KeyForMonster(c.Monster);
                    a.Tint = SpriteLibrary.MonsterTint(c.Monster);
                    a.Fallback = Ui.Hex(c.Monster.ColorHex);
                    a.Flip = !SpriteLibrary.IsFrontal(a.Key) && !SpriteLibrary.FacesRight(a.Key); // a sinistra guardano verso destra
                    a.Dead = c.Hp <= 0;
                    a.Down = false;
                }
                a.BaseAnim = "idle";
                a.SetIn3D(false);
                // Verso il nemico più vicino: gli sprite si specchiano (frontali e pose girate guardano a destra, i vecchi disegni a mano a sinistra).
                var left = FacesLeft(c, foes);
                a.Turned = true;
                a.TurnedLeft = left;
                var looksRight = SpriteLibrary.IsFrontal(a.Key) || SpriteLibrary.FacesRight(a.Key);
                a.Flip = looksRight ? left : !left;
                a.SetHp(c.Hp, c.MaxHp);
                if (c.Unconscious)
                {
                    a.Down = true;
                    a.Name.text = c.Name.Split(' ')[0] + " (svenuto)";
                }
                a.Status.text = c.ConditionText;
                // Griglia 8x8: party in basso a destra, nemici in alto a sinistra.
                var pos = Cell(c.X, c.Y);
                if (_snap) a.Place(pos);
                else a.WalkTo(pos);
                seen.Add(a.Id);
            }
        }

        private void SetupHero(Actor a, Hero h, bool onRight)
        {
            a.Key = SpriteLibrary.KeyFor(h);
            a.Tint = SpriteLibrary.TintFor(h);
            a.Fallback = Ui.Hex(h.Class.ColorHex);
            a.Flip = !SpriteLibrary.IsFrontal(a.Key) && (onRight ? SpriteLibrary.FacesRight(a.Key) : !SpriteLibrary.FacesRight(a.Key));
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

        private Vector2 Cell(int x, int y) => _stage.Iso((x + 0.5f) / Battle.Size, (y + 0.5f) / Battle.Size);

        private void ReactToAction(Battle b)
        {
            var action = b.LastAction;
            if (action == null || action == _lastSeenAction) return;
            _lastSeenAction = action;
            var actor = Find(b, action.ActorId);

            // Prima i passi sulla griglia, poi l'attacco.
            foreach (var (id, x, y) in action.Moves) Find(b, id)?.WalkTo(Cell(x, y));
            var spell = action.Kind == ActionKind.Incantesimo || action.Kind == ActionKind.Area || action.Kind == ActionKind.Cura;
            if (action.Kind != ActionKind.Attesa) actor?.Flash(spell ? "cast" : "attack", 0.6f);
            var firstTarget = action.Hits.Where(h => h.Kind != HitKind.Heal).Select(h => Find(b, h.TargetId)).FirstOrDefault(t => t != null && t != actor);
            if (actor != null && firstTarget != null && action.Kind == ActionKind.Mischia) actor.Lunge(firstTarget.Position);

            foreach (var hit in action.Hits)
            {
                var target = Find(b, hit.TargetId);
                if (target == null) continue;
                if (actor != null && target != actor)
                {
                    if (hit.Kind == HitKind.Heal) Burst(target.Position, "fx-heal");
                    else if (action.Kind == ActionKind.Distanza || action.Kind == ActionKind.Incantesimo) Projectile(actor.Position, target.Position, action.Kind == ActionKind.Incantesimo);
                    else if (action.Kind == ActionKind.Area) Burst(target.Position, "fx-burst");
                    else if (action.Kind == ActionKind.Cura) Burst(target.Position, "fx-heal");
                }
                if (hit.Kind == HitKind.Damage || hit.Kind == HitKind.Crit) target.Shake(0.3f);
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

        private void BuildMembers(List<Hero> members) => Ui.Rebuild(_members, root =>
        {
            foreach (var h in members)
            {
                var row = Ui.El("hero-row", root);
                row.name = h.Id;
                var col = Ui.El("grow", row);
                var lord = h.Pact != null ? _game.S.Lord(h.Pact.LordId) : null;
                var name = Ui.Text($"{h.Name}{(h.IsWarlock ? " ◆" : "")}", null, col);
                if (lord != null) name.style.color = Ui.Hex(lord.ColorHex);
                Ui.Text($"{h.ClassName} liv. {h.Level} · PF {h.Hp}/{h.MaxHp}{(h.Dying ? " · a terra" : "")}{(h.PotionCount > 0 ? $" · pozioni {h.PotionCount}" : "")}", "k", col);
                Ui.Bar((float)h.Hp / h.MaxHp, h.Dying ? Ui.Blood : Ui.Hp, null, col);
                var id = h.Id;
                Ui.Btn("Scheda", () => _game.SelectHero(id), "btn--small", row);
            }
        });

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

        private void Projectile(Vector2 from, Vector2 to, bool magic)
        {
            var el = Ui.El(magic ? "fx-bolt fx-bolt--magic" : "fx-bolt", _stage);
            el.pickingMode = PickingMode.Ignore;
            _fx.Add(new Fx { El = el, From = from + new Vector2(0, -50), To = to + new Vector2(0, -45), Start = Time.time, Duration = 0.35f });
        }

        private void Burst(Vector2 at, string cls)
        {
            var el = Ui.El("fx-burst-base " + cls, _stage);
            el.pickingMode = PickingMode.Ignore;
            _fx.Add(new Fx { El = el, From = at + new Vector2(0, -40), To = at + new Vector2(0, -40), Start = Time.time, Duration = 0.6f, Burst = true });
        }

        /// <summary>Barra dell'iniziativa, chi tocca adesso, la cronaca con i dadi e l'ordine di profondità.</summary>
        private void BattleHud(Battle b)
        {
            var upcoming = b.Upcoming(8);
            _initiative.Clear();
            Ui.Text($"Round {b.Round}", "initiative-round", _initiative);
            for (var i = 0; i < upcoming.Count; i++)
            {
                var c = upcoming[i];
                var chip = Ui.Text(c.Name.Split(' ')[0] + (c.Name.Length > 2 && char.IsUpper(c.Name[c.Name.Length - 1]) && c.Name[c.Name.Length - 2] == ' ' ? " " + c.Name[c.Name.Length - 1] : ""),
                    "initiative-chip " + (c.Side == BattleSide.Party ? "initiative-chip--party" : "initiative-chip--foe") + (i == 0 ? " initiative-chip--now" : ""), _initiative);
                chip.pickingMode = PickingMode.Ignore;
            }
            var next = upcoming.FirstOrDefault();
            foreach (var kv in _actors) kv.Value.SetActive(next != null && Find(b, next.Id) == kv.Value);

            var lines = b.LastAction?.Lines;
            _banner.text = lines == null || lines.Count == 0 ? "Tirate l'iniziativa!" : string.Join("\n", lines.Skip(System.Math.Max(0, lines.Count - 4)));

            // Chi sta più in basso sullo schermo si disegna davanti.
            foreach (var a in _actors.Values.OrderBy(a => a.Position.y))
            {
                a.Shadow.BringToFront();
                a.Sprite.BringToFront();
                a.Name.BringToFront();
                a.HpBar.BringToFront();
                a.Status.BringToFront();
                a.Damage.BringToFront();
            }
            foreach (var f in _fx) f.El.BringToFront();
            _initiative.BringToFront();
            _banner.BringToFront();
            _bubble.BringToFront();
        }

        public void Animate()
        {
            if (_backdropPending && _partyId != null)
            {
                var bp = _game.S.Party(_partyId);
                if (bp != null)
                {
                    UpdateBackdrop(bp);
                    if (_stage.HasBackdrop)
                    {
                        _stage.MarkDirtyRepaint();
                        _stage.Front.MarkDirtyRepaint();
                    }
                }
            }
            _stage.Tick(Time.deltaTime);
            Animate3D();
            foreach (var a in _actors.Values) a.Animate();
            for (var i = _fx.Count - 1; i >= 0; i--)
            {
                var f = _fx[i];
                var t = (Time.time - f.Start) / f.Duration;
                if (t >= 1f)
                {
                    f.El.RemoveFromHierarchy();
                    _fx.RemoveAt(i);
                    continue;
                }
                var p = Vector2.Lerp(f.From, f.To, Mathf.Clamp01(t));
                f.El.style.left = p.x;
                f.El.style.top = p.y;
                if (f.Burst)
                {
                    var s = 0.4f + t * 1.4f;
                    f.El.style.scale = new Scale(new Vector3(s, s, 1));
                    f.El.style.opacity = 1f - t;
                }
            }
        }
    }
}
