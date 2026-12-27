using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public partial class RandomDrawer
    {
        private const float BUTTON_WIDTH_TO_HEIGHT_RATIO = 1.05f;
        private const float PADDING = 2f;
        
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Float &&
                property.propertyType != SerializedPropertyType.Integer)
            {
                EditorGUI.LabelField(position, label, INVALID_TYPE_MESSAGE);
                return;
            }
            
            Initialize();
            ComputeRects(property, ref position, out Rect button1Rect, out Rect button2Rect);
            EditorGUI.PropertyField(position, property, label);
            DrawButtonsGUI(property, button1Rect, button2Rect);
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label);
        }
        
        private static void ComputeRects(SerializedProperty property, ref Rect position, out Rect button1Rect,
            out Rect button2Rect)
        {
            float buttonWidth = MathUtils.RoundToEven(position.height * BUTTON_WIDTH_TO_HEIGHT_RATIO);
            
            if (property.serializedObject.isEditingMultipleObjects)
            {
                position.width -= 2f * (buttonWidth + PADDING);
                
                button1Rect = new Rect
                {
                    x = position.xMax + PADDING,
                    y = position.y,
                    width = buttonWidth,
                    height = position.height
                };

                button2Rect = new Rect
                {
                    x = button1Rect.xMax + PADDING,
                    y = position.y,
                    width = buttonWidth,
                    height = position.height
                };
            }
            else
            {
                position.width -= buttonWidth + PADDING;
                
                button1Rect = new Rect
                {
                    x = position.xMax + PADDING,
                    y = position.y,
                    width = buttonWidth,
                    height = position.height
                };

                button2Rect = new Rect();
            }
        }
        
        private void DrawButtonsGUI(SerializedProperty property, in Rect button1Rect, in Rect button2Rect)
        {
            if (property.serializedObject.isEditingMultipleObjects)
            {
                if (GUI.Button(button1Rect, _randomizeIndividuallyButtonContent,
                        GUIUtils.IconButtonStyle))
                {
                    RandomizeIndividually(property);
                }

                if (GUI.Button(button2Rect, _randomizeGroupButtonContent, GUIUtils.IconButtonStyle))
                {
                    RandomizeGroup(property);
                }
            }
            else
            {
                if (GUI.Button(button1Rect, _randomizeSingleButtonContent, GUIUtils.IconButtonStyle))
                {
                    RandomizeGroup(property);
                }
            }
        }
    }
}