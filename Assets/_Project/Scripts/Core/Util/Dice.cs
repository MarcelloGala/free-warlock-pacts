using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Util
{
    public static class Dice
    {
        /// <summary>Tira un dado da n facce: 1..n.</summary>
        public static int D(this IRandom random, int faces) => random.Range(1, Math.Max(1, faces) + 1);

        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;

        public static void Shuffle<T>(this IRandom random, IList<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
