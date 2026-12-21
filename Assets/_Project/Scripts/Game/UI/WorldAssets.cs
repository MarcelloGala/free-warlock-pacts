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
