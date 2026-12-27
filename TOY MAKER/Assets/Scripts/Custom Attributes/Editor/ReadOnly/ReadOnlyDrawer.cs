using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    public partial class ReadOnlyDrawer : PropertyDrawer { }
}