using System;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// Lo sfondo della scena di battaglia: il paesaggio del posto (bioma e quota della cella della mappa) dipinto come la mappa
    /// da vicino, con il campo di battaglia a rombo lasciato libero. Gli oggetti oltre i lati bassi del rombo vanno nello strato
    /// davanti (coprono chi è sul bordo del campo), quelli oltre i lati alti restano dietro.
    /// Il rombo è quello del palco: centro in alto a 0,22 dell'altezza, mezza larghezza 0,46, mezza altezza 0,36.
    /// </summary>
    public sealed class BattleBackdrop
    {
        public const int Rows = 12;
        public const float TopY = 0.22f, HalfW = 0.46f, HalfH = 0.36f;

        public PixelImage Image { get; private set; }
        public PixelImage Front { get; private set; }
        public int Cols { get; private set; }

        /// <summary>Coordinate del rombo (0..1, 0..1) per un punto dell'immagine in frazioni (fx, fy); fuori dal campo se una delle due esce da 0..1.</summary>
        public static (float gx, float gy) Grid(float fx, float fy)
        {
            var a = (fx - 0.5f) / HalfW;      // gx - gy
            var b = (fy - TopY) / HalfH;      // gx + gy
            return ((a + b) / 2f, (b - a) / 2f);
        }

        /// <param name="aspect">Larghezza / altezza del palco: la larghezza in celle si adatta, così il rombo combacia.</param>
        public static BattleBackdrop Build(DetailWorld world, int cellX, int cellY, float aspect)
        {
            var src = world.Grid;
            var cols = Math.Max(Rows, (int)Math.Round(Rows * aspect));
            var g = new WorldGrid(cols, Rows)
            {
                SeaLevel = src.SeaLevel, HillLevel = src.HillLevel, HighLevel = src.HighLevel,
                MountainLevel = src.MountainLevel, SnowLevel = src.SnowLevel
            };
            g.Biomes.AddRange(src.Biomes);
            cellX = Math.Max(0, Math.Min(src.W - 1, cellX));
            cellY = Math.Max(0, Math.Min(src.H - 1, cellY));
            var j = cellY * src.W + cellX;
            // In mare (battaglia su una nave o sulla costa) si combatte sulla terra più vicina: la quota minima è quella di terra.
            var height = Math.Max(src.Height[j], (byte)(src.SeaLevel + 2));
            for (var i = 0; i < cols * Rows; i++)
            {
                g.Height[i] = height;
                g.Biome[i] = src.Biome[j];
                g.Kingdom[i] = src.Kingdom[j];
            }
            g.SetProvinces(new short[cols * Rows]);

            var w = new DetailWorld(g, world.Objects).Build();
            // Il campo (con mezza cella di margine) resta libero.
            for (var y = 0; y < Rows; y++)
            for (var x = 0; x < cols; x++)
            {
                var free = false;
                for (var k = 0; k < 4 && !free; k++)
                {
                    var (gx, gy) = Grid((x + (k % 2)) / (float)cols, (y + (k / 2)) / (float)Rows);
                    free = gx > -0.1f && gy > -0.1f && gx < 1.22f && gy < 1.22f; // più spazio davanti: gli alberi lì coprirebbero il bordo del campo
                }
                if (free) w.PathCell[y * cols + x] = 0;
            }

            int pw = cols * DetailPainter.Scale, ph = Rows * DetailPainter.Scale;
            var front = new PixelImage(pw, ph, new uint[pw * ph]);
            var img = DetailPainter.Paint(w, null, 0, 0, cols, Rows, front, (px, py) =>
            {
                var (gx, gy) = Grid(px / (float)pw, py / (float)ph);
                return gx + gy > 1f; // oltre i lati bassi del rombo
            });
            return new BattleBackdrop { Image = img, Front = front, Cols = cols };
        }
    }
}
