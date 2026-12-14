using System;
using System.Globalization;

namespace BandCareer.Sim
{
    /// <summary>
    /// Deterministic randomness. <see cref="For"/> derives an independent stream from the band seed and
    /// named parts (purpose, date, gig, slot, song): the same inputs always give the same numbers.
    /// </summary>
    public struct Rng
    {
        private ulong _state;

        public static Rng For(ulong seed, params object[] parts)
        {
            ulong h = 14695981039346656037UL ^ (seed * 0x9E3779B97F4A7C15UL);
            foreach (var part in parts)
            {
                string text = Convert.ToString(part, CultureInfo.InvariantCulture) ?? string.Empty;
                foreach (char c in text)
                {
                    h ^= c;
                    h *= 1099511628211UL;
                }

                h ^= 0x1F; // separator, so ("ab","c") differs from ("a","bc")
                h *= 1099511628211UL;
            }

            return new Rng { _state = h };
        }

        public ulong NextULong()
        {
            // SplitMix64
            ulong z = _state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>[0, 1)</summary>
        public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));

        /// <summary>[min, max)</summary>
        public double Range(double min, double max) => min + (max - min) * NextDouble();

        /// <summary>[-magnitude, +magnitude)</summary>
        public double Signed(double magnitude) => Range(-magnitude, magnitude);

        /// <summary>[minInclusive, maxExclusive)</summary>
        public int Int(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + (int) (NextULong() % (ulong) (maxExclusive - minInclusive));
        }

        public bool Chance(double probability) => NextDouble() < probability;
    }
}
