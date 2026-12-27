using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class MaxDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Float &&
                property.propertyType != SerializedPropertyType.Integer)
            {
                EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                return;
            }
            
            float max = ((MaxAttribute)attribute).Max;
            
            EditorGUI.BeginChangeCheck();
            EditorGUI.PropertyField(position, property, label);
            if (EditorGUI.EndChangeCheck())
            {
                switch (property.numericType)
                {
                    case SerializedPropertyNumericType.Int8 or SerializedPropertyNumericType.Int16
                        or SerializedPropertyNumericType.Int32:
                        
                        IMGUIValidation.MaxInt32(property, max);
                        break;

                    case SerializedPropertyNumericType.UInt8 or SerializedPropertyNumericType.UInt16
                        or SerializedPropertyNumericType.UInt32:
                        
                         IMGUIValidation.MaxUInt32(property, max);
                        break;

                    case SerializedPropertyNumericType.Int64:
                        
                        IMGUIValidation.MaxInt64(property, max);
                        break;

                    case SerializedPropertyNumericType.UInt64:
                        
                        IMGUIValidation.MaxUInt64(property, max);
                        break;

                    case SerializedPropertyNumericType.Float:
                        
                        IMGUIValidation.MaxFloat(property, max);
                        break;

                    case SerializedPropertyNumericType.Double:
                        
                        IMGUIValidation.MaxDouble(property, max);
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