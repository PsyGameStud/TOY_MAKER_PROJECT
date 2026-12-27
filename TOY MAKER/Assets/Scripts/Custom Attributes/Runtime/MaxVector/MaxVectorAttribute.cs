using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Prevents the vector components from exceeding the specified thresholds
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class MaxVectorAttribute : PropertyAttribute
    {
        public readonly float[] Max;

        public MaxVectorAttribute(float max)
        {
            Max = new[] { max, max, max, max };
        }
        
        public MaxVectorAttribute(float maxX, float maxY)
        {
            Max = new[] { maxX, maxY, maxY, maxY };
        }
        
        public MaxVectorAttribute(float maxX, float maxY, float maxZ)
        {
            Max = new[] { maxX, maxY, maxZ, maxZ };
        }
        
        public MaxVectorAttribute(float maxX, float maxY, float maxZ, float maxW)
        {
            Max = new[] { maxX, maxY, maxZ, maxW };
        }
    }
}