using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class RangeVectorDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            RangeVectorAttribute atr = (RangeVectorAttribute)attribute;
            
            int componentIndex = 0;
            
            switch (property.propertyType)
            {
                case SerializedPropertyType.Vector2 or SerializedPropertyType.Vector3 or SerializedPropertyType.Vector4:
                    
                    DrawFoldout(ref position, property, label);
                    if (property.isExpanded)
                    {
                        EditorGUI.indentLevel++;
                        
                        foreach (SerializedProperty componentProperty in property.Copy())
                        {
                            DrawFloatComponentProperty(ref position, componentProperty, atr, componentIndex);
                            componentIndex++;
                        }
                        
                        EditorGUI.indentLevel--;
                    }
                    break;
                
                case SerializedPropertyType.Vector2Int or SerializedPropertyType.Vector3Int:
                    
                    DrawFoldout(ref position, property, label);
                    if (property.isExpanded)
                    {
                        EditorGUI.indentLevel++;
                        
                        foreach (SerializedProperty componentProperty in property.Copy())
                        {
                            DrawInt32ComponentProperty(ref position, componentProperty, atr, componentIndex);
                            componentIndex++;
                        }
                        
                        EditorGUI.indentLevel--;
                    }
                    break;
                
                default:
                    
                    EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                    break;
            }
        }
        
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            int visibleLinesCount = GetVisibleLinesCount(property);
            return visibleLinesCount * EditorGUIUtility.singleLineHeight +
                   (visibleLinesCount - 1) * EditorGUIUtility.standardVerticalSpacing;
        }

        private static void DrawFoldout(ref Rect position, SerializedProperty property, GUIContent label)
        {
            position.height = EditorGUIUtility.singleLineHeight;
            EditorGUI.BeginProperty(position, label, property);
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, label, true);
            EditorGUI.EndProperty();
        }
        
        private static void DrawFloatComponentProperty(ref Rect position, SerializedProperty property,
            RangeVectorAttribute atr, int componentIndex)
        {
            position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.Slider(position, property, atr.Min[componentIndex], atr.Max[componentIndex]);
        }
        
        private static void DrawInt32ComponentProperty(ref Rect position, SerializedProperty property,
            RangeVectorAttribute atr, int componentIndex)
        {
            position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.IntSlider(position, property, MathUtils.RoundToInt32Safely(atr.Min[componentIndex]),
                MathUtils.RoundToInt32Safely(atr.Max[componentIndex]));
        }
        
        private static int GetVisibleLinesCount(SerializedProperty property)
        {
            if (property.isExpanded)
            {
                return property.propertyType switch
                {
                    SerializedPropertyType.Vector2 => 3,
                    SerializedPropertyType.Vector3 => 4,
                    SerializedPropertyType.Vector4 => 5,
                    SerializedPropertyType.Vector2Int => 3,
                    SerializedPropertyType.Vector3Int => 4,
                    _ => 1
                };
            }
            else
            {
                return 1;
            }
        }
    }
}