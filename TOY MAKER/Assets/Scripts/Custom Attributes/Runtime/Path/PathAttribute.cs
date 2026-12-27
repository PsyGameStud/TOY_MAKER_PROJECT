using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Adds a button to the right of the string property, upon clicking which, a dialog box opens, allowing the user to specify the path to a file or a folder.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class PathAttribute : PropertyAttribute
    {
        public readonly PathType PathType;
        public readonly string ButtonTooltip;
        public readonly string Extension;
        public readonly bool AllowTyping;
        public readonly bool Delayed;
        
        /// <param name="extension">file extension (ignored with folder types)</param>
        /// <param name="allowTyping">whether to allow typing the path manually or only set it via the button</param>
        /// <param name="delayed">whether to delay the panel's opening until the editor UI completes its rendering</param>
        public PathAttribute(PathType pathType, string extension = "", string buttonTooltip = "",
            bool allowTyping = true, bool delayed = false)
        {
            PathType = pathType;
            Extension = extension.TrimStart('.');
            ButtonTooltip = buttonTooltip;
            AllowTyping = allowTyping;
            Delayed = delayed;
        }
    }
}