using System;

namespace CustomAttributes
{
    public static class RandomUtils
    {
        private static uint _nextHash32;
        private static ulong _nextHash64;
        
        static RandomUtils()
        {
            _nextHash32 = (uint)DateTime.Now.Millisecond;
            _nextHash64 = (ulong)DateTime.Now.Ticks;
        }
        
        private static uint Hash32()
        {
            _nextHash32 = unchecked(_nextHash32 * 1103515245u + 12345u);
            return _nextHash32;
        }
        
        private static ulong Hash64()
        {
            _nextHash64 = unchecked(_nextHash64 * 6364136223846793005ul + 1442695040888963407ul);
            return _nextHash64;
        }

        /// <summary>
        /// Returns a random signed 32-bit integer number in [–2,147,483,648; 2,147,483,647] range
        /// </summary>
        public static int NextInt32()
        {
            return (int)Hash32();
        }
        
        /// <summary>
        /// Returns a random signed 32-bit integer number in [minInclusive; maxInclusive] range
        /// </summary>
        public static int NextInt32(int minInclusive, int maxInclusive)
        {
            uint range = (uint)(maxInclusive - minInclusive);
            return (int)(Hash32() % (range + 1u) + (uint)minInclusive);
        }
        
        /// <summary>
        /// Returns a random unsigned 32-bit integer number in [0; 4,294,967,295] range
        /// </summary>
        public static uint NextUInt32()
        {
            return Hash32();
        }
        
        /// <summary>
        /// Returns a random unsigned 32-bit integer number in [minInclusive; maxInclusive] range
        /// </summary>
        public static uint NextUInt32(uint minInclusive, uint maxInclusive)
        {
            return Hash32() % (maxInclusive + 1u - minInclusive) + minInclusive;
        }
        
        /// <summary>
        /// Returns a random signed 64-bit integer number in [-9,223,372,036,854,775,808; 9,223,372,036,854,775,807] range
        /// </summary>
        public static long NextInt64()
        {
            return (long)Hash64();
        }
        
        /// <summary>
        /// Returns a random signed 64-bit integer number in [minInclusive; maxInclusive] range
        /// </summary>
        public static long NextInt64(long minInclusive, long maxInclusive)
        {
            ulong range = (ulong)(maxInclusive - minInclusive);
            return (long)(Hash64() % (range + 1ul) + (ulong)minInclusive);
        }
        
        /// <summary>
        /// Returns a random unsigned 64-bit integer number in [0; 18,446,744,073,709,551,615] range
        /// </summary>
        public static ulong NextUInt64()
        {
            return Hash64();
        }
        
        /// <summary>
        /// Returns a random unsigned 64-bit integer number in [minInclusive; maxInclusive] range
        /// </summary>
        public static ulong NextUInt64(ulong minInclusive, ulong maxInclusive)
        {
            return Hash64() % (maxInclusive + 1ul - minInclusive) + minInclusive;
        }
        
        /// <summary>
        /// Returns a random 32-bit floating point number in [0.0; 1.0] range
        /// </summary>
        public static float NextFloat()
        {
            return Hash32() / (float)uint.MaxValue;
        }
        
        /// <summary>
        /// Returns a random 32-bit floating point number in [minInclusive; maxInclusive] range
        /// </summary>
        public static float NextFloat(float minInclusive, float maxInclusive)
        {
            return (maxInclusive - minInclusive) * Hash32() / uint.MaxValue + minInclusive;
        }

        /// <summary>
        /// Returns a random 64-bit floating point number in [0.0; 1.0] range
        /// </summary>
        public static double NextDouble()
        {
            return (double)Hash64() / ulong.MaxValue;
        }

        /// <summary>
        /// Returns a random 64-bit floating point number in [0.0; 1.0] range
        /// </summary>
        public static double NextDouble(double minInclusive, double maxInclusive)
        {
            return (maxInclusive - minInclusive) * ((double)Hash64() / ulong.MaxValue) + minInclusive;
        }
    }
}