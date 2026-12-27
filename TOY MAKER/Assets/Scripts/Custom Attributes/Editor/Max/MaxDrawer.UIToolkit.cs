#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

// we could check if DelayedAttribute is applied to this field 

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CustomAttributes
{
    public partial class MaxDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.Float &&
                property.propertyType != SerializedPropertyType.Integer)
            {
                return new Label(INVALID_TYPE_MESSAGE);
            }

            float max = ((MaxAttribute)attribute).Max;
            
            BindableElement numericField;
            
            switch (property.numericType)
            {
                case SerializedPropertyNumericType.Int8 or SerializedPropertyNumericType.Int16
                    or SerializedPropertyNumericType.Int32:
                    
                    IntegerField int32Field = new(preferredLabel);
                    int32Field.RegisterCallback<ChangeEvent<int>, (IntegerField, float)>(
                        UIToolkitValidation.MaxInt32, (int32Field, max));
                    numericField = int32Field;
                    break;
                
                case SerializedPropertyNumericType.UInt8 or SerializedPropertyNumericType.UInt16
                    or SerializedPropertyNumericType.UInt32:
                    
                    UnsignedIntegerField uint32Field = new(preferredLabel);
                    uint32Field.RegisterCallback<ChangeEvent<uint>, (UnsignedIntegerField, float)>(
                        UIToolkitValidation.MaxUInt32, (uint32Field, max));
                    numericField = uint32Field;
                    break;
                
                case SerializedPropertyNumericType.Int64:
                    
                    LongField int64Field = new(preferredLabel);
                    int64Field.RegisterCallback<ChangeEvent<long>, (LongField, float)>(
                        UIToolkitValidation.MaxInt64, (int64Field, max));
                    numericField = int64Field;
                    break;
                
                case SerializedPropertyNumericType.UInt64:
                    
                    UnsignedLongField uint64Field = new(preferredLabel);
                    uint64Field.RegisterCallback<ChangeEvent<ulong>, (UnsignedLongField, float)>(
                        UIToolkitValidation.MaxUInt64, (uint64Field, max));
                    numericField = uint64Field;
                    break;
                
                case SerializedPropertyNumericType.Float:
                    
                    FloatField floatField = new(preferredLabel);
                    floatField.RegisterCallback<ChangeEvent<float>, (FloatField, float)>(
                        UIToolkitValidation.MaxFloat, (floatField, max));
                    numericField = floatField;
                    break;
                
                case SerializedPropertyNumericType.Double:
                    
                    DoubleField doubleField = new(preferredLabel);
                    doubleField.RegisterCallback<ChangeEvent<double>, (DoubleField, float)>(
                        UIToolkitValidation.MaxDouble, (doubleField, max));
                    numericField = doubleField;
                    break;
                
                default:

                    numericField = new BindableElement();
                    break;
            }
            
            numericField.tooltip = property.tooltip;
            numericField.bindingPath = property.propertyPath;
            numericField.AddToClassList(TextField.alignedFieldUssClassName);
            
            return numericField;
        }
    }
}

#endif