#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CustomAttributes
{
    public partial class ReadOnlyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            PropertyField propertyField = new(property, preferredLabel);
            propertyField.SetEnabled(false);
            return propertyField;
        }
    }
}

#endif