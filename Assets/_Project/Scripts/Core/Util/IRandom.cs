namespace FreeWarlockPacts.Core.Util
{
    /// <summary>Sorgente di casualità astratta, così le run sono riproducibili da un seed e testabili.</summary>
    public interface IRandom
    {
        /// <summary>Intero in [minInclusive, maxExclusive).</summary>
        int Range(int minInclusive, int maxExclusive);

        /// <summary>Double in [0, 1).</summary>
        double NextDouble();
    }

    public sealed class SeededRandom : IRandom
    {
        private readonly System.Random _random;

        public SeededRandom(int seed) => _random = new System.Random(seed);

        public int Range(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);

        public double NextDouble() => _random.NextDouble();
    }

    public static class RandomExtensions
    {
        public static T Pick<T>(this IRandom random, System.Collections.Generic.IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0)
                throw new System.ArgumentException("Impossibile scegliere da una lista vuota.", nameof(items));
            return items[random.Range(0, items.Count)];
        }

        public static bool Chance(this IRandom random, double probability) => random.NextDouble() < probability;
    }
}
