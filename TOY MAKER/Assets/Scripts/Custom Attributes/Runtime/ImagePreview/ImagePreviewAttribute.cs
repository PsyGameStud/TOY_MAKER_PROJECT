using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Displays an image field as a large box
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class ImagePreviewAttribute : PropertyAttribute { }
}