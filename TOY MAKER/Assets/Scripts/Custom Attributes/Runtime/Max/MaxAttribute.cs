using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Prevents the numeric value from exceeding the specified threshold
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class MaxAttribute : PropertyAttribute
    {
        public readonly float Max;
        
        public MaxAttribute(float max)
        {
            Max = max;
        }
    }
}