using System;

namespace CatHeroes
{
    /// <summary>
    /// Isolated xorshift32 streams. Visual/preview code must never touch Deck or Damage.
    /// </summary>
    public sealed class DeterministicRng
    {
        uint _state;

        public DeterministicRng(uint seed)
        {
            _state = seed == 0 ? 1u : seed;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        public float NextFloat()
        {
            return NextUInt() / 4294967296f;
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
                return 0;
            return (int)(NextFloat() * maxExclusive);
        }

        public float NextDamageFloat()
        {
            return 0.95f + NextFloat() * 0.1f;
        }
    }

    public sealed class BattleRng
    {
        public const int DefaultSeed = 27;
        public DeterministicRng Deck { get; private set; }
        public DeterministicRng Damage { get; private set; }
        public DeterministicRng Presentation { get; private set; }

        public BattleRng(int seed)
        {
            Reset(seed);
        }

        public void Reset(int seed)
        {
            uint root = (uint)seed;
            Deck = new DeterministicRng(root ^ 0x739a501u);
            Damage = new DeterministicRng(root ^ 0x5481721u);
            Presentation = new DeterministicRng(root ^ 0x51ed270bu);
        }
    }
}
