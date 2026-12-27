using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class HideIfDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (!AggregateCondition(property))
                EditorGUI.PropertyField(position, property, label, true);
        }
        
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return AggregateCondition(property)
                ? 0f
                : EditorGUI.GetPropertyHeight(property, label, true);
        }
    }
}