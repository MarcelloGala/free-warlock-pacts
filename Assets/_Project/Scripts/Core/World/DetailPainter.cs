using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// Quello che serve alla mappa dettagliata oltre alla griglia: luoghi, sentieri e gli oggetti PixelLab "da vicino"
    /// (Resources/Map/vicino). Le distanze da sentieri e luoghi si calcolano una volta per tutta la mappa.
    /// </summary>
    public sealed class DetailWorld
    {
        public readonly WorldGrid Grid;
        public readonly List<(int x, int y, string type)> Sites = new List<(int, int, string)>();
        /// <summary>Sentieri di terra (le rotte per mare no), in celle.</summary>
        public readonly List<(float x0, float y0, float x1, float y1)> Paths = new List<(float, float, float, float)>();
        public readonly Dictionary<string, PixelImage> Objects;
        /// <summary>Riga più bassa non trasparente di ogni oggetto: lì l'oggetto tocca terra.</summary>
        public readonly Dictionary<string, int> Foot = new Dictionary<string, int>();
        /// <summary>Per cella: 0 sul sentiero, 1 a bordo sentiero, 255 lontano.</summary>
        public byte[] PathCell;
        /// <summary>Per cella: distanza (celle, max 15) dal luogo più vicino, e il suo tipo.</summary>
        public byte[] SiteDist;
        public string[] SiteType;

        public DetailWorld(WorldGrid g, IReadOnlyDictionary<string, PixelImage> objects)
        {
            Grid = g;
            Objects = new Dictionary<string, PixelImage>();
            if (objects != null)
                foreach (var kv in objects)
                {
                    if (kv.Value == null) continue;
                    Objects[kv.Key] = kv.Value;
                    var foot = kv.Value.H - 1;
                    for (var y = kv.Value.H - 1; y >= 0; y--)
                    {
                        var any = false;
                        for (var x = 0; x < kv.Value.W && !any; x++) any = (kv.Value.Px[y * kv.Value.W + x] >> 24) > 40;
                        if (any) { foot = y; break; }
                    }
                    Foot[kv.Key] = foot;
                }
        }

        /// <summary>Da chiamare dopo aver riempito Sites e Paths.</summary>
        public DetailWorld Build()
        {
            var g = Grid;
            PathCell = new byte[g.W * g.H];
            for (var i = 0; i < PathCell.Length; i++) PathCell[i] = 255;
            foreach (var (x0, y0, x1, y1) in Paths)
            {
                int ax = (int)Math.Floor(Math.Min(x0, x1)) - 3, bx = (int)Math.Ceiling(Math.Max(x0, x1)) + 3;
                int ay = (int)Math.Floor(Math.Min(y0, y1)) - 3, by = (int)Math.Ceiling(Math.Max(y0, y1)) + 3;
                for (var y = Math.Max(0, ay); y <= Math.Min(g.H - 1, by); y++)
                for (var x = Math.Max(0, ax); x <= Math.Min(g.W - 1, bx); x++)
                {
                    var d = SegmentDistance(x + 0.5f, y + 0.5f, x0, y0, x1, y1);
                    var v = d < 0.9f ? (byte)0 : d < 1.9f ? (byte)1 : (byte)255;
                    if (v < PathCell[y * g.W + x]) PathCell[y * g.W + x] = v;
                }
            }
            SiteDist = new byte[g.W * g.H];
            SiteType = new string[g.W * g.H];
            for (var i = 0; i < SiteDist.Length; i++) SiteDist[i] = 15;
            foreach (var (sx, sy, type) in Sites)
                for (var y = Math.Max(0, sy - 15); y <= Math.Min(g.H - 1, sy + 15); y++)
                for (var x = Math.Max(0, sx - 15); x <= Math.Min(g.W - 1, sx + 15); x++)
                {
                    var d = (byte)Math.Min(15, (int)Math.Round(Math.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy))));
                    if (d < SiteDist[y * g.W + x]) { SiteDist[y * g.W + x] = d; SiteType[y * g.W + x] = type; }
                }
            return this;
        }

        public static float SegmentDistance(float px, float py, float x0, float y0, float x1, float y1)
        {
            float dx = x1 - x0, dy = y1 - y0;
            var l2 = dx * dx + dy * dy;
            var t = l2 <= 0 ? 0 : Math.Max(0, Math.Min(1, ((px - x0) * dx + (py - y0) * dy) / l2));
            float qx = x0 + t * dx - px, qy = y0 + t * dy - py;
            return (float)Math.Sqrt(qx * qx + qy * qy);
        }
    }

    /// <summary>
    /// La mappa dettagliata da vicino: il terreno di <see cref="HdTerrainPainter"/> a <see cref="Scale"/> pixel per cella,
    /// i sentieri di terra disegnati nel terreno e gli oggetti PixelLab "da vicino" disposti per fare da bordo ai sentieri
    /// e da confine tra le zone: boschi fitti, montagne grandi, cespugli, rocce, staccionate e muretti vicino ai paesi.
    /// </summary>
    public static class DetailPainter
    {
        public const int Scale = 24;
        private const uint Dirt = 0x8a6c46, DirtDark = 0x6a5034, DirtLight = 0xa4845a;

        private static readonly string[] Broadleaf = { "latifoglia_1", "latifoglia_2", "latifoglia_3", "latifoglia_4", "betulla_1", "latifoglia_1", "latifoglia_2", "betulla_2" };
        private static readonly string[] BigBroadleaf = { "quercia_1", "quercia_2" };
        private static readonly string[] Conifer = { "conifera_1", "conifera_2", "conifera_3", "conifera_4" };
        private static readonly string[] SnowConifer = { "abete_neve_1", "abete_neve_2" };
        private static readonly string[] Jungle = { "giungla_1", "giungla_2", "giungla_3", "palma_1" };
        private static readonly string[] Dead = { "morto_1", "morto_2" };
        private static readonly string[] Swamp = { "salice_1", "mangrovia_1", "morto_1" };
        private static readonly string[] Mountains = { "montagna_1", "montagna_3" };
        private static readonly string[] SnowMountains = { "montagna_neve_1", "montagna_neve_2" };
        private static readonly string[] GreenBush = { "cespuglio_1", "cespuglio_2", "cespuglio_3", "cespuglio_fiori_1", "cespuglio_fiori_2", "felci_1" };
        private static readonly string[] DryBush = { "cespuglio_secco_1", "cespuglio_secco_2", "sassi_1", "sassi_2", "masso_1" };
        private static readonly string[] Rocks = { "masso_1", "masso_2", "masso_3", "sassi_1", "sassi_2" };
        private static readonly string[] Fences = { "staccionata_1", "staccionata_2", "staccionata_1" };
        private static readonly HashSet<string> Towns = new HashSet<string> { "villaggio", "citta", "capitale", "castello", "porto" };

        /// <summary>Dipinge il rettangolo di celle (cx0, cy0, cw, ch) della mappa dettagliata. <paramref name="farDecor"/> serve solo se mancano gli oggetti da vicino.</summary>
        public static PixelImage Paint(DetailWorld w, IReadOnlyDictionary<string, PixelImage> farDecor, int cx0, int cy0, int cw, int ch)
            => Paint(w, farDecor, cx0, cy0, cw, ch, null, int.MaxValue);

        /// <summary>
        /// Come sopra, ma gli oggetti con la base più in basso di <paramref name="frontFrom"/> (pixel dell'immagine) vanno in
        /// <paramref name="front"/> (stessa misura, trasparente): uno strato da disegnare sopra i personaggi, che così passano dietro.
        /// </summary>
        public static PixelImage Paint(DetailWorld w, IReadOnlyDictionary<string, PixelImage> farDecor, int cx0, int cy0, int cw, int ch, PixelImage front, int frontFrom)
            => Paint(w, farDecor, cx0, cy0, cw, ch, front, (x, y) => y >= frontFrom);

        /// <summary>Come sopra, con la regola per lo strato davanti data dal punto di base dell'oggetto (pixel dell'immagine).</summary>
        public static PixelImage Paint(DetailWorld w, IReadOnlyDictionary<string, PixelImage> farDecor, int cx0, int cy0, int cw, int ch, PixelImage front, Func<int, int, bool> inFront)
        {
            var g = w.Grid;
            var near = w.Objects.Count > 0;
            var img = HdTerrainPainter.Paint(g, near ? null : farDecor, cx0, cy0, cw, ch, Scale);
            PaintPaths(w, img, cx0, cy0, cw, ch);
            if (near) PlaceObjects(w, img, cx0, cy0, cw, ch, front, inFront);
            return img;
        }

        private static bool LandAt(WorldGrid g, int cx, int cy) => g.In(cx, cy) && g.IsLand(cy * g.W + cx);

        private static void PaintPaths(DetailWorld w, PixelImage img, int cx0, int cy0, int cw, int ch)
        {
            var g = w.Grid;
            const int S = Scale;
            float bx0 = cx0 - 2, by0 = cy0 - 2, bx1 = cx0 + cw + 2, by1 = cy0 + ch + 2;
            foreach (var (x0, y0, x1, y1) in w.Paths)
            {
                if (Math.Max(x0, x1) < bx0 || Math.Min(x0, x1) > bx1 || Math.Max(y0, y1) < by0 || Math.Min(y0, y1) > by1) continue;
                var len = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) * S;
                if (len < 1) continue;
                // perpendicolare, per far serpeggiare il sentiero (stessa curva in tutti i riquadri: dipende solo dal segmento)
                double nx = -(y1 - y0) * S / len, ny = (x1 - x0) * S / len;
                var salt = (int)(x0 * 13 + y0 * 7 + x1 * 3 + y1 * 5);
                var steps = (int)(len / 1.5);
                for (var k = 0; k <= steps; k++)
                {
                    var t = (double)k / steps;
                    var bend = (HdTerrainPainter.Noise(t * len, 0, 1 / 60.0, salt) - 0.5) * 2 * S * 0.35 * Math.Sin(t * Math.PI);
                    var px = (x0 + (x1 - x0) * t) * S + nx * bend - cx0 * S;
                    var py = (y0 + (y1 - y0) * t) * S + ny * bend - cy0 * S;
                    Stamp(g, img, cx0, cy0, (int)px, (int)py);
                }
            }
        }

        private static void Stamp(WorldGrid g, PixelImage img, int cx0, int cy0, int px, int py)
        {
            const int S = Scale;
            for (var oy = -5; oy <= 5; oy++)
            for (var ox = -5; ox <= 5; ox++)
            {
                int x = px + ox, y = py + oy;
                if (x < 0 || y < 0 || x >= img.W || y >= img.H) continue;
                var d2 = ox * ox + oy * oy;
                if (d2 > 28) continue;
                int ax = x + cx0 * S, ay = y + cy0 * S;
                if (!LandAt(g, Math.Max(0, ax / S), Math.Max(0, ay / S))) continue;
                var i = y * img.W + x;
                var cur = img.Px[i];
                if (d2 > 16)
                {
                    // bordo: scurisce l'erba, non il sentiero già disegnato
                    if ((cur & 0xffffff) != Dirt && (cur & 0xffffff) != DirtLight) img.Px[i] = 0xff000000u | DirtDark;
                }
                else
                {
                    var r = WorldGrid.Rand(ax, ay, 97);
                    img.Px[i] = 0xff000000u | (r < 0.12 ? DirtLight : r < 0.2 ? DirtDark : Dirt);
                }
            }
        }

        private static void PlaceObjects(DetailWorld w, PixelImage img, int cx0, int cy0, int cw, int ch, PixelImage front, Func<int, int, bool> inFront)
        {
            var g = w.Grid;
            const int S = Scale;
            const int M = 9; // margine in celle: le montagne grandi sporgono fino a 8 celle
            var items = new List<(int by, int bx, string name)>();
            for (var y = Math.Max(0, cy0 - 2); y < Math.Min(g.H, cy0 + ch + M); y++)
            for (var x = Math.Max(0, cx0 - M); x < Math.Min(g.W, cx0 + cw + M); x++)
            {
                var name = Choose(w, x, y);
                if (name == null || !w.Objects.ContainsKey(name)) continue;
                var jx = (int)(WorldGrid.Hash(x, y, 121) % 13) - 6;
                var jy = (int)(WorldGrid.Hash(x, y, 122) % 9) - 4;
                items.Add((y * S + S - 4 + jy, x * S + S / 2 + jx, name));
            }
            items.Sort((a, b) => a.by != b.by ? a.by.CompareTo(b.by) : a.bx.CompareTo(b.bx));
            foreach (var (by, bx, name) in items)
            {
                var sp = w.Objects[name];
                var foot = w.Foot.TryGetValue(name, out var f) ? f : sp.H - 1;
                var baseY = by - cy0 * S;
                if (front != null && inFront(bx - cx0 * S, baseY)) Blit(front, sp, bx - cx0 * S - sp.W / 2, baseY - foot);
                else Blit(img, sp, bx - cx0 * S - sp.W / 2, baseY - foot);
            }
        }

        /// <summary>Che oggetto va nella cella (x, y), se ne va uno. Deterministico: dipende solo dalla cella.</summary>
        private static string Choose(DetailWorld w, int x, int y)
        {
            var g = w.Grid;
            var i = y * g.W + x;
            if (!g.IsLand(i) || g.River[i] != 0 || TerrainPainter.IsCoast(g, x, y)) return null;
            var siteD = w.SiteDist[i];
            if (siteD <= 1) return null; // l'icona del luogo resta libera
            var path = w.PathCell[i];
            if (path == 0) return null; // sul sentiero non cresce nulla
            var b = g.BiomeAt(i);
            var id = b.Id;
            var trees = b.Trees ?? "";
            var hv = g.Height[i];
            var r = WorldGrid.Rand(x, y, 123);
            var h = WorldGrid.Hash(x, y, 124);
            var snowy = hv >= g.SnowLevel || id == "ghiacciaio" || id == "tundra";

            // montagne: grandi e rade, a griglia sfalsata
            if (hv >= g.MountainLevel)
            {
                if (x % 5 == (y / 4 % 2) * 2 && y % 4 == 0) return (snowy ? SnowMountains : Mountains)[h % 2];
                return r < 0.12 ? Rocks[h % Rocks.Length] : null;
            }
            if (hv >= g.HillLevel && x % 6 == 0 && y % 5 == 0 && r < 0.4 && (id == "deserto" || id == "brulla" || id == "savana"))
                return "collina_roccia_2";

            var townNear = siteD <= 5 && w.SiteType[i] != null && Towns.Contains(w.SiteType[i]);
            // bordo sentiero: staccionate e muretti vicino ai paesi, cartelli all'uscita, cespugli o alberi altrove
            if (path == 1)
            {
                if ((x + y) % 2 != 0 || r > 0.7) return null;
                if (siteD == 3 && r < 0.12) return w.SiteType[i] == "capitale" || w.SiteType[i] == "citta" ? "lanterna_1" : "cartello_1";
                if (townNear) return Fences[h % Fences.Length];
                if (trees != "" && trees != "morto") return TreeFor(trees, id, snowy, h, r);
                return Dry(id) ? DryBush[h % DryBush.Length] : GreenBush[h % GreenBush.Length];
            }

            // confini tra zone: file di oggetti lungo il bordo della provincia (cippi e muretti tra regni)
            if (IsBorder(g, x, y, out var kingdomBorder) && r < (trees != "" ? 0.75 : 0.4))
            {
                if (kingdomBorder && h % 3 == 0) return "cippo_1";
                if (trees != "") return TreeFor(trees, id, snowy, h, r);
                return Dry(id) ? Rocks[h % Rocks.Length] : GreenBush[h % GreenBush.Length];
            }

            // campi attorno ai paesi: poco o niente
            if (townNear && siteD <= 3) return r < 0.05 ? GreenBush[h % GreenBush.Length] : null;

            // boschi: fitti
            if (trees != "")
            {
                var density = trees == "morto" ? 0.25 : id == "boscaglia" || id == "savana" ? 0.35 : 0.8;
                if (r < density) return TreeFor(trees, id, snowy, h, r);
                return r < density + 0.08 ? (Dry(id) ? DryBush : GreenBush)[h % 5] : null;
            }
            switch (id)
            {
                case "palude": return r < 0.22 ? (h % 3 == 0 ? Swamp[h % Swamp.Length] : h % 2 == 0 ? "canne_1" : "canne_2") : null;
                case "deserto": return r < 0.035 ? (h % 3 == 0 ? "roccia_sabbia_1" : h % 2 == 0 ? "cactus_1" : "cactus_2") : r < 0.05 ? "sassi_2" : null;
                case "corrotta": return r < 0.15 ? (h % 2 == 0 ? "morto_3" : "morto_2") : null;
                case "ghiacciaio": return r < 0.03 ? "masso_1" : null;
            }
            if (r < 0.05) return Dry(id) ? DryBush[h % DryBush.Length] : GreenBush[h % GreenBush.Length];
            if (r < 0.058) return Rocks[h % Rocks.Length];
            if (r < 0.08 && !Dry(id)) return h % 2 == 0 ? "tronco_1" : "ceppo_1";
            return null;
        }

        private static bool Dry(string id) => id == "deserto" || id == "brulla" || id == "savana" || id == "tundra";

        private static string TreeFor(string trees, string id, bool snowy, uint h, double r)
        {
            if (id == "palude") return Swamp[h % Swamp.Length];
            if (id == "corrotta") return h % 2 == 0 ? "morto_3" : "morto_1";
            switch (trees)
            {
                case "conifera": return snowy ? SnowConifer[h % 2] : Conifer[h % Conifer.Length];
                case "giungla": return Jungle[h % Jungle.Length];
                case "morto": return Dead[h % Dead.Length];
                default: return r < 0.08 ? BigBroadleaf[h % 2] : Broadleaf[h % Broadleaf.Length];
            }
        }

        private static bool IsBorder(WorldGrid g, int x, int y, out bool kingdom)
        {
            kingdom = false;
            var p = g.Province;
            if (p == null) return false;
            var i = y * g.W + x;
            var border = false;
            foreach (var (dx, dy) in new[] { (1, 0), (0, 1) })
            {
                int nx = x + dx, ny = y + dy;
                if (!g.In(nx, ny)) continue;
                var j = ny * g.W + nx;
                if (!g.IsLand(j) || p[j] == p[i]) continue;
                border = true;
                if (g.Kingdom[j] != g.Kingdom[i]) kingdom = true;
            }
            return border;
        }

        private static void Blit(PixelImage dst, PixelImage src, int ox, int oy)
        {
            for (var y = 0; y < src.H; y++)
            {
                var dy = oy + y;
                if (dy < 0 || dy >= dst.H) continue;
                for (var x = 0; x < src.W; x++)
                {
                    var dx = ox + x;
                    if (dx < 0 || dx >= dst.W) continue;
                    var s = src.Px[y * src.W + x];
                    var a = s >> 24;
                    if (a == 0) continue;
                    var i = dy * dst.W + dx;
                    if (a == 255) { dst.Px[i] = s; continue; }
                    var d = dst.Px[i];
                    if (d >> 24 == 0) { dst.Px[i] = s; continue; } // strato trasparente: si copia com'è
                    uint Ch(int sh) => (((s >> sh) & 0xff) * a + ((d >> sh) & 0xff) * (255 - a)) / 255;
                    dst.Px[i] = 0xff000000u | Ch(16) << 16 | Ch(8) << 8 | Ch(0);
                }
            }
        }
    }
}
