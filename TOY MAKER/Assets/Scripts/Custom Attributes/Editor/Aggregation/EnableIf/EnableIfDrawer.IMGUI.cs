using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class EnableIfDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            bool disabled = !AggregateCondition(property);
            EditorGUI.BeginDisabledGroup(disabled);
            EditorGUI.PropertyField(position, property, label, true);
            EditorGUI.EndDisabledGroup();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }
    }
}