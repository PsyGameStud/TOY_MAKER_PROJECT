using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Disallows editing the value of the property and its children
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class ReadOnlyAttribute : PropertyAttribute
    {
        public ReadOnlyAttribute()
        {
            order += AttributeOrders.READ_ONLY;
        }
    }
}