using System;

namespace TownOfHost
{
    // 参考: https://ja.wikipedia.org/wiki/Permuted_congruential_generator
    internal class PCG32 : IRandom
    {
        private static ulong mcg_state = 0xcafef00dd15ea5e5UL; // 奇数
        private const ulong multiplier = 6364136223846793005UL;

        public uint Next()
        {
            ulong x = mcg_state;
            uint count = (uint)(x >> 61);

            mcg_state = x * multiplier;
            x ^= x >> 22;
            return (uint)(x >> (int)(22 + count));
        }

        private int? CheckValue(int min, int max)
        {
            if (min < 0) throw new ArgumentOutOfRangeException(nameof(min), "minValue must be bigger than 0.(minValue は 0 より大きくなければなりません。)");
            else if (max < 0) throw new ArgumentOutOfRangeException(nameof(max), "maxValue must be bigger than 0.(maxValue は 0 より大きくなければなりません。)");
            else if (min > max) throw new ArgumentException("maxValue must be bigger than minValue.(maxValue は minValue より大きくなければなりません。)");
            else if (min == max) return min;
            return null;
        }

        public int Next(int minValue, int maxValue)
        {
            int? v = CheckValue(minValue, maxValue);
            if (v != null) return (int)v;
            return minValue + (int)(Next() % (uint)(maxValue - minValue));
        }

        public int Next(int maxValue) => Next(0, maxValue);
    }
}
