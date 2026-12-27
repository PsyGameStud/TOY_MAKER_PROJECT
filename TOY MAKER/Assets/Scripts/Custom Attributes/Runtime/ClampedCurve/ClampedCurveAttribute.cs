using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Defines the region where users can place the curve's points and specifies its color
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class ClampedCurveAttribute : PropertyAttribute
    {
        private const EnumColor DEFAULT_COLOR = EnumColor.Green;
        
        public readonly Rect Ranges;
        public readonly EnumColor Color;
        
        /// <summary>
        /// Clamps the curve in [(0, 0); (1, 1)] range
        /// </summary>
        public ClampedCurveAttribute(EnumColor color = DEFAULT_COLOR)
        {
            Ranges = Rect.MinMaxRect(0f, 0f, 1f, 1f);
            Color = color;
        }
        
        public ClampedCurveAttribute(float minX, float minY, float maxX, float maxY, EnumColor color = DEFAULT_COLOR)
        {
            Ranges = Rect.MinMaxRect(minX, minY, maxX, maxY);
            Color = color;
        }
    }
}