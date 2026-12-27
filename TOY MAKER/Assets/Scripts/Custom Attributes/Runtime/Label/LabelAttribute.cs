using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Replaces the default property label with the specified string
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class LabelAttribute : PropertyAttribute
    {
        public readonly string Label;
        
        public LabelAttribute(string label)
        {
            Label = label;
            order += AttributeOrders.LABEL;
        }
    }
}