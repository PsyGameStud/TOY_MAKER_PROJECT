// #define ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEngine.UIElements;

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

namespace CustomAttributes.Editor
{
    public partial class SubclassSelectorDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            return base.CreatePropertyGUI(property);
        }
    }
}

#endif