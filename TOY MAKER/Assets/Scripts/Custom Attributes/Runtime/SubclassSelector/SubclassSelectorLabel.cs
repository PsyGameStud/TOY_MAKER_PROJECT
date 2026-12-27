using System;

namespace CustomAttributes
{
    /// <summary>
    /// Provides a custom label for the type in the Subclass Selector Window
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
    public class SubclassSelectorLabel : Attribute
    {
        public readonly string Label;
        
        public SubclassSelectorLabel(string label)
        {
            Label = label;
        }
    }
}