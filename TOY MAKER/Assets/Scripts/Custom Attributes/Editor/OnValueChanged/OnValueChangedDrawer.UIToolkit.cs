// #define ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

namespace CustomAttributes
{
    public partial class OnValueChangedDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            OnValueChangedAttribute atr = (OnValueChangedAttribute) attribute;
            Debug.Log($"{property.displayName} is array: {property.isArray}");
            PropertyField propertyField = new(property, preferredLabel);
            propertyField.RegisterValueChangeCallback(OnValueChanged);
            return propertyField;
        }
        
        private void OnValueChanged(SerializedPropertyChangeEvent evt)
        {
            
        }
    }
}

#endif