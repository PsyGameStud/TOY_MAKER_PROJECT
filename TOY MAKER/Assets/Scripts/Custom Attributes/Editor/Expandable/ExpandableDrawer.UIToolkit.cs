#define ENABLE_UI_TOOLKIT_IMPLEMENTATION
// #define DEFAULT_INSPECTOR

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Toggle = UnityEngine.UIElements.Toggle;

namespace CustomAttributes
{
    public partial class ExpandableDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            VisualElement root = new();
            
            // error message if the attribute is applied to invalid type
            
            if (property.propertyType != SerializedPropertyType.ObjectReference)
            {
                Label errorLabel = new(INVALID_TYPE_MESSAGE);
                root.Add(errorLabel);
                return root;
            }
            
            // object field
            
            ObjectField objectField = new("\0")
            {
                name = "ObjectField",
                bindingPath = property.propertyPath,
                objectType = fieldInfo.GetSerializedFieldType(),
                allowSceneObjects = true,
                style =
                {
                    overflow = Overflow.Visible
                }
            };

            objectField.AddToClassList(ObjectField.alignedFieldUssClassName);

            // foldout
            
            Foldout foldout = new()
            {
                name = "Foldout",
                value = property.isExpanded,
                text = preferredLabel,
                tooltip = property.tooltip,
                style =
                {
                    marginRight = 0f,
                    marginLeft = 0f,
                    height = 16,
                    overflow = Overflow.Visible
                }
            };

            // a container for expanded properties
            
            Box inspectorBox = new()
            {
                name = "InspectorBox",
                style =
                {
                    paddingLeft = 16
                }
            };

            // ебучий франкенштейн чтобы гармонично запердолить фолдаут внутрь лейбла

            Label objectFieldLabel = objectField.labelElement;
            objectFieldLabel.style.overflow = Overflow.Visible;

            Toggle toggle = foldout.Q<Toggle>();
            toggle.style.marginBottom = 0f;
            toggle.style.marginRight = 0f;
            toggle.style.marginTop = 0f;
            toggle.style.translate = new StyleTranslate(new Translate(-3, 0));
            
            // event subscriptions

            foldout.RegisterCallback<ChangeEvent<bool>, (SerializedProperty, VisualElement)>(OnFoldoutClicked,
                (property, root));
            objectField.RegisterCallback<ChangeEvent<Object>, (SerializedProperty, VisualElement)>(
                OnObjectReferenceChanged, (property, root));

            // element layout

            objectFieldLabel.Add(foldout);
            root.Add(objectField);
            root.Add(inspectorBox);

            // initializing
            
            UpdateVisualElements(property, root);
            
            return root;
        }
        
        private static void OnFoldoutClicked(ChangeEvent<bool> changeEvent,
            (SerializedProperty Property, VisualElement Root) tuple)
        {
            // Debug.Log("Foldout Clicked");
            tuple.Property.isExpanded = changeEvent.newValue;
            tuple.Root.Q("InspectorBox").style.display =
                tuple.Property.isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnObjectReferenceChanged(ChangeEvent<Object> evt,
            (SerializedProperty Property, VisualElement Root) tuple)
        {
            // Debug.Log("Object Reference Changed");
            UpdateVisualElements(tuple.Property, tuple.Root);
        }

        /// <summary>
        /// Displays the foldout if the expanded object is valid or hides if null
        /// </summary>
        /// <param name="property"></param>
        /// <param name="root"></param>
        private void UpdateVisualElements(SerializedProperty property, VisualElement root)
        {
            VisualElement foldout = root.Q("Foldout");
            Label objectFieldLabel = root.Q<ObjectField>("ObjectField").labelElement;
            VisualElement inspectorBox = root.Q("InspectorBox");
            
            SerializedObject expandableSO = GetExpandableSerializedObject(property);

            inspectorBox.Clear();
            
            if (expandableSO == null)
            {
                // hide foldout
                foldout.style.display = DisplayStyle.None;
                
                // change object field label
                objectFieldLabel.text = preferredLabel;
                objectFieldLabel.tooltip = property.tooltip;
                objectFieldLabel.style.paddingRight = 2f;
                objectFieldLabel.style.paddingLeft = 1f;
                objectFieldLabel.style.paddingTop = 2f;
                
                // hide inspector box
                inspectorBox.style.display = DisplayStyle.None;
            }
            else
            {
                // show foldout
                foldout.style.display = DisplayStyle.Flex;

                // clear object field label
                objectFieldLabel.text = "\0";
                objectFieldLabel.tooltip = string.Empty;
                objectFieldLabel.style.paddingRight = 0f;
                objectFieldLabel.style.paddingLeft = 0f;
                objectFieldLabel.style.paddingTop = 1f;

                // check if inspector box should be displayed
                inspectorBox.style.display = property.isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
                
                // fill properties
                FillExpandableProperties(expandableSO, inspectorBox);
            }
        }

        private void FillExpandableProperties(SerializedObject expandableSO, VisualElement inspectorBox)
        {
            #if DEFAULT_INSPECTOR
            
            SerializedProperty prop = expandableSO.GetIterator();
            bool enterChildren = true;
            while (prop.NextVisible(enterChildren))
            {
                enterChildren = false;
                
                if (prop.name == "m_Script")
                    continue;
                
                PropertyField propField = new(prop);
                propField.BindProperty(expandableSO);
                inspectorBox.Add(propField);
            }
            
            #else
            
            InspectorElement inspectorElement = new(expandableSO)
            {
                style =
                {
                    paddingBottom = 2f
                }
            };
            
            inspectorBox.Add(inspectorElement);
            
            #endif
        }
    }
}

#endif