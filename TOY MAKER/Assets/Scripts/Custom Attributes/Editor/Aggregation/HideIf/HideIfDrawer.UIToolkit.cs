#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CustomAttributes
{
    public partial class HideIfDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            PropertyField propertyField = new(property, preferredLabel);
            propertyField.TrackSerializedObjectValue(property.serializedObject, UpdateVisibility);
            UpdateVisibility(null);
            
            return propertyField;

            void UpdateVisibility(SerializedObject _)
            {
                if (propertyField.style != null)
                    propertyField.style.display = AggregateCondition(property)
                        ? DisplayStyle.None
                        : DisplayStyle.Flex;
            }
        }
    }
}

#endif