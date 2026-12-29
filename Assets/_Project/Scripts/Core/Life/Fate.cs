using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>
    /// Il caso di una persona in un giorno. Non è un dado unico per tutta la città: ognuno ha il suo, che dipende solo da seme, giorno e persona.
    /// Così, se la patrona sussurra a uno, cambia solo chi viene toccato dalle conseguenze: gli altri vivono lo stesso anno di prima.
    /// </summary>
    public sealed class Fate : IRandom
    {
        private ulong _s;

        public Fate(int seed, int day, int who, int salt)
        {
            _s = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL ^ (ulong)(uint)day * 0xC2B2AE3D27D4EB4FUL ^ (ulong)(uint)who * 0x165667B19E3779F9UL ^ (ulong)(uint)salt * 0xD6E8FEB86659FD93UL;
            Next();
        }

        private ulong Next()
        {
            _s += 0x9E3779B97F4A7C15UL;
            var z = _s;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public int Range(int min, int max) => max <= min ? min : min + (int)(Next() % (ulong)(max - min));
        public double NextDouble() => (Next() >> 11) / (double)(1UL << 53);

        /// <summary>
        /// Una persona a caso, più facile se pesa di più. Ognuno tira il suo dado: se nella lista manca uno che non c'entrava, la scelta non cambia.
        /// </summary>
        public Person One(IEnumerable<(double weight, Person who)> all)
        {
            var salt = Next();
            Person best = null;
            var least = double.MaxValue;
            foreach (var (weight, who) in all)
            {
                if (weight <= 0) continue;
                var wait = -Math.Log(1 - new Fate((int)salt, (int)(salt >> 32), who.id, 77).NextDouble()) / weight;
                if (wait < least) (best, least) = (who, wait);
            }
            return best;
        }

        /// <summary>Uno a caso, più facile se pesa di più. Null se nessuno pesa niente.</summary>
        public T Heavy<T>(IEnumerable<(double weight, T item)> all) where T : class
        {
            var list = all.Where(x => x.weight > 0).ToList();
            var left = NextDouble() * list.Sum(x => x.weight);
            foreach (var (weight, item) in list)
                if ((left -= weight) < 0) return item;
            return list.Count > 0 ? list[list.Count - 1].item : null;
        }
    }
}
