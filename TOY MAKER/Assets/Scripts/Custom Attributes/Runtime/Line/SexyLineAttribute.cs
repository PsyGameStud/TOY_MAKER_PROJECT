using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Draws a colored separator line above the next property
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public class SexyLineAttribute : PropertyAttribute
    {
        public readonly EnumColor Color;
        public readonly FadeMode FadeMode;
        public readonly float Height;
        public readonly float TopIndent;
        public readonly float BottomIndent;
        
        /// <param name="topIndent">space in pixels from the top property</param>
        /// <param name="bottomIndent">space in pixels from the bottom property</param>
        public SexyLineAttribute(EnumColor color = EnumColor.Default, FadeMode fadeMode = FadeMode.None,
            float height = 2f, float topIndent = 8f, float bottomIndent = 8f)
        {
            Color = color;
            FadeMode = fadeMode;
            Height = height;
            TopIndent = topIndent;
            BottomIndent = bottomIndent;
        }
    }
}