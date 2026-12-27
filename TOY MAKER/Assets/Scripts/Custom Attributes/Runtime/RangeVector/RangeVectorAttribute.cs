using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Draws each vector component as a slider
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class RangeVectorAttribute : PropertyAttribute
    {
        public readonly float[] Min;
        public readonly float[] Max;

        public RangeVectorAttribute(float min, float max)
        {
            Min = new[] { min, min, min, min };
            Max = new[] { max, max, max, max };
        }
        
        public RangeVectorAttribute(float minX, float minY, float maxX, float maxY)
        {
            Min = new[] { minX, minY, minY, minY };
            Max = new[] { maxX, maxY, maxY, maxY };
        }
        
        public RangeVectorAttribute(float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
        {
            Min = new[] { minX, minY, minZ, minZ };
            Max = new[] { maxX, maxY, maxZ, maxZ };
        }
        
        public RangeVectorAttribute(float minX, float minY, float minZ, float minW, float maxX, float maxY, float maxZ,
            float maxW)
        {
            Min = new[] { minX, minY, minZ, minW };
            Max = new[] { maxX, maxY, maxZ, maxW };
        }
    }
}