using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// La mappa in 3D (<see cref="IMapStage"/>): qui sopra ci stanno solo nomi e aree da toccare, messi a ogni frame dove dice la telecamera.
    /// Se la grafica 3D non c'è resta la mappa disegnata.
    /// </summary>
    public sealed partial class MapView
    {
        /// <summary>Più vicino di così non si va; "da vicino" si guarda da qui.</summary>
        private const float Closest = 25, CloseUp = 30, Along = 58;
        /// <summary>Oltre queste distanze spariscono i nomi dei posti piccoli, poi dei paesi, poi delle città.</summary>
        private const float StopsTo = 170, VillagesTo = 1300, CitiesTo = 3000;
        /// <summary>Quanto ci si avvicina a ogni scatto della rotella.</summary>
        private const float Notch = 0.8f;

        private IMapStage _stage;
        private VisualElement _picture;
        private RenderTexture _pictured;
        private bool _wasReady;
        private string _follow;
        private MapLand.Point _centerStart;
        private readonly List<string> _knownPlaces = new List<string>(), _ownedPlaces = new List<string>();
        private readonly Dictionary<string, MapUnit> _units = new Dictionary<string, MapUnit>();
        private readonly List<MapUnit> _onStage = new List<MapUnit>();
        private readonly HashSet<string> _named = new HashSet<string>();
        private readonly List<Rect> _busy = new List<Rect>();
        private List<Region> _ranked;

        /// <summary>La mappa in 3D da mostrare; null = quella disegnata.</summary>
        public IMapStage Stage
        {
            get => _stage;
            set
            {
                _stage = value;
                _wasReady = false;
                _follow = null;
                foreach (var e in new[] { _canvas, _scene }) Ui.SetVisible(e, value == null);
                Ui.SetVisible(_picture, value != null);
                Root.EnableInClassList("map--stage", value != null);
                Picture(null);
            }
        }

        public bool In3D => _stage != null;
        /// <summary>Con le luci e le sfocature migliori.</summary>
        public bool HighQuality { get; set; } = true;

        private void BuildPicture()
        {
            _picture = Ui.El("map-picture");
            Root.Insert(0, _picture);
            _picture.pickingMode = PickingMode.Ignore;
            Ui.SetVisible(_picture, false);
        }

        private void Picture(RenderTexture image)
        {
            if (_pictured == image) return;
            _pictured = image;
            _picture.style.backgroundImage = image != null ? new StyleBackground(Background.FromRenderTexture(image)) : new StyleBackground(StyleKeyword.None);
        }

        // ---------------------------------------------------------------- inquadratura

        private MapLand.Point Inside(float x, float d) => new MapLand.Point(Mathf.Clamp(x, 0, _stage.Land.Width), Mathf.Clamp(d, 0, _stage.Land.Depth));

        /// <summary>Punta la telecamera sull'area da mostrare.</summary>
        private void FrameStage()
        {
            if (!_stage.Ready || _userMoved) return;
            var map = _game.S.Map;
            var area = _frame ?? new Rect(0, 0, map.Width, map.Height);
            var c = _stage.Land.At(area.center.x, area.center.y);
            _stage.Center = Inside(c.X, c.D);
            var size = Root.contentRect.size;
            // La terra è inclinata: in profondità ce ne sta di più che in altezza.
            float wide = area.width * _stage.Land.Scale / (0.62f * size.x / size.y), deep = area.height * _stage.Land.Scale * 0.8f / 0.55f;
            _stage.Distance = Mathf.Clamp(Mathf.Max(wide, deep) * _stage.Distance / Mathf.Max(0.01f, _stage.ViewHeightAt(_stage.Distance)), CloseUp, _stage.Farthest);
        }

        /// <summary>
        /// Va a guardare una compagnia, e la segue finché il giocatore non sposta la vista: da vicino, oppure con un po' di terra attorno
        /// (<paramref name="around"/>).
        /// </summary>
        public void Close(string party, float x, float y, bool around = false)
        {
            Frame(new Rect(x - 30, y - 30, 60, 60));
            if (_stage == null) return;
            _follow = party;
            _stage.Distance = around ? Along : CloseUp;
        }

        private void DragStage(Vector2 delta)
        {
            _follow = null;
            var k = _stage.ViewHeight / Mathf.Max(1, Root.contentRect.height);
            _stage.Center = Inside(_centerStart.X - delta.x * k, _centerStart.D - delta.y * k * 1.3f);
        }

        private void ZoomStage(Vector2 local, bool nearer)
        {
            if (!_stage.Ready) return;
            var size = Root.contentRect.size;
            var under = _stage.Ground(new Vector2(local.x / size.x, local.y / size.y)) ?? _stage.Center;
            var to = Mathf.Clamp(_stage.Distance * (nearer ? Notch : 1 / Notch), Closest, _stage.Farthest);
            var k = to / _stage.Distance;
            _stage.Distance = to;
            // Si va verso il punto sotto il mouse; se si sta seguendo qualcuno resta lui al centro.
            if (_follow == null) _stage.Center = Inside(under.X + (_stage.Center.X - under.X) * k, under.D + (_stage.Center.D - under.D) * k);
            _userMoved = true;
        }

        // ---------------------------------------------------------------- un frame

        private void AnimateStage()
        {
            var size = Root.contentRect.size;
            var root = Root.panel?.visualTree.layout.width ?? 0f;
            if (_game == null || float.IsNaN(size.x) || size.x < 16 || size.y < 16 || !(root > 0)) return;
            if (_stage.Failed)
            {
                Stage = null;
                _userMoved = false;
                Fit();
                return;
            }
            Muster();
            if (_follow != null && _stage.WhereIs(_follow) is { } leader) _stage.Center = Inside(leader.x, leader.z);
            var pixels = Screen.width / root;
            _stage.Tick(Mathf.RoundToInt(size.x * pixels), Mathf.RoundToInt(size.y * pixels), HighQuality, _knownPlaces, _ownedPlaces, _onStage);
            Ui.SetVisible(_layer, _stage.Ready);
            if (!_stage.Ready) return;
            if (!_wasReady)
            {
                // La terra è appena arrivata: la prima inquadratura è già quella giusta, senza volarci.
                _wasReady = true;
                FrameStage();
                _stage.Cut();
                return;
            }
            Picture(_stage.Output);
            Pin(size);
        }

        /// <summary>Quello che la mappa deve sapere di luoghi e compagnie.</summary>
        private void Muster()
        {
            var s = _game.S;
            _onStage.Clear();
            foreach (var party in s.Parties)
            {
                if (!PartyVisible(party) || party.Path.Count == 0) continue;
                if (!_units.TryGetValue(party.Id, out var u)) _units[party.Id] = u = new MapUnit { Id = party.Id };
                u.Path = party.Path;
                u.Segment = Mathf.Clamp(party.Segment, 0, party.Path.Count - 1);
                u.Part = 0;
                if (u.Segment < party.Path.Count - 1)
                {
                    Region a = s.Map.Get(party.Path[u.Segment]), b = s.Map.Get(party.Path[u.Segment + 1]);
                    var all = new Vector2(b.X - a.X, b.Y - a.Y);
                    u.Part = Mathf.Clamp01(Vector2.Dot(new Vector2(party.X - a.X, party.Y - a.Y), all) / Mathf.Max(1e-4f, all.sqrMagnitude));
                }
                u.Walking = party.State == PartyState.Viaggio && party.RestTicks <= 0;
                u.Halt = u.Walking || u.Segment >= party.Path.Count - 1 ? null : s.Map.Halts(party.Path[u.Segment], party.Path[u.Segment + 1]).FirstOrDefault(h => Mathf.Abs(h.At - u.Part) < 0.01f)?.Id;
                u.Thread = _game.ThreadOf(party.Id);
                u.Figures.Clear();
                foreach (var h in s.Members(party)) u.Figures.Add((SpriteLibrary.KeyFor(h), SpriteLibrary.TintFor(h)));
                _onStage.Add(u);
            }
        }

        /// <summary>I luoghi che si vedono e quelli conquistati: cambiano di rado, si rileggono con <see cref="Refresh"/>.</summary>
        private void ReadPlaces()
        {
            _knownPlaces.Clear();
            _knownPlaces.AddRange(_game.S.Map.Regions.Where(r => !(Fog && ProvinceOverlay.Hidden(_game.S, r.Id))).Select(r => r.Id));
            _ownedPlaces.Clear();
            _ownedPlaces.AddRange(_game.Owned);
        }

        /// <summary>Chi scrive il suo nome per primo: i luoghi tuoi, le città, i paesi, il resto.</summary>
        private static int Rank(Region r, bool mine) => mine ? 0 : r.IsCapital ? 1 : City(r) ? 2 : r.IsRestStop ? 5 : r.Inhabited ? 3 : 4;
        private static bool City(Region r) => r.SiteType == "citta" || r.SiteType == "porto";

        private void Pin(Vector2 size)
        {
            Vector2 At(float x, float y, float d, out bool seen)
            {
                var p = _stage.Project(x, y, d);
                seen = p.z > 0 && p.x > -0.05f && p.x < 1.05f && p.y > -0.05f && p.y < 1.1f;
                return new Vector2(p.x * size.x, p.y * size.y);
            }
            // Quanti pixel fa un'unità del plastico, al centro.
            var unit = size.y / Mathf.Max(0.01f, _stage.ViewHeight);
            var grow = _stage.TownGrow;
            _busy.Clear();

            // Prima le compagnie: sono loro che si cercano.
            foreach (var pair in _markers)
            {
                var marker = pair.Value;
                var where = _stage.WhereIs(pair.Key);
                var seen = false;
                var feet = where is { } w ? At(w.x, w.y, w.z, out seen) : default;
                Ui.SetVisible(marker, seen);
                if (!seen) continue;
                var tall = Mathf.Clamp(unit * 2f, 26, 150);
                (marker.style.left, marker.style.top) = (feet.x, feet.y - Mathf.Min(tall, unit * 2f) / 2);
                marker.style.width = marker.style.height = tall;
                var label = marker.Q<Label>();
                // Il nome sta sopra la testa; se due stanno nello stesso posto, uno sopra l'altro.
                var up = 2f;
                var mine = Around(label, new Vector2(feet.x, feet.y - Mathf.Min(tall, unit * 2f) / 2 - tall / 2 - up), 12);
                for (var i = 0; i < 6 && _busy.Any(b => b.Overlaps(mine)); i++)
                {
                    up += mine.height + 2;
                    mine.y -= mine.height + 2;
                }
                _busy.Add(mine);
                label.style.bottom = tall + up;
            }

            _ranked ??= _game.S.Map.Regions.ToList();
            var owned = _ownedPlaces;
            _ranked.Sort((a, b) =>
            {
                var c = (a.Id == _hoverRegion ? -1 : Rank(a, owned.Contains(a.Id))).CompareTo(b.Id == _hoverRegion ? -1 : Rank(b, owned.Contains(b.Id)));
                return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
            });
            foreach (var r in _ranked)
            {
                var dot = _regions[r.Id];
                var parts = (Label[])dot.userData;
                var site = _stage.Land.Find(r.Id);
                var seen = false;
                var at = site != null && _knownPlaces.Contains(r.Id) ? At(site.X, site.Y + 0.4f, site.D, out seen) : default;
                Ui.SetVisible(dot, seen);
                Ui.SetVisible(parts[2], false);
                if (!seen)
                {
                    Ui.SetVisible(parts[0], false);
                    Ui.SetVisible(parts[1], false);
                    _named.Remove(r.Id);
                    continue;
                }
                var hover = _hoverRegion == r.Id;
                var wide = Mathf.Clamp(unit * site.R * grow * 1.7f, 24, 260);
                dot.style.width = wide;
                dot.style.height = wide * 0.8f;
                dot.style.translate = new Translate(-wide / 2, -wide * 0.45f);
                (dot.style.left, dot.style.top) = (at.x, at.y);

                // Il nome sta davanti al luogo, dove non copre le case.
                var front = At(site.X, site.Y, site.D + (site.R + 0.4f) * grow, out _);
                var spot = new Vector2(front.x, Mathf.Min(Mathf.Max(front.y, at.y + 9), Mathf.Max(at.y + 9, size.y - 90)));
                var text = Around(parts[0], spot, 0);
                var had = _named.Contains(r.Id);
                // Chi c'era già ha un po' di margine: così i nomi non lampeggiano.
                var tight = had ? new Rect(text.x + 4, text.y + 3, text.width - 8, text.height - 6) : new Rect(text.x - 2, text.y - 1, text.width + 4, text.height + 2);
                // I tuoi luoghi e le città contano più delle compagnie: se il posto è preso, il nome scende un po' invece di sparire.
                var big = owned.Contains(r.Id) || r.IsCapital || City(r);
                for (var i = 0; i < 4 && big && _busy.Any(b => b.Overlaps(tight)); i++)
                {
                    spot.y += text.height + 2;
                    text.y += text.height + 2;
                    tight.y += text.height + 2;
                }
                var shown = hover || (owned.Contains(r.Id) || r.IsCapital || _stage.Now < (r.IsRestStop ? StopsTo : City(r) ? CitiesTo : VillagesTo)) && !_busy.Any(b => b.Overlaps(tight));
                Ui.SetVisible(parts[0], shown);
                if (shown)
                {
                    _named.Add(r.Id);
                    _busy.Add(text);
                    (parts[0].style.left, parts[0].style.top) = (spot.x, spot.y);
                }
                else _named.Remove(r.Id);
                Ui.SetVisible(parts[1], hover);
                if (hover) (parts[1].style.left, parts[1].style.top) = (spot.x, spot.y + text.height + 2);
            }
        }

        /// <summary>Lo spazio di una scritta centrata su un punto: <paramref name="above"/> più di zero = sta sopra. Finché non è stata misurata si va a occhio.</summary>
        private static Rect Around(Label label, Vector2 at, float above)
        {
            float w = label.layout.width, h = label.layout.height;
            if (float.IsNaN(w) || w < 4) (w, h) = (label.text.Length * 8 + 14, 18);
            return new Rect(at.x - w / 2, above > 0 ? at.y - h : at.y, w, h);
        }
    }
}
