using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Draws a bool property as a check mark to the left of the label
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class ToggleLeftAttribute : PropertyAttribute { }
}