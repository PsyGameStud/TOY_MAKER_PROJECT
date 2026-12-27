// #define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

namespace CustomAttributes.Editor
{
    public partial class RandomDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            switch(property.propertyType)
            {
                case SerializedPropertyType.Integer or SerializedPropertyType.Float:
                    
                    return CreateProperty(property);
                
                default:
                    
                    return new Label(INVALID_TYPE_MESSAGE.text);
            }
        }

        private VisualElement CreateProperty(SerializedProperty property)
        {
            VisualElement container = new()
            {
                style = { flexDirection = FlexDirection.Row }
            };
            
            // numeric field instead:
            
            
            GUIContent singleButtonContent = GUIUtilities.RandomizeSingleButtonContent;
            
            Button singleButton = new Button
            {
                // text = "Button",
                tooltip = singleButtonContent.tooltip,
                style =
                {
                    backgroundImage = new StyleBackground(singleButtonContent.image as Texture2D)
                }
            };
            
            GUIContent individuallyButtonContent = GUIUtilities.RandomizeIndividuallyButtonContent;
            
            Button individuallyButton = new Button
            {
                // text = "Button",
                tooltip = individuallyButtonContent.tooltip,
                style =
                {
                    backgroundImage = new StyleBackground(individuallyButtonContent.image as Texture2D)
                }
            };
            
            
            BindableElement propertyField;

            switch (property.numericType)
            {
                case SerializedPropertyNumericType.Int8 or SerializedPropertyNumericType.Int16
                    or SerializedPropertyNumericType.Int32:
                    
                    IntegerField int32Field = new(preferredLabel);
                    propertyField = int32Field;
                    singleButton.RegisterCallback<ClickEvent, IntegerField>(OnRandomizeSingleInt32ButtonClicked,
                        int32Field);
                    individuallyButton.RegisterCallback<ClickEvent, (SerializedProperty, IntegerField)>(OnRandomizeIndividuallyInt32ButtonClicked, (property, int32Field));
                    
                    int32Field.TrackPropertyValue(property, OnPropertyChangedCallback);
                    int32Field.BindProperty(property);
                    
                    break;
                
                case SerializedPropertyNumericType.UInt8 or SerializedPropertyNumericType.UInt16
                    or SerializedPropertyNumericType.UInt32:
                    
                    UnsignedIntegerField uint32Field = new(preferredLabel);
                    propertyField = uint32Field;
                    singleButton.RegisterCallback<ClickEvent, UnsignedIntegerField>(
                        OnRandomizeSingleUInt32ButtonClicked, uint32Field);
                    break;
                
                case SerializedPropertyNumericType.Int64:
                    
                    LongField int64Field = new(preferredLabel);
                    propertyField = int64Field;
                    singleButton.RegisterCallback<ClickEvent, LongField>(OnRandomizeSingleInt64ButtonClicked,
                        int64Field);
                    break;
                    
                case SerializedPropertyNumericType.UInt64:
                    
                    UnsignedLongField uint64Field = new(preferredLabel);
                    propertyField = uint64Field;
                    singleButton.RegisterCallback<ClickEvent, UnsignedLongField>(OnRandomizeSingleUInt64ButtonClicked,
                        uint64Field);
                    break;
                    
                case SerializedPropertyNumericType.Float:
                    
                    FloatField floatField = new(preferredLabel);
                    propertyField = floatField;
                    singleButton.RegisterCallback<ClickEvent, FloatField>(OnRandomizeSingleFloatButtonClicked,
                        floatField);
                    break;
                    
                case SerializedPropertyNumericType.Double:
                    
                    DoubleField doubleField = new(preferredLabel);
                    propertyField = doubleField;
                    singleButton.RegisterCallback<ClickEvent, DoubleField>(OnRandomizeSingleDoubleButtonClicked,
                        doubleField);
                    break;
                    
                default:
                    
                    propertyField = new BindableElement();
                    break;
            }
            
            propertyField.AddToClassList(TextField.alignedFieldUssClassName);
            
            propertyField.style.flexGrow = 1f;
            propertyField.style.flexShrink = 1f;
            // propertyField.bindingPath = property.propertyPath;
            
            // propertyField.RegisterCallback<ChangeEvent>();
            // propertyField.Bind(property.serializedObject);
            // propertyField.TrackPropertyValue(null);
            
            container.Add(propertyField);
            container.Add(singleButton);
            container.Add(individuallyButton);
            
            return container;
        }

        private void Callback(SerializedPropertyChangeEvent evt, IntegerField userargs)
        {
            Debug.Log(nameof(Callback));
        }

        private void OnPropertyChangedCallback(SerializedProperty obj)
        {
            Debug.Log(obj.intValue);
        }

        private void OnRandomizeIndividuallyInt32ButtonClicked(ClickEvent evt, (SerializedProperty property, IntegerField field) tuple)
        {
            Debug.Log(nameof(OnRandomizeIndividuallyInt32ButtonClicked));
            
            tuple.property = tuple.property.Copy();
            tuple.field.Unbind();
            tuple.field.TrackPropertyValue(tuple.property, OnPropertyChangedCallback);
            tuple.field.BindProperty(tuple.property);

            
            tuple.property.intValue = 123456789;


            // tuple.field.value = tuple.property.intValue;
            // tuple.field.BindProperty(tuple.property);
        }

        private static void OnRandomizeSingleInt32ButtonClicked(ClickEvent evt, IntegerField field)
        {
            field.value = -100500;
        }
        
        private static void OnRandomizeSingleUInt32ButtonClicked(ClickEvent evt, UnsignedIntegerField field)
        {
            field.value = 3500u;
        }
        
        private static void OnRandomizeSingleInt64ButtonClicked(ClickEvent evt, LongField field)
        {
            field.value = -35000L;
        }
        
        private static void OnRandomizeSingleUInt64ButtonClicked(ClickEvent evt, UnsignedLongField field)
        {
            field.value = 3500ul;
        }
        
        private static void OnRandomizeSingleFloatButtonClicked(ClickEvent evt, FloatField field)
        {
            field.value = 100500f;
        }
        
        private static void OnRandomizeSingleDoubleButtonClicked(ClickEvent evt, DoubleField field)
        {
            field.value = 100500.0;
        }
    }
}

#endif