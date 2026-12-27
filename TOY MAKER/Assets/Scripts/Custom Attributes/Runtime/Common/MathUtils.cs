using System;
using UnityEngine;

namespace CustomAttributes
{
    public static class MathUtils
    {
        /// <summary>
        /// Rounds a floating point value to a signed 32-bit integer making sure it won't under- or overflow.
        /// </summary>
        public static int RoundToInt32Safely(float x)
        {
            if (x < int.MinValue)
                return int.MinValue;
            
            if (x > int.MaxValue)
                return int.MaxValue;
            
            return Mathf.RoundToInt(x);
        }
        
        /// <summary>
        /// Rounds a floating point value to an unsigned 32-bit integer making sure it won't under- or overflow.
        /// </summary>
        public static uint RoundToUInt32Safely(float x)
        {
            if (x < uint.MinValue)
                return uint.MinValue;
            
            if (x > uint.MaxValue)
                return uint.MaxValue;
            
            return (uint)Math.Floor(x + 0.5);
        }
        
        /// <summary>
        /// Rounds a floating point value to a signed 64-bit integer making sure it won't under- or overflow.
        /// </summary>
        public static long RoundToInt64Safely(float x)
        {
            if (x < long.MinValue)
                return long.MinValue;
            
            if (x > long.MaxValue)
                return long.MaxValue;
            
            return (long)Math.Floor(x + 0.5);
        }
        
        /// <summary>
        /// Rounds a floating point value to an unsigned 64-bit integer making sure it won't under- or overflow.
        /// </summary>
        public static ulong RoundToUInt64Safely(float x)
        {
            if (x < ulong.MinValue)
                return ulong.MinValue;
            
            if (x > ulong.MaxValue)
                return ulong.MaxValue;
            
            return (ulong)Math.Floor(x + 0.5);
        }
        
        public static Vector2Int RoundToIntSafely(in Vector2 a)
        {
            return new Vector2Int()
            {
                x = RoundToInt32Safely(a.x),
                y = RoundToInt32Safely(a.y)
            };
        }

        public static Vector2 Clamp(in Vector2 a, float min, float max)
        {
            return new Vector2()
            {
                x = Mathf.Clamp(a.x, min, max),
                y = Mathf.Clamp(a.y, min, max)
            };
        }
        
        public static float RoundToEven(float x)
        {
            return 2f * Mathf.Floor(0.5f * x + 0.5f);
        }
    }
}