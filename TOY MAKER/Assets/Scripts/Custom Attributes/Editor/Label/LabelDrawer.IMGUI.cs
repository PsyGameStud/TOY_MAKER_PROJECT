using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class LabelDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            label.text = ((LabelAttribute)attribute).Label;
            Debug.Log(property.tooltip);
            EditorGUI.PropertyField(position, property, label, true);
        }
        
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            label.text = ((LabelAttribute)attribute).Label;
            return EditorGUI.GetPropertyHeight(property, label, true);
        }
    }
}