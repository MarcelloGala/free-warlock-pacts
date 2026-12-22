using System;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// Lo sfondo della scena di viaggio: un sentiero dritto che scorre senza fine, con alberi, cespugli, sassi e staccionate
    /// scelti dal bioma (e dalla quota) del posto in cui si trova la compagnia, dipinto come la mappa da vicino.
    /// Non copia la mappa vera: così tra un tratto e l'altro non ci sono stacchi. Si dipinge a pezzi di <see cref="Chunk"/> celle
    /// che combaciano tra loro; la colonna k del sentiero è la stessa ovunque la si dipinga.
    /// </summary>
    public sealed class TravelScenery
    {
        public const int Rows = 12;
        public const int Chunk = 16;
        public const int Pad = 4;
        /// <summary>Lunghezza del giro (in celle): dopo si ricomincia da capo.</summary>
        public const int Length = 2048;
        public const int Chunks = Length / Chunk;
        public static float PathRow => Rows / 2f;
        /// <summary>Gli oggetti con la base sotto questa riga (pixel) vanno nello strato davanti ai personaggi.</summary>
        public static int FrontFrom => (int)((PathRow + 0.35f) * DetailPainter.Scale);

        private readonly DetailWorld _w;
        /// <summary>Bioma e quota: due paesaggi con la stessa chiave sono identici.</summary>
        public string Key { get; }

        private TravelScenery(DetailWorld w, string key)
        {
            _w = w;
            Key = key;
        }

        /// <summary>La chiave del paesaggio per una cella della mappa (in mare: la terra più vicina conta come prateria di costa).</summary>
        public static string KeyFor(WorldGrid src, int cellX, int cellY)
        {
            var (biome, height) = Sample(src, cellX, cellY);
            return biome + ":" + height;
        }

        internal static (int biome, byte height) Sample(WorldGrid src, int cellX, int cellY)
        {
            cellX = Math.Max(0, Math.Min(src.W - 1, cellX));
            cellY = Math.Max(0, Math.Min(src.H - 1, cellY));
            var j = cellY * src.W + cellX;
            if (src.IsLand(j)) return (src.Biome[j], Band(src, src.Height[j]));
            // In mare si cerca la terra più vicina, a cerchi.
            for (var r = 1; r < 12; r++)
            for (var dy = -r; dy <= r; dy++)
            for (var dx = -r; dx <= r; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                int x = cellX + dx, y = cellY + dy;
                if (src.In(x, y) && src.IsLand(y * src.W + x)) return (src.Biome[y * src.W + x], Band(src, src.Height[y * src.W + x]));
            }
            return (src.Biomes.FindIndex(b => b.Id == "prateria") is var p && p >= 0 ? p : 0, (byte)(src.SeaLevel + 3));
        }

        /// <summary>Quote a fasce (pianura, colline, montagna, neve): cambia paesaggio solo quando cambia davvero.</summary>
        private static byte Band(WorldGrid g, byte h) =>
            h >= g.SnowLevel ? (byte)g.SnowLevel : h >= g.MountainLevel ? (byte)g.MountainLevel : h >= g.HillLevel ? (byte)g.HillLevel : (byte)(g.SeaLevel + 4);

        public static TravelScenery For(DetailWorld world, int cellX, int cellY)
        {
            var src = world.Grid;
            var (biome, height) = Sample(src, cellX, cellY);
            var cols = Length + 2 * Pad;
            var g = new WorldGrid(cols, Rows)
            {
                SeaLevel = src.SeaLevel, HillLevel = src.HillLevel, HighLevel = src.HighLevel,
                MountainLevel = src.MountainLevel, SnowLevel = src.SnowLevel
            };
            g.Biomes.AddRange(src.Biomes);
            for (var i = 0; i < cols * Rows; i++)
            {
                g.Height[i] = height;
                g.Biome[i] = (byte)biome;
            }
            g.SetProvinces(new short[cols * Rows]);
            var w = new DetailWorld(g, world.Objects);
            w.Paths.Add((0f, PathRow, cols, PathRow));
            // Ogni tanto un casolare fuori scena (in alto): staccionate e cartelli lungo il sentiero.
            for (var x = 40; x < cols; x += 96) w.Sites.Add((x, 1, "villaggio"));
            w.Build();
            // La fila cammina sul sentiero: lì e nelle tre righe sotto non si mette niente (un albero lì la coprirebbe tutta);
            // davanti restano gli oggetti più in basso, che coprono al massimo i piedi.
            for (var v = (int)PathRow - 1; v <= (int)PathRow + 3; v++)
                for (var u = 0; u < cols; u++)
                    w.PathCell[v * cols + u] = 0;
            return new TravelScenery(w, biome + ":" + height);
        }

        /// <summary>Il pezzo k (0..<see cref="Chunks"/>-1): sfondo e strato davanti, <see cref="Chunk"/>×<see cref="Rows"/> celle.</summary>
        public (PixelImage back, PixelImage front) Paint(int k)
        {
            k = ((k % Chunks) + Chunks) % Chunks;
            return PaintRange(Pad + k * Chunk, Chunk);
        }

        /// <summary>Le colonne [start, start+cells) del giro (start da <see cref="Pad"/>), con la cornice che serve perché i pezzi combacino.</summary>
        public (PixelImage back, PixelImage front) PaintRange(int start, int cells)
        {
            const int S = DetailPainter.Scale;
            int x0 = start - Pad, cw = cells + 2 * Pad;
            var front = new PixelImage(cw * S, Rows * S, new uint[cw * S * Rows * S]);
            var back = DetailPainter.Paint(_w, null, x0, 0, cw, Rows, front, FrontFrom);
            return (Crop(back, cells), Crop(front, cells));
        }

        private static PixelImage Crop(PixelImage img, int cells)
        {
            const int S = DetailPainter.Scale;
            int o = Pad * S, n = cells * S;
            var px = new uint[n * img.H];
            for (var y = 0; y < img.H; y++) Array.Copy(img.Px, y * img.W + o, px, y * n, n);
            return new PixelImage(n, img.H, px);
        }
    }
}
