using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class PropertyButtonDrawer
    {
        private const float PADDING = 2f;
        private GUIContent _buttonContent;
        
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            PropertyButtonAttribute atr = (PropertyButtonAttribute)attribute;
            CacheGUIContent(atr);
            Rect buttonRect = GetButtonRect(ref position);
            EditorGUI.PropertyField(position, property, includeChildren: true);
            
            if (!GUI.Button(buttonRect, _buttonContent))
                return;
            
            SerializedObject so = property.serializedObject;
            
            so.ApplyModifiedProperties();
            so.Update();
            
            OnButtonClicked(property, atr);
                
            so.ApplyModifiedProperties();
            so.Update();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }

        private void CacheGUIContent(PropertyButtonAttribute atr)
        {
            _buttonContent ??= new GUIContent(atr.Title, atr.Tooltip);
        }
        
        private Rect GetButtonRect(ref Rect position)
        {
            Vector2 buttonSize = GUI.skin.button.CalcSize(_buttonContent);

            Rect buttonRect = new()
            {
                x = position.xMax - buttonSize.x,
                y = position.y,
                width = buttonSize.x,
                height = position.height
            };
            position.width -= buttonRect.width + PADDING;
            
            return buttonRect;
        }
    }
}