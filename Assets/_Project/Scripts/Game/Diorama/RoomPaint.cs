#if FWP_URP
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using UnityEngine;

namespace FreeWarlockPacts.Game.Scene3D
{
    /// <summary>I colori di una stanza di città: muri, legno, pavimento e stoffe come li vuole la gente di lì, con una sfumatura diversa da una città all'altra.</summary>
    public static class RoomPaint
    {
        private sealed class Paint
        {
            public Color Wall, Wood, Floor, Cloth;
        }

        private static readonly Dictionary<string, Paint> Peoples = new Dictionary<string, Paint>
        {
            ["umani"] = new Paint { Wall = new Color(1.25f, 1.2f, 1.1f), Wood = new Color(1, 1, 1), Floor = new Color(1, 1, 1), Cloth = new Color(0.55f, 0.75f, 1.5f) },
            ["nani"] = new Paint { Wall = new Color(0.8f, 0.82f, 0.9f), Wood = new Color(0.75f, 0.7f, 0.72f), Floor = new Color(0.72f, 0.74f, 0.82f), Cloth = new Color(1.3f, 0.9f, 0.35f) },
            ["tiefling"] = new Paint { Wall = new Color(0.72f, 0.5f, 0.72f), Wood = new Color(0.6f, 0.45f, 0.6f), Floor = new Color(0.68f, 0.5f, 0.62f), Cloth = new Color(1.25f, 0.5f, 0.9f) },
            ["dragonidi"] = new Paint { Wall = new Color(1.45f, 1.1f, 0.72f), Wood = new Color(1.25f, 0.85f, 0.6f), Floor = new Color(1.25f, 1, 0.7f), Cloth = new Color(1.4f, 0.95f, 0.3f) },
            ["gnomi"] = new Paint { Wall = new Color(0.95f, 1.3f, 1.12f), Wood = new Color(1.15f, 1.05f, 0.85f), Floor = new Color(1.05f, 1.05f, 0.95f), Cloth = new Color(0.55f, 1.1f, 1.2f) },
            ["halfling"] = new Paint { Wall = new Color(1.4f, 1.28f, 0.9f), Wood = new Color(1.3f, 1.1f, 0.8f), Floor = new Color(1.25f, 1.1f, 0.85f), Cloth = new Color(0.7f, 1.25f, 0.55f) },
            ["orchi"] = new Paint { Wall = new Color(0.95f, 0.75f, 0.58f), Wood = new Color(0.85f, 0.75f, 0.65f), Floor = new Color(0.88f, 0.75f, 0.62f), Cloth = new Color(0.95f, 0.75f, 0.55f) },
            ["elfi"] = new Paint { Wall = new Color(1.3f, 1.45f, 1.3f), Wood = new Color(1.25f, 1.2f, 1.05f), Floor = new Color(1.2f, 1.2f, 1.1f), Cloth = new Color(0.55f, 1.3f, 0.85f) }
        };

        /// <summary>Di quanto cambia da una città all'altra della stessa gente.</summary>
        private const float Shade = 0.14f;

        /// <summary>Per quanto si moltiplica il colore di un materiale. Fuori dalle stanze di città resta com'è.</summary>
        public static Vector4 Of(string scene, string material)
        {
            var at = scene.IndexOf('@');
            if (at < 0) return Vector4.one;
            var town = scene.Substring(at + 1);
            var p = Peoples[CityMap.PeopleOf(town)];
            Color c;
            switch (material)
            {
                case "intonaco":
                case "scura":
                case "marmo": c = p.Wall; break;
                case "legno": c = p.Wood; break;
                case "piancito":
                case "pietra": c = p.Floor; break;
                case "tappeto":
                case "tenda": c = p.Cloth; break;
                default: return Vector4.one;
            }
            // Un numero che resta lo stesso per la stessa città, su ogni computer.
            var seed = 7;
            foreach (var l in town) seed = (seed * 31 + l) % 9973;
            float Turn(int by) => 1 + (seed * by % 97 / 96f * 2 - 1) * Shade;
            return new Vector4(c.r * Turn(3), c.g * Turn(5), c.b * Turn(11), 1);
        }
    }
}
#endif
