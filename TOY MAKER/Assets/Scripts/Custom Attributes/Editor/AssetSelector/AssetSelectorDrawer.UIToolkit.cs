// #define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using System.Numerics;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CustomAttributes.Editor
{
    public partial class AssetSelectorDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference)
            {
                return new Label(INVALID_TYPE_MESSAGE);
            }
        
            Initialize(property);
            
            VisualElement root = new()
            {
                style = { flexDirection = FlexDirection.Row, flexGrow = 1f, flexShrink = 1f }
            };
            
            ObjectField objectField = new(preferredLabel)
            {
                objectType = fieldInfo.GetSerializedFieldType(),
                allowSceneObjects = false,
            };

            DropdownField dropdownField = new DropdownField()
            {
                value = "Druzhok"
            };
            
            dropdownField.RegisterCallback<ClickEvent, SerializedProperty>(OnDropdownClicked, property);
                
            objectField.AddToClassList(ObjectField.alignedFieldUssClassName);
            // root.AddToClassList(ObjectField.alignedFieldUssClassName);
            
            root.Add(objectField);
            root.Add(dropdownField);
            
            return root;
        }

        private void OnDropdownClicked(ClickEvent evt, SerializedProperty property)
        {
            // _lastSelectedProperty = property;
            // Vector2 point = position.position +
            //                 new Vector2(position.width * 0.5f, EditorGUIUtility.singleLineHeight * 2f);
            // point = EditorGUIUtility.PointsToPixels(GUIUtility.GUIToScreenPoint(point));
            SearchWindow.Open(new SearchWindowContext(evt.position, 150), _searchPopup);
        }
    }
}

#endif