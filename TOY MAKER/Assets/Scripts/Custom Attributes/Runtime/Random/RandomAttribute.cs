using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Adds a button to the right of the numeric property, upon clicking which, its value will be randomized within the specified range
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class RandomAttribute : PropertyAttribute
    {
        public readonly float Min;
        public readonly float Max;
        public readonly bool UseDefaultRange;

        public RandomAttribute()
        {
            UseDefaultRange = true;
        }

        public RandomAttribute(float minInclusive, float maxInclusive)
        {
            Min = minInclusive;
            Max = maxInclusive;
            UseDefaultRange = false;
        }
    }
}