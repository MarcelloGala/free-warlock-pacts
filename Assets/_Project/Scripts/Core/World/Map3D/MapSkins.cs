using System;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// Le trame del plastico, disegnate dal codice con pochi colori per materiale. Tutto ha lo stesso pixel: 24 per unità, terreno e case.
    /// </summary>
    public static class MapSkins
    {
        public const int PerUnit = 24;

        // Cinque toni per materiale, dal più scuro.
        internal static readonly uint[] Grass = { 0x34521f, 0x40642a, 0x4d7631, 0x5b8839, 0x6f9c45 }, Dry = { 0x5d5a2a, 0x737036, 0x8a8543, 0xa09a52, 0xb5ae66 }, Sand = { 0x8a6a40, 0xa3814f, 0xba9860, 0xcdae75, 0xdcc28c },
            Path = { 0x5e4229, 0x75553a, 0x8a694a, 0xa17f5b, 0xb8976e }, Jungle = { 0x1f4a24, 0x28592a, 0x336a30, 0x427c38, 0x579044 }, Pine = { 0x2e4a34, 0x3a5a3e, 0x486b49, 0x587c55, 0x6c8f64 },
            Tundra = { 0x59624f, 0x6d765f, 0x828a72, 0x979e87, 0xafb49f }, Snow = { 0x9fb0c6, 0xb4c3d6, 0xc7d4e3, 0xd9e3ee, 0xebf1f7 }, Marsh = { 0x2c3f32, 0x384e3a, 0x465d43, 0x566c4c, 0x6b7e58 },
            Blight = { 0x2e2436, 0x3d3046, 0x4c3e55, 0x5d4d64, 0x725f76 };
        private static readonly uint[] Rock = { 0x2c2830, 0x3d3840, 0x544c50, 0x6d625f, 0x8a7b70 }, Stone = { 0x35313a, 0x4b454d, 0x645c61, 0x7f7573, 0x9c9088 }, Wood = { 0x2f1d14, 0x4a2f1e, 0x66452b, 0x836039 },
            Plaster = { 0x7d6446, 0x957a57, 0xab906a, 0xbfa67f, 0xcdb791 }, Thatch = { 0x54391f, 0x7a5730, 0xa07a42, 0xc09a57, 0xd9b873 }, Tiles = { 0x4a1a1a, 0x6a2521, 0x8a332a, 0xa64736, 0xbd6147 },
            Canvas = { 0x6d6048, 0x8a7a5c, 0xa5946f, 0xbfae86 };

        internal static uint Pick(uint[] tones, float k) => tones[Math.Max(0, Math.Min(tones.Length - 1, (int)Math.Floor(k * tones.Length)))];

        private static PixelImage Draw(int w, int h, Func<int, int, uint> color)
        {
            var img = new PixelImage(w, h);
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++) img.Px[y * w + x] = 0xff000000u | color(x, y);
            return img;
        }

        /// <summary>La trama di un materiale, che si ripete; null se è un colore solo.</summary>
        public static PixelImage Of(MapSkin skin)
        {
            switch (skin)
            {
                case MapSkin.Pietra: return Bricks(Stone);
                case MapSkin.Roccia: return Grain(Rock);
                case MapSkin.Legno: return Draw(64, 64, (x, y) => Pick(Wood, y % 8 == 7 ? 0 : 0.45f + MapLand.Hash(0, y >> 3) * 0.2f + MapLand.Noise(x / 9f, y * 1.3f) * 0.35f));
                case MapSkin.Intonaco: return Grain(Plaster);
                case MapSkin.Paglia: return Roof(Thatch);
                case MapSkin.Tegole: return Roof(Tiles);
                case MapSkin.Telo: return Grain(Canvas);
                case MapSkin.Fronde:
                    return Draw(64, 64, (x, y) =>
                    {
                        var v = new[] { 90u, 145u, 200u, 250u }[Math.Min(3, (int)((MapLand.Noise(x / 3f, y / 3f) * 0.6f + MapLand.Hash(x >> 1, y >> 1) * 0.45f) * 4))];
                        return v << 16 | v << 8 | v;
                    });
                default: return null;
            }
        }

        private static PixelImage Grain(uint[] tones) =>
            Draw(64, 64, (x, y) => Pick(tones, 0.3f + MapLand.Noise(x / 9f, y / 7f) * 0.35f + MapLand.Hash(x >> 1, y >> 1) * 0.35f));

        private static PixelImage Bricks(uint[] tones) => Draw(64, 64, (x, y) =>
        {
            int row = y >> 3, at = x + (row & 1) * 8;
            if ((y & 7) == 7 || at % 16 == 15) return Pick(tones, 0.07f);
            return Pick(tones, 0.42f + MapLand.Hash(at / 16 % 4, row) * 0.3f + MapLand.Hash(x >> 1, y >> 1) * 0.12f);
        });

        private static PixelImage Roof(uint[] tones) => Draw(64, 64, (x, y) =>
        {
            var q = y + MapLand.Hash(x >> 1, 5) * 4;
            var row = (int)(q / 8);
            var f = q % 8 / 8;
            return Pick(tones, f > 0.86f ? 0.04f : 0.75f - f * 0.5f + MapLand.Hash(x, row * 7) * 0.28f);
        });

        /// <summary>La parete di roccia che spunta dove il terreno è ripido (128 × 96, si ripete).</summary>
        public static PixelImage Cliff() => Draw(128, 96, (x, y) =>
        {
            float calm = Math.Min(1, Math.Min(x, 127 - x) / 20f), w = y + MapLand.Noise(x / 18f, y / 26f) * 16 * calm;
            float strata = MapLand.Noise(3.3f, w / 5) * 0.35f + MapLand.Noise(x / 26f, w / 3.2f) * 0.3f, crack = Math.Abs(MapLand.Noise(x / 9f, y / 22f + 9) - 0.5f);
            var k = 0.12f + strata + MapLand.Noise(x / 5f, y / 4f) * 0.25f + MapLand.Hash(x >> 1, y >> 1) * 0.14f;
            if (crack < 0.022f) k = 0.04f;
            else if (crack < 0.05f) k += 0.14f;
            return Pick(Rock, k);
        });
    }
}
