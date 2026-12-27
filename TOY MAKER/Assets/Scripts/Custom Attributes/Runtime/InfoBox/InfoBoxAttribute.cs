using System;
using UnityEngine;

namespace CustomAttributes
{    
    /// <summary>
    /// Draws a message box above the next property
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public class InfoBoxAttribute : PropertyAttribute
    {
        public readonly InfoBoxType Type;
        public readonly string Message;
        public readonly float TopIndent;
        public readonly float BottomIndent;
        
        /// <param name="type">icon to the left of the message</param>
        /// <param name="topIndent">space in pixels from the top property</param>
        /// <param name="bottomIndent">space in pixels from the bottom property</param>
        public InfoBoxAttribute(string message, InfoBoxType type = InfoBoxType.Info, float topIndent = 8f,
            float bottomIndent = 8f)
        {
            Message = message ?? string.Empty;
            Type = type;
            TopIndent = topIndent;
            BottomIndent = bottomIndent;
        }
    }
}