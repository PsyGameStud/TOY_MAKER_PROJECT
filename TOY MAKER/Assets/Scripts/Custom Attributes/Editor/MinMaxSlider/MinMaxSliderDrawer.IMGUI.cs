using System;
using JetBrains.Annotations;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomAttributes
{
    public partial class MinMaxSliderDrawer
    {
        private const float MIN_SLIDER_WIDTH = 50f;
        const float FIELDS_WIDTH = 55f;
        const float SLIDER_FIELD_PADDING = 5f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var atr = (MinMaxSliderAttribute)attribute;
            
            switch (property.propertyType)
            {
                case SerializedPropertyType.Vector2:
                    DrawGUI(position, property, label, atr, false);
                    break;
                case SerializedPropertyType.Vector2Int:
                    DrawGUI(position, property, label, atr, true);
                    break;
                default:
                    EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                    break;
            }
        }

        private void DrawGUI(in Rect position, SerializedProperty property, GUIContent label, MinMaxSliderAttribute atr,
            bool isInteger)
        {
            EditorGUI.BeginProperty(position, label, property);
            Rect controlRect = EditorGUI.PrefixLabel(position, label);
            EditorGUI.EndProperty();
            
            ComputeRects(controlRect, out Rect minMaxSliderRect, out Rect leftFieldRect, out Rect rightFieldRect);
            
            Vector2 newMinMaxSlider = isInteger ? property.vector2IntValue : property.vector2Value;
            
            // draw left float field
            EditorGUI.BeginProperty(leftFieldRect, GUIContent.none, property.FindPropertyRelative("x"));
            EditorGUI.BeginChangeCheck();
            newMinMaxSlider.x = property.hasMultipleDifferentValues
                ? EditorGUI.DelayedFloatField(leftFieldRect, newMinMaxSlider.x)
                : EditorGUI.FloatField(leftFieldRect, newMinMaxSlider.x);
            if (EditorGUI.EndChangeCheck())
            {
                ValidateLeftEdge(property, atr, newMinMaxSlider, isInteger);
            }
            EditorGUI.EndProperty();
            
            // draw right float field
            EditorGUI.BeginProperty(rightFieldRect, GUIContent.none, property.FindPropertyRelative("y"));
            EditorGUI.BeginChangeCheck();
            newMinMaxSlider.y = property.hasMultipleDifferentValues
                ? EditorGUI.DelayedFloatField(rightFieldRect, newMinMaxSlider.y)
                : EditorGUI.FloatField(rightFieldRect, newMinMaxSlider.y);
            if (EditorGUI.EndChangeCheck())
            {
                ValidateRightEdge(property, atr, newMinMaxSlider, isInteger);
            }
            EditorGUI.EndProperty();

            // draw min-max slider
            if (!property.hasMultipleDifferentValues && !(minMaxSliderRect.width < MIN_SLIDER_WIDTH))
            {
                EditorGUI.BeginProperty(minMaxSliderRect, GUIContent.none, property);
                EditorGUI.BeginChangeCheck();
                EditorGUI.MinMaxSlider(minMaxSliderRect, ref newMinMaxSlider.x, ref newMinMaxSlider.y,
                    atr.Min, atr.Max);
                if (EditorGUI.EndChangeCheck())
                {
                    if (isInteger)
                        property.vector2IntValue = MathUtils.RoundToIntSafely(newMinMaxSlider);
                    else
                        property.vector2Value = newMinMaxSlider;
                }
                EditorGUI.EndProperty();
            }
        }
        
        private static void ComputeRects(in Rect controlRect, out Rect minMaxSliderRect, out Rect leftFieldRect,
            out Rect rightFieldRect)
        {
            leftFieldRect = new Rect
            {
                x = controlRect.x,
                y = controlRect.y,
                width = Mathf.Min(FIELDS_WIDTH, controlRect.width * 0.5f),
                height = controlRect.height
            };

            rightFieldRect = new Rect
            {
                x = controlRect.xMax - Mathf.Min(FIELDS_WIDTH, controlRect.width * 0.5f),
                y = controlRect.y,
                width = Mathf.Min(FIELDS_WIDTH, controlRect.width * 0.5f),
                height = controlRect.height
            };

            minMaxSliderRect = new Rect
            {
                x = leftFieldRect.xMax + SLIDER_FIELD_PADDING,
                y = controlRect.y,
                width = controlRect.width - (leftFieldRect.width + leftFieldRect.width + 2f * SLIDER_FIELD_PADDING),
                height = controlRect.height
            };
        }
        
        // single value editing: clamp it between attribute's min and right slider head position
        // multiple values editing: set left value, then for each instance shift right value if necessary
        // these iteration should only happen when the user completed their input, this is why we need
        // delayed field for multi-editing
        private void ValidateLeftEdge(SerializedProperty property, [NotNull] MinMaxSliderAttribute atr,
            Vector2 newValue, bool isInteger)
        {
            if (atr == null) throw new ArgumentNullException(nameof(atr));
            newValue = MathUtils.Clamp(newValue, atr.Min, atr.Max);
            Vector2Int newValueInt = MathUtils.RoundToIntSafely(newValue);
            
            if (property.hasMultipleDifferentValues)
            {
                foreach (Object obj in property.serializedObject.targetObjects)
                {
                    SerializedObject instanceSO = new(obj);
                    instanceSO.Update();
                    SerializedProperty instanceVector2Prop = instanceSO.FindProperty(property.propertyPath);
                    SerializedProperty instancePropX = instanceVector2Prop.FindPropertyRelative("x");
                    SerializedProperty instancePropY = instanceVector2Prop.FindPropertyRelative("y");
                    if (isInteger)
                    {
                        instancePropX.intValue = newValueInt.x;
                        instancePropY.intValue = Mathf.Max(instancePropY.intValue, newValueInt.x);
                    }
                    else
                    {
                        instancePropX.floatValue = newValue.x;
                        instancePropY.floatValue = Mathf.Max(instancePropY.floatValue, newValue.x);
                    }
                    instanceSO.ApplyModifiedProperties();
                }
            }
            else
            {
                if (isInteger)
                {
                    property.FindPropertyRelative("x").intValue = Mathf.Min(newValueInt.x, newValueInt.y);
                }
                else
                {
                    property.FindPropertyRelative("x").floatValue = Mathf.Min(newValue.x, newValue.y);
                }
            }
        }
        
        // single object editing: clamp it between right slider head position and attribute's max
        // multiple objects editing: set right value, then for each instance shift left value if necessary
        // these iteration should only happen when the user completed their input, this is why we need
        // delayed field for multi-editing
        private void ValidateRightEdge(SerializedProperty property, MinMaxSliderAttribute atr, Vector2 newValue,
            bool isInteger)
        {
            newValue = MathUtils.Clamp(newValue, atr.Min, atr.Max);
            Vector2Int newValueInt = MathUtils.RoundToIntSafely(newValue);
            
            if (property.hasMultipleDifferentValues)
            {
                foreach (Object obj in property.serializedObject.targetObjects)
                {
                    SerializedObject instanceSO = new(obj);
                    instanceSO.Update();
                    SerializedProperty instanceVector2Prop = instanceSO.FindProperty(property.propertyPath);
                    SerializedProperty instancePropX = instanceVector2Prop.FindPropertyRelative("x");
                    SerializedProperty instancePropY = instanceVector2Prop.FindPropertyRelative("y");
                    if (isInteger)
                    {
                        instancePropX.intValue = Mathf.Min(instancePropX.intValue, newValueInt.y);
                        instancePropY.intValue = newValueInt.y;
                    }
                    else
                    {
                        instancePropX.floatValue = Mathf.Min(instancePropX.floatValue, newValue.y);
                        instancePropY.floatValue = newValue.y;
                    }
                    instanceSO.ApplyModifiedProperties();
                }
            }
            else
            {
                if (isInteger)
                {
                    property.FindPropertyRelative("y").intValue = Mathf.Max(newValueInt.y, newValueInt.x);
                }
                else
                {
                    property.FindPropertyRelative("y").floatValue = Mathf.Max(newValue.y, newValue.x);
                }
            }
        }
    }
}