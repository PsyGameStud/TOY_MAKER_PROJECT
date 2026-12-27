#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

namespace CustomAttributes
{
    public partial class DisableIfDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            PropertyField propertyField = new(property, preferredLabel);
            propertyField.TrackSerializedObjectValue(property.serializedObject, UpdateVisibility);
            UpdateVisibility(null);
            
            return propertyField;
            
            void UpdateVisibility(SerializedObject _)
            {
                propertyField.SetEnabled(!AggregateCondition(property));
            }
        }
    }
}

#endif