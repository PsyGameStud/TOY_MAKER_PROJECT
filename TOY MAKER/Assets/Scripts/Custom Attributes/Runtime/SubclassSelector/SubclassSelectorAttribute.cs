using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Allows creating a particular subclass instance of a base class or an interface. To be used with SerializedReference attribute.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class SubclassSelectorAttribute : PropertyAttribute { }
}