using System.Collections.Generic;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;
using UnityEngine;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// La mappa del mondo in Resources/Map: world.json (regni, luoghi, strade e la griglia "grid" fatta con l'editor),
    /// alberi.png 16x24 e alberi_vicino.png 32x48 (strip), siti.png (icone). Terreno, regni e alberi si disegnano dalla griglia;
    /// le vecchie terreno.png, regni.png e forest.png servono solo se world.json non ha la griglia.
    /// Se manca world.json si gioca sulla mappa di prova.
    /// </summary>
    public static class WorldAssets
    {
        public const string WorldId = "mondo";
        /// <summary>Larghezza della mappa in unità di gioco: le distanze restano quelle già bilanciate.</summary>
        public const float WorldUnitsWide = 1600f;

        public struct Tree
        {
            public float X, Y; // unità mappa (base dell'albero)
            public int Variant;
            /// <summary>Posizione sulla griglia fine (passo 2 pixel): serve a sfoltire gli alberi da lontano.</summary>
            public int GX, GY;
            /// <summary>Cella della griglia (per la nebbia).</summary>
            public int Cell;
        }

        private static bool _loaded;
        private static string _json;

        public static Texture2D Terrain { get; private set; }
        /// <summary>La griglia letta da world.json (null se non c'è): solo per disegnare, le province stanno su WorldMap.Grid.</summary>
        public static WorldGrid Grid { get; private set; }
        public static Texture2D Kingdoms { get; private set; }
        public static Texture2D TreesSmall { get; private set; }
        public static Texture2D TreesNear { get; private set; }
        /// <summary>Alberi PixelLab 32x32 (stesse varianti di alberi.png): se ci sono, sostituiscono quelli piccoli e quelli vicini.</summary>
        public static Texture2D TreesHd { get; private set; }
        /// <summary>Il terreno in alta qualità (8 pixel per cella): si calcola in background, finché non è pronto si usa <see cref="Terrain"/>.</summary>
        public static Texture2D TerrainHd { get; private set; }
        private static System.Threading.Tasks.Task<Color32[]> _hdTask;
        private static int _hdW, _hdH;
        public static Texture2D SiteIcons { get; private set; }
        /// <summary>Lato in pixel di una cella di siti.png (world.json icons.cell; 16 per l'atlante vecchio).</summary>
        public static int IconCell { get; private set; } = 16;
        public static List<Tree> Trees { get; } = new List<Tree>();
        public static int TreeVariants { get; private set; } = 6;
        /// <summary>Icone dei luoghi: tipo -> razza -> (colonna, riga) nella griglia 16x16.</summary>
        public static Dictionary<string, Dictionary<string, Vector2Int>> Icons { get; } = new Dictionary<string, Dictionary<string, Vector2Int>>();

        public static bool Available
        {
            get
            {
                Load();
                return _json != null;
            }
        }

        /// <summary>Una mappa nuova (le regioni hanno stato: va creata per ogni partita).</summary>
        public static WorldMap CreateMap(string worldId)
        {
            if (worldId != WorldId || !Available) return null;
            var map = WorldMap.FromJson(_json, ScaleFor(_json));
            if (!map.IsConnected()) Debug.LogWarning("[FWP] Mappa del mondo: alcuni luoghi non sono raggiungibili.");
            if (Trees.Count == 0) BuildTrees(map.PixelScale);
            return map;
        }

        private static float ScaleFor(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var width = root.TryGetValue("size", out var s) && s is List<object> size ? (float)(double)size[0] : 480f;
            return WorldUnitsWide / width;
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            var text = Resources.Load<TextAsset>("Map/world");
            if (text == null) return;
            _json = text.text;
            try
            {
                var root = (Dictionary<string, object>)MiniJson.Parse(_json);
                Grid = WorldGrid.FromJson(root);
                if (Grid != null)
                {
                    var colors = new List<uint>();
                    if (root.TryGetValue("kingdoms", out var ks) && ks is List<object> kingdoms)
                        foreach (var k in kingdoms)
                            if (k is Dictionary<string, object> kd && kd.TryGetValue("color", out var c))
                                colors.Add(WorldGrid.ParseColor(c?.ToString()));
                    var terrain = TerrainPainter.Paint(Grid);
                    Terrain = FromPixels(Grid.W, Grid.H, terrain);
                    Kingdoms = FromPixels(Grid.W, Grid.H, TerrainPainter.PaintKingdoms(Grid, terrain, colors));
                    StartHd();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FWP] Griglia della mappa non letta, uso le immagini: " + e.Message);
                Grid = null;
            }
            if (Grid == null)
            {
                Terrain = Tex("Map/terreno");
                Kingdoms = Tex("Map/regni");
            }
            TreesSmall = Tex("Map/alberi");
            TreesNear = Tex("Map/alberi_vicino");
            TreesHd = Tex("Map/alberi_hd");
            SiteIcons = Tex("Map/siti");
            if (TreesSmall != null) TreeVariants = Mathf.Max(1, TreesSmall.width / 16);

            try
            {
                var root = (Dictionary<string, object>)MiniJson.Parse(_json);
                if (root.TryGetValue("icons", out var ic0) && ic0 is Dictionary<string, object> iconInfo
                    && iconInfo.TryGetValue("cell", out var cellSize) && cellSize is double cs && cs >= 1)
                    IconCell = (int)cs;
                if (root.TryGetValue("icons", out var ic) && ic is Dictionary<string, object> iconRoot)
                    foreach (var type in iconRoot.TryGetValue("map", out var m) && m is Dictionary<string, object> inner ? inner : iconRoot)
                    {
                        var byRace = new Dictionary<string, Vector2Int>();
                        if (type.Value is Dictionary<string, object> races)
                            foreach (var race in races)
                                if (race.Value is List<object> cell && cell.Count == 2)
                                    byRace[race.Key] = new Vector2Int((int)(double)cell[0], (int)(double)cell[1]);
                        Icons[type.Key] = byRace;
                    }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FWP] Icone dei luoghi non lette: " + e.Message);
            }
        }

        /// <summary>Avvia il calcolo del terreno in alta qualità su un altro thread (le decorazioni si leggono qui, sul thread principale).</summary>
        private static void StartHd()
        {
            var decor = new Dictionary<string, PixelImage>();
            foreach (var name in HdTerrainPainter.DecorNames)
            {
                var t = Tex("Map/decori/" + name);
                if (t == null) continue;
                try
                {
                    var c = t.GetPixels32();
                    var px = new uint[c.Length];
                    for (var y = 0; y < t.height; y++)
                    for (var x = 0; x < t.width; x++)
                    {
                        var k = c[(t.height - 1 - y) * t.width + x];
                        px[y * t.width + x] = (uint)(k.a << 24 | k.r << 16 | k.g << 8 | k.b);
                    }
                    decor[name] = new PixelImage(t.width, t.height, px);
                }
                catch (UnityException)
                {
                    Debug.LogWarning($"[FWP] decori/{name}.png non è leggibile (serve Read/Write: lo imposta MapTextureImporter).");
                }
            }
            _decor = decor;
            ClearDetail();
            _detailWorld = BuildDetailWorld();
            var grid = Grid;
            _hdW = grid.W * HdTerrainPainter.Scale;
            _hdH = grid.H * HdTerrainPainter.Scale;
            _hdTask = System.Threading.Tasks.Task.Run(() =>
            {
                var img = HdTerrainPainter.Paint(grid, decor);
                return ToColors(img.W, img.H, img.Px);
            });
        }

        /// <summary>Da chiamare ogni frame: quando il terreno HD è pronto crea la texture. Vero il frame in cui succede.</summary>
        public static bool PollHd()
        {
            if (_hdTask == null || !_hdTask.IsCompleted) return false;
            var task = _hdTask;
            _hdTask = null;
            if (task.IsFaulted)
            {
                Debug.LogWarning("[FWP] Terreno in alta qualità non riuscito: " + task.Exception?.GetBaseException().Message);
                return false;
            }
            var tex = new Texture2D(_hdW, _hdH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(task.Result);
            tex.Apply(false, true);
            TerrainHd = tex;
            return true;
        }

        // ------------------------------------------------------------------ mappa dettagliata (da vicino)

        /// <summary>Pixel per cella della mappa dettagliata (la HD è a 8).</summary>
        public const int DetailScale = DetailPainter.Scale;
        /// <summary>Lato in celle di un riquadro dettagliato.</summary>
        public const int DetailTile = 32;
        private const int DetailPad = 4;
        private const int DetailKeep = 48;
        private static Dictionary<string, PixelImage> _decor;
        private static DetailWorld _detailWorld;

        /// <summary>Oggetti da vicino (Resources/Map/vicino), luoghi e sentieri di terra per la mappa dettagliata.</summary>
        private static DetailWorld BuildDetailWorld()
        {
            var objects = new Dictionary<string, PixelImage>();
            foreach (var t in Resources.LoadAll<Texture2D>("Map/vicino"))
            {
                try
                {
                    var c = t.GetPixels32();
                    var px = new uint[c.Length];
                    for (var y = 0; y < t.height; y++)
                    for (var x = 0; x < t.width; x++)
                    {
                        var k = c[(t.height - 1 - y) * t.width + x];
                        px[y * t.width + x] = (uint)(k.a << 24 | k.r << 16 | k.g << 8 | k.b);
                    }
                    objects[t.name] = new PixelImage(t.width, t.height, px);
                }
                catch (UnityException)
                {
                    Debug.LogWarning($"[FWP] vicino/{t.name}.png non è leggibile (serve Read/Write: lo imposta MapTextureImporter).");
                }
            }
            var w = new DetailWorld(Grid, objects);
            try
            {
                var root = (Dictionary<string, object>)MiniJson.Parse(_json);
                var at = new Dictionary<string, (float x, float y)>();
                foreach (var o in (List<object>)root["sites"])
                    if (o is Dictionary<string, object> site)
                    {
                        float x = (float)(double)site["x"], y = (float)(double)site["y"];
                        at[site["id"].ToString()] = (x, y);
                        w.Sites.Add(((int)x, (int)y, site.TryGetValue("type", out var ty) ? ty?.ToString() : ""));
                    }
                foreach (var o in (List<object>)root["roads"])
                    if (o is List<object> road && road.Count >= 2 && !(road.Count > 2 && road[2] is bool sea && sea)
                        && at.TryGetValue(road[0].ToString(), out var a) && at.TryGetValue(road[1].ToString(), out var b))
                        w.Paths.Add((a.x, a.y, b.x, b.y));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FWP] Sentieri della mappa dettagliata non letti: " + e.Message);
            }
            return w.Build();
        }
        // ------------------------------------------------------------------ scena di viaggio

        private static readonly Dictionary<string, TravelScenery> _sceneries = new Dictionary<string, TravelScenery>();
        private static readonly Dictionary<(string, int), (Texture2D back, Texture2D front)> _chunks = new Dictionary<(string, int), (Texture2D, Texture2D)>();
        private static readonly List<(string, int)> _chunkOrder = new List<(string, int)>();
        private static readonly Dictionary<(string, int), System.Threading.Tasks.Task<(Color32[] back, Color32[] front, int w, int h)>> _chunkJobs =
            new Dictionary<(string, int), System.Threading.Tasks.Task<(Color32[], Color32[], int, int)>>();
        private const int ChunkKeep = 24;

        /// <summary>La chiave del paesaggio di viaggio per una cella della mappa (bioma e fascia di quota), o null senza mappa.</summary>
        public static string SceneryKey(int cellX, int cellY) => Grid != null ? TravelScenery.KeyFor(Grid, cellX, cellY) : null;

        /// <summary>
        /// Il pezzo k del sentiero di viaggio del paesaggio <paramref name="key"/> (come da <see cref="SceneryKey"/>), se è pronto;
        /// se no lo chiede (in background, al massimo due alla volta) e rende null.
        /// </summary>
        public static (Texture2D back, Texture2D front)? TravelChunk(string key, int cellX, int cellY, int k)
        {
            k = ((k % TravelScenery.Chunks) + TravelScenery.Chunks) % TravelScenery.Chunks;
            var id = (key, k);
            if (_chunks.TryGetValue(id, out var ready)) return ready;
            if (_chunkJobs.TryGetValue(id, out var job))
            {
                if (!job.IsCompleted) return null;
                _chunkJobs.Remove(id);
                if (job.IsFaulted)
                {
                    Debug.LogWarning("[FWP] Pezzo di sentiero non riuscito: " + job.Exception?.GetBaseException().Message);
                    return null;
                }
                var t = (PixelTex(job.Result.w, job.Result.h, job.Result.back), PixelTex(job.Result.w, job.Result.h, job.Result.front));
                _chunks[id] = t;
                _chunkOrder.Add(id);
                while (_chunkOrder.Count > ChunkKeep)
                {
                    var old = _chunkOrder[0];
                    _chunkOrder.RemoveAt(0);
                    if (_chunks.TryGetValue(old, out var o))
                    {
                        Object.Destroy(o.back);
                        Object.Destroy(o.front);
                        _chunks.Remove(old);
                    }
                }
                return t;
            }
            if (_chunkJobs.Count >= 2) return null;
            if (!_sceneries.TryGetValue(key, out var scenery))
            {
                var world = _detailWorld ?? (_detailWorld = Grid != null ? BuildDetailWorld() : null);
                if (world == null) return null;
                scenery = TravelScenery.For(world, cellX, cellY);
                _sceneries[key] = scenery;
            }
            _chunkJobs[id] = System.Threading.Tasks.Task.Run(() =>
            {
                var (back, front) = scenery.Paint(k);
                return (ToColors(back.W, back.H, back.Px), ToColors(front.W, front.H, front.Px), back.W, back.H);
            });
            return null;
        }

        /// <summary>Il paesaggio di viaggio in 3D per una cella della mappa (stessa chiave di <see cref="SceneryKey"/>).</summary>
        public static Diorama Diorama(int cellX, int cellY) => Core.World.Diorama.For(Grid, cellX, cellY);

        private static string _backKey, _backJobKey;
        private static Texture2D _backTex, _backFront;
        private static System.Threading.Tasks.Task<(Color32[] px, Color32[] front, int w, int h)> _backJob;

        /// <summary>Lo sfondo della battaglia per la cella (x, y) e il rapporto del palco, se è pronto; se no lo chiede (in background).</summary>
        public static (Texture2D tex, Texture2D front) Backdrop(int cellX, int cellY, float aspect)
        {
            var cols = Mathf.Max(BattleBackdrop.Rows, Mathf.RoundToInt(BattleBackdrop.Rows * aspect));
            var key = $"{cellX},{cellY},{cols}";
            if (_backKey == key && _backTex != null) return (_backTex, _backFront);
            if (_backJob != null && _backJob.IsCompleted)
            {
                var job = _backJob;
                _backJob = null;
                if (job.IsFaulted)
                    Debug.LogWarning("[FWP] Sfondo della battaglia non riuscito: " + job.Exception?.GetBaseException().Message);
                else
                {
                    if (_backTex != null) Object.Destroy(_backTex);
                    if (_backFront != null) Object.Destroy(_backFront);
                    _backTex = PixelTex(job.Result.w, job.Result.h, job.Result.px);
                    _backFront = PixelTex(job.Result.w, job.Result.h, job.Result.front);
                    _backKey = _backJobKey;
                    if (_backKey == key) return (_backTex, _backFront);
                }
            }
            if (_backJob == null)
            {
                var world = _detailWorld ?? (_detailWorld = Grid != null ? BuildDetailWorld() : null);
                if (world == null) return (null, null);
                _backJobKey = key;
                _backJob = System.Threading.Tasks.Task.Run(() =>
                {
                    var b = BattleBackdrop.Build(world, cellX, cellY, aspect);
                    return (ToColors(b.Image.W, b.Image.H, b.Image.Px), ToColors(b.Front.W, b.Front.H, b.Front.Px), b.Image.W, b.Image.H);
                });
            }
            return (null, null);
        }

        private static Texture2D PixelTex(int w, int h, Color32[] px)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static readonly Dictionary<(int, int), Texture2D> _detail = new Dictionary<(int, int), Texture2D>();
        private static readonly Dictionary<(int, int), System.Threading.Tasks.Task<Color32[]>> _detailJobs =
            new Dictionary<(int, int), System.Threading.Tasks.Task<Color32[]>>();
        private static (int, int) _detailCenter;

        private static void ClearDetail()
        {
            foreach (var t in _detail.Values) if (t != null) Object.Destroy(t);
            _detail.Clear();
            _detailJobs.Clear();
        }

        /// <summary>Il riquadro dettagliato (tx, ty), se è già pronto.</summary>
        public static Texture2D Detail(int tx, int ty) => _detail.TryGetValue((tx, ty), out var t) ? t : null;

        /// <summary>Chiede il riquadro: si calcola in background (al massimo due alla volta, prima i più vicini al centro).</summary>
        public static void RequestDetail(int tx, int ty, int cx, int cy)
        {
            _detailCenter = (cx, cy);
            var key = (tx, ty);
            var grid = Grid;
            if (grid == null || _detail.ContainsKey(key) || _detailJobs.ContainsKey(key) || _detailJobs.Count >= 2) return;
            var decor = _decor;
            var world = _detailWorld;
            if (world == null) return;
            _detailJobs[key] = System.Threading.Tasks.Task.Run(() =>
            {
                int x0 = tx * DetailTile - DetailPad, y0 = ty * DetailTile - DetailPad, side = DetailTile + 2 * DetailPad;
                var img = DetailPainter.Paint(world, decor, x0, y0, side, side);
                // Si ritaglia la cornice (serve solo perché onde e coste combacino tra riquadri).
                var o = DetailPad * DetailScale;
                var n = DetailTile * DetailScale;
                var inner = new uint[n * n];
                for (var y = 0; y < n; y++)
                    System.Array.Copy(img.Px, (y + o) * img.W + o, inner, y * n, n);
                return ToColors(n, n, inner);
            });
        }

        /// <summary>Ogni frame: trasforma in texture i riquadri pronti e butta i più lontani. Vero se ne è arrivato uno.</summary>
        public static bool PollDetail()
        {
            var any = false;
            foreach (var kv in new List<KeyValuePair<(int, int), System.Threading.Tasks.Task<Color32[]>>>(_detailJobs))
            {
                if (!kv.Value.IsCompleted) continue;
                _detailJobs.Remove(kv.Key);
                if (kv.Value.IsFaulted)
                {
                    Debug.LogWarning("[FWP] Riquadro dettagliato non riuscito: " + kv.Value.Exception?.GetBaseException().Message);
                    _detail[kv.Key] = null;
                    continue;
                }
                var n = DetailTile * DetailScale;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels32(kv.Value.Result);
                tex.Apply(false, true);
                _detail[kv.Key] = tex;
                any = true;
            }
            if (_detail.Count > DetailKeep)
            {
                var far = new List<(int, int)>(_detail.Keys);
                far.Sort((a, b) => Dist(b).CompareTo(Dist(a)));
                for (var i = 0; i < far.Count - DetailKeep; i++)
                {
                    if (_detail[far[i]] != null) Object.Destroy(_detail[far[i]]);
                    _detail.Remove(far[i]);
                }
            }
            return any;
        }

        private static int Dist((int x, int y) t) => System.Math.Abs(t.x - _detailCenter.Item1) + System.Math.Abs(t.y - _detailCenter.Item2);

        /// <summary>Texture da pixel 0xAARRGGBB con la riga 0 in alto (le texture hanno y=0 in basso).</summary>
        public static Texture2D FromPixels(int w, int h, uint[] px)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(ToColors(w, h, px));
            tex.Apply(false);
            return tex;
        }

        public static Color32[] ToColors(int w, int h, uint[] px, Color32[] into = null)
        {
            var colors = into ?? new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                var src = y * w;
                var dst = (h - 1 - y) * w;
                for (var x = 0; x < w; x++)
                {
                    var c = px[src + x];
                    colors[dst + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(c >> 24));
                }
            }
            return colors;
        }

        private static Texture2D Tex(string path)
        {
            var t = Resources.Load<Texture2D>(path);
            if (t != null) t.filterMode = FilterMode.Point;
            return t;
        }

        public static bool TryIcon(Region r, out Vector2Int cell)
        {
            cell = default;
            if (SiteIcons == null || !Icons.TryGetValue(r.SiteType ?? "", out var byRace)) return false;
            if (byRace.TryGetValue(r.Race ?? "", out cell)) return true;
            foreach (var any in byRace.Values)
            {
                cell = any;
                return true;
            }
            return false;
        }

        /// <summary>Gli alberi dalla maschera: uno ogni 2 pixel di foresta, spostato un po' a caso (sempre uguale). La mappa ne mostra una parte in base allo zoom.</summary>
        private static void BuildTrees(float scale)
        {
            if (Grid != null)
            {
                var forest = TerrainPainter.ForestMask(Grid);
                AddTrees(Grid.W, Grid.H, scale, (x, y) => forest[y * Grid.W + x]);
                return;
            }
            var mask = Tex("Map/forest");
            if (mask == null) return;
            Color32[] px;
            try
            {
                px = mask.GetPixels32();
            }
            catch (UnityException)
            {
                Debug.LogWarning("[FWP] forest.png non è leggibile (serve Read/Write: lo imposta MapTextureImporter).");
                return;
            }
            // Le texture hanno y=0 in basso; la mappa ha y=0 in alto.
            AddTrees(mask.width, mask.height, scale, (x, y) => px[(mask.height - 1 - y) * mask.width + x].r);
        }

        private static void AddTrees(int w, int h, float scale, System.Func<int, int, byte> level0)
        {
            const int step = 2;
            for (var y = 0; y < h; y += step)
            for (var x = 0; x < w; x += step)
            {
                var hash = (uint)(x * 73856093 ^ y * 19349663);
                var jx = Mathf.Clamp(x + (int)(hash % 2), 0, w - 1);
                var jy = Mathf.Clamp(y + (int)((hash >> 8) % 2), 0, h - 1);
                var g = level0(jx, jy);
                if (g < 32) continue;
                var level = g < 96 ? 0 : g < 160 ? 1 : g < 224 ? 2 : 3; // latifoglia, conifera, giungla, palude/morto
                var variant = level switch
                {
                    0 => (int)(hash >> 16) % 2,
                    1 => 2 + (int)(hash >> 16) % 2,
                    2 => 4,
                    _ => 5
                };
                Trees.Add(new Tree { X = (jx + 0.5f) * scale, Y = (jy + 1f) * scale, Variant = Mathf.Min(variant, TreeVariants - 1), GX = x / step, GY = y / step, Cell = jy * w + jx });
            }
        }
    }
}
