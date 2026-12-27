using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Draws the Vector2 or Vector2Int property as a two-headed slider
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class MinMaxSliderAttribute : PropertyAttribute
    {
        public readonly float Min;
        public readonly float Max;

        public MinMaxSliderAttribute(float min, float max)
        {
            Min = min;
            Max = max;
        }
    }
}