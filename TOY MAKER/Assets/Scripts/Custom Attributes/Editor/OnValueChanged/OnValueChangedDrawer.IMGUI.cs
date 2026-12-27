using UnityEditor;
using UnityEngine;

// actually, IMGUI implementation tracks changes to the the whole serialized object
// rather than to the particularly specified property

namespace CustomAttributes
{
    public partial class OnValueChangedDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            OnValueChangedAttribute atr = (OnValueChangedAttribute)attribute;
            SerializedObject so = property.serializedObject;
            so.ApplyModifiedProperties();
            so.Update();
            
            SerializedProperty[] splitProperties = property.Split();
            object[] sourceValues = CollectSourceValues(property, atr, splitProperties);
            
            EditorGUI.PropertyField(position, property, label, true);
            
            if (!so.hasModifiedProperties)
                return;
            
            so.ApplyModifiedProperties();
            so.Update();
            
            OnValueChanged(property, atr, splitProperties, sourceValues);
            
            // so.ApplyModifiedProperties();
            so.Update();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }
    }
}