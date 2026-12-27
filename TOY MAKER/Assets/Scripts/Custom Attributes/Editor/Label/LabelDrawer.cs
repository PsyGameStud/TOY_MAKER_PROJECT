using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(LabelAttribute))]
    public partial class LabelDrawer : PropertyDrawer { }
}