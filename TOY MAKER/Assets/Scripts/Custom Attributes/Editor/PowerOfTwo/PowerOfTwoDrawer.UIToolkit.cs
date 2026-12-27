#define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static CustomAttributes.PowerOfTwoAttribute;

namespace CustomAttributes
{
    public partial class PowerOfTwoDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            PowerOfTwoAttribute atr = (PowerOfTwoAttribute)attribute;
            
            switch (property.propertyType)
            {
                case SerializedPropertyType.Float or SerializedPropertyType.Integer:

                    return CreateProperty(property, preferredLabel, property.tooltip, atr);

                case SerializedPropertyType.Vector2 or SerializedPropertyType.Vector3 or SerializedPropertyType.Vector4
                    or SerializedPropertyType.Vector2Int or SerializedPropertyType.Vector3Int:
                    
                    Foldout vectorFoldout = CreatePropertyFoldout(property);
                    int componentIndex = 0;
                    foreach (SerializedProperty componentProperty in property.Copy())
                    {
                        vectorFoldout.Add(CreateProperty(componentProperty, atr, componentIndex));
                        componentIndex++;
                    }
                    return vectorFoldout;
                
                default:
                    return new Label(INVALID_TYPE_MESSAGE);
            }
        }
        
        private Foldout CreatePropertyFoldout(SerializedProperty property)
        {
            return new Foldout
            {
                text = preferredLabel,
                tooltip = property.tooltip,
                viewDataKey = property.propertyPath
            };
        }

        // we will only bind input field to our serialized property
        // the slider will get log2 of the field's value
        // since the slider is not bound
        // initialize its value

        private static VisualElement CreateProperty(SerializedProperty property, PowerOfTwoAttribute atr,
            int componentIndex = 0)
        {
            return CreateProperty(property, property.displayName, property.tooltip, atr, componentIndex);
        }
        
        private static VisualElement CreateProperty(SerializedProperty property, string label, string tooltip,
            PowerOfTwoAttribute atr, int componentIndex = 0)
        {
            VisualElement container = new();
            
            SliderInt slider = new(label, (int)atr.MinExp[componentIndex], (int)atr.MaxExp[componentIndex]);
            slider.tooltip = tooltip;
            
            BindableElement field;
            
            switch (property.numericType)
            {
                case SerializedPropertyNumericType.Int8 or SerializedPropertyNumericType.Int16
                    or SerializedPropertyNumericType.Int32:
                    
                    IntegerField int32Field = new() { isDelayed = true };
                    field = int32Field;
                    slider.value = MathUtils.RoundToInt32Safely(GetExpFromPoT(property.intValue));
                    ComponentInfo<IntegerField> int32Args = new(slider, int32Field, atr, componentIndex);
                    slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<IntegerField>>(OnSliderInt32ValueChanged, int32Args);
                    field.RegisterCallback<ChangeEvent<int>, ComponentInfo<IntegerField>>(OnFieldInt32ValueChanged, int32Args);
                    
                    break;
                case SerializedPropertyNumericType.UInt8 or SerializedPropertyNumericType.UInt16
                    or SerializedPropertyNumericType.UInt32:

                    UnsignedIntegerField uint32Field = new() { isDelayed = true };
                    field = uint32Field;
                    slider.value = MathUtils.RoundToInt32Safely(GetExpFromPoT(property.uintValue));
                    ComponentInfo<UnsignedIntegerField> uint32Args = new(slider, uint32Field, atr, componentIndex);
                    slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<UnsignedIntegerField>>(OnSliderUInt32ValueChanged, uint32Args);
                    field.RegisterCallback<ChangeEvent<uint>, ComponentInfo<UnsignedIntegerField>>(OnFieldUInt32ValueChanged, uint32Args);
                    
                    break;
                case SerializedPropertyNumericType.Int64:

                    LongField int64Field = new() { isDelayed = true };
                    field = int64Field;
                    slider.value = MathUtils.RoundToInt32Safely(GetExpFromPoT(property.longValue));
                    ComponentInfo<LongField> int64Args = new(slider, int64Field, atr, componentIndex);
                    slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<LongField>>(OnSliderInt64ValueChanged, int64Args);
                    field.RegisterCallback<ChangeEvent<long>, ComponentInfo<LongField>>(OnFieldInt64ValueChanged, int64Args);
                    
                    break;
                case SerializedPropertyNumericType.UInt64:
                    
                    UnsignedLongField uint64Field = new() { isDelayed = true };
                    field = uint64Field;
                    slider.value = MathUtils.RoundToInt32Safely(GetExpFromPoT(property.ulongValue));
                    ComponentInfo<UnsignedLongField> uint64Args = new(slider, uint64Field, atr, componentIndex);
                    slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<UnsignedLongField>>(OnSliderUInt64ValueChanged, uint64Args);
                    field.RegisterCallback<ChangeEvent<ulong>, ComponentInfo<UnsignedLongField>>(OnFieldUInt64ValueChanged, uint64Args);

                    break;
                case SerializedPropertyNumericType.Float:
                    
                    FloatField floatField = new() { isDelayed = true };
                    field = floatField;
                    slider.value = MathUtils.RoundToInt32Safely(GetExpFromPoT(property.floatValue));
                    ComponentInfo<FloatField> floatArgs = new(slider, floatField, atr, componentIndex);
                    slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<FloatField>>(OnSliderFloatValueChanged, floatArgs);
                    field.RegisterCallback<ChangeEvent<float>, ComponentInfo<FloatField>>(OnFieldFloatValueChanged, floatArgs);

                    break;
                case SerializedPropertyNumericType.Double:
                    
                    DoubleField doubleField = new() { isDelayed = true };
                    field = doubleField;
                    slider.value = MathUtils.RoundToInt32Safely(GetExpFromPoT((float)property.doubleValue));
                    ComponentInfo<DoubleField> doubleArgs = new(slider, doubleField, atr, componentIndex);
                    slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<DoubleField>>(OnSliderDoubleValueChanged, doubleArgs);
                    field.RegisterCallback<ChangeEvent<double>, ComponentInfo<DoubleField>>(OnFieldDoubleValueChanged, doubleArgs);
                    
                    break;
                
                default:
                    
                    field = new BindableElement();
                    break;
            }

            field.bindingPath = property.propertyPath;
            field.style.width = NUMERIC_FIELD_WIDTH;
            
            slider.AddToClassList(SliderInt.alignedFieldUssClassName);
        
            slider.style.marginRight = 1f;
            slider.style.flexGrow = 1f;
            slider.style.flexShrink = 1f;
            
            container.style.flexDirection = FlexDirection.Row;
            
            container.Add(slider);
            container.Add(field);
            
            return container;
        }
        
        // CALLBACKS
        
        private static void OnSliderFloatValueChanged(ChangeEvent<int> evt, ComponentInfo<FloatField> args)
        {
            float pot = GetPoTFromExp(evt.newValue, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.UnregisterCallback<ChangeEvent<float>, ComponentInfo<FloatField>>(OnFieldFloatValueChanged);
            args.Field.value = pot;
            args.Field.RegisterCallback<ChangeEvent<float>, ComponentInfo<FloatField>>(OnFieldFloatValueChanged, args);
        }
        
        private static void OnFieldFloatValueChanged(ChangeEvent<float> evt, ComponentInfo<FloatField> args)
        {
            float exp = GetExpFromPoT(evt.newValue, args.MinPoT, args.MaxPoT, args.MinExp, args.MaxExp);
            float pot = GetPoTFromExp(exp, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.value = pot;
            args.Slider.UnregisterCallback<ChangeEvent<int>, ComponentInfo<FloatField>>(OnSliderFloatValueChanged);
            args.Slider.value = Mathf.RoundToInt(exp);
            args.Slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<FloatField>>(OnSliderFloatValueChanged, args);
        }
        
        private static void OnSliderDoubleValueChanged(ChangeEvent<int> evt, ComponentInfo<DoubleField> args)
        {
            float pot = GetPoTFromExp(evt.newValue, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.UnregisterCallback<ChangeEvent<double>, ComponentInfo<DoubleField>>(OnFieldDoubleValueChanged);
            args.Field.value = pot;
            args.Field.RegisterCallback<ChangeEvent<double>, ComponentInfo<DoubleField>>(OnFieldDoubleValueChanged, args);
        }
        
        private static void OnFieldDoubleValueChanged(ChangeEvent<double> evt, ComponentInfo<DoubleField> args)
        {
            float exp = GetExpFromPoT((float)evt.newValue, args.MinPoT, args.MaxPoT, args.MinExp, args.MaxExp);
            float pot = GetPoTFromExp(exp, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.value = pot;
            args.Slider.UnregisterCallback<ChangeEvent<int>, ComponentInfo<DoubleField>>(OnSliderDoubleValueChanged);
            args.Slider.value = Mathf.RoundToInt(exp);
            args.Slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<DoubleField>>(OnSliderDoubleValueChanged, args);
        }

        private static void OnSliderInt32ValueChanged(ChangeEvent<int> evt, ComponentInfo<IntegerField> args)
        {
            float pot = GetPoTFromExp(evt.newValue, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.UnregisterCallback<ChangeEvent<int>, ComponentInfo<IntegerField>>(OnFieldInt32ValueChanged);
            args.Field.value = MathUtils.RoundToInt32Safely(pot);
            args.Field.RegisterCallback<ChangeEvent<int>, ComponentInfo<IntegerField>>(OnFieldInt32ValueChanged, args);
        }
        
        private static void OnFieldInt32ValueChanged(ChangeEvent<int> evt, ComponentInfo<IntegerField> args)
        {
            float exp = GetExpFromPoT(evt.newValue, args.MinPoT, args.MaxPoT, args.MinExp, args.MaxExp);
            float pot = GetPoTFromExp(exp, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.value = MathUtils.RoundToInt32Safely(pot);
            args.Slider.UnregisterCallback<ChangeEvent<int>, ComponentInfo<IntegerField>>(OnSliderInt32ValueChanged);
            args.Slider.value = Mathf.RoundToInt(exp);
            args.Slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<IntegerField>>(OnSliderInt32ValueChanged, args);
        }
        
        private static void OnSliderUInt32ValueChanged(ChangeEvent<int> evt, ComponentInfo<UnsignedIntegerField> args)
        {
            float pot = GetPoTFromExp(evt.newValue, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.UnregisterCallback<ChangeEvent<uint>, ComponentInfo<UnsignedIntegerField>>(OnFieldUInt32ValueChanged);
            args.Field.value = MathUtils.RoundToUInt32Safely(pot);
            args.Field.RegisterCallback<ChangeEvent<uint>, ComponentInfo<UnsignedIntegerField>>(OnFieldUInt32ValueChanged, args);
        }
        
        private static void OnFieldUInt32ValueChanged(ChangeEvent<uint> evt, ComponentInfo<UnsignedIntegerField> args)
        {
            float exp = GetExpFromPoT(evt.newValue, args.MinPoT, args.MaxPoT, args.MinExp, args.MaxExp);
            float pot = GetPoTFromExp(exp, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.value = MathUtils.RoundToUInt32Safely(pot);
            args.Slider.UnregisterCallback<ChangeEvent<int>, ComponentInfo<UnsignedIntegerField>>(OnSliderUInt32ValueChanged);
            args.Slider.value = Mathf.RoundToInt(exp);
            args.Slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<UnsignedIntegerField>>(OnSliderUInt32ValueChanged, args);
        }
        
        private static void OnSliderInt64ValueChanged(ChangeEvent<int> evt, ComponentInfo<LongField> args)
        {
            float pot = GetPoTFromExp(evt.newValue, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.UnregisterCallback<ChangeEvent<long>, ComponentInfo<LongField>>(OnFieldInt64ValueChanged);
            args.Field.value = MathUtils.RoundToInt64Safely(pot);
            args.Field.RegisterCallback<ChangeEvent<long>, ComponentInfo<LongField>>(OnFieldInt64ValueChanged, args);
        }
        
        private static void OnFieldInt64ValueChanged(ChangeEvent<long> evt, ComponentInfo<LongField> args)
        {
            float exp = GetExpFromPoT(evt.newValue, args.MinPoT, args.MaxPoT, args.MinExp, args.MaxExp);
            float pot = GetPoTFromExp(exp, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.value = MathUtils.RoundToInt64Safely(pot);
            args.Slider.UnregisterCallback<ChangeEvent<int>, ComponentInfo<LongField>>(OnSliderInt64ValueChanged);
            args.Slider.value = Mathf.RoundToInt(exp);
            args.Slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<LongField>>(OnSliderInt64ValueChanged, args);
        }
        
        private static void OnSliderUInt64ValueChanged(ChangeEvent<int> evt, ComponentInfo<UnsignedLongField> args)
        {
            float pot = GetPoTFromExp(evt.newValue, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.UnregisterCallback<ChangeEvent<ulong>, ComponentInfo<UnsignedLongField>>(OnFieldUInt64ValueChanged);
            args.Field.value = MathUtils.RoundToUInt64Safely(pot);
            args.Field.RegisterCallback<ChangeEvent<ulong>, ComponentInfo<UnsignedLongField>>(OnFieldUInt64ValueChanged, args);
        }
        
        private static void OnFieldUInt64ValueChanged(ChangeEvent<ulong> evt, ComponentInfo<UnsignedLongField> args)
        {
            float exp = GetExpFromPoT(evt.newValue, args.MinPoT, args.MaxPoT, args.MinExp, args.MaxExp);
            float pot = GetPoTFromExp(exp, args.MinExp, args.MaxExp, args.MinPoT, args.MaxPoT);
            
            args.Field.value = MathUtils.RoundToUInt64Safely(pot);
            args.Slider.UnregisterCallback<ChangeEvent<int>, ComponentInfo<UnsignedLongField>>(OnSliderUInt64ValueChanged);
            args.Slider.value = Mathf.RoundToInt(exp);
            args.Slider.RegisterCallback<ChangeEvent<int>, ComponentInfo<UnsignedLongField>>(OnSliderUInt64ValueChanged, args);
        }
        
        private class ComponentInfo<T>
        {
            public readonly SliderInt Slider;
            public readonly T Field;
            public readonly float MinPoT;
            public readonly float MaxPoT;
            public readonly float MinExp;
            public readonly float MaxExp;
            
            public ComponentInfo(SliderInt slider, T field, PowerOfTwoAttribute atr, int componentIndex)
            {
                Slider = slider;
                Field = field;
                MinPoT = atr.MinPoT[componentIndex];
                MinExp = (int)atr.MinExp[componentIndex];
                MaxPoT = atr.MaxPoT[componentIndex];
                MaxExp = (int)atr.MaxExp[componentIndex];
            }
        }
    }
}

#endif