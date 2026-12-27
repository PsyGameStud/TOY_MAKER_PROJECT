#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(ToggleLeftAttribute))]
    public class ToggleLeftDrawer : PropertyDrawer
    {
#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.Boolean)
                return new VisualElement(); // implement

            Toggle toggle = new Toggle()
            {
                text = preferredLabel
            };

            toggle.Q<Label>().style.marginLeft = 3f;
            //toggle[0][1].style.marginLeft = new StyleLength(50f);

            toggle.bindingPath = property.propertyPath;

            return toggle;
        }

#endif

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType == SerializedPropertyType.Boolean)
            {
                label = EditorGUI.BeginProperty(position, label, property);
                EditorGUI.BeginChangeCheck();
                bool toggle = EditorGUI.ToggleLeft(position, label, property.boolValue);
                if (EditorGUI.EndChangeCheck())
                {
                    property.boolValue = toggle;
                }
                EditorGUI.EndProperty();
            }
            else
            {
                EditorGUI.LabelField(position, label,
                    new GUIContent($"{nameof(ToggleLeftAttribute)} is only compatible with bool type."));
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label);
        }
    }
}