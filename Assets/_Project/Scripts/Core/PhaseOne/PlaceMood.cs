using System;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Luce e aria di un luogo: sole, cielo, foschia e colori finali. I numeri sono quelli della demo HTML, già in colori lineari
    /// moltiplicati per la forza; a Gormash e nelle case cambiano con l'ora.
    /// </summary>
    public sealed class PlaceMood
    {
        /// <summary>L'esposizione dei luoghi al chiuso della demo: su questa è tarata la forza delle luci in Unity.</summary>
        public const float BaseExposure = 1.25f;

        /// <summary>Da dove arriva la luce grande (x, y in alto, d verso chi guarda).</summary>
        public Spot3 Sun;
        public float[] SunColor, Sky, Soil, Fog, Background;
        /// <summary>Quanto è fitta la foschia (cresce col quadrato della distanza).</summary>
        public float FogDensity;
        public float Exposure = BaseExposure;
        /// <summary>Tinta delle ombre e delle luci nell'immagine finita.</summary>
        public float[] Shade = { 0.92f, 0.9f, 1.15f }, Bright = { 1.04f, 1, 0.96f };
        public bool Shadows = true;
        /// <summary>0 = giorno pieno, 1 = notte: accende finestre, lanterne e bracieri.</summary>
        public float Night = 1;
        /// <summary>Colori che cambiano con l'ora: vetri di fuori, finestra della locanda, acqua, pulviscolo.</summary>
        public float[] Glass, Window, Water, Dust;

        /// <summary>L'aria di un luogo. <paramref name="hour"/> vale per Gormash e i suoi interni, <paramref name="evening"/> per la strada.</summary>
        public static PlaceMood For(string place, float hour, bool evening)
        {
            switch (place)
            {
                case "cripta":
                    return new PlaceMood
                    {
                        Sun = new Spot3(-7, 12, 6), SunColor = Rgb(0xa99aff, 1.7f), Sky = Rgb(0x8c86c8, 1.15f), Soil = Rgb(0x2a2036, 1.15f),
                        Background = Rgb(0x07050d), Fog = Rgb(0x140d26), FogDensity = 0.022f
                    };
                case "strada":
                    // Prima dell'alba, nel fitto: si vede quello che arriva a illuminare il fuoco, e poco altro.
                    if (evening && hour < 8)
                        return new PlaceMood
                        {
                            Sun = new Spot3(-9, 15, 8), SunColor = Rgb(0x7088c8, 0.16f), Sky = Rgb(0x46588c, 0.2f), Soil = Rgb(0x1c1a28, 0.2f),
                            Background = Rgb(0x05070d), Fog = Rgb(0x05070d), FogDensity = 0.075f
                        };
                    return evening
                        ? new PlaceMood
                        {
                            Sun = new Spot3(-9, 15, 8), SunColor = Rgb(0x8ea4ff, 1), Sky = Rgb(0x5a6cb4, 0.85f), Soil = Rgb(0x2c2a40, 0.85f),
                            Background = Rgb(0x1a2148), Fog = Rgb(0x1a2148), FogDensity = 0.016f
                        }
                        : new PlaceMood
                        {
                            Sun = new Spot3(-9, 15, 8), SunColor = Rgb(0xffe6c0, 3.4f), Sky = Rgb(0xb9d0f0, 1.5f), Soil = Rgb(0x7d7048, 1.5f),
                            Background = Rgb(0x9fb39a), Fog = Rgb(0x9fb39a), FogDensity = 0.016f
                        };
                case "bosco":
                    // Di "sera" è il bosco che Fosco si ricorda in sogno.
                    if (evening)
                        return new PlaceMood
                        {
                            Sun = new Spot3(-8, 14, 9), SunColor = Rgb(0xb79cff, 1.9f), Sky = Rgb(0x7a68c0, 1.3f), Soil = Rgb(0x3a2a58, 1.3f),
                            Background = Rgb(0x1c1236), Fog = Rgb(0x1c1236), FogDensity = 0.03f
                        };
                    return new PlaceMood
                    {
                        Sun = new Spot3(-8, 14, 9), SunColor = Rgb(0xf4e4b4, 2.5f), Sky = Rgb(0x9cc4c8, 1.35f), Soil = Rgb(0x4c5a3a, 1.35f),
                        Background = Rgb(0x5f7a72), Fog = Rgb(0x5f7a72), FogDensity = 0.024f
                    };
                case "pascoli":
                    // Il tramonto è quello in cui arriva il bracconiere.
                    if (evening)
                        return new PlaceMood
                        {
                            Sun = new Spot3(-13, 7, 7), SunColor = Rgb(0xffa868, 3.4f), Sky = Rgb(0xa294d4, 1.5f), Soil = Rgb(0x6e5a54, 1.5f),
                            Background = Rgb(0xd08a72), Fog = Rgb(0xd08a72), FogDensity = 0.015f
                        };
                    return new PlaceMood
                    {
                        Sun = new Spot3(-8, 15, 8), SunColor = Rgb(0xfff0d0, 3.3f), Sky = Rgb(0xb4d4f4, 1.5f), Soil = Rgb(0x7a7c4c, 1.5f),
                        Background = Rgb(0xa8c4cc), Fog = Rgb(0xa8c4cc), FogDensity = 0.013f
                    };
                case "santuario":
                    // Si vede sempre di notte: la luna, e le candele di chi ci si nasconde.
                    return new PlaceMood
                    {
                        Sun = new Spot3(-8, 14, 7), SunColor = Rgb(0x9ab4ff, 1.5f), Sky = Rgb(0x5a6cb4, 1), Soil = Rgb(0x2c2a40, 1),
                        Background = Rgb(0x141a3a), Fog = Rgb(0x141a3a), FogDensity = 0.018f
                    };
                case "sogno":
                    return new PlaceMood
                    {
                        Sun = new Spot3(-4, 9, 7), SunColor = Rgb(0xc9b0ff, 1.6f), Sky = Rgb(0x8a70d8, 1.1f), Soil = Rgb(0x1c1030, 1.1f),
                        Background = Rgb(0x0a0616), Fog = Rgb(0x130a28), FogDensity = 0.035f, Shadows = false
                    };
                case "porta":
                case "piazza":
                case "paesino":
                case "mura":
                case "gormash": return Outside(hour);
                case "trono":
                case "salone": return Inside(Outside(hour));
                default:
                    if (CityMap.IsCity(place)) return Outside(hour);
                    if (TownRooms.Find(place) != null) return Inside(Outside(hour));
                    throw new ArgumentException("Luogo sconosciuto: " + place);
            }
        }

        // ---------------------------------------------------------------- le ore

        private readonly struct Hour
        {
            public readonly float At, SunPower, SkyPower, Exposure, Night;
            public readonly Spot3 Sun, Shade, Bright;
            public readonly uint SunColor, Sky, Soil, Fog;

            public Hour(float at, Spot3 sun, uint sunColor, float sunPower, uint sky, uint soil, float skyPower, uint fog, float exposure, Spot3 shade, Spot3 bright, float night)
            {
                At = at;
                Sun = sun;
                SunColor = sunColor;
                SunPower = sunPower;
                Sky = sky;
                Soil = soil;
                SkyPower = skyPower;
                Fog = fog;
                Exposure = exposure;
                Shade = shade;
                Bright = bright;
                Night = night;
            }
        }

        private static readonly Hour[] Hours =
        {
            new Hour(7.5f, new Spot3(-13, 7, 6), 0xffc890, 3.1f, 0xb8c8ea, 0x7d7048, 1.35f, 0xdcc9b4, 0.95f, new Spot3(0.88f, 0.93f, 1.12f), new Spot3(1.07f, 1, 0.9f), 0.25f),
            new Hour(10, new Spot3(-10, 13, 8), 0xffe6c0, 3.8f, 0xb9d0f0, 0x7d7048, 1.6f, 0xc6cfc4, 0.86f, new Spot3(0.9f, 0.95f, 1.08f), new Spot3(1.04f, 1, 0.93f), 0),
            new Hour(14, new Spot3(5, 15, 9), 0xfff0d4, 3.9f, 0xb9d0f0, 0x7d7048, 1.65f, 0xc6cfc4, 0.84f, new Spot3(0.9f, 0.95f, 1.08f), new Spot3(1.03f, 1, 0.94f), 0),
            new Hour(17, new Spot3(12, 9, 7), 0xffc27c, 3.8f, 0xb4b8e0, 0x7d6448, 1.4f, 0xe0bd94, 0.88f, new Spot3(0.88f, 0.9f, 1.14f), new Spot3(1.1f, 1, 0.86f), 0.15f),
            new Hour(18.6f, new Spot3(14, 5.5f, 5), 0xff8c56, 3, 0x9a90cc, 0x5a4654, 1.2f, 0xc88a86, 0.95f, new Spot3(0.9f, 0.86f, 1.18f), new Spot3(1.1f, 0.97f, 0.88f), 0.6f),
            new Hour(19.8f, new Spot3(-9, 13, 8), 0x8ea4ff, 1.35f, 0x5a6cb4, 0x2c2a40, 1, 0x1f2856, 1.12f, new Spot3(0.84f, 0.92f, 1.18f), new Spot3(1.04f, 1, 0.92f), 1),
            new Hour(24, new Spot3(-6, 14, 8), 0x8ea4ff, 1.3f, 0x5a6cb4, 0x2c2a40, 1, 0x1f2856, 1.12f, new Spot3(0.84f, 0.92f, 1.18f), new Spot3(1.04f, 1, 0.92f), 1)
        };

        private static PlaceMood Outside(float hour)
        {
            var i = 0;
            while (i < Hours.Length - 2 && hour > Hours[i + 1].At) i++;
            Hour a = Hours[i], b = Hours[i + 1];
            var k = Math.Max(0, Math.Min(1, (hour - a.At) / (b.At - a.At)));
            var n = Mix(a.Night, b.Night, k);
            var fog = Rgb(a.Fog, 1, b.Fog, 1, k);
            return new PlaceMood
            {
                Sun = new Spot3(Mix(a.Sun.X, b.Sun.X, k), Mix(a.Sun.Y, b.Sun.Y, k), Mix(a.Sun.D, b.Sun.D, k)),
                SunColor = Rgb(a.SunColor, a.SunPower, b.SunColor, b.SunPower, k),
                Sky = Rgb(a.Sky, a.SkyPower, b.Sky, b.SkyPower, k),
                Soil = Rgb(a.Soil, a.SkyPower, b.Soil, b.SkyPower, k),
                Fog = fog, Background = fog, FogDensity = 0.012f,
                Exposure = Mix(a.Exposure, b.Exposure, k),
                Shade = Mix(a.Shade, b.Shade, k), Bright = Mix(a.Bright, b.Bright, k), Night = n,
                Glass = new[] { Mix(0.03f, 2.1f, n), Mix(0.045f, 1.05f, n), Mix(0.08f, 0.34f, n) },
                Window = new[] { Mix(1.5f, 0.06f, n), Mix(1.4f, 0.09f, n), Mix(1.15f, 0.24f, n) },
                Water = new[] { Mix(1.1f, 0.16f, n), Mix(1.02f, 0.24f, n), Mix(0.95f, 0.46f, n) },
                Dust = Rgb(n > 0.7f ? 0xc8ff90u : 0xffd89au, Mix(0.5f, 0.95f, n))
            };
        }

        private static PlaceMood Inside(PlaceMood m)
        {
            var n = m.Night;
            float sky = Mix(1.5f, 0.8f, n), sun = Mix(1.7f, 0.7f, n);
            m.Sun = new Spot3(-5, 11, 8);
            m.SunColor = Rgb(n > 0.8f ? 0xb9a4e8u : 0xffe2b8u, sun);
            m.Sky = new[] { Mix(1, 0.5f, n) * sky, Mix(0.86f, 0.46f, n) * sky, Mix(0.74f, 0.66f, n) * sky };
            m.Soil = Rgb(0x3a2418, sky);
            m.Fog = m.Background = Rgb(0x0b0710);
            m.FogDensity = 0.008f;
            return m;
        }

        // ---------------------------------------------------------------- colori

        private static float Mix(float a, float b, float k) => a + (b - a) * k;
        private static float[] Mix(Spot3 a, Spot3 b, float k) => new[] { Mix(a.X, b.X, k), Mix(a.Y, b.Y, k), Mix(a.D, b.D, k) };

        private static float Channel(uint c, int shift)
        {
            var v = ((c >> shift) & 255) / 255.0;
            return (float)(v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4));
        }

        /// <summary>Colore lineare per la forza.</summary>
        public static float[] Rgb(uint c, float power = 1) => new[] { Channel(c, 16) * power, Channel(c, 8) * power, Channel(c, 0) * power };

        private static float[] Rgb(uint a, float powerA, uint b, float powerB, float k)
        {
            float[] x = Rgb(a), y = Rgb(b);
            var power = Mix(powerA, powerB, k);
            for (var i = 0; i < 3; i++) x[i] = Mix(x[i], y[i], k) * power;
            return x;
        }

        /// <summary>Tre disegni di fiamma affiancati (12×18 l'uno).</summary>
        public static PixelImage FlameTexture()
        {
            var img = new PixelImage(36, 18);
            for (var y = 0; y < 18; y++)
            for (var px = 0; px < 36; px++)
            {
                int f = px / 12, x = px % 12;
                double cx = 5.5 + Math.Sin(y * 0.6 + f * 2) * (1 - y / 18.0) * 1.6, w = y < 3 ? 1 : y < 13 ? 1 + (y - 3) * 0.38 : 4.6 - (y - 13) * 0.6, d = Math.Abs(x - cx);
                img.Px[y * 36 + px] = d > w ? 0 : d < w * 0.35 && y > 7 ? 0xfffff4d2 : d < w * 0.7 && y > 4 ? 0xffffb256 : 0xffe85828;
            }
            return img;
        }
    }
}
