using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public partial class MinMaxDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Float &&
                property.propertyType != SerializedPropertyType.Integer)
            {
                EditorGUI.LabelField(position, label, INVALID_TYPE_MESSAGE);
                return;
            }
            
            Initialize();
            
            EditorGUI.BeginChangeCheck();
            EditorGUI.PropertyField(position, property, label);
            if (EditorGUI.EndChangeCheck())
            {
                switch (property.numericType)
                {
                    case SerializedPropertyNumericType.Int8 or SerializedPropertyNumericType.Int16
                        or SerializedPropertyNumericType.Int32:
                        
                        IMGUIValidation.MinMaxInt32(property, _min, _max);
                        break;

                    case SerializedPropertyNumericType.UInt8 or SerializedPropertyNumericType.UInt16
                        or SerializedPropertyNumericType.UInt32:
                        
                         IMGUIValidation.MinMaxUInt32(property, _min, _max);
                        break;

                    case SerializedPropertyNumericType.Int64:
                        
                        IMGUIValidation.MinMaxInt64(property, _min, _max);
                        break;

                    case SerializedPropertyNumericType.UInt64:
                        
                        IMGUIValidation.MinMaxUInt64(property, _min, _max);
                        break;
                        
                    case SerializedPropertyNumericType.Float:
                        
                        IMGUIValidation.MinMaxFloat(property, _min, _max);
                        break;
                        
                    case SerializedPropertyNumericType.Double:
                        
                        IMGUIValidation.MinMaxDouble(property, _min, _max);
                        break;
                }
            }
        }
        
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label);
        }
    }
}