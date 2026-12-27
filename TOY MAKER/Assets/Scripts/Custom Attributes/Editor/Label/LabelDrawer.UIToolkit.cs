#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CustomAttributes
{
    public partial class LabelDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            PropertyField prop = new(property)
            {
                label = ((LabelAttribute)attribute).Label,
                tooltip = property.tooltip
            };
            return prop;
        }
    }
}

#endif