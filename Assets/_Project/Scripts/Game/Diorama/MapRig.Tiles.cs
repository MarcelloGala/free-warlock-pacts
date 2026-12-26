#if FWP_URP
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>Il mondo da lontano, i riquadri del plastico attorno a chi guarda, l'acqua e le nuvole.</summary>
    public sealed partial class MapRig
    {
        private sealed class World
        {
            public MapLand Land;
            /// <summary>Un'altezza per cella, e la stessa cosa più fitta per la mesh.</summary>
            public float[] Heights, Relief;
            public uint[] Colors;
            /// <summary>Tutte le case; foot = dove sta il loro luogo, per ingrandirle da lontano.</summary>
            public readonly List<(MapSkin skin, Vector3[] pos, Vector3[] normal, Vector2[] uv, Vector3[] foot)> Towns = new List<(MapSkin, Vector3[], Vector3[], Vector2[], Vector3[])>();
            public Wood[] Woods;
        }

        /// <summary>
        /// Un tappeto di riquadri che si costruiscono man mano attorno a chi guarda: quelli del plastico, e sotto quelli della mezza distanza,
        /// che si vedono quando ci si allontana o finché gli altri non sono pronti.
        /// </summary>
        private sealed class Carpet
        {
            public float Size, From, To;
            public int NX, ND, Keep;
            public System.Func<int, int, Draft> Sketch;
            public Texture2D Mask;
            public Color32[] Shown;
            public readonly Dictionary<int, Tile> Built = new Dictionary<int, Tile>();
            public readonly Dictionary<int, Task<Draft>> Drafts = new Dictionary<int, Task<Draft>>();
        }

        /// <summary>Un riquadro calcolato su un altro thread: solo numeri, pronti per la scheda video.</summary>
        private sealed class Draft
        {
            public MapChunk Chunk;
            /// <summary>Per la mezza distanza: la terra e il suo bosco.</summary>
            public MapExpanse Expanse;
            public Wood Wood;
            public Vector3[] Pos, Normal, WaterPos;
            public Vector2[] Uv, WaterUv;
            public readonly List<(MapSkin skin, Vector3[] pos, Vector3[] normal, Vector2[] uv)> Towns = new List<(MapSkin, Vector3[], Vector3[], Vector2[])>();
            public readonly Dictionary<MapTreeKind, Matrix4x4[]> Trees = new Dictionary<MapTreeKind, Matrix4x4[]>();
        }

        private sealed class Tile
        {
            public int Key;
            public GameObject Root;
            public Bounds Bounds;
            public readonly List<Object> Owned = new List<Object>();
            public Dictionary<MapTreeKind, Matrix4x4[]> Trees;
            public List<MapTown> Towns;
            public int Seen;
            public bool Shown;
        }

        private struct Blaze
        {
            public Vector3 at;
            public float size, phase;
        }

        private Task<World> _making;
        private Carpet _near, _middle;
        private Texture2D _zone, _seen, _realmTex;
        private Material _worldMat, _waterMat, _farGlass, _middleWoodMat;
        private Texture2D _cliff;
        private readonly Dictionary<MapSkin, Material> _materials = new Dictionary<MapSkin, Material>();
        private readonly List<Material> _cloudMats = new List<Material>();
        private readonly List<GameObject> _cloudLayers = new List<GameObject>();
        private readonly Dictionary<MapTreeKind, (Mesh near, Mesh far)> _treeMeshes = new Dictionary<MapTreeKind, (Mesh, Mesh)>();
        private Material _treeMat;
        private int[] _groundIx, _expanseIx;
        private float[] _heights;
        private byte[] _seenNow;
        private string _knownSign;
        private Task<byte[]> _looking;
        private readonly List<Blaze> _fires = new List<Blaze>();
        private readonly List<Vector3> _chimneys = new List<Vector3>();
        private Mesh _sail, _arm;

        // ---------------------------------------------------------------- il mondo intero

        /// <summary>Appena la terra è pronta la porta sulla scheda video. Falso = non ancora.</summary>
        private bool Finish()
        {
            if (Ready) return true;
            if (_making == null || !_making.IsCompleted) return false;
            var made = _making;
            _making = null;
            if (made.IsFaulted)
            {
                Failed = true;
                Debug.LogError("[FWP] La mappa 3D non si è costruita: " + made.Exception?.GetBaseException());
                return false;
            }
            var w = made.Result;
            var land = Land = w.Land;
            _heights = w.Heights;
            _web = new MapWeb(Land);
            foreach (MapSkin skin in System.Enum.GetValues(typeof(MapSkin))) _materials[skin] = Skin(skin);
            _treeMat = _materials[MapSkin.Fronde];
            _treeMat.SetFloat("_Kind", 3);
            _treeMat.enableInstancing = true;
            foreach (MapTreeKind kind in System.Enum.GetValues(typeof(MapTreeKind))) _treeMeshes[kind] = (Loose(MapLand.TreeShape(kind, false)), Loose(MapLand.TreeShape(kind, true)));
            _cliff = Own(Drawn(MapSkins.Cliff()));
            _waterMat = Mat(_water);
            _groundIx = Grid(MapChunk.Side, MapChunk.Side);
            _expanseIx = Grid(MapExpanse.Side, MapExpanse.Side);
            _near = Lay(MapLand.Tile, TilesTo, KeepTiles, (i, j) => Sketch(land, i, j));
            _middle = Lay(MapExpanse.Size, MiddleTo, KeepExpanses, (i, j) => SketchExpanse(land, i, j));
            _middle.From = MiddleFrom;
            _zone = Own(Data(1, 1, FilterMode.Bilinear));
            _seen = Own(Data(Land.Grid.W, Land.Grid.H, FilterMode.Bilinear));
            _realmTex = Own(RealmColors());
            BuildWorld(w);
            BuildClouds();
            BuildMill();
            Ready = true;
            // Le strade servono appena qualcuno ci cammina: si preparano intanto.
            Task.Run(() =>
            {
                foreach (var r in land.Roads) land.Walk(r.A.Id, r.B.Id);
            });
            return true;
        }

        private Carpet Lay(float size, float to, int keep, System.Func<int, int, Draft> sketch)
        {
            var c = new Carpet { Size = size, To = to, Keep = keep, Sketch = sketch, NX = Mathf.CeilToInt(Land.Width / size), ND = Mathf.CeilToInt(Land.Depth / size) };
            c.Shown = new Color32[c.NX * c.ND];
            c.Mask = Own(Data(c.NX, c.ND, FilterMode.Point));
            c.Mask.SetPixels32(c.Shown);
            c.Mask.Apply(false);
            return c;
        }

        private static Texture2D Data(int w, int h, FilterMode filter) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false, true) { filterMode = filter, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };

        /// <summary>Una trama disegnata dal codice, con le copie ridotte per quando è lontana.</summary>
        private static Texture2D Drawn(PixelImage img)
        {
            var tex = new Texture2D(img.W, img.H, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(UI.WorldAssets.ToColors(img.W, img.H, img.Px));
            tex.Apply(true, true);
            return tex;
        }

        private Material Skin(MapSkin skin)
        {
            var m = Mat(_solid);
            var img = MapSkins.Of(skin);
            m.SetTexture("_BaseMap", img != null ? Own(Drawn(img)) : Texture2D.whiteTexture);
            if (skin == MapSkin.Buio) m.SetVector("_Tint", new Vector4(0.004f, 0.002f, 0.003f, 1));
            if (skin == MapSkin.Vetro) m.SetVector("_Tint", new Vector4(0.014f, 0.019f, 0.042f, 1));
            if (skin == MapSkin.Brace)
            {
                m.SetVector("_Tint", new Vector4(0.2f, 0.05f, 0.02f, 1));
                m.SetVector("_Emission", new Vector4(3.2f, 1.1f, 0.3f, 0));
            }
            return m;
        }

        private static int[] Grid(int w, int h)
        {
            var ix = new int[(w - 1) * (h - 1) * 6];
            var o = 0;
            for (var j = 0; j < h - 1; j++)
            for (var i = 0; i < w - 1; i++)
            {
                var a = j * w + i;
                (ix[o], ix[o + 1], ix[o + 2], ix[o + 3], ix[o + 4], ix[o + 5]) = (a, a + 1, a + w, a + 1, a + w + 1, a + w);
                o += 6;
            }
            return ix;
        }

        private static Mesh Upload(string label, Vector3[] pos, Vector3[] normal, Vector2[] uv, Color[] color, int[] ix, Vector3[] foot = null)
        {
            var mesh = new Mesh { name = label, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(pos);
            if (normal != null) mesh.SetNormals(normal);
            mesh.SetUVs(0, uv);
            if (foot != null) mesh.SetUVs(1, foot);
            if (color != null) mesh.SetColors(color);
            mesh.SetTriangles(ix, 0, true);
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static (Vector3[] pos, Vector3[] normal, Vector2[] uv) Turned(MapMesh m)
        {
            var (pos, normal, uv) = (new Vector3[m.Count], new Vector3[m.Count], new Vector2[m.Count]);
            for (var i = 0; i < m.Count; i++)
            {
                pos[i] = new Vector3(m.Pos[i * 3], m.Pos[i * 3 + 1], -m.Pos[i * 3 + 2]);
                normal[i] = new Vector3(m.Normal[i * 3], m.Normal[i * 3 + 1], -m.Normal[i * 3 + 2]);
                uv[i] = new Vector2(m.Uv[i * 2], m.Uv[i * 2 + 1]);
            }
            return (pos, normal, uv);
        }

        private static int[] InOrder(int n)
        {
            var ix = new int[n];
            for (var i = 0; i < n; i++) ix[i] = i;
            return ix;
        }

        private Mesh Loose(MapMesh m)
        {
            var (pos, normal, uv) = Turned(m);
            Color[] color = null;
            if (m.Color.Count > 0)
            {
                color = new Color[m.Count];
                for (var i = 0; i < color.Length; i++) color[i] = new Color(m.Color[i * 3], m.Color[i * 3 + 1], m.Color[i * 3 + 2]);
            }
            return Own(Upload("mappa", pos, normal, uv, color, InOrder(m.Count)));
        }

        private void BuildWorld(World w)
        {
            int nx = Land.Grid.W * Finer + 1, nd = Land.Grid.H * Finer + 1;
            const float step = MapLand.Cell / Finer;
            var pos = new Vector3[nx * nd];
            var normal = new Vector3[pos.Length];
            var uv = new Vector2[pos.Length];
            float At(int i, int j) => w.Relief[Mathf.Clamp(j, 0, nd - 1) * nx + Mathf.Clamp(i, 0, nx - 1)];
            for (var j = 0; j < nd; j++)
            for (var i = 0; i < nx; i++)
            {
                var n = j * nx + i;
                pos[n] = new Vector3(i * step, At(i, j), -j * step);
                normal[n] = new Vector3(At(i - 1, j) - At(i + 1, j), 2 * step, At(i, j + 1) - At(i, j - 1)).normalized;
                uv[n] = new Vector2(i / (float)(nx - 1), 1 - j / (float)(nd - 1));
            }
            var tex = Own(new Texture2D(Land.Grid.W * MapLand.OverviewPixels, Land.Grid.H * MapLand.OverviewPixels, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave });
            tex.SetPixelData(w.Colors, 0);
            tex.Apply(true, true);
            _worldMat = Mat(_solid);
            _worldMat.SetTexture("_BaseMap", tex);
            _worldMat.SetTexture("_CliffMap", _cliff);
            _worldMat.SetFloat("_Kind", 2);
            DioramaRig.Show(Child("mondo"), Own(Upload("mondo", pos, normal, uv, null, Grid(nx, nd))), _worldMat, false, true);
            ShowWoods(w.Woods);
            // I luoghi visti da lontano: tutti insieme, una mesh per materiale. Dove c'è il riquadro ci pensa lui.
            foreach (var (skin, p, n, u, foot) in w.Towns)
            {
                var m = Own(new Material(_materials[skin]) { hideFlags = HideFlags.DontSave });
                m.SetFloat("_Kind", 4);
                if (skin == MapSkin.Vetro) _farGlass = m;
                var mesh = Own(Upload("luoghi", p, n, u, null, InOrder(p.Length), foot));
                mesh.bounds = new Bounds(new Vector3(Land.Width / 2, 10, -Land.Depth / 2), new Vector3(Land.Width + 200, 60, Land.Depth + 200));
                DioramaRig.Show(Child("luoghi lontani"), mesh, m, false, true);
            }
        }

        /// <summary>
        /// Il colore del regno di ogni cella, con i confini segnati (alfa 255 invece di 128). Nell'acqua continua quello della riva accanto, o lungo le coste si vedrebbero i quadretti;
        /// dove non c'è nessun regno è trasparente.
        /// </summary>
        private Texture2D RealmColors()
        {
            var g = Land.Grid;
            var colors = Land.Map.Kingdoms.Select(k => WorldGrid.ParseColor(k.ColorHex)).ToList();
            int Realm(int x, int y) => g.In(x, y) && g.IsLand(x, y) ? g.Kingdom[y * g.W + x] : 0;
            var px = new Color32[g.W * g.H];
            for (var y = 0; y < g.H; y++)
            for (var x = 0; x < g.W; x++)
            {
                var k = Realm(x, y);
                for (var r = 1; r <= 2 && k == 0; r++)
                for (var j = -r; j <= r && k == 0; j++)
                for (var i = -r; i <= r && k == 0; i++) k = Realm(x + i, y + j);
                if (k == 0 || k > colors.Count) continue;
                int east = Realm(x + 1, y), south = Realm(x, y + 1);
                var border = Realm(x, y) != 0 && (east != 0 && east != k || south != 0 && south != k);
                var c = colors[k - 1];
                px[(g.H - 1 - y) * g.W + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(border ? 255 : 128));
            }
            var tex = new Texture2D(g.W, g.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private void BuildClouds()
        {
            // Molto più larghe del mondo: oltre il bordo c'è solo l'ignoto.
            const float side = 2600 * MapLand.Grow;
            var pos = new[] { new Vector3(-side, 0, -side), new Vector3(-side, 0, side), new Vector3(side, 0, side), new Vector3(side, 0, -side) };
            var mesh = Own(Upload("nuvole", pos, null, new Vector2[4], null, new[] { 0, 1, 2, 0, 2, 3 }));
            for (var i = 0; i < 5; i++)
            {
                var m = Mat(_clouds);
                m.SetTexture("_Seen", _seen);
                m.SetFloat("_Layer", i);
                m.renderQueue = 2980 + i;
                var go = Child("nuvole");
                go.transform.localPosition = new Vector3(Land.Width / 2, 1.7f + i * 0.62f, -Land.Depth / 2);
                DioramaRig.Show(go, mesh, m, false, false);
                _cloudMats.Add(m);
                _cloudLayers.Add(go);
            }
        }

        /// <summary>Quando i warlock scoprono un luogo le nuvole si ritirano. Il conto si fa su un altro thread.</summary>
        private void LookFor(IReadOnlyCollection<string> known)
        {
            // Da lontanissimo ne bastano tre: gli altri non si distinguono.
            for (var i = 0; i < _cloudLayers.Count; i++) _cloudLayers[i].SetActive(i % 2 == 0 || Now < 260 * MapLand.Grow);
            if (_looking != null)
            {
                if (!_looking.IsCompleted) return;
                if (!_looking.IsFaulted) _seen.SetPixels32(Seen(_seenNow = _looking.Result));
                _seen.Apply(false);
                _looking = null;
                GatherFires();
            }
            var sign = known.Count + ":" + string.Join(",", known.OrderBy(k => k, System.StringComparer.Ordinal));
            if (sign == _knownSign) return;
            var first = _knownSign == null;
            _knownSign = sign;
            var (land, now) = (Land, new HashSet<string>(known));
            _looking = Task.Run(() => land.Seen(now));
            // La prima volta si aspetta, o per un attimo si vedrebbe tutto coperto.
            if (first) _looking.Wait();
        }

        private Color32[] Seen(byte[] seen)
        {
            int w = Land.Grid.W, h = Land.Grid.H;
            var px = new Color32[w * h];
            for (var j = 0; j < h; j++)
            for (var i = 0; i < w; i++)
            {
                // Le cime alte bucano le nuvole; al bordo del mondo le nuvole ci sono sempre.
                var south = h - 1 - j;
                var top = MapLand.Ease(2.6f, 4.6f, _heights[south * (w + 1) + i]) * 255;
                var rim = MapLand.Ease(0.5f, 4, Mathf.Min(Mathf.Min(i, w - 1 - i), Mathf.Min(j, h - 1 - j)));
                var v = (byte)(Mathf.Max(seen[j * w + i], top) * rim);
                // Nel verde quello che si è visto davvero, senza le cime: alberi e case spuntano solo lì.
                px[j * w + i] = new Color32(v, (byte)(seen[j * w + i] * rim), v, 255);
            }
            return px;
        }

        // ---------------------------------------------------------------- riquadri

        /// <summary>Costruisce i riquadri che si vedono, dal centro in fuori, e dimentica i più lontani.</summary>
        private void Stream()
        {
            Stream(_middle);
            if (Stream(_near)) GatherFires();
            foreach (var t in _near.Built.Values)
                if (t.Shown) DrawTrees(t);
        }

        /// <returns>Vero se è cambiato quali riquadri si vedono.</returns>
        private bool Stream(Carpet c)
        {
            var wanted = new List<(float far, int i, int j)>();
            if (Now < c.To)
            {
                float x0 = float.MaxValue, x1 = float.MinValue, d0 = float.MaxValue, d1 = float.MinValue;
                foreach (var corner in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) })
                {
                    var p = Ground(corner) ?? _at;
                    (x0, x1, d0, d1) = (Mathf.Min(x0, p.X), Mathf.Max(x1, p.X), Mathf.Min(d0, p.D), Mathf.Max(d1, p.D));
                }
                // Le cose alte appena sotto lo schermo si vedono lo stesso, e le ombre vengono da fuori.
                (x0, x1, d0, d1) = (x0 - 5, x1 + 5, d0 - 3, d1 + 6);
                for (var j = Mathf.Max(0, Mathf.FloorToInt(d0 / c.Size)); j <= Mathf.Min(c.ND - 1, Mathf.FloorToInt(d1 / c.Size)); j++)
                for (var i = Mathf.Max(0, Mathf.FloorToInt(x0 / c.Size)); i <= Mathf.Min(c.NX - 1, Mathf.FloorToInt(x1 / c.Size)); i++)
                    wanted.Add((MapLand.Dist((i + 0.5f) * c.Size - _at.X, (j + 0.5f) * c.Size - _at.D), i, j));
                wanted.Sort((a, b) => a.far.CompareTo(b.far));
            }
            foreach (var t in c.Built.Values) t.Shown = false;
            // Uno alla volta sulla scheda video: di più farebbe scattare l'immagine.
            var uploaded = false;
            foreach (var (_, i, j) in wanted)
            {
                var key = j * c.NX + i;
                if (!c.Built.TryGetValue(key, out var tile))
                {
                    if (c.Drafts.TryGetValue(key, out var draft))
                    {
                        if (uploaded || !draft.IsCompleted) continue;
                        c.Drafts.Remove(key);
                        if (draft.IsFaulted)
                        {
                            Debug.LogError("[FWP] Un riquadro della mappa non si è costruito: " + draft.Exception?.GetBaseException());
                            continue;
                        }
                        tile = c.Built[key] = draft.Result.Expanse != null ? PlaceExpanse(key, draft.Result) : Place(key, draft.Result);
                        uploaded = true;
                    }
                    else
                    {
                        if (c.Drafts.Count < Workers && Now >= c.From) c.Drafts[key] = Task.Run(() => c.Sketch(i, j));
                        continue;
                    }
                }
                (tile.Shown, tile.Seen) = (true, Time.frameCount);
            }
            // I conti finiti per riquadri che non servono più si buttano, o occuperebbero il posto degli altri.
            foreach (var key in c.Drafts.Where(d => d.Value.IsCompleted && wanted.All(w => w.j * c.NX + w.i != d.Key)).Select(d => d.Key).ToList()) c.Drafts.Remove(key);
            foreach (var old in c.Built.Values.Where(t => !t.Shown).OrderBy(t => t.Seen).Take(Mathf.Max(0, c.Built.Count - c.Keep)).ToList())
            {
                Mark(old, false);
                Drop(old);
                c.Built.Remove(old.Key);
            }

            var changed = false;
            void Mark(Tile t, bool on)
            {
                if (c.Shown[t.Key].r > 0 == on) return;
                c.Shown[t.Key] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
                changed = true;
            }
            foreach (var t in c.Built.Values)
            {
                Mark(t, t.Shown);
                if (t.Root.activeSelf != t.Shown) t.Root.SetActive(t.Shown);
            }
            if (!changed) return false;
            c.Mask.SetPixels32(c.Shown);
            c.Mask.Apply(false);
            return true;
        }

        private static Draft SketchExpanse(MapLand land, int i, int j)
        {
            var c = land.Expanse(i, j);
            const int side = MapExpanse.Side;
            var o = new Draft { Expanse = c, Pos = new Vector3[side * side], Normal = new Vector3[side * side], Uv = new Vector2[side * side], Wood = Plant(c.Trees) };
            for (var b = 0; b < side; b++)
            for (var a = 0; a < side; a++)
            {
                var n = b * side + a;
                o.Pos[n] = new Vector3(c.X + a, c.Height[n], -(c.D + b));
                o.Normal[n] = new Vector3(c.Normal[n * 3], c.Normal[n * 3 + 1], -c.Normal[n * 3 + 2]);
                o.Uv[n] = new Vector2(a / (float)(side - 1), 1 - b / (float)(side - 1));
            }
            return o;
        }

        private Tile PlaceExpanse(int key, Draft o)
        {
            var c = o.Expanse;
            var t = new Tile { Key = key, Root = Child($"distesa {c.I},{c.J}") };
            T Mine<T>(T thing) where T : Object
            {
                t.Owned.Add(thing);
                return thing;
            }
            var tex = Mine(new Texture2D(MapExpanse.Pixels, MapExpanse.Pixels, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave });
            tex.SetPixelData(c.Colors, 0);
            tex.Apply(true, true);
            var ground = Mine(new Material(_solid) { hideFlags = HideFlags.DontSave });
            ground.SetTexture("_BaseMap", tex);
            ground.SetTexture("_CliffMap", _cliff);
            ground.SetFloat("_Kind", 6);
            DioramaRig.Show(Child("terreno", t.Root.transform), Mine(Upload("terreno", o.Pos, o.Normal, o.Uv, null, _expanseIx)), ground, false, true);
            if (o.Wood.Pos.Length > 0) DioramaRig.Show(Child("boschi", t.Root.transform), Mine(Upload(o.Wood)), _middleWoodMat, false, true);
            return t;
        }

        private void DrawTrees(Tile t)
        {
            var light = Now > 40;
            foreach (var pair in t.Trees)
            {
                var (near, far) = _treeMeshes[pair.Key];
                var how = new RenderParams(_treeMat)
                {
                    layer = Layer, camera = _cam, worldBounds = t.Bounds, receiveShadows = true, shadowCastingMode = Now > 130 ? ShadowCastingMode.Off : ShadowCastingMode.On
                };
                Graphics.RenderMeshInstanced(how, light ? far : near, 0, pair.Value);
            }
        }

        private static Draft Sketch(MapLand land, int i, int j)
        {
            var c = land.Chunk(i, j);
            const int side = MapChunk.Side;
            var o = new Draft { Chunk = c, Pos = new Vector3[side * side], Normal = new Vector3[side * side], Uv = new Vector2[side * side] };
            for (var b = 0; b < side; b++)
            for (var a = 0; a < side; a++)
            {
                var n = b * side + a;
                o.Pos[n] = new Vector3(c.X + a * MapChunk.Spacing, c.Height[n], -(c.D + b * MapChunk.Spacing));
                o.Normal[n] = new Vector3(c.Normal[n * 3], c.Normal[n * 3 + 1], -c.Normal[n * 3 + 2]);
                o.Uv[n] = new Vector2(a / (float)(side - 1), 1 - b / (float)(side - 1));
            }
            o.WaterPos = new Vector3[c.Water.Count / 3];
            o.WaterUv = new Vector2[o.WaterPos.Length];
            for (var n = 0; n < o.WaterPos.Length; n++)
            {
                o.WaterPos[n] = new Vector3(c.Water[n * 3], MapLand.WaterLevel, -c.Water[n * 3 + 1]);
                o.WaterUv[n] = new Vector2(c.Water[n * 3 + 2], 0);
            }
            foreach (var town in c.Towns)
                foreach (var m in town.Meshes)
                {
                    var (pos, normal, uv) = Turned(m.Value);
                    o.Towns.Add((m.Key, pos, normal, uv));
                }
            foreach (var kind in c.Trees.GroupBy(t => t.Kind))
                o.Trees[kind.Key] = kind.Select(t => Matrix4x4.TRS(new Vector3(t.X, t.Y, -t.D), Quaternion.Euler(0, t.Turn * Mathf.Rad2Deg, 0), new Vector3(t.Size, t.Size * (0.9f + t.Shade * 0.15f), t.Size))).ToArray();
            return o;
        }

        private Tile Place(int key, Draft o)
        {
            var c = o.Chunk;
            var t = new Tile { Key = key, Root = Child($"riquadro {c.I},{c.J}"), Trees = o.Trees, Towns = c.Towns };
            T Mine<T>(T thing) where T : Object
            {
                t.Owned.Add(thing);
                return thing;
            }
            t.Bounds = new Bounds(new Vector3(c.X + MapLand.Tile / 2, 5, -(c.D + MapLand.Tile / 2)), new Vector3(MapLand.Tile + 4, 16, MapLand.Tile + 4));

            var tex = Mine(new Texture2D(MapChunk.Pixels, MapChunk.Pixels, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave });
            tex.SetPixelData(c.Colors, 0);
            tex.Apply(true, true);
            var ground = Mine(new Material(_solid) { hideFlags = HideFlags.DontSave });
            ground.SetTexture("_BaseMap", tex);
            ground.SetTexture("_CliffMap", _cliff);
            ground.SetFloat("_Kind", 1);
            DioramaRig.Show(Child("terreno", t.Root.transform), Mine(Upload("terreno", o.Pos, o.Normal, o.Uv, null, _groundIx)), ground, true, true);
            if (o.WaterPos.Length > 0)
            {
                var ix = new int[o.WaterPos.Length / 4 * 6];
                for (int q = 0, v = 0; v < o.WaterPos.Length; q += 6, v += 4) (ix[q], ix[q + 1], ix[q + 2], ix[q + 3], ix[q + 4], ix[q + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
                DioramaRig.Show(Child("acqua", t.Root.transform), Mine(Upload("acqua", o.WaterPos, null, o.WaterUv, null, ix)), _waterMat, false, false);
            }
            foreach (var (skin, pos, normal, uv) in o.Towns)
                DioramaRig.Show(Child(skin.ToString(), t.Root.transform), Mine(Upload("luogo", pos, normal, uv, null, InOrder(pos.Length))), _materials[skin], skin != MapSkin.Vetro && skin != MapSkin.Buio && skin != MapSkin.Brace, true);
            foreach (var town in c.Towns)
                if (town.Mill.HasValue) AddMill(t, town.Mill.Value);
            return t;
        }

        private static void Drop(Tile t)
        {
            foreach (var o in t.Owned) Destroy(o);
            Destroy(t.Root);
        }

        // ---------------------------------------------------------------- cose vive dei luoghi

        private bool Found(float x, float d)
        {
            if (_seenNow == null) return false;
            int i = Mathf.Clamp((int)(x / MapLand.Cell), 0, Land.Grid.W - 1), j = Mathf.Clamp((int)(d / MapLand.Cell), 0, Land.Grid.H - 1);
            return _seenNow[(Land.Grid.H - 1 - j) * Land.Grid.W + i] > 90;
        }

        private void GatherFires()
        {
            _fires.Clear();
            _chimneys.Clear();
            foreach (var town in _near.Built.Values.Where(t => t.Shown).SelectMany(t => t.Towns))
            {
                // Di un posto non ancora scoperto non si vedono nemmeno i fuochi.
                if (!Found(town.Site.X, town.Site.D)) continue;
                foreach (var f in town.Fires) _fires.Add(new Blaze { at = new Vector3(f.X, f.Y, -f.D), size = f.Size, phase = f.X * 3 + f.D });
                foreach (var c in town.Chimneys) _chimneys.Add(new Vector3(c.X, c.Y, -c.D));
            }
        }

        private readonly List<(Transform hub, Tile tile)> _mills = new List<(Transform, Tile)>();

        private void BuildMill()
        {
            Mesh Plank(float w, float h, float d, float x, float y)
            {
                var m = new MapMesh();
                foreach (var c in MapMesh.Slab(w, h, d)) m.Add(c.x + x, c.y + y, c.d, c.nx, c.ny, c.nd, (c.x + x) / MapMesh.SkinSize, (c.y + y) / MapMesh.SkinSize);
                return Loose(m);
            }
            _arm = Plank(0.09f, 1.5f, 0.06f, 0, 0.75f);
            _sail = Plank(0.4f, 1.1f, 0.03f, 0.22f, 0.95f);
        }

        private void AddMill(Tile t, MapTown.Fire at)
        {
            var hub = Child("pale", t.Root.transform).transform;
            hub.localPosition = new Vector3(at.X, at.Y, -at.D);
            hub.localScale = Vector3.one * at.Size;
            for (var i = 0; i < 4; i++)
            {
                var blade = Child("pala", hub).transform;
                blade.localRotation = Quaternion.Euler(0, 0, i * 90);
                DioramaRig.Show(Child("asta", blade), _arm, _materials[MapSkin.Legno], true, true);
                DioramaRig.Show(Child("vela", blade), _sail, _materials[MapSkin.Telo], true, true);
            }
            _mills.Add((hub, t));
        }

        private void TurnMills()
        {
            _mills.RemoveAll(m => m.hub == null);
            foreach (var (hub, _) in _mills) hub.localRotation = Quaternion.Euler(0, 0, -Time.time * 0.7f * Mathf.Rad2Deg);
        }
    }
}
#endif
