// #define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEngine.UIElements;

namespace CustomAttributes
{    
    public partial class MinMaxSliderDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.Vector2 &&
                property.propertyType != SerializedPropertyType.Vector2Int)
            {
                return new Label(INVALID_TYPE_MESSAGE);
            }
            
            MinMaxSliderAttribute atr = (MinMaxSliderAttribute)attribute;
            MinMaxSlider sliderField = new(preferredLabel, atr.Min, atr.Max);
            sliderField.bindingPath = property.propertyPath;
            sliderField.AddToClassList(MinMaxSlider.alignedFieldUssClassName);
            return sliderField;
        }
    }
}

#endif