using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Forces the property to be drawn with Immediate Mode GUI. Use it if you happen to receive weird errors in console.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class IMGUIAttribute : PropertyAttribute
    {
        /*
        public readonly bool FixIndent;
        
        /// <param name="fixIndent">set it to true to fix unintended foldouts in the Inspector window</param>
        public IMGUIAttribute(bool fixIndent = false)
        {
            FixIndent = fixIndent;
            order += AttributeOrders.IMGUI;
        }
        */

        public IMGUIAttribute()
        {
            order += AttributeOrders.IMGUI;
        }
    }
}