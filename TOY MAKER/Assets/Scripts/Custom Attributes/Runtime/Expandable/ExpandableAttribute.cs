using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Displays the object field together with its child properties
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class ExpandableAttribute : PropertyAttribute { }
}