#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomAttributes
{
    public partial class MatrixDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.type != "Matrix4x4f")
                return new Label(INVALID_TYPE_MESSAGE);
            
            Foldout root = new()
            {
                text = preferredLabel,
                viewDataKey = property.propertyPath
            };
            
            for (int i = 0; i < 4; i++)
            {
                VisualElement row = new()
                {
                    style = { flexDirection = FlexDirection.Row }
                };
                
                for (int j = 0; j < 4; j++)
                {
                    VisualElement elementContainer = new()
                    {
                        style =
                        {
                            flexGrow = 1f, flexBasis = 1f, marginRight = j == 3 ? 0f : HORIZONTAL_PADDING,
                            marginBottom = i == 3 ? 0f : VERTICAL_PADDING
                        }
                    };
                    
                    FloatField elementField = new($"M{i}{j}")
                    {
                        bindingPath = $"e{i}{j}",
                        tooltip = $"M{i}{j}",
                        style = { marginLeft = 0f, marginRight = 0f, marginBottom = 0f }
                    };

                    elementField.labelElement.style.fontSize = 11;
                    ColorUtility.TryParseHtmlString("D2D2D2", out var color);
                    color.a *= 0.5f;
                    elementField.labelElement.style.color = color;
                    elementField.labelElement.style.minWidth = 25f;
                    elementField.labelElement.style.maxWidth = 25f;

                    elementContainer.Add(elementField);
                    
                    if (i < 3)
                    {
                        Image elementImage = new()
                        {
                            image = Texture2D.whiteTexture,
                            tintColor = COLORS[j],
                            scaleMode = ScaleMode.StretchToFill,
                            style = { height = 2f, paddingLeft = 2f, paddingRight = 2f }
                        };
                        
                        elementContainer.Add(elementImage);
                    }
                    
                    row.Add(elementContainer);
                }
                
                root.bindingPath = property.propertyPath;
                root.Add(row);
            }
            
            return root;
        }
    }
}

#endif