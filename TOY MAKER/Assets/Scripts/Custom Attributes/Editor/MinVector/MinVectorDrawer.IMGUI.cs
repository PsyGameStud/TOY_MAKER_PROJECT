using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class MinVectorDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            float[] min = ((MinVectorAttribute)attribute).Min;
            
            switch (property.propertyType)
            {
                case SerializedPropertyType.Vector2:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("x"), min[0]);
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("y"), min[1]);
                    }
                    break;
                
                case SerializedPropertyType.Vector3:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("x"), min[0]);
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("y"), min[1]);
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("z"), min[2]);
                    }
                    
                    break;
                
                case SerializedPropertyType.Vector4:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("x"), min[0]);
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("y"), min[1]);
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("z"), min[2]);
                        IMGUIValidation.MinFloat(property.FindPropertyRelative("w"), min[3]);
                    }
                    break;
                
                case SerializedPropertyType.Vector2Int:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MinInt32(property.FindPropertyRelative("x"), min[0]);
                        IMGUIValidation.MinInt32(property.FindPropertyRelative("y"), min[1]);
                    }
                    break;
                
                case SerializedPropertyType.Vector3Int:
                    
                    EditorGUI.BeginChangeCheck();
                    EditorGUI.PropertyField(position, property, label, true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        IMGUIValidation.MinInt32(property.FindPropertyRelative("x"), min[0]);
                        IMGUIValidation.MinInt32(property.FindPropertyRelative("y"), min[1]);
                        IMGUIValidation.MinInt32(property.FindPropertyRelative("z"), min[2]);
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