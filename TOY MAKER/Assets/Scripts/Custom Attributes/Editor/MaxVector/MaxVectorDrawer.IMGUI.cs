using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class MaxVectorDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            float[] max = ((MaxVectorAttribute)attribute).Max;
            
            switch (property.propertyType)
            {
                case SerializedPropertyType.Vector2:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("x"), max[0]);
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("y"), max[1]);
                    }
                    break;
                
                case SerializedPropertyType.Vector3:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("x"), max[0]);
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("y"), max[1]);
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("z"), max[2]);
                    }
                    
                    break;
                
                case SerializedPropertyType.Vector4:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("x"), max[0]);
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("y"), max[1]);
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("z"), max[2]);
                        IMGUIValidation.MaxFloat(property.FindPropertyRelative("w"), max[3]);
                    }
                    break;
                
                case SerializedPropertyType.Vector2Int:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MaxInt32(property.FindPropertyRelative("x"), max[0]);
                        IMGUIValidation.MaxInt32(property.FindPropertyRelative("y"), max[1]);
                    }
                    break;
                
                case SerializedPropertyType.Vector3Int:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MaxInt32(property.FindPropertyRelative("x"), max[0]);
                        IMGUIValidation.MaxInt32(property.FindPropertyRelative("y"), max[1]);
                        IMGUIValidation.MaxInt32(property.FindPropertyRelative("z"), max[2]);
                    }
                    break;
                    
                default:
                    
                    EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                    break;
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, includeChildren: true);
        }
    }
}