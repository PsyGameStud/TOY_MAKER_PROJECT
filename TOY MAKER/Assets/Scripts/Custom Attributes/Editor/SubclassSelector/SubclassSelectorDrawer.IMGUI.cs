using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public partial class SubclassSelectorDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                return;
            }
            
            Initialize();
            _dropdownStyle ??= new GUIStyle(EditorStyles.popup);
            UpdateDropdownContentAndStyle(property);
            Rect popupPosition = GetPopupPosition(position);
            
            if (EditorGUI.DropdownButton(popupPosition, _dropdownLabel, FocusType.Passive, _dropdownStyle))
            {
                _lastSelectedProperty = property;
                Vector2 point = popupPosition.position + new Vector2(popupPosition.width * 0.5f, EditorGUIUtility.singleLineHeight * 2f);
                point = EditorGUIUtility.PointsToPixels(GUIUtility.GUIToScreenPoint(point));
                SearchWindow.Open(new SearchWindowContext(point, popupPosition.width), _searchPopup);
            }
            
            // if managedReferenceValue is not null, fix indent
            EditorGUI.PropertyField(position, property, label, true);
        }
        
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, true);
        }
        
        private static Rect GetPopupPosition(Rect currentPosition)
        {
            Rect popupPosition = new(currentPosition);
            
            popupPosition.x += EditorGUIUtility.labelWidth + 2f;
            popupPosition.width -= EditorGUIUtility.labelWidth + 2f;
            popupPosition.height = EditorGUIUtility.singleLineHeight;
            
            return popupPosition;
        }

        private void UpdateDropdownContentAndStyle(SerializedProperty property)
        {
            if (property.hasMultipleDifferentValues)
            {
                _dropdownLabel.text = GUIUtils.MULTIPLE_VALUES_DASH;

                Color textColor;

                textColor = _dropdownStyle.normal.textColor;
                textColor.a = 0.5f;
                _dropdownStyle.normal.textColor = textColor;

                textColor = _dropdownStyle.hover.textColor;
                textColor.a = 0.5f;
                _dropdownStyle.hover.textColor = textColor;

                textColor = _dropdownStyle.active.textColor;
                textColor.a = 0.5f;
                _dropdownStyle.active.textColor = textColor;
            }
            else
            {
                _dropdownLabel.text = GetDisplayTypeNameFromPropertyValue(property.managedReferenceValue);

                Color textColor;

                textColor = _dropdownStyle.normal.textColor;
                textColor.a = 1f;
                _dropdownStyle.normal.textColor = textColor;

                textColor = _dropdownStyle.hover.textColor;
                textColor.a = 1f;
                _dropdownStyle.hover.textColor = textColor;

                textColor = _dropdownStyle.active.textColor;
                textColor.a = 1f;
                _dropdownStyle.active.textColor = textColor;
            }
        }
    }
}