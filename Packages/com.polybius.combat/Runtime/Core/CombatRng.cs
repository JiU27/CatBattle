using System;

namespace Polybius.Combat
{
    /// <summary>
    /// Deterministic SplitMix64 stream. Same seed always yields the same sequence.
    /// </summary>
    public sealed class Rng
    {
        private ulong _state;

        public Rng(ulong seed)
        {
            _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        public uint NextUInt()
        {
            _state += 0x9E3779B97F4A7C15UL;
            ulong z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (uint)(z ^ (z >> 31));
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            uint span = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt() % span);
        }

        public float Value01() => (NextUInt() >> 8) * (1f / 16777216f);
    }

    /// <summary>
    /// Battle RNG facade. Call <see cref="Initialize"/> then <see cref="BeginBattle"/>
    /// so shuffles and intent rolls stay deterministic.
    /// </summary>
    public static class CombatRng
    {
        public static long MasterSeed { get; private set; } = DateTime.Now.Ticks;

        private static Rng s_battle;

        public static void Initialize(long masterSeed)
        {
            MasterSeed = masterSeed;
            s_battle = null;
        }

        public static Rng For(string domain) => new Rng(HashCoords(domain, 0, 0, 0));
        public static Rng For(string domain, int a) => new Rng(HashCoords(domain, a, 0, 1));
        public static Rng For(string domain, int a, int b) => new Rng(HashCoords(domain, a, b, 2));

        public static Rng Battle
        {
            get
            {
                if (s_battle == null)
                    s_battle = For("battle.fallback");
                return s_battle;
            }
        }

        public static void BeginBattle(int battleIndex)
        {
            s_battle = For("battle", battleIndex);
        }

        private static ulong HashCoords(string domain, int a, int b, int coordCount)
        {
            ulong h = 14695981039346656037UL;
            h ^= (ulong)MasterSeed;
            h *= 1099511628211UL;

            if (!string.IsNullOrEmpty(domain))
            {
                foreach (char c in domain)
                {
                    h ^= c;
                    h *= 1099511628211UL;
                }
            }

            h ^= (ulong)(uint)coordCount; h *= 1099511628211UL;
            h ^= (ulong)(uint)a; h *= 1099511628211UL;
            h ^= (ulong)(uint)b; h *= 1099511628211UL;

            h += 0x9E3779B97F4A7C15UL;
            h = (h ^ (h >> 30)) * 0xBF58476D1CE4E5B9UL;
            h = (h ^ (h >> 27)) * 0x94D049BB133111EBUL;
            return h ^ (h >> 31);
        }
    }
}
