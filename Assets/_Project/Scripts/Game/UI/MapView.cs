using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Chi mostra la mappa: il mondo da disegnare e cosa fare quando si tocca un luogo o una compagnia.</summary>
    public interface IMapHost
    {
        /// <summary>Quanto è pericoloso un luogo, da scrivere sotto il nome.</summary>
        string DangerText(Region r);
        GameState S { get; }
        Simulation Sim { get; }
        void ShowInn(string regionId);
        void FocusParty(string partyId);
        /// <summary>I luoghi conquistati: solo lì, nella Tela, si stende la rete.</summary>
        IEnumerable<string> Owned { get; }
        /// <summary>Il colore del filo che una compagnia si lascia dietro (oltre 1 perché brilla); null = non è legata alla patrona.</summary>
        Color? ThreadOf(string partyId);
    }

    /// <summary>La mappa del mondo: regioni, strade, compagnie in viaggio. Trascina per spostarti, rotella per lo zoom.</summary>
    public sealed partial class MapView
    {
        public VisualElement Root { get; }
        private readonly VisualElement _canvas;
        private readonly VisualElement _layer;
        private readonly VisualElement _scene;
        private readonly Button _modeBtn;
        private bool _showKingdoms;
        private readonly Dictionary<string, VisualElement> _regions = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, VisualElement> _markers = new Dictionary<string, VisualElement>();
        private IMapHost _game;
        private readonly ProvinceOverlay _overlay = new ProvinceOverlay();
        /// <summary>Nebbia di guerra: solo sulla mappa a celle.</summary>
        private bool Fog => HasArt && _game?.S?.Map.Grid != null;

        private float _zoom = 0.6f;
        private float _minZoom = 0.25f;

        /// <summary>Pixel di schermo per pixel della mappa disegnata (1 se la mappa non ha immagine).</summary>
        private float PixelSize => _zoom * Mathf.Max(1f, _game?.S?.Map.PixelScale ?? 1f);
        /// <summary>Sulla mappa in pixel art le compagnie sono i loro personaggi che camminano (niente segnalini).</summary>
        private bool ShowCharacters => HasArt;
        /// <summary>Da qui in su gli alberi usano gli sprite grandi, alla scala dei personaggi.</summary>
        private bool NearTrees => HasArt && PixelSize >= 4.5f;
        private bool HasArt => (_game?.S?.Map.PixelScale ?? 0) > 0 && WorldAssets.Terrain != null;
        /// <summary>Altezza a schermo di un personaggio sulla mappa.</summary>
        // Grandi più o meno come un albero (gli sprite PixelLab hanno margine attorno alla figura).
        private float CharacterPx => Mathf.Max(22f, PixelSize * 6f);
        private Vector2 _offset = new Vector2(20, 10);
        private string _hoverRegion;

        /// <summary>Lato a schermo dell'icona di un luogo: cresce con lo zoom.</summary>
        private float SiteSize(Region r)
        {
            var px = PixelSize;
            var size = WorldAssets.IconCell > 16 ? Mathf.Max(32f, px * 7f) : Mathf.Max(24f, px * 5f);
            return r.IsRestStop ? size * 0.7f : size;
        }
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

        public MapView(string hint = "Clicca una compagnia per seguirla, un luogo per entrare in locanda. Trascina per spostarti, rotella per lo zoom.")
        {
            Root = Ui.El("map");
            _canvas = Ui.El(null, Root);
            _canvas.style.position = Position.Absolute;
            _canvas.style.left = 0;
            _canvas.style.top = 0;
            _canvas.style.right = 0;
            _canvas.style.bottom = 0;
            _canvas.generateVisualContent += DrawRoads;
            // Alberi, personaggi e icone dei luoghi: ordinati per y, crescono con lo zoom.
            _scene = Ui.El(null, Root);
            _scene.style.position = Position.Absolute;
            _scene.style.left = 0;
            _scene.style.top = 0;
            _scene.style.right = 0;
            _scene.style.bottom = 0;
            _scene.pickingMode = PickingMode.Ignore;
            _scene.generateVisualContent += DrawScene;
            BuildPicture();
            _layer = Ui.El(null, Root);
            _layer.style.position = Position.Absolute;
            _layer.style.left = 0;
            _layer.style.top = 0;
            _layer.style.right = 0;
            _layer.style.bottom = 0;
            _layer.pickingMode = PickingMode.Ignore;
            Ui.Text(hint, "map-hint", Root);
            _modeBtn = Ui.Btn("Regni", () =>
            {
                _showKingdoms = !_showKingdoms;
                _modeBtn.text = _showKingdoms ? "Terreno" : "Regni";
                if (_stage != null) _stage.Realms = _showKingdoms;
                _canvas.MarkDirtyRepaint();
            }, "btn--small map-mode", Root);

            Root.RegisterCallback<PointerDownEvent>(OnDown);
            Root.RegisterCallback<PointerMoveEvent>(OnMove);
            Root.RegisterCallback<PointerUpEvent>(OnUp);
            Root.RegisterCallback<WheelEvent>(OnWheel);
            Root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        public void Bind(IMapHost game)
        {
            _game = game;
            _layer.Clear();
            _regions.Clear();
            _markers.Clear();
            _units.Clear();
            _named.Clear();
            _ranked = null;
            foreach (var r in game.S.Map.Regions)
            {
                var regionId = r.Id;
                var dot = Ui.El("region", _layer);
                dot.style.backgroundColor = KindColor[r.Kind];
                dot.pickingMode = PickingMode.Position;
                dot.RegisterCallback<ClickEvent>(_ => { if (!_dragMoved) _game.ShowInn(regionId); });
                // Passandoci sopra il nome si accende e compaiono i dettagli.
                dot.RegisterCallback<PointerEnterEvent>(_ => { _hoverRegion = regionId; Refresh(); });
                dot.RegisterCallback<PointerLeaveEvent>(_ => { if (_hoverRegion == regionId) { _hoverRegion = null; Refresh(); } });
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
            if (float.IsNaN(w) || float.IsNaN(h) || w < 100 || h < 100) return;
            if (_stage != null)
            {
                FrameStage();
                Refresh();
                return;
            }
            if (_frame.HasValue && !_userMoved)
            {
                FitFrame(w, h);
                return;
            }
            if (_userMoved) return;
            var map = _game?.S?.Map;
            var mw = map?.Width ?? 1600f;
            var mh = map?.Height ?? 1000f;
            _zoom = Mathf.Min(w / (mw * 1.04f), h / (mh * 1.04f));
            _minZoom = _zoom * 0.8f;
            _offset = new Vector2((w - mw * _zoom) / 2f, (h - mh * _zoom) / 2f);
            Refresh();
        }

        private Rect? _frame;

        /// <summary>Inquadra un pezzo di mappa (in unità) invece che tutta, finché il giocatore non sposta la vista.</summary>
        public void Frame(Rect area)
        {
            _frame = area;
            _userMoved = false;
            _follow = null;
            Fit();
        }

        private void FitFrame(float w, float h)
        {
            var map = _game?.S?.Map;
            if (map == null) return;
            var area = _frame.Value;
            _minZoom = Mathf.Min(w / (map.Width * 1.04f), h / (map.Height * 1.04f)) * 0.8f;
            // Non più vicino di così: da lì in poi si perde dove si è.
            var most = 12f / Mathf.Max(1f, map.PixelScale);
            _zoom = Mathf.Clamp(Mathf.Min(w * 0.5f / Mathf.Max(1f, area.width), h * 0.5f / Mathf.Max(1f, area.height)), _minZoom, most);
            _offset = new Vector2(w / 2f, h / 2f) - area.center * _zoom;
            Refresh();
        }

        /// <summary>Da quanti pixel di schermo per cella si passa alla mappa dettagliata.</summary>
        private const float DetailFrom = 14f;
        private bool Detailed => HasArt && !_showKingdoms && WorldAssets.TerrainHd != null && WorldAssets.Grid != null && PixelSize >= DetailFrom;

        private void DrawDetail(MeshGenerationContext mgc, WorldMap map)
        {
            var g = WorldAssets.Grid;
            var cell = map.Width / g.W; // unità di mappa per cella
            var tileSize = WorldAssets.DetailTile * cell * _zoom;
            var area = _canvas.contentRect;
            int tx0 = Mathf.Max(0, Mathf.FloorToInt(-_offset.x / tileSize)), ty0 = Mathf.Max(0, Mathf.FloorToInt(-_offset.y / tileSize));
            int tx1 = Mathf.Min((g.W - 1) / WorldAssets.DetailTile, Mathf.FloorToInt((area.width - _offset.x) / tileSize));
            int ty1 = Mathf.Min((g.H - 1) / WorldAssets.DetailTile, Mathf.FloorToInt((area.height - _offset.y) / tileSize));
            int cx = (tx0 + tx1) / 2, cy = (ty0 + ty1) / 2;
            var missing = new List<(int, int)>();
            for (var ty = ty0; ty <= ty1; ty++)
            for (var tx = tx0; tx <= tx1; tx++)
            {
                var tex = WorldAssets.Detail(tx, ty);
                if (tex == null)
                {
                    missing.Add((tx, ty));
                    continue;
                }
                var tl = ToScreen(tx * WorldAssets.DetailTile * cell, ty * WorldAssets.DetailTile * cell);
                MeshDraw.Quad(mgc, new Rect(tl.x, tl.y, tileSize, tileSize), Color.white, tex, new Rect(0, 0, 1, 1));
            }
            missing.Sort((a, b) => (Mathf.Abs(a.Item1 - cx) + Mathf.Abs(a.Item2 - cy)).CompareTo(Mathf.Abs(b.Item1 - cx) + Mathf.Abs(b.Item2 - cy)));
            foreach (var (tx, ty) in missing) WorldAssets.RequestDetail(tx, ty, cx, cy);
        }

        private Vector2 ToScreen(float x, float y) => new Vector2(x * _zoom + _offset.x, y * _zoom + _offset.y);

        /// <summary>Il punto dello schermo appena sopra chi si trova qui, nome compreso.</summary>
        public Vector2 Above(float x, float y) => ToScreen(x, y) - new Vector2(0, ShowCharacters ? CharacterPx * 0.5f + 26 : 24);

        public void Refresh()
        {
            if (_game == null) return;
            var s = _game.S;
            var player = s.Player;
            if (Fog) _game.Sim.UpdateDiscovery();
            if (_stage == null) _overlay.Update(s, Fog);
            else ReadPlaces();

            foreach (var r in s.Map.Regions)
            {
                var dot = _regions[r.Id];
                var p = ToScreen(r.X, r.Y);
                var parts = (Label[])dot.userData;
                // Sotto la nebbia il luogo non c'è ancora.
                var hidden = Fog && ProvinceOverlay.Hidden(s, r.Id);
                if (_stage == null) Ui.SetVisible(dot, !hidden);
                if (hidden)
                {
                    foreach (var e in parts) Ui.SetVisible(e, false);
                    continue;
                }
                var icon = _stage != null || HasArt && WorldAssets.TryIcon(r, out _);
                var hover = _hoverRegion == r.Id;
                if (_stage == null)
                {
                    // Il nome sta appena sotto l'icona, che cresce con lo zoom; i dettagli sotto il nome.
                    var below = icon ? SiteSize(r) * 0.42f : 18f;
                    foreach (var e in new VisualElement[] { dot, parts[0], parts[1], parts[2] })
                        e.style.left = p.x;
                    dot.style.top = p.y;
                    parts[2].style.top = p.y;
                    parts[0].style.top = p.y + below;
                    parts[1].style.top = p.y + below + (hover ? 22f : 18f);
                    if (icon)
                    {
                        // L'area cliccabile copre l'icona a ogni zoom.
                        var hit = SiteSize(r) * 0.8f;
                        dot.style.width = dot.style.height = hit;
                        dot.style.translate = new Translate(-hit / 2f, -hit / 2f);
                    }
                    else
                    {
                        dot.style.width = dot.style.height = StyleKeyword.Null;
                        dot.style.translate = StyleKeyword.Null;
                    }
                }
                parts[0].EnableInClassList("region-label--hover", hover);
                parts[0].EnableInClassList("region-label--small", r.IsRestStop && !hover);
                parts[1].EnableInClassList("region-sub--hover", hover);
                if (hover)
                {
                    parts[0].BringToFront();
                    parts[1].BringToFront();
                }
                var detail = !HasArt || PixelSize >= 3.5f;
                dot.EnableInClassList("region--icon", icon);
                // Con l'icona il cerchio colorato non serve: resta solo l'area cliccabile.
                dot.style.backgroundColor = HasArt ? new StyleColor(Color.clear) : KindColor[r.Kind];
                var owner = s.Lord(r.OwnerLordId);
                var siege = _game.Sim.SiegeAt(r.Id);
                if (_stage == null) Ui.SetVisible(parts[0], hover || !HasArt || r.IsCapital || owner != null || siege != null || PixelSize >= (r.IsRestStop ? 4f : 2.6f));
                // Le zone conquistate prendono il colore del loro Lord (nome e bordo).
                // Testo sempre chiaro (i colori scuri dei Lord non si leggerebbero): il colore del Lord fa da bordo della targhetta.
                var ownerBorder = owner != null && !hover ? new StyleColor(Ui.Hex(owner.ColorHex)) : new StyleColor(StyleKeyword.Null);
                parts[0].style.borderTopColor = parts[0].style.borderBottomColor = parts[0].style.borderLeftColor = parts[0].style.borderRightColor = ownerBorder;
                parts[0].EnableInClassList("region-label--owned", owner != null);
                parts[0].text = (siege != null && siege.Arrived ? "[assedio] " : "") + r.Name;
                dot.style.borderTopColor = dot.style.borderBottomColor = dot.style.borderLeftColor = dot.style.borderRightColor =
                    owner != null ? new StyleColor(Ui.Hex(owner.ColorHex)) : new StyleColor(StyleKeyword.Null);
                // Sulla mappa disegnata i dettagli (pericolo, padrone, locanda) solo passandoci sopra: coprono meno.
                if (_stage == null) Ui.SetVisible(parts[1], HasArt ? hover : detail);
                dot.EnableInClassList("region--fallen", r.Fallen);
                dot.EnableInClassList("region--owned", owner != null);
                var idle = s.Alive.Count(h => h.RegionId == r.Id && h.PartyId == null && !h.IsHunter);
                var relic = s.RelicQuests.FirstOrDefault(q => !q.Completed && q.RegionId == r.Id);
                parts[1].text = (owner != null ? $"di {owner.Name} · " : "") + $"{_game.DangerText(r)}{(r.Fallen ? " · caduta" : "")}{(idle > 0 ? $" · {idle} in locanda" : "")}{(relic != null ? $"\n✦ {relic.Name} (liv. {Simulation.RecommendedLevel(relic.Difficulty)})" : "")}";
                if (_stage == null) Ui.SetVisible(parts[2], player.Seals.Any(seal => !seal.Completed && seal.RegionId == r.Id));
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
                if (_stage == null)
                {
                    var pos = ToScreen(party.X, party.Y);
                    Ui.SetVisible(marker, PartyVisible(party));
                    marker.style.left = pos.x;
                    marker.style.top = pos.y;
                    // Da vicino si vedono i personaggi (disegnati nella scena): il segnalino resta come area cliccabile.
                    if (ShowCharacters)
                    {
                        marker.style.width = CharacterPx * (0.6f + 0.55f * System.Math.Max(1, s.Members(party).Count()));
                        marker.style.height = CharacterPx;
                    }
                    else
                    {
                        marker.style.width = StyleKeyword.Null;
                        marker.style.height = StyleKeyword.Null;
                    }
                }
                marker.EnableInClassList("party-marker--ghost", ShowCharacters);
                marker.EnableInClassList("party-marker--stage", _stage != null);
                var lordId = _game.Sim.Allegiance(party);
                var lord = s.Lord(lordId);
                // Sulla mappa in pixel art niente pallino colorato: si vedono i personaggi, col nome senza sfondo.
                marker.style.backgroundColor = ShowCharacters ? new StyleColor(Color.clear) : (lord != null ? Ui.Hex(lord.ColorHex) : new Color(0.85f, 0.85f, 0.85f));
                var nameLabel = marker.Q<Label>();
                var lordBorder = ShowCharacters && lord != null ? new StyleColor(Ui.Hex(lord.ColorHex)) : new StyleColor(StyleKeyword.Null);
                nameLabel.style.borderTopColor = nameLabel.style.borderBottomColor = nameLabel.style.borderLeftColor = nameLabel.style.borderRightColor = lordBorder;
                var members = s.Members(party).ToList();
                marker.EnableInClassList("party-marker--dying", members.Any(h => h.Dying));
                marker.EnableInClassList("party-marker--frozen", party.State == PartyState.Fermo);
                var icon = party.State == PartyState.Battaglia || party.State == PartyState.Fermo ? "⚔ " : "";
                marker.Q<Label>().text = icon + (party.Label ?? string.Join(" ", members.Select(h => h.FirstName).Take(3))) + (_stage == null && lord != null && lord.IsPlayer ? " ★" : "");
            }
            foreach (var gone in _markers.Keys.Where(k => !alive.Contains(k)).ToList())
            {
                _markers[gone].RemoveFromHierarchy();
                _markers.Remove(gone);
            }
            _canvas.MarkDirtyRepaint();
            _scene.MarkDirtyRepaint();
        }

        /// <summary>Le compagnie degli altri si vedono solo dove il giocatore conosce il territorio.</summary>
        private bool PartyVisible(Party party)
        {
            if (!Fog || _game.Sim.Allegiance(party) == _game.S.Player.Id) return true;
            var here = party.Path.Count > 0 ? party.Path[Mathf.Clamp(party.Segment, 0, party.Path.Count - 1)] : party.TargetRegionId;
            return !ProvinceOverlay.Hidden(_game.S, here) || (party.NextStopId != null && !ProvinceOverlay.Hidden(_game.S, party.NextStopId));
        }

        /// <summary>Ogni frame: da vicino i personaggi camminano, quindi la scena va ridisegnata.</summary>
        public void Animate()
        {
            if (_stage != null)
            {
                AnimateStage();
                return;
            }
            if (WorldAssets.PollHd() | WorldAssets.PollDetail()) _canvas.MarkDirtyRepaint();
            if (ShowCharacters) _scene.MarkDirtyRepaint();
        }

        private void DrawRoads(MeshGenerationContext mgc)
        {
            if (_game == null) return;
            var map = _game.S.Map;

            // Sfondo: la mappa in pixel art (terreno o regni).
            var bg = _showKingdoms && WorldAssets.Kingdoms != null ? WorldAssets.Kingdoms : WorldAssets.TerrainHd != null ? WorldAssets.TerrainHd : WorldAssets.Terrain;
            if (HasArt && bg != null)
            {
                var tl = ToScreen(0, 0);
                MeshDraw.Quad(mgc, new Rect(tl.x, tl.y, map.Width * _zoom, map.Height * _zoom), Color.white, bg, new Rect(0, 0, 1, 1));
                // Da vicino: sopra si posano i riquadri della mappa dettagliata, calcolati man mano (prima quelli al centro).
                if (bg == WorldAssets.TerrainHd && Detailed) DrawDetail(mgc, map);
                // Province (confini e colore del padrone) e nebbia.
                if (_overlay.Texture != null)
                    MeshDraw.Quad(mgc, new Rect(tl.x, tl.y, map.Width * _zoom, map.Height * _zoom), Color.white, _overlay.Texture, new Rect(0, 0, 1, 1));
            }

            var land = HasArt ? new Color(0.45f, 0.33f, 0.2f, 0.85f) : new Color(0.32f, 0.29f, 0.42f);
            var sea = new Color(0.75f, 0.85f, 1f, 0.45f);
            foreach (var (a, b) in map.Roads)
            {
                if (Fog && (ProvinceOverlay.Hidden(_game.S, a) || ProvinceOverlay.Hidden(_game.S, b))) continue;
                var ra = map.Get(a);
                var rb = map.Get(b);
                var isSea = map.IsSeaRoad(a, b);
                if (Detailed && !isSea) continue; // da vicino i sentieri sono disegnati nel terreno
                var width = HasArt ? Mathf.Clamp(PixelSize * (isSea ? 0.5f : 0.8f), 1.5f, 6f) : Mathf.Max(2f, 6f * _zoom);
                Line(mgc, ToScreen(ra.X, ra.Y), ToScreen(rb.X, rb.Y), width, isSea ? sea : land);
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

        private struct SceneItem
        {
            public float Y;
            /// <summary>0 = alberi e luoghi, 1 = personaggi (sempre davanti).</summary>
            public int Layer;
            public Rect Rect;
            public Texture2D Texture;
            public Rect Uv;
            public Color Tint;
        }

        private readonly List<SceneItem> _items = new List<SceneItem>();

        /// <summary>
        /// Alberi, icone dei luoghi e personaggi, ordinati dall'alto in basso. Gli alberi compaiono avvicinandosi
        /// e da vicino usano gli sprite grandi, alla stessa scala dei personaggi: così si capisce che è una foresta.
        /// </summary>
        private void DrawScene(MeshGenerationContext mgc)
        {
            if (_game == null || !HasArt) return;
            var s = _game.S;
            var px = PixelSize;
            var view = _scene.contentRect;
            if (view.width <= 0) return;
            _items.Clear();

            // Alberi.
            var hdTrees = WorldAssets.TreesHd != null;
            var near = NearTrees && (hdTrees || WorldAssets.TreesNear != null);
            var treeTex = hdTrees ? WorldAssets.TreesHd : near ? WorldAssets.TreesNear : WorldAssets.TreesSmall;
            if (treeTex != null && !Detailed) // da vicino gli alberi sono quelli della mappa dettagliata
            {
                // Lontano: alberi piccoli e radi (alti ~8 pixel di mappa). Avvicinandosi crescono e si infittiscono;
                // da vicino diventano gli sprite grandi, alti 1,5 volte un personaggio.
                var grow = Mathf.InverseLerp(_minZoom * s.Map.PixelScale, 4.5f, px);
                // Alberi PixelLab (32x32, a 8 pixel per cella sono 4 celle): da vicino crescono verso la scala dei personaggi.
                var th = hdTrees ? (near ? Mathf.Max(px * 4f, CharacterPx * 0.8f) : px * 4f)
                    : near ? CharacterPx * 0.9f : px * Mathf.Lerp(3.5f, 5f, grow);
                var tw = hdTrees ? th : th * 2f / 3f;
                // Distanza tra alberi in pixel di mappa (la griglia fine è a passo 2).
                var spacing = 0.65f * tw / px;
                var kx = Mathf.Max(1, Mathf.RoundToInt(spacing / 2f));
                var ky = Mathf.Max(1, Mathf.RoundToInt(spacing * 0.75f / 2f));
                var variants = Mathf.Max(1, treeTex.width / (hdTrees || near ? 32 : 16));
                foreach (var t in WorldAssets.Trees)
                {
                    if (t.GX % kx != 0 || t.GY % ky != 0 || !_overlay.CellVisible(t.Cell)) continue;
                    var p = ToScreen(t.X, t.Y);
                    if (p.x < -tw || p.x > view.width + tw || p.y < 0 || p.y > view.height + th) continue;
                    _items.Add(new SceneItem
                    {
                        Y = p.y,
                        Rect = new Rect(p.x - tw / 2f, p.y - th, tw, th),
                        Texture = treeTex,
                        Uv = MeshDraw.StripUv(t.Variant % variants, variants),
                        Tint = Color.white
                    });
                }
            }

            // Icone dei luoghi.
            if (WorldAssets.SiteIcons != null)
            {
                // Le icone PixelLab (64px) hanno più dettaglio: un po' più grandi delle vecchie da 16.

                foreach (var r in s.Map.Regions)
                {
                    if (!WorldAssets.TryIcon(r, out var cell) || (Fog && ProvinceOverlay.Hidden(s, r.Id))) continue;
                    var p = ToScreen(r.X, r.Y);
                    // Le soste sono più piccole dei paesi.
                    var size = SiteSize(r);
                    _items.Add(new SceneItem
                    {
                        Y = p.y + size / 2f,
                        Rect = new Rect(p.x - size / 2f, p.y - size / 2f, size, size),
                        Texture = WorldAssets.SiteIcons,
                        Uv = MeshDraw.GridUv(WorldAssets.SiteIcons, cell.x, cell.y, WorldAssets.IconCell),
                        Tint = r.Fallen ? new Color(1f, 0.6f, 0.6f) : Color.white
                    });
                }
            }

            // Personaggi delle compagnie, in fila lungo la strada.
            if (ShowCharacters)
            {
                var ch = CharacterPx;
                foreach (var party in s.Parties)
                {
                    if (!PartyVisible(party)) continue;
                    var members = s.Members(party).ToList();
                    var p = ToScreen(party.X, party.Y);
                    var anim = party.State == PartyState.Viaggio && party.RestTicks <= 0 ? "walk" : "idle";
                    var nextStop = party.NextStopId != null ? s.Region(party.NextStopId) : null;
                    var goingLeft = nextStop != null && nextStop.X < party.X - 0.01f;
                    for (var i = 0; i < members.Count; i++)
                    {
                        var h = members[i];
                        var key = SpriteLibrary.KeyFor(h);
                        var a = h.Dying ? "down" : anim;
                        var strip = SpriteLibrary.Get(key, a);
                        if (strip == null) continue;
                        var frame = strip.Loop ? (int)(Time.time * strip.Fps + i * 3) % strip.Frames : 0;
                        var w = ch * strip.Width / (float)strip.Height;
                        var x = p.x + (i - (members.Count - 1) / 2f) * ch * 0.55f;
                        var y = p.y + ch * 0.5f + (i % 2) * ch * 0.12f;
                        _items.Add(new SceneItem
                        {
                            Y = y,
                            Layer = 1,
                            Rect = new Rect(x - w / 2f, y - ch + strip.Foot * ch / (float)strip.Height, w, ch), // piedi sul punto, non il bordo del frame
                            Texture = strip.Texture,
                            Uv = MeshDraw.StripUv(frame, strip.Frames, SpriteLibrary.FlipFor(key, a, goingLeft, !SpriteLibrary.IsFrontal(key) && !SpriteLibrary.FacesRight(key))),
                            Tint = SpriteLibrary.TintFor(h)
                        });
                    }
                }
            }

            // I personaggi stanno sempre davanti agli alberi, così si vedono bene.
            _items.Sort((a, b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer) : a.Y.CompareTo(b.Y));
            foreach (var it in _items) MeshDraw.Quad(mgc, it.Rect, it.Tint, it.Texture, it.Uv);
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
            if (_stage != null) _centerStart = _stage.Center;
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (!_dragging) return;
            var delta = (Vector2)e.position - _dragStart;
            if (delta.magnitude > 4) _dragMoved = true;
            if (!_dragMoved) return;
            _userMoved = true;
            if (_stage != null)
            {
                DragStage(delta);
                return;
            }
            _offset = _offsetStart + delta;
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
            if (_stage != null)
            {
                ZoomStage(local, e.delta.y < 0);
                e.StopPropagation();
                return;
            }
            // Da vicino si arriva a 48 pixel di schermo per cella (il terreno HD è a 8): tutto si ingrandisce insieme.
            var maxZoom = HasArt ? 48f / _game.S.Map.PixelScale : 2.5f;
            var newZoom = Mathf.Clamp(_zoom * (e.delta.y < 0 ? 1.12f : 0.89f), _minZoom, Mathf.Max(_minZoom, maxZoom));
            _offset = local - (local - _offset) * (newZoom / _zoom);
            _zoom = newZoom;
            _userMoved = true;
            Refresh();
            e.StopPropagation();
        }
    }
}
