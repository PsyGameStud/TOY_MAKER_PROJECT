using UnityEditor;
using UnityEngine;
using static CustomAttributes.PowerOfTwoAttribute;

namespace CustomAttributes
{
    public partial class PowerOfTwoDrawer
    {
        private const float SLIDER_MIN_WIDTH = 50f;
        private const float PADDING = 5f;
        
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            PowerOfTwoAttribute atr = (PowerOfTwoAttribute)attribute;
            
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer or SerializedPropertyType.Float:

                    DrawProperty(ref position, property, label, atr);
                    break;
                
                case SerializedPropertyType.Vector2 or SerializedPropertyType.Vector3 or SerializedPropertyType.Vector4
                    or SerializedPropertyType.Vector2Int or SerializedPropertyType.Vector3Int:

                    DrawFoldout(ref position, property, label);
                    if (property.isExpanded)
                    {
                        EditorGUI.indentLevel++;
                        int componentIndex = 0;
                        foreach (SerializedProperty componentProperty in property.Copy())
                        {
                            DrawProperty(ref position, componentProperty, atr, componentIndex);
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
            position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        }

        private static void DrawProperty(ref Rect position, SerializedProperty property, PowerOfTwoAttribute atr,
            int componentIndex = 0)
        {
            DrawProperty(ref position, property, new GUIContent(property.displayName), atr, componentIndex);
        }

        private static void DrawProperty(ref Rect position, SerializedProperty property, GUIContent label,
            PowerOfTwoAttribute atr, int componentIndex = 0)
        {
            position.height = EditorGUIUtility.singleLineHeight;
            
            EditorGUI.BeginProperty(position, label, property);

            Rect controlRect = EditorGUI.PrefixLabel(position, label);
            
            ComputeRects(controlRect, out Rect sliderRect, out Rect fieldRect);

            float propertyValue = 1f;
            switch (property.numericType)
            {
                case SerializedPropertyNumericType.Int8 or SerializedPropertyNumericType.Int16
                    or SerializedPropertyNumericType.Int32:
                    propertyValue = property.intValue;
                    break;
                case SerializedPropertyNumericType.UInt8 or SerializedPropertyNumericType.UInt16
                    or SerializedPropertyNumericType.UInt32:
                    propertyValue = property.uintValue;
                    break;
                case SerializedPropertyNumericType.Int64:
                    propertyValue = property.longValue;
                    break;
                case SerializedPropertyNumericType.UInt64:
                    propertyValue = property.ulongValue;
                    break;
                case SerializedPropertyNumericType.Float:
                    propertyValue = property.floatValue;
                    break;
                case SerializedPropertyNumericType.Double:
                    propertyValue = (float)property.doubleValue;
                    break;
            }

            float minPoT = atr.MinPoT[componentIndex];
            float maxPoT = atr.MaxPoT[componentIndex];
            float minExp = atr.MinExp[componentIndex];
            float maxExp = atr.MaxExp[componentIndex];
            
            float exp = GetExpFromPoT(propertyValue, minPoT, maxPoT, minExp, maxExp);
            float pot = GetPoTFromExp(exp, minExp, maxExp, minPoT, maxPoT);
            
            // NUMERIC FIELD (drawing it first so it grabs the prefix label focus)
            
            int indentLevel = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            
            EditorGUI.BeginChangeCheck();
            pot = EditorGUI.DelayedFloatField(fieldRect, GUIContent.none, pot);
            if (EditorGUI.EndChangeCheck())
            {
                exp = GetExpFromPoT(pot, minPoT, maxPoT, minExp, maxExp);
                pot = GetPoTFromExp(exp, minExp, maxExp, minPoT, maxPoT);
                AssignPropertyValue(property, pot);
            }

            EditorGUI.indentLevel = indentLevel;
            
            // SLIDER
            
            if (sliderRect.width >= SLIDER_MIN_WIDTH)
            {
                EditorGUI.BeginChangeCheck();
                exp = GUI.HorizontalSlider(sliderRect, exp, minExp, maxExp);
                
                if (EditorGUI.EndChangeCheck())
                {
                    pot = GetPoTFromExp(exp, minExp, maxExp, minPoT, maxPoT);
                    AssignPropertyValue(property, pot);
                }
            }
                    
            EditorGUI.EndProperty();
            
            position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        }
        
        private static void ComputeRects(in Rect controlRect, out Rect sliderRect, out Rect fieldRect)
        {
            fieldRect = controlRect;
            fieldRect.width = NUMERIC_FIELD_WIDTH;
            fieldRect.x = controlRect.xMax - fieldRect.width;

            sliderRect = controlRect;
            sliderRect.width -= fieldRect.width + PADDING;
        }

        private static void AssignPropertyValue(SerializedProperty property, float pot)
        {
            switch (property.numericType)
            {
                case SerializedPropertyNumericType.Int8 or SerializedPropertyNumericType.Int16
                    or SerializedPropertyNumericType.Int32:
                    property.intValue = MathUtils.RoundToInt32Safely(pot);
                    break;
                case SerializedPropertyNumericType.UInt8 or SerializedPropertyNumericType.UInt16
                    or SerializedPropertyNumericType.UInt32:
                    property.uintValue = MathUtils.RoundToUInt32Safely(pot);
                    break;
                case SerializedPropertyNumericType.Int64:
                    property.longValue = MathUtils.RoundToInt64Safely(pot);
                    break;
                case SerializedPropertyNumericType.UInt64:
                    property.ulongValue = MathUtils.RoundToUInt64Safely(pot);
                    break;
                case SerializedPropertyNumericType.Float:
                    property.floatValue = pot;
                    break;
                case SerializedPropertyNumericType.Double:
                    property.doubleValue = pot;
                    break;
            }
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