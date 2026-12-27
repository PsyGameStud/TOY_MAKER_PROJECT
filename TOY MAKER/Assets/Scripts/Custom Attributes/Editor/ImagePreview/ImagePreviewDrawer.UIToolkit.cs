// #define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

// No direct UI Toolkit analogue yet:
// https://forum.unity.com/threads/create-large-object-field-at-ui-builder.1387770/#post-8740623
// This implementation mimics the IMGUI behavior but is not as convenient:
// - tiny selector button (can't be stretched though because becomes ugly)
// - doesnt't ping texture on click

namespace CustomAttributes
{
    public partial class ImagePreviewDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            Initialize();
            
            if (_typeIsInvalid)
            {
                return new Label(INVALID_TYPE_MESSAGE);
            }
            
            ObjectField field = new(preferredLabel)
            {
                allowSceneObjects = false,
                objectType = _propertyType,
                style = { height = _propertyHeight }
            };
            
            // enlarging image
            IStyle imageStyle = field.Q<Image>().style;
            imageStyle.width = _propertyHeight - 4;
            imageStyle.height = _propertyHeight - 4;
            imageStyle.maxWidth = _propertyHeight - 4;
            imageStyle.maxHeight = _propertyHeight - 4;
            
            // making label's width adjustable
            IStyle labelStyle = field.Q<Label>().style;
            labelStyle.flexGrow = 1f;
            labelStyle.flexShrink = 1f;
            
            // making image control rect of fixed width
            IStyle controlStyle = field[1].style;
            controlStyle.flexGrow = 100f;
            controlStyle.flexShrink = 0f;
            controlStyle.width = 80f;
            controlStyle.maxWidth = 80f;
            
            // Hiding image name label
            IStyle imageLabelStyle = field[1].Q<Label>().style;
            imageLabelStyle.display = DisplayStyle.None;
            
            // field.AddToClassList(ObjectField.alignedFieldUssClassName);
            
            return field;
        }
    }
}

#endif