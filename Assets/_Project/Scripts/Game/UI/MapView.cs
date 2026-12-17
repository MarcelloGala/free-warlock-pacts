using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>La mappa del mondo: regioni, strade, compagnie in viaggio. Trascina per spostarti, rotella per lo zoom.</summary>
    public sealed class MapView
    {
        public VisualElement Root { get; }
        private readonly VisualElement _canvas;
        private readonly VisualElement _layer;
        private readonly Dictionary<string, VisualElement> _regions = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, VisualElement> _markers = new Dictionary<string, VisualElement>();
        private GameController _game;

        private float _zoom = 0.6f;
        private Vector2 _offset = new Vector2(20, 10);
        private bool _userMoved;
        private bool _dragging;
        private bool _dragMoved;
        private Vector2 _dragStart;
        private Vector2 _offsetStart;

        private static readonly Dictionary<RegionKind, Color> KindColor = new Dictionary<RegionKind, Color>
        {
            [RegionKind.Valle] = Ui.Hex("#6b9a4a"), [RegionKind.Cripta] = Ui.Hex("#6a5a7a"), [RegionKind.Porto] = Ui.Hex("#3f7fa8"),
            [RegionKind.Bosco] = Ui.Hex("#2f6a3a"), [RegionKind.Citta] = Ui.Hex("#b08a5a"), [RegionKind.Monti] = Ui.Hex("#8a8a96"),
            [RegionKind.Palude] = Ui.Hex("#5a6a3a"), [RegionKind.Rovine] = Ui.Hex("#7a5a4a")
        };

        public MapView()
        {
            Root = Ui.El("map");
            _canvas = Ui.El(null, Root);
            _canvas.style.position = Position.Absolute;
            _canvas.style.left = 0;
            _canvas.style.top = 0;
            _canvas.style.right = 0;
            _canvas.style.bottom = 0;
            _canvas.generateVisualContent += DrawRoads;
            _layer = Ui.El(null, Root);
            _layer.style.position = Position.Absolute;
            _layer.style.left = 0;
            _layer.style.top = 0;
            _layer.style.right = 0;
            _layer.style.bottom = 0;
            _layer.pickingMode = PickingMode.Ignore;
            Ui.Text("Clicca una compagnia per seguirla, una regione per entrare in locanda. Trascina per spostarti, rotella per lo zoom.", "map-hint", Root);

            Root.RegisterCallback<PointerDownEvent>(OnDown);
            Root.RegisterCallback<PointerMoveEvent>(OnMove);
            Root.RegisterCallback<PointerUpEvent>(OnUp);
            Root.RegisterCallback<WheelEvent>(OnWheel);
            Root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        public void Bind(GameController game)
        {
            _game = game;
            _layer.Clear();
            _regions.Clear();
            _markers.Clear();
            foreach (var r in game.S.Map.Regions)
            {
                var regionId = r.Id;
                var dot = Ui.El("region", _layer);
                dot.style.backgroundColor = KindColor[r.Kind];
                dot.pickingMode = PickingMode.Position;
                dot.RegisterCallback<ClickEvent>(_ => { if (!_dragMoved) _game.ShowInn(regionId); });
                var label = Ui.Text(r.Name, "region-label", _layer);
                var sub = Ui.Text("", "region-sub", _layer);
                var seal = Ui.Text("◆", "seal-mark", _layer);
                label.pickingMode = PickingMode.Ignore;
                sub.pickingMode = PickingMode.Ignore;
                seal.pickingMode = PickingMode.Ignore;
                dot.userData = new[] { label, sub, seal };
                _regions[r.Id] = dot;
            }
            _userMoved = false;
            Fit();
        }

        /// <summary>
        /// Adatta la mappa alla finestra. Il primo layout può dare una misura minuscola (o zero),
        /// quindi si riadatta a ogni cambio di dimensione finché il giocatore non ha spostato o zoomato.
        /// </summary>
        private void Fit()
        {
            var w = Root.contentRect.width;
            var h = Root.contentRect.height;
            if (float.IsNaN(w) || float.IsNaN(h) || w < 100 || h < 100 || _userMoved) return;
            _zoom = Mathf.Min(w / 1700f, h / 1050f);
            _offset = new Vector2((w - 1600 * _zoom) / 2f, (h - 1000 * _zoom) / 2f + 10);
            Refresh();
        }

        private Vector2 ToScreen(float x, float y) => new Vector2(x * _zoom + _offset.x, y * _zoom + _offset.y);

        public void Refresh()
        {
            if (_game == null) return;
            var s = _game.S;
            var player = s.Player;

            foreach (var r in s.Map.Regions)
            {
                var dot = _regions[r.Id];
                var p = ToScreen(r.X, r.Y);
                var parts = (Label[])dot.userData;
                foreach (var e in new VisualElement[] { dot, parts[0], parts[1], parts[2] })
                {
                    e.style.left = p.x;
                    e.style.top = p.y;
                }
                dot.EnableInClassList("region--fallen", r.Fallen);
                dot.EnableInClassList("region--owned", r.OwnerHeroId != null);
                var idle = s.Alive.Count(h => h.RegionId == r.Id && h.PartyId == null && !h.IsHunter);
                var relic = s.RelicQuests.FirstOrDefault(q => !q.Completed && q.RegionId == r.Id);
                parts[1].text = $"pericolo {r.Threat}{(r.Fallen ? " · caduta" : "")}{(idle > 0 ? $" · {idle} in locanda" : "")}{(relic != null ? $"\n✦ {relic.Name} (liv. {Simulation.RecommendedLevel(relic.Difficulty)})" : "")}";
                Ui.SetVisible(parts[2], player.Seals.Any(seal => !seal.Completed && seal.RegionId == r.Id));
            }

            // Compagnie: crea, sposta, rimuovi.
            var alive = new HashSet<string>();
            foreach (var party in s.Parties)
            {
                alive.Add(party.Id);
                if (!_markers.TryGetValue(party.Id, out var marker))
                {
                    var id = party.Id;
                    marker = Ui.El("party-marker", _layer);
                    marker.pickingMode = PickingMode.Position;
                    marker.RegisterCallback<ClickEvent>(_ => { if (!_dragMoved) _game.FocusParty(id); });
                    Ui.Text("", "party-label", marker).pickingMode = PickingMode.Ignore;
                    _markers[party.Id] = marker;
                }
                var pos = ToScreen(party.X, party.Y);
                marker.style.left = pos.x;
                marker.style.top = pos.y;
                var lordId = _game.Sim.Allegiance(party);
                var lord = s.Lord(lordId);
                marker.style.backgroundColor = lord != null ? Ui.Hex(lord.ColorHex) : new Color(0.85f, 0.85f, 0.85f);
                var members = s.Members(party).ToList();
                marker.EnableInClassList("party-marker--dying", members.Any(h => h.Dying));
                marker.EnableInClassList("party-marker--frozen", party.State == PartyState.Fermo);
                var icon = party.State == PartyState.Battaglia || party.State == PartyState.Fermo ? "⚔ " : "";
                marker.Q<Label>().text = icon + string.Join(" ", members.Select(h => h.FirstName).Take(3)) + (lord != null && lord.IsPlayer ? " ★" : "");
            }
            foreach (var gone in _markers.Keys.Where(k => !alive.Contains(k)).ToList())
            {
                _markers[gone].RemoveFromHierarchy();
                _markers.Remove(gone);
            }
            _canvas.MarkDirtyRepaint();
        }

        private void DrawRoads(MeshGenerationContext mgc)
        {
            if (_game == null) return;
            var map = _game.S.Map;
            var color = new Color(0.32f, 0.29f, 0.42f);
            foreach (var (a, b) in map.Roads)
            {
                var ra = map.Get(a);
                var rb = map.Get(b);
                Line(mgc, ToScreen(ra.X, ra.Y), ToScreen(rb.X, rb.Y), Mathf.Max(2f, 6f * _zoom), color);
            }

            // Percorso delle compagnie del giocatore.
            foreach (var p in _game.S.Parties.Where(p => _game.Sim.Allegiance(p) == _game.S.Player.Id))
            {
                var prev = new Vector2(p.X, p.Y);
                for (var i = p.Segment + 1; i < p.Path.Count; i++)
                {
                    var n = map.Get(p.Path[i]);
                    Line(mgc, ToScreen(prev.x, prev.y), ToScreen(n.X, n.Y), 2f, new Color(0.35f, 0.82f, 0.69f, 0.7f));
                    prev = new Vector2(n.X, n.Y);
                }
            }
        }

        private static void Line(MeshGenerationContext mgc, Vector2 a, Vector2 b, float width, Color color)
        {
            var dir = (b - a).normalized;
            var n = new Vector2(-dir.y, dir.x) * (width / 2f);
            var mesh = mgc.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(a.x + n.x, a.y + n.y, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(b.x + n.x, b.y + n.y, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(b.x - n.x, b.y - n.y, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(a.x - n.x, a.y - n.y, Vertex.nearZ), tint = color });
            // Senso orario sullo schermo (y verso il basso), come vuole UI Toolkit.
            mesh.SetNextIndex(0); mesh.SetNextIndex(2); mesh.SetNextIndex(1);
            mesh.SetNextIndex(0); mesh.SetNextIndex(3); mesh.SetNextIndex(2);
        }

        private void OnDown(PointerDownEvent e)
        {
            _dragging = true;
            _dragMoved = false;
            _dragStart = e.position;
            _offsetStart = _offset;
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (!_dragging) return;
            var delta = (Vector2)e.position - _dragStart;
            if (delta.magnitude > 4) _dragMoved = true;
            if (!_dragMoved) return;
            _offset = _offsetStart + delta;
            _userMoved = true;
            Refresh();
        }

        private void OnUp(PointerUpEvent e)
        {
            _dragging = false;
            Root.schedule.Execute(() => _dragMoved = false).StartingIn(10);
        }

        private void OnWheel(WheelEvent e)
        {
            var local = Root.WorldToLocal(e.mousePosition);
            var newZoom = Mathf.Clamp(_zoom * (e.delta.y < 0 ? 1.1f : 0.9f), 0.25f, 2.5f);
            _offset = local - (local - _offset) * (newZoom / _zoom);
            _zoom = newZoom;
            _userMoved = true;
            Refresh();
            e.StopPropagation();
        }
    }
}
