#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEngine.UIElements;

namespace CustomAttributes
{
    public partial class MinVectorDrawer
    {
        private static readonly string[] COMPONENT_PROPERTY_NAMES =
        {
            "x",
            "y",
            "z",
            "w"
        };
        
        private static readonly string[] COMPONENT_FIELD_NAMES =
        {
            "unity-x-input",
            "unity-y-input",
            "unity-z-input",
            "unity-w-input"
        };
        
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            MinVectorAttribute atr = (MinVectorAttribute)attribute;
            
            BindableElement propertyField;
            
            switch (property.propertyType)
            {
                case SerializedPropertyType.Vector2:
                    
                    Vector2Field vector2Field = new(preferredLabel);
                    RegisterFloatComponentChangeCallback(property, vector2Field, atr, 0);
                    RegisterFloatComponentChangeCallback(property, vector2Field, atr, 1);
                    propertyField = vector2Field;
                    break;
                
                case SerializedPropertyType.Vector3:
                    
                    Vector3Field vector3Field = new(preferredLabel);
                    RegisterFloatComponentChangeCallback(property, vector3Field, atr, 0);
                    RegisterFloatComponentChangeCallback(property, vector3Field, atr, 1);
                    RegisterFloatComponentChangeCallback(property, vector3Field, atr, 2);
                    propertyField = vector3Field;
                    break;
                
                case SerializedPropertyType.Vector4:
                    
                    Vector4Field vector4Field = new(preferredLabel);
                    RegisterFloatComponentChangeCallback(property, vector4Field, atr, 0);
                    RegisterFloatComponentChangeCallback(property, vector4Field, atr, 1);
                    RegisterFloatComponentChangeCallback(property, vector4Field, atr, 2);
                    RegisterFloatComponentChangeCallback(property, vector4Field, atr, 3);
                    propertyField = vector4Field;
                    break;
                
                case SerializedPropertyType.Vector2Int:
                    
                    Vector2IntField vector2IntField = new(preferredLabel);
                    RegisterInt32ComponentChangeCallback(property, vector2IntField, atr, 0);
                    RegisterInt32ComponentChangeCallback(property, vector2IntField, atr, 1);
                    propertyField = vector2IntField;
                    break;
                
                case SerializedPropertyType.Vector3Int:
                    
                    Vector3IntField vector3IntField = new(preferredLabel);
                    RegisterInt32ComponentChangeCallback(property, vector3IntField, atr, 0);
                    RegisterInt32ComponentChangeCallback(property, vector3IntField, atr, 1);
                    RegisterInt32ComponentChangeCallback(property, vector3IntField, atr, 2);
                    propertyField = vector3IntField;
                    break;
                
                default:
                    
                    return new Label(INVALID_TYPE_MESSAGE);
            }
            
            propertyField.tooltip = property.tooltip;
            propertyField.bindingPath = property.propertyPath;
            propertyField.AddToClassList(TextField.alignedFieldUssClassName);
            
            return propertyField;
        }

        private void RegisterFloatComponentChangeCallback(SerializedProperty property, BindableElement vectorField,
            MinVectorAttribute atr, int componentIndex)
        {
            SerializedProperty componentProp = property.FindPropertyRelative(COMPONENT_PROPERTY_NAMES[componentIndex]);
            FloatField componentField = vectorField.Q<FloatField>(COMPONENT_FIELD_NAMES[componentIndex]);
            componentField.bindingPath = componentProp.propertyPath;
            componentField.RegisterCallback<ChangeEvent<float>, (FloatField, float)>(
                UIToolkitValidation.MinFloat, (componentField, atr.Min[componentIndex]));
        }

        private void RegisterInt32ComponentChangeCallback(SerializedProperty property, BindableElement vectorField,
            MinVectorAttribute atr, int componentIndex)
        {
            SerializedProperty componentProp = property.FindPropertyRelative(COMPONENT_PROPERTY_NAMES[componentIndex]);
            IntegerField componentField = vectorField.Q<IntegerField>(COMPONENT_FIELD_NAMES[componentIndex]);
            componentField.bindingPath = componentProp.propertyPath;
            componentField.RegisterCallback<ChangeEvent<int>, (IntegerField, float)>(
                UIToolkitValidation.MinInt32, (componentField, atr.Min[componentIndex]));
        }
    }
}

#endif