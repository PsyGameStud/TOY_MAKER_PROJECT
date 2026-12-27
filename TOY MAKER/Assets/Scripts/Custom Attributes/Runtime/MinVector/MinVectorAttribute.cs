using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Prevents the vector elements from falling below the specified thresholds
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class MinVectorAttribute : PropertyAttribute
    {
        public readonly float[] Min;

        public MinVectorAttribute(float min)
        {
            Min = new[] { min, min, min, min };
        }
        
        public MinVectorAttribute(float minX, float minY)
        {
            Min = new[] { minX, minY, minY, minY };
        }
        
        public MinVectorAttribute(float minX, float minY, float minZ)
        {
            Min = new[] { minX, minY, minZ, minZ };
        }
        
        public MinVectorAttribute(float minX, float minY, float minZ, float minW)
        {
            Min = new[] { minX, minY, minZ, minW };
        }
    }
}