using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(IMGUIAttribute))]
    public class IMGUIDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            /*
            IMGUIAttribute atr = (IMGUIAttribute)attribute;
            if (atr.FixIndent)
            {
                position.x += 1f;
                position.width -= 1f;
                EditorGUI.indentLevel--;
                EditorGUI.PropertyField(position, property, label, true);
                EditorGUI.indentLevel++;
            }
            else
            {
                EditorGUI.PropertyField(position, property, label, true);
            }
            */
            
            EditorGUI.PropertyField(position, property, label, true);
        }
        
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }
    }
}