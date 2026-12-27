using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public partial class AssetSelectorDrawer
    {
        private const float DROPDOWN_WIDTH_FACTOR = 1.05f;
        private const float PADDING = 2f;
        
        private GUIStyle _dropdownStyle;
        
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference)
            {
                EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                return;
            }
            
            Initialize();
            
            _dropdownStyle ??= new GUIStyle(EditorStyles.popup);
            
            UpdateDropdownContentAndStyle(property);
            
            float dropdownWidth = _dropdownStyle is null
                ? _atr.DropdownMaxWidth
                : Mathf.Clamp(Mathf.Round(DROPDOWN_WIDTH_FACTOR * _dropdownStyle.CalcSize(_dropdownLabel).x),
                    _atr.DropdownMinWidth, _atr.DropdownMaxWidth);
            
            position.width -= dropdownWidth + PADDING;
            
            EditorGUI.PropertyField(position, property, label, true);

            position.x += position.width + PADDING;
            position.width = dropdownWidth;

            if (EditorGUI.DropdownButton(position, _dropdownLabel, FocusType.Passive, _dropdownStyle))
            {
                _cachedProperty = property;
                Vector2 point = position.position +
                                new Vector2(position.width * 0.5f, EditorGUIUtility.singleLineHeight * 2f);
                point = EditorGUIUtility.PointsToPixels(GUIUtility.GUIToScreenPoint(point));
                SearchWindow.Open(new SearchWindowContext(point, position.width), _searchPopup);
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, true);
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
                _dropdownLabel.text =
                    property.objectReferenceValue == null ? "Null" : property.objectReferenceValue.name;
                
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