using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Draws a framed colored header above the next property
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public class SexyHeaderAttribute : PropertyAttribute
    {
        public readonly string Header;
        public readonly string Tooltip;
        public readonly EnumColor TextColor;
        public readonly EnumColor BackgroundColor;
        public readonly FadeMode FadeMode;
        public readonly int FontSize;
        public readonly float TopIndent;
        public readonly float BottomIndent;
        
        /// <param name="topIndent">space in pixels from the top property</param>
        /// <param name="bottomIndent">space in pixels from the bottom property</param>
        public SexyHeaderAttribute(string header,
            string tooltip = "",
            EnumColor backgroundColor = EnumColor.Default,
            EnumColor textColor = EnumColor.Default,
            FadeMode fadeMode = FadeMode.None,
            int fontSize = 12,
            float topIndent = 4f,
            float bottomIndent = 4f)
        {
            Header = header;
            Tooltip = tooltip;
            BackgroundColor = backgroundColor;
            TextColor = textColor;
            FadeMode = fadeMode;
            FontSize = fontSize;
            TopIndent = topIndent;
            BottomIndent = bottomIndent;
        }
    }
}