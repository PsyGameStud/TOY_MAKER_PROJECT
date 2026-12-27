using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Draws 4x4 matrix elements in a convenient for analysis way
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class MatrixAttribute : PropertyAttribute { }
}