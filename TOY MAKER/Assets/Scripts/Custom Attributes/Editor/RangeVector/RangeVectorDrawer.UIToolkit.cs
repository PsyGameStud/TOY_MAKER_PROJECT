#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CustomAttributes
{
    public partial class RangeVectorDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            RangeVectorAttribute atr = (RangeVectorAttribute)attribute;
            
            int componentIndex = 0;
            
            switch (property.propertyType)
            {
                case SerializedPropertyType.Vector2 or SerializedPropertyType.Vector3 or SerializedPropertyType.Vector4:

                    Foldout vectorFoldout = CreatePropertyFoldout(property);

                    foreach (SerializedProperty componentProperty in property.Copy())
                    {
                        vectorFoldout.Add(CreateFloatComponentField(componentProperty, atr, componentIndex));
                        componentIndex++;
                    }
                    
                    return vectorFoldout;

                case SerializedPropertyType.Vector2Int or SerializedPropertyType.Vector3Int:

                    Foldout vectorIntFoldout = CreatePropertyFoldout(property);

                    foreach (SerializedProperty componentProperty in property.Copy())
                    {
                        vectorIntFoldout.Add(CreateInt32ComponentField(componentProperty, atr, componentIndex));
                        componentIndex++;
                    }
                    
                    return vectorIntFoldout;

                default:

                    return new Label(INVALID_TYPE_MESSAGE);
            }
        }

        private Foldout CreatePropertyFoldout(SerializedProperty property)
        {
            Foldout foldout =  new()
            {
                text = preferredLabel,
                tooltip = property.tooltip,
                // viewDataKey = property.propertyPath,
                bindingPath = property.propertyPath
            };
            
            return foldout;
        }
        
        private VisualElement CreateFloatComponentField(SerializedProperty property, RangeVectorAttribute atr,
            int componentIndex)
        {
            Slider componentSlider =
                new(property.displayName, atr.Min[componentIndex], atr.Max[componentIndex])
            {
                bindingPath = property.propertyPath,
                showInputField = true
            };
                        
            componentSlider.AddToClassList(Slider.alignedFieldUssClassName);
            
            return componentSlider;
        }
        
        private VisualElement CreateInt32ComponentField(SerializedProperty property, RangeVectorAttribute atr,
            int componentIndex)
        {
            SliderInt componentSlider =
                new(property.displayName, MathUtils.RoundToInt32Safely(atr.Min[componentIndex]),
                    MathUtils.RoundToInt32Safely(atr.Max[componentIndex]))
                {
                    bindingPath = property.propertyPath,
                    showInputField = true
                };
                        
            componentSlider.AddToClassList(SliderInt.alignedFieldUssClassName);

            return componentSlider;
        }
    }
}

#endif