#if FWP_URP
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Chi cammina sulla mappa, i fili che si lascia dietro, la rete e gli aloni.</summary>
    public sealed partial class MapRig
    {
        /// <summary>Quanto stanno distanti in fila.</summary>
        private const float FileGap = 1.05f, FileMost = 2.4f;
        /// <summary>I disegni sono a 32 pixel per unità; qui un pixel è come quello del terreno, appena più piccolo.</summary>
        private const float FigureSize = 1.07f;

        private sealed class Actor
        {
            public StandingSprite Sprite;
            public GameObject Boat;
            public Vector3 At;
            public bool Placed, Left;
            public float Phase;
        }

        private sealed class Troop
        {
            public readonly List<Actor> Actors = new List<Actor>();
            public readonly MapTrail Trail = new MapTrail();
            public readonly MapWeb.Walker Walker = new MapWeb.Walker();
            public Color? Thread;
            public Vector3 At;
            public bool Here;

            public void Drop()
            {
                foreach (var a in Actors) Drop(a);
            }

            public static void Drop(Actor a)
            {
                a.Sprite.Drop();
                if (a.Boat != null) Destroy(a.Boat);
            }
        }

        private MapWeb _web;
        private readonly Dictionary<string, Troop> _units = new Dictionary<string, Troop>();
        private readonly MapStrands _silk = new MapStrands(), _trails = new MapStrands();
        private StrandMesh _silkMesh, _trailMesh;
        private Mesh _boat;

        // ---------------------------------------------------------------- chi cammina

        private void MoveUnits(float dt, IReadOnlyList<MapUnit> units)
        {
            foreach (var u in _units.Values) u.Here = false;
            var taken = new Dictionary<string, int>();
            foreach (var u in units)
            {
                if (u.Path == null || u.Path.Count == 0 || u.Path.Any(id => Land.Find(id) == null)) continue;
                if (!_units.TryGetValue(u.Id, out var troop)) troop = _units[u.Id] = new Troop();
                (troop.Here, troop.Thread) = (true, u.Thread);
                while (troop.Actors.Count > u.Figures.Count)
                {
                    Troop.Drop(troop.Actors[troop.Actors.Count - 1]);
                    troop.Actors.RemoveAt(troop.Actors.Count - 1);
                }
                while (troop.Actors.Count < u.Figures.Count)
                    troop.Actors.Add(new Actor { Sprite = NewFigure(), Phase = troop.Actors.Count * 3 + u.Id.Length });

                var ways = new List<MapLand.Way>();
                for (var k = 1; k <= Mathf.Min(u.Segment + 1, u.Path.Count - 1); k++) ways.Add(Land.Walk(u.Path[k - 1], u.Path[k]));
                float before = ways.Take(ways.Count - 1).Sum(w => w.Length), run = u.Path.Count < 2 || u.Segment >= u.Path.Count - 1 ? ways.Sum(w => w.Length) : before + ways[ways.Count - 1].RunAt(u.Part);
                // Fermi in un luogo ognuno ha il suo posto; fermi per strada restano in fila.
                string stop = null;
                if (!u.Walking)
                {
                    if (u.Path.Count == 1 || u.Segment >= u.Path.Count - 1) stop = u.Path[Mathf.Min(u.Segment, u.Path.Count - 1)];
                    else if (u.Part < 0.02f) stop = u.Path[u.Segment];
                    else if (u.Part > 0.98f) stop = u.Path[u.Segment + 1];
                    else stop = u.Halt;
                }
                var last = run;
                var ahead = Vector3.zero;
                for (var i = 0; i < troop.Actors.Count; i++)
                {
                    var place = stop;
                    var mine = last;
                    // Chi cammina verso chi guarda (o gli dà le spalle) sta più indietro, o sarebbe nascosto da chi ha davanti.
                    if (i > 0)
                        for (mine = last - FileGap; mine > last - FileMost && mine > 0; mine -= 0.15f)
                        {
                            var p = Along(ways, mine);
                            if (!MapLand.Crowded(new MapLand.Point(ahead.x, -ahead.z), new MapLand.Point(p.x, -p.z))) break;
                        }
                    last = mine;
                    // Chi è in coda aspetta al suo posto finché quelli davanti non sono partiti.
                    if (place == null && mine < 0) place = u.Path[0];
                    Vector3 to;
                    var side = 0f;
                    var sea = false;
                    if (place != null)
                    {
                        var site = Land.Find(place);
                        var spots = Land.Spots(site);
                        taken.TryGetValue(place, out var n);
                        if (stop != null) taken[place] = n + 1;
                        else n += i;
                        var p = spots[n % spots.Count];
                        to = new Vector3(p.X, Land.Height(p.X, p.D), -p.D);
                    }
                    else
                    {
                        var w = 0;
                        while (w < ways.Count - 1 && mine > ways[w].Length) mine -= ways[w++].Length;
                        var (x, y, d, s) = ways[w].At(mine);
                        to = new Vector3(x, y, -d);
                        (side, sea) = (s, ways[w].Sea);
                    }
                    ahead = to;
                    Step(troop.Actors[i], u.Figures[i], to, side, sea && place == null, u.Walking && place == null, dt);
                }
                if (troop.Actors.Count == 0) continue;
                troop.At = troop.Actors[0].At;
                Follow(troop, ways, run, stop == null);
            }
            foreach (var id in _units.Where(u => !u.Value.Here).Select(u => u.Key).ToList())
            {
                _units[id].Drop();
                _units.Remove(id);
            }
        }

        private static Vector3 Along(IReadOnlyList<MapLand.Way> ways, float run)
        {
            var w = 0;
            while (w < ways.Count - 1 && run > ways[w].Length) run -= ways[w++].Length;
            var (x, y, d, _) = ways[w].At(run);
            return new Vector3(x, y, -d);
        }

        private StandingSprite NewFigure()
        {
            var s = new StandingSprite(Child("personaggio"), _standing);
            // I fili non gli passano mai davanti (vedi FwpFilo).
            s.Mat.SetFloat("_Figure", 1);
            s.Mat.SetFloat("_Glow", 0.1f);
            return s;
        }

        private void Step(Actor a, (string key, Color tint) look, Vector3 to, float side, bool sea, bool walking, float dt)
        {
            var gap = to - a.At;
            var far = MapLand.Dist(gap.x, gap.z);
            if (!a.Placed || far > 5 || far > 0.5f && !Clear(a.At, to)) a.At = to;
            else a.At = Vector3.Lerp(a.At, to, 1 - Mathf.Exp(-dt * (walking ? 14 : 4)));
            // Scivolando si può tagliare un angolo: meglio un passo più lungo che un piede nel muro.
            if (!sea && Land.Cost(a.At.x, -a.At.z) >= MapLand.Blocked) a.At = to;
            var moving = walking || a.Placed && far > 0.12f;
            a.Placed = true;
            var way = walking ? side : gap.x;
            if (moving && Mathf.Abs(way) > 0.02f) a.Left = way < 0;
            var anim = moving && !sea && SpriteLibrary.Has(look.key, "walk") ? "walk" : "idle";
            var strip = SpriteLibrary.Get(look.key, anim) ?? SpriteLibrary.Get(look.key, "walk");
            a.Sprite.Go.SetActive(strip != null);
            if (strip == null) return;
            var frame = strip.Loop ? (int)(Time.time * strip.Fps + a.Phase) % strip.Frames : 0;
            var flip = SpriteLibrary.FlipFor(look.key, anim, a.Left, !SpriteLibrary.IsFrontal(look.key) && !SpriteLibrary.FacesRight(look.key));
            // Nella Tela resta appena la sagoma: a dire chi è ci pensa il suo filo.
            a.Sprite.Set(strip, frame, flip, Color.Lerp(look.tint, new Color(0.10f, 0.08f, 0.16f), Web), FigureSize);
            a.Sprite.Go.transform.localPosition = a.At + Vector3.up * (sea ? 0.28f : 0);
            a.Sprite.Go.transform.localRotation = Quaternion.Euler(_pitch * 0.42f * Mathf.Rad2Deg, 0, 0);
            if (sea && a.Boat == null)
            {
                _boat ??= BuildBoat();
                a.Boat = Child("barca");
                DioramaRig.Show(a.Boat, _boat, _materials[MapSkin.Legno], true, true);
            }
            if (a.Boat == null) return;
            a.Boat.SetActive(sea);
            a.Boat.transform.localPosition = a.At + Vector3.up * (Mathf.Sin(Time.time * 1.6f + a.Phase) * 0.03f);
        }

        /// <summary>Ci si può andare dritti senza attraversare niente?</summary>
        private bool Clear(Vector3 a, Vector3 b)
        {
            for (var k = 1; k < 8; k++)
            {
                var p = Vector3.Lerp(a, b, k / 8f);
                if (Land.Cost(p.x, -p.z) >= MapLand.Blocked) return false;
            }
            return true;
        }

        private Mesh BuildBoat()
        {
            var m = new MapMesh();
            void Board(float w, float h, float d, float x, float y, float z)
            {
                foreach (var c in MapMesh.Slab(w, h, d)) m.Add(c.x + x, c.y + y, c.d + z, c.nx, c.ny, c.nd, (c.x + x) / MapMesh.SkinSize, (c.y + c.d) / MapMesh.SkinSize);
            }
            Board(1.1f, 0.12f, 0.5f, 0, 0.16f, 0);
            Board(1.3f, 0.3f, 0.08f, 0, 0.24f, 0.27f);
            Board(1.3f, 0.3f, 0.08f, 0, 0.24f, -0.27f);
            Board(0.1f, 0.34f, 0.5f, 0.62f, 0.26f, 0);
            Board(0.1f, 0.34f, 0.5f, -0.62f, 0.26f, 0);
            return Loose(m);
        }

        public Vector3? WhereIs(string unit) => _units.TryGetValue(unit, out var u) && u.Here ? new Vector3(u.At.x, u.At.y, -u.At.z) : (Vector3?)null;

        // ---------------------------------------------------------------- fili e rete

        /// <summary>Il filo si allunga dietro a chi cammina; se arriva da un viaggio già cominciato si ridisegna la strada fatta.</summary>
        private static void Follow(Troop u, IReadOnlyList<MapLand.Way> ways, float run, bool onTheWay)
        {
            if (!u.Thread.HasValue)
            {
                u.Trail.Clear();
                return;
            }
            var t = u.Trail;
            var jump = t.Count == 0 || MapLand.Dist(t[t.Count - 1].x - u.At.x, t[t.Count - 1].d + u.At.z) > 6;
            if (jump) t.Follow(ways, run);
            if (onTheWay || t.Count == 0) t.Reach(u.At.x, u.At.y, -u.At.z);
        }

        private void BuildStrands()
        {
            _silkMesh = new StrandMesh(Child("rete"), Mat(_strand));
            _trailMesh = new StrandMesh(Child("fili"), Mat(_strand));
            _trailMesh.Mat.renderQueue = 3010;
        }

        private void Weave(IReadOnlyCollection<string> owned)
        {
            var t = Time.time;
            _web.Update(t, owned);
            if (_web.ZoneDirty)
            {
                _web.ZoneDirty = false;
                if (_zone.width != _web.ZoneW || _zone.height != _web.ZoneH)
                {
                    _owned.Remove(_zone);
                    Destroy(_zone);
                    _zone = Own(Data(_web.ZoneW, _web.ZoneH, FilterMode.Bilinear));
                    Shader.SetGlobalTexture("_FwpZone", _zone);
                }
                Shader.SetGlobalVector("_FwpZoneRect", new Vector4(_web.ZoneX, _web.ZoneD, _web.ZoneWidth, _web.ZoneDepth));
                _zone.SetPixels32(_web.Zone.Select(z => new Color32(z, z, z, 255)).ToArray());
                _zone.Apply(false);
            }
            var walkers = new List<MapWeb.Walker>();
            _trails.Clear();
            foreach (var u in _units.Values.Where(u => u.Thread.HasValue && u.Actors.Count > 0))
            {
                var c = u.Thread.Value;
                (u.Walker.X, u.Walker.Y, u.Walker.D, u.Walker.R, u.Walker.G, u.Walker.B) = (u.At.x, u.At.y, -u.At.z, c.r, c.g, c.b);
                walkers.Add(u.Walker);
                u.Trail.Draw(_trails, u.At.x, u.At.y, -u.At.z, t, Mathf.Max(Web, _far * 0.6f), c.r, c.g, c.b);
            }
            _trailMesh.Draw(_trails, 0.55f + 0.45f * Mathf.Max(Web, _far), _far < 0.5f);
            // Di giorno una luce sola sommata all'erba chiara sarebbe bianca: il filo copre un po' quello che ha dietro e tiene il suo colore.
            _trailMesh.Mat.SetFloat("_Cover", 0.8f * (1 - Web));
            _trailMesh.Mat.SetFloat("_Least", Mathf.Lerp(0.62f, 1.3f, _far));
            _silk.Clear();
            if (Web > 0.01f) _web.Draw(t, walkers, _silk);
            _silkMesh.Draw(_silk, Web, false);
        }

        /// <summary>Una mesh che si riscrive a ogni frame con i fili da mostrare.</summary>
        private sealed class StrandMesh
        {
            public readonly Material Mat;
            private readonly GameObject _go;
            private readonly Mesh _mesh = new Mesh { name = "fili", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            private Vector3[] _pos = new Vector3[0];
            private Vector2[] _size;
            private Vector4[] _other;
            private Color[] _color;
            private int[] _ix;

            public StrandMesh(GameObject go, Material mat)
            {
                (_go, Mat) = (go, mat);
                _mesh.MarkDynamic();
                DioramaRig.Show(go, _mesh, mat, false, false);
            }

            public void Draw(MapStrands s, float strength, bool behindThings)
            {
                _go.SetActive(s.Count > 0);
                if (s.Count == 0) return;
                var n = s.Count * 4;
                if (n > _pos.Length)
                {
                    var room = n * 3 / 2 / 4 * 4;
                    (_pos, _size, _other, _color, _ix) = (new Vector3[room], new Vector2[room], new Vector4[room], new Color[room], new int[room / 4 * 6]);
                    for (int v = 0, i = 0; v < room; v += 4, i += 6) (_ix[i], _ix[i + 1], _ix[i + 2], _ix[i + 3], _ix[i + 4], _ix[i + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
                }
                var d = s.Data;
                Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
                for (var k = 0; k < s.Count; k++)
                {
                    int o = k * MapStrands.Stride, v = k * 4;
                    Vector3 a = new Vector3(d[o], d[o + 1], -d[o + 2]), b = new Vector3(d[o + 3], d[o + 4], -d[o + 5]);
                    var size = new Vector2(d[o + 6], 0);
                    var color = new Color(d[o + 7], d[o + 8], d[o + 9]);
                    _pos[v] = _pos[v + 1] = a;
                    _pos[v + 2] = _pos[v + 3] = b;
                    // Dal capo opposto destra e sinistra sono scambiate.
                    _other[v] = new Vector4(b.x, b.y, b.z, 1);
                    _other[v + 1] = new Vector4(b.x, b.y, b.z, -1);
                    _other[v + 2] = new Vector4(a.x, a.y, a.z, 1);
                    _other[v + 3] = new Vector4(a.x, a.y, a.z, -1);
                    _size[v] = _size[v + 1] = _size[v + 2] = _size[v + 3] = size;
                    _color[v] = _color[v + 1] = _color[v + 2] = _color[v + 3] = color;
                    min = Vector3.Min(min, Vector3.Min(a, b));
                    max = Vector3.Max(max, Vector3.Max(a, b));
                }
                _mesh.Clear(true);
                _mesh.SetVertices(_pos, 0, n);
                _mesh.SetUVs(0, _size, 0, n);
                _mesh.SetUVs(1, _other, 0, n);
                _mesh.SetColors(_color, 0, n);
                _mesh.SetIndices(_ix, 0, s.Count * 6, MeshTopology.Triangles, 0, false);
                _mesh.bounds = new Bounds((min + max) / 2, max - min + Vector3.one * 4);
                Mat.SetFloat("_Strength", strength);
                Mat.SetFloat("_Test", (float)(behindThings ? CompareFunction.LessEqual : CompareFunction.Always));
            }

            public void Drop() => Destroy(_mesh);
        }

        // ---------------------------------------------------------------- aloni

        private readonly List<MeshRenderer> _cards = new List<MeshRenderer>();
        private int _cardsUsed;

        private void Glow(Vector3 at, float size, Vector4 color)
        {
            if (_cardsUsed == _cards.Count)
            {
                var go = Child("alone");
                DioramaRig.Show(go, _card, _glowMat, false, false);
                _cards.Add(go.GetComponent<MeshRenderer>());
            }
            var card = _cards[_cardsUsed++];
            card.enabled = true;
            card.transform.localPosition = at;
            card.transform.localScale = Vector3.one * size;
            card.transform.rotation = _cam.transform.rotation;
            _block.SetVector("_Color", color);
            card.SetPropertyBlock(_block);
        }

        private void Glows(IReadOnlyCollection<string> owned)
        {
            _cardsUsed = 0;
            float t = Time.time, night = _mood.Night;
            TurnMills();
            if (Now < TilesTo)
            {
                foreach (var f in _fires) Glow(f.at + Vector3.up * 0.1f, 2.6f * f.size, new Vector4(1, 0.35f, 0.08f, 0) * ((0.10f + 0.34f * night) * Flicker(f.phase) * (1 - Web)));
                foreach (var c in _chimneys)
                    for (var i = 0; i < 3; i++)
                    {
                        var k = (i / 3f + t * 0.08f + c.x) % 1;
                        Glow(c + new Vector3(k * k * 1.1f, k * 1.9f, 0), 0.35f + k, Vector4.one * (0.10f * Mathf.Sin(k * Mathf.PI) * (1 - night * 0.7f) * (1 - Web)));
                    }
            }
            // Da molto lontano gli aloni non rimpiccioliscono oltre: si deve vedere dove sono i nodi e chi si muove.
            var least = ViewHeight * 0.028f;
            if (Web > 0.01f)
                foreach (var id in owned)
                {
                    var s = Land.Find(id);
                    if (s != null) Glow(new Vector3(s.X, s.Top, -s.D), Mathf.Max(id == "gormash" ? 6 : 4.4f, least * 1.3f), new Vector4(0.48f, 0.26f, 1, 0) * (Web * _web.Grown(id) * (0.75f + Mathf.Sin(t * 1.6f + s.Index) * 0.2f)));
                }
            var spark = Mathf.Max(Web, 0.7f * MapLand.Ease(70, 150, Now));
            if (spark > 0.01f)
                foreach (var u in _units.Values)
                {
                    if (u.Actors.Count == 0) continue;
                    var c = u.Thread.HasValue ? (Vector4)u.Thread.Value * 0.5f : new Vector4(0.35f, 0.35f, 0.4f, 0);
                    Glow(u.At + Vector3.up * 0.7f, Mathf.Max(2, least), c * spark);
                }
            for (var i = _cardsUsed; i < _cards.Count; i++) _cards[i].enabled = false;
        }
    }
}
#endif
