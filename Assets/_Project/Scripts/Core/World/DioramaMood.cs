namespace FreeWarlockPacts.Core.World
{
    /// <summary>Luce e aria del diorama per bioma. Colori 0xRRGGBB, intensità per la formula degli shader FWP (colore × luce, senza π).</summary>
    public sealed class DioramaMood
    {
        public uint Sun = 0xffd09a, Sky = 0xb9d0f0, Soil = 0x7d7048, Fog = 0xd8cfae, Ray = 0xffc873, Dust = 0xffd89a, Water = 0xfff2e4;
        public float SunPower = 1.46f, Ambient = 0.56f, Exposure = 0.15f, Saturation = 8f, Contrast = 10f, RayPower = 0.1f;
        /// <summary>Distanza dalla telecamera a cui comincia e finisce la foschia.</summary>
        public float FogStart = 17f, FogEnd = 40f;

        public static DioramaMood For(Diorama d)
        {
            if (d.Snowy)
                return new DioramaMood
                {
                    Sun = 0xffe2c4, SunPower = 1.05f, Sky = 0xb4c8ee, Soil = 0x8a98b4, Fog = 0xcfdcee, Ambient = 0.5f,
                    Ray = 0xdfe8ff, RayPower = 0.05f, Dust = 0xffffff, Exposure = 0f, Saturation = 0f, Water = 0xe8f2ff
                };
            switch (d.Biome)
            {
                case "deserto": case "brulla": case "savana":
                    return new DioramaMood { Sun = 0xffd8a0, SunPower = 1.3f, Sky = 0xc4cfe0, Soil = 0x9a7a50, Fog = 0xeed7ac, RayPower = 0.05f, FogStart = 15f, Ambient = 0.46f, Exposure = 0f };
                case "palude":
                    return new DioramaMood
                    {
                        Sun = 0xd8dca0, SunPower = 1.1f, Sky = 0x94b0a8, Soil = 0x4c5a40, Fog = 0x92a692, FogStart = 13f, FogEnd = 33f,
                        Ray = 0xc8e0a0, RayPower = 0.07f, Dust = 0xc8f090, Saturation = -4f, Water = 0xa8c8a0
                    };
                case "corrotta":
                    return new DioramaMood
                    {
                        Sun = 0xe0a0d8, SunPower = 1.25f, Sky = 0x8a7ad0, Soil = 0x4a3058, Fog = 0x6a4f86, FogStart = 13f, FogEnd = 34f,
                        Ray = 0xb070e0, RayPower = 0.09f, Dust = 0xe08aff, Water = 0xb080d0, Exposure = 0.35f
                    };
                case "giungla": case "foresta_umida": case "taiga":
                    return new DioramaMood { Sky = 0xa8ccd0, Soil = 0x5c6e44, Fog = 0xb4ccb0, FogStart = 15f, SunPower = 1.35f, Exposure = 0.3f };
                case "tundra":
                    return new DioramaMood { Sun = 0xffe0b8, SunPower = 1.15f, Fog = 0xcad4d8, Soil = 0x7c8478, RayPower = 0.06f, Exposure = 0f };
                default:
                    return new DioramaMood();
            }
        }
    }
}
