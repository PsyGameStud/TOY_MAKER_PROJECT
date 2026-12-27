using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Keeps the numeric value in the specified range
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class MinMaxAttribute : PropertyAttribute
    {
        public readonly float Min;
        public readonly float Max;
        
        public MinMaxAttribute(float min, float max)
        {
            Min = min;
            Max = max;
        }
    }
}
