using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CustomAttributes
{
    /// <summary>
    /// Draws the scalar or each vector component as a slider, rounding them to the nearest power of two (128, 256, 512, etc.)
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class PowerOfTwoAttribute : PropertyAttribute
    {
        public readonly float[] MinPoT;
        public readonly float[] MaxPoT;
        public readonly float[] MinExp;
        public readonly float[] MaxExp;

        public PowerOfTwoAttribute(float min, float max)
        {
            float minExp = GetExpFromPoT(min);
            float maxExp = GetExpFromPoT(max);
            
            float minPoT = GetPoTFromExp(minExp);
            float maxPoT = GetPoTFromExp(maxExp);
            
            MinPoT = new[] { minPoT, minPoT, minPoT, minPoT }; 
            MaxPoT = new[] { maxPoT, maxPoT, maxPoT, maxPoT };
            
            MinExp = new[] { minExp, minExp, minExp, minExp };
            MaxExp = new[] { maxExp, maxExp, maxExp, maxExp };
        }
        
        public PowerOfTwoAttribute(float minX, float minY, float maxX, float maxY)
        {
            float minXExp = GetExpFromPoT(minX);
            float minYExp = GetExpFromPoT(minY);
            float maxXExp = GetExpFromPoT(maxX);
            float maxYExp = GetExpFromPoT(maxY);
            
            float minXPoT = GetPoTFromExp(minXExp);
            float minYPoT = GetPoTFromExp(minYExp);
            float maxXPoT = GetPoTFromExp(maxXExp);
            float maxYPoT = GetPoTFromExp(maxYExp);
            
            MinPoT = new[] { minXPoT, minYPoT, minYPoT, minYPoT }; 
            MaxPoT = new[] { maxXPoT, maxYPoT, maxYPoT, maxYPoT };
            
            MinExp = new[] { minXExp, minYExp, minYExp, minYExp };
            MaxExp = new[] { maxXExp, maxYExp, maxYExp, maxYExp };
        }
        
        public PowerOfTwoAttribute(float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
        {
            float minXExp = GetExpFromPoT(minX);
            float minYExp = GetExpFromPoT(minY);
            float minZExp = GetExpFromPoT(minZ);
            float maxXExp = GetExpFromPoT(maxX);
            float maxYExp = GetExpFromPoT(maxY);
            float maxZExp = GetExpFromPoT(maxZ);
            
            float minXPoT = GetPoTFromExp(minXExp);
            float minYPoT = GetPoTFromExp(minYExp);
            float minZPoT = GetPoTFromExp(minZExp);
            float maxXPoT = GetPoTFromExp(maxXExp);
            float maxYPoT = GetPoTFromExp(maxYExp);
            float maxZPoT = GetPoTFromExp(maxZExp);
            
            MinPoT = new[] { minXPoT, minYPoT, minZPoT, minZPoT }; 
            MaxPoT = new[] { maxXPoT, maxYPoT, maxZPoT, maxZPoT };
            
            MinExp = new[] { minXExp, minYExp, minZExp, minZExp };
            MaxExp = new[] { maxXExp, maxYExp, maxZExp, maxZExp };
        }
        
        public PowerOfTwoAttribute(float minX, float minY, float minZ, float minW, float maxX, float maxY, float maxZ,
            float maxW)
        {
            float minXExp = GetExpFromPoT(minX);
            float minYExp = GetExpFromPoT(minY);
            float minZExp = GetExpFromPoT(minZ);
            float minWExp = GetExpFromPoT(minW);
            float maxXExp = GetExpFromPoT(maxX);
            float maxYExp = GetExpFromPoT(maxY);
            float maxZExp = GetExpFromPoT(maxZ);
            float maxWExp = GetExpFromPoT(maxW);
            
            float minXPoT = GetPoTFromExp(minXExp);
            float minYPoT = GetPoTFromExp(minYExp);
            float minZPoT = GetPoTFromExp(minZExp);
            float minWPoT = GetPoTFromExp(minWExp);
            float maxXPoT = GetPoTFromExp(maxXExp);
            float maxYPoT = GetPoTFromExp(maxYExp);
            float maxZPoT = GetPoTFromExp(maxZExp);
            float maxWPoT = GetPoTFromExp(maxWExp);
            
            MinPoT = new[] { minXPoT, minYPoT, minZPoT, minWPoT }; 
            MaxPoT = new[] { maxXPoT, maxYPoT, maxZPoT, maxWPoT };
            
            MinExp = new[] { minXExp, minYExp, minZExp, minWExp };
            MaxExp = new[] { maxXExp, maxYExp, maxZExp, maxWExp };
        }

        public static float GetExpFromPoT(float pot, float minPoT = 0f, float maxPoT = float.PositiveInfinity,
            float minExp = float.NegativeInfinity, float maxExp = float.PositiveInfinity)
        {
            return Clamp(Round(Log(Clamp(pot, minPoT, maxPoT), 2f)), minExp, maxExp);
        }
        
        public static float GetPoTFromExp(float exp, float minExp = float.NegativeInfinity,
            float maxExp = float.PositiveInfinity, float minPoT = 0f, float maxPoT = float.PositiveInfinity)
        {
            return Clamp(Pow(2f, Round(Clamp(exp, minExp, maxExp))), minPoT, maxPoT);
        }
    }
}