using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>Un bioma della mappa: colore del terreno, alberi che ci crescono e mostri che ci vivono.</summary>
    public sealed class BiomeDef
    {
        public string Id = "";
        public string Name = "";
        public uint Color = 0xff8ab84a;
        /// <summary>"", "latifoglia", "conifera", "giungla", "morto".</summary>
        public string Trees = "";
        public RegionKind Habitat = RegionKind.Valle;
    }

    /// <summary>
    /// La mappa a celle (world.json -> "grid"): altezza 0-63, bioma, regno, fiumi. La disegna l'editor,
    /// il gioco ne ricava il terreno, gli alberi e le province (la zona di ogni luogo).
    /// Stesso formato e stessi algoritmi in tools/mappa/editor (JavaScript): se cambi qui, cambia anche lì.
    /// </summary>
    public sealed class WorldGrid
    {
        public const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz!#$%&()*+,./";

        public int W { get; }
        public int H { get; }
        public byte[] Height { get; }
        public byte[] Biome { get; }
        public byte[] Kingdom { get; }
        public byte[] River { get; }
        public List<BiomeDef> Biomes { get; } = new List<BiomeDef>();

        public int SeaLevel = 13, HillLevel = 30, HighLevel = 32, MountainLevel = 39, SnowLevel = 47;

        /// <summary>Provincia di ogni cella: indice del luogo in <see cref="ProvinceSites"/>, -1 se nessuna (mare, isole vuote).</summary>
        public short[] Province { get; private set; }
        /// <summary>Per il mare: la provincia della terra più vicina (serve alla nebbia).</summary>
        public short[] SeaProvince { get; private set; }
        public List<string> ProvinceSites { get; } = new List<string>();

        public WorldGrid(int w, int h)
        {
            W = w;
            H = h;
            Height = new byte[w * h];
            Biome = new byte[w * h];
            Kingdom = new byte[w * h];
            River = new byte[w * h];
        }

        /// <summary>Province già calcolate altrove (la striscia della scena di viaggio le copia dalla mappa vera).</summary>
        public void SetProvinces(short[] province)
        {
            Province = province;
        }

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public bool IsLand(int i) => Height[i] >= SeaLevel;
        public bool IsLand(int x, int y) => In(x, y) && Height[y * W + x] >= SeaLevel;

        public BiomeDef BiomeAt(int i) => Biome[i] < Biomes.Count ? Biomes[Biome[i]] : Biomes.Count > 0 ? Biomes[0] : new BiomeDef();

        // ------------------------------------------------------------------ formato

        public static byte[] Decode(string text, int n)
        {
            var output = new byte[n];
            var count = 0;
            var i = 0;
            while (i < text.Length)
            {
                var v = Alphabet.IndexOf(text[i]);
                if (v < 0) throw new FormatException($"griglia: simbolo '{text[i]}' sconosciuto");
                i++;
                var j = i;
                while (j < text.Length && text[j] >= '0' && text[j] <= '9') j++;
                var k = j > i ? int.Parse(text.Substring(i, j - i), CultureInfo.InvariantCulture) : 1;
                if (count + k > n) throw new FormatException("griglia: troppe celle");
                for (var t = 0; t < k; t++) output[count++] = (byte)v;
                i = j;
            }
            if (count != n) throw new FormatException($"griglia: {count} celle invece di {n}");
            return output;
        }

        public static string Encode(byte[] values)
        {
            var sb = new StringBuilder();
            var i = 0;
            while (i < values.Length)
            {
                var j = i + 1;
                while (j < values.Length && values[j] == values[i]) j++;
                sb.Append(Alphabet[values[i] & 63]);
                if (j - i > 1) sb.Append((j - i).ToString(CultureInfo.InvariantCulture));
                i = j;
            }
            return sb.ToString();
        }

        /// <summary>Legge "grid" e "biomes" da world.json già parsato. Null se la mappa non ha griglia.</summary>
        public static WorldGrid FromJson(Dictionary<string, object> root)
        {
            if (!root.TryGetValue("grid", out var g) || !(g is Dictionary<string, object> grid)) return null;
            var w = (int)Num(grid["w"]);
            var h = (int)Num(grid["h"]);
            var result = new WorldGrid(w, h);
            Decode(Str(grid, "height"), w * h).CopyTo(result.Height, 0);
            Decode(Str(grid, "biome"), w * h).CopyTo(result.Biome, 0);
            if (grid.ContainsKey("kingdom")) Decode(Str(grid, "kingdom"), w * h).CopyTo(result.Kingdom, 0);
            if (grid.ContainsKey("river")) Decode(Str(grid, "river"), w * h).CopyTo(result.River, 0);
            if (grid.TryGetValue("levels", out var l) && l is Dictionary<string, object> levels)
            {
                if (levels.TryGetValue("sea", out var v)) result.SeaLevel = (int)Num(v);
                if (levels.TryGetValue("hill", out v)) result.HillLevel = (int)Num(v);
                if (levels.TryGetValue("high", out v)) result.HighLevel = (int)Num(v);
                if (levels.TryGetValue("mountain", out v)) result.MountainLevel = (int)Num(v);
                if (levels.TryGetValue("snow", out v)) result.SnowLevel = (int)Num(v);
            }
            if (root.TryGetValue("biomes", out var b) && b is List<object> biomes)
                foreach (var o in biomes)
                    if (o is Dictionary<string, object> bd)
                        result.Biomes.Add(new BiomeDef
                        {
                            Id = Str(bd, "id"),
                            Name = Str(bd, "name"),
                            Color = ParseColor(Str(bd, "color")),
                            Trees = Str(bd, "trees"),
                            Habitat = Enum.TryParse<RegionKind>(Str(bd, "habitat"), true, out var k) ? k : RegionKind.Valle
                        });
            return result;
        }

        public static uint ParseColor(string hex)
        {
            hex = (hex ?? "").TrimStart('#');
            if (hex.Length < 6) return 0xff808080;
            return 0xff000000u | uint.Parse(hex.Substring(0, 6), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        private static double Num(object o) => o is double d ? d : double.Parse(o.ToString(), CultureInfo.InvariantCulture);
        private static string Str(Dictionary<string, object> o, string key) => o.TryGetValue(key, out var v) && v != null ? v.ToString() : "";

        // ------------------------------------------------------------------ province

        /// <summary>
        /// Ogni cella di terra va al luogo più vicino "a piedi": montagne e fiumi costano di più, il mare non si attraversa.
        /// Coda a secchi (costi interi), vicini sempre nello stesso ordine: stesso risultato nell'editor.
        /// </summary>
        public void ComputeProvinces(IReadOnlyList<(string id, int x, int y)> sites)
        {
            var n = W * H;
            Province = new short[n];
            SeaProvince = new short[n];
            ProvinceSites.Clear();
            var dist = new int[n];
            for (var i = 0; i < n; i++)
            {
                Province[i] = -1;
                SeaProvince[i] = -1;
                dist[i] = int.MaxValue;
            }
            var buckets = new List<List<int>>();
            void Push(int cost, int cell)
            {
                while (buckets.Count <= cost) buckets.Add(new List<int>());
                buckets[cost].Add(cell);
            }
            for (var s = 0; s < sites.Count; s++)
            {
                ProvinceSites.Add(sites[s].id);
                var cell = SnapToLand(sites[s].x, sites[s].y);
                if (cell < 0 || Province[cell] >= 0) continue;
                Province[cell] = (short)s;
                dist[cell] = 0;
                Push(0, cell);
            }
            for (var c = 0; c < buckets.Count; c++)
            {
                var bucket = buckets[c];
                for (var k = 0; k < bucket.Count; k++)
                {
                    var i = bucket[k];
                    if (dist[i] != c) continue;
                    var x = i % W;
                    var y = i / W;
                    for (var d = 0; d < 8; d++)
                    {
                        var nx = x + Dx[d];
                        var ny = y + Dy[d];
                        if (!In(nx, ny)) continue;
                        var j = ny * W + nx;
                        if (!IsLand(j)) continue;
                        // Passo dritto 2, in diagonale 3: province tondeggianti invece che a rombo.
                        var nd = c + StepCost(j) * (d < 4 ? 2 : 3);
                        if (nd >= dist[j]) continue;
                        dist[j] = nd;
                        Province[j] = Province[i];
                        Push(nd, j);
                    }
                }
            }
            // Il mare prende la provincia della costa più vicina.
            var queue = new Queue<int>();
            for (var i = 0; i < n; i++)
                if (Province[i] >= 0) queue.Enqueue(i);
            var seaDist = new int[n];
            while (queue.Count > 0)
            {
                var i = queue.Dequeue();
                var p = Province[i] >= 0 ? Province[i] : SeaProvince[i];
                var x = i % W;
                var y = i / W;
                for (var d = 0; d < 4; d++)
                {
                    var nx = x + Dx[d];
                    var ny = y + Dy[d];
                    if (!In(nx, ny)) continue;
                    var j = ny * W + nx;
                    if (IsLand(j) || SeaProvince[j] >= 0) continue;
                    seaDist[j] = seaDist[i] + 1;
                    if (seaDist[j] > 40) continue;
                    SeaProvince[j] = p;
                    queue.Enqueue(j);
                }
            }
        }

        private static readonly int[] Dx = { 1, -1, 0, 0, 1, -1, 1, -1 };
        private static readonly int[] Dy = { 0, 0, 1, -1, 1, 1, -1, -1 };

        private int StepCost(int i)
        {
            var cost = 1;
            if (Height[i] >= MountainLevel) cost += 3;
            else if (Height[i] >= HillLevel) cost += 1;
            if (River[i] != 0) cost += 2;
            return cost;
        }

        /// <summary>La cella di terra più vicina al punto (anello per anello, fino a 5 celle), -1 se è tutto mare.</summary>
        public int SnapToLand(int x, int y)
        {
            for (var r = 0; r <= 5; r++)
            for (var dy = -r; dy <= r; dy++)
            for (var dx = -r; dx <= r; dx++)
                if (IsLand(x + dx, y + dy))
                    return (y + dy) * W + x + dx;
            return -1;
        }

        /// <summary>Il bioma più diffuso nella provincia e quanto è montuosa (0-1).</summary>
        public (int biome, float rugged, int cells) ProvinceSummary(int province)
        {
            var counts = new int[Math.Max(1, Biomes.Count)];
            var rugged = 0;
            var cells = 0;
            for (var i = 0; i < Province.Length; i++)
            {
                if (Province[i] != province) continue;
                cells++;
                if (Biome[i] < counts.Length) counts[Biome[i]]++;
                if (Height[i] >= HillLevel) rugged++;
            }
            var best = 0;
            for (var b = 1; b < counts.Length; b++)
                if (counts[b] > counts[best]) best = b;
            return (best, cells > 0 ? (float)rugged / cells : 0f, cells);
        }

        // ------------------------------------------------------------------ hash comune

        /// <summary>Numero pseudo-casuale fisso per cella (uguale in JavaScript: Math.imul).</summary>
        public static uint Hash(int x, int y, int salt)
        {
            unchecked
            {
                var h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)salt * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        /// <summary>Tra 0 e 1.</summary>
        public static double Rand(int x, int y, int salt) => Hash(x, y, salt) / 4294967296.0;
    }
}
