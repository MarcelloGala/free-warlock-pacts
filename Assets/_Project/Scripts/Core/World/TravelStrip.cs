using System;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// La scena di viaggio: il pezzo di mappa vero tra due tappe, "srotolato" in una striscia orizzontale
    /// (la tappa di partenza a sinistra, quella d'arrivo a destra, il sentiero dritto nel mezzo), dipinto come la mappa da vicino.
    /// Così il bioma, i fiumi, i boschi e i confini che la compagnia attraversa sono quelli della mappa, e la fila cammina sempre verso destra.
    /// </summary>
    public sealed class TravelStrip
    {
        /// <summary>Celle di striscia sopra e sotto il sentiero, in tutto.</summary>
        public const int Rows = 12;
        /// <summary>Celle di striscia prima della partenza e dopo l'arrivo: la scena si vede anche alle tappe.</summary>
        public const int Margin = 24;

        public PixelImage Image { get; private set; }
        /// <summary>Gli oggetti più in basso del sentiero, su fondo trasparente: vanno disegnati sopra i personaggi.</summary>
        public PixelImage Front { get; private set; }
        /// <summary>Lunghezza del tratto tra le due tappe, in celle.</summary>
        public float Length { get; private set; }
        public int Cols { get; private set; }
        /// <summary>Riga (in celle, frazionaria) del sentiero.</summary>
        public static float PathRow => Rows / 2f;

        /// <summary>Colonna della striscia (in celle) per un punto della mappa (in celle): quanto è avanti sul tratto.</summary>
        public float ColumnOf(float x, float y)
        {
            var dx = _bx - _ax;
            var dy = _by - _ay;
            var t = Length > 0 ? ((x - _ax) * dx + (y - _ay) * dy) / (Length * Length) : 0f;
            return Margin + Math.Max(0f, Math.Min(1f, t)) * Length;
        }

        private float _ax, _ay, _bx, _by;

        /// <summary>Dove cade nella striscia (colonna, riga in celle) un punto della mappa (in celle).</summary>
        public (float u, float v) ToStrip(float x, float y)
        {
            float dx = 1f, dy = 0f;
            if (Length > 0.01f) { dx = (_bx - _ax) / Length; dy = (_by - _ay) / Length; }
            float rx = x - _ax, ry = y - _ay;
            return (Margin + rx * dx + ry * dy, PathRow + rx * -dy + ry * dx);
        }

        /// <summary>
        /// Costruisce la striscia da (ax, ay) a (bx, by), in celle della griglia di <paramref name="world"/>.
        /// Deterministica: lo stesso tratto dà sempre la stessa immagine.
        /// </summary>
        public static TravelStrip Build(DetailWorld world, float ax, float ay, float bx, float by)
        {
            var src = world.Grid;
            var len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            float dx = 1f, dy = 0f;
            if (len > 0.01f) { dx = (bx - ax) / len; dy = (by - ay) / len; }
            // normale: con il viaggio verso est, la riga 0 della striscia è a nord
            float nx = -dy, ny = dx;
            var cols = (int)Math.Ceiling(len) + Margin * 2;
            var g = new WorldGrid(cols, Rows)
            {
                SeaLevel = src.SeaLevel, HillLevel = src.HillLevel, HighLevel = src.HighLevel,
                MountainLevel = src.MountainLevel, SnowLevel = src.SnowLevel
            };
            g.Biomes.AddRange(src.Biomes);
            var province = new short[cols * Rows];
            var srcProvince = src.Province;

            // Punto della mappa per il centro della cella (u, v) della striscia.
            (float x, float y) At(float u, float v)
            {
                var a = u - Margin;
                var b = v - PathRow;
                return (ax + a * dx + b * nx, ay + a * dy + b * ny);
            }

            for (var v = 0; v < Rows; v++)
            for (var u = 0; u < cols; u++)
            {
                var (x, y) = At(u + 0.5f, v + 0.5f);
                int sx = (int)Math.Floor(x), sy = (int)Math.Floor(y);
                var i = v * cols + u;
                if (!src.In(sx, sy))
                {
                    g.Height[i] = 0;
                    province[i] = -1;
                    continue;
                }
                var j = sy * src.W + sx;
                g.Height[i] = src.Height[j];
                g.Biome[i] = src.Biome[j];
                g.Kingdom[i] = src.Kingdom[j];
                g.River[i] = src.River[j];
                province[i] = srcProvince != null ? srcProvince[j] : (short)-1;
            }
            g.SetProvinces(province);

            // Dalla mappa alla striscia (inverso di At).
            (float u, float v) ToStrip(float x, float y)
            {
                var rx = x - ax;
                var ry = y - ay;
                return (Margin + rx * dx + ry * dy, PathRow + rx * nx + ry * ny);
            }

            var w = new DetailWorld(g, world.Objects);
            // Il tratto percorso: dritto, lungo il centro. Prima e dopo prosegue dritto (la scena continua oltre le tappe).
            w.Paths.Add((0f, PathRow, cols, PathRow));
            // Gli altri sentieri che incrociano la striscia (bivi alle tappe).
            foreach (var (x0, y0, x1, y1) in world.Paths)
            {
                var (u0, v0) = ToStrip(x0, y0);
                var (u1, v1) = ToStrip(x1, y1);
                if (Math.Max(v0, v1) < -2 || Math.Min(v0, v1) > Rows + 2 || Math.Max(u0, u1) < -2 || Math.Min(u0, u1) > cols + 2) continue;
                if (Math.Abs(v0 - PathRow) < 1.5f && Math.Abs(v1 - PathRow) < 1.5f) continue; // è il tratto stesso, o la sua continuazione dritta
                w.Paths.Add((u0, v0, u1, v1));
            }
            foreach (var (sx, sy, type) in world.Sites)
            {
                var (u, v) = ToStrip(sx + 0.5f, sy + 0.5f);
                if (u < -16 || u > cols + 16 || v < -16 || v > Rows + 16) continue;
                w.Sites.Add(((int)Math.Floor(u), (int)Math.Floor(v), type));
            }
            w.Build();
            // La fila cammina sul sentiero: lì e nella riga subito sotto non si mette niente, se no un albero la nasconde tutta.
            for (var v = (int)PathRow - 1; v <= (int)PathRow + 1; v++)
                for (var u = 0; u < cols; u++)
                    w.PathCell[v * cols + u] = 0;

            var front = new PixelImage(cols * DetailPainter.Scale, Rows * DetailPainter.Scale, new uint[cols * DetailPainter.Scale * Rows * DetailPainter.Scale]);
            // I piedi della fila stanno sul sentiero (fino a un terzo di cella sotto): ciò che poggia più in basso sta davanti.
            var frontFrom = (int)((PathRow + 0.35f) * DetailPainter.Scale);
            return new TravelStrip
            {
                Image = DetailPainter.Paint(w, null, 0, 0, cols, Rows, front, frontFrom),
                Front = front,
                Length = len,
                Cols = cols,
                _ax = ax, _ay = ay, _bx = bx, _by = by
            };
        }
    }
}
