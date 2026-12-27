using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class StandaloneButtonDrawer
    {
        private GUIContent _buttonContent;
        private GUIStyle _buttonStyle;
        
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            StandaloneButtonAttribute atr = (StandaloneButtonAttribute)attribute;

            CacheGUI(property, atr);
            
            position = EditorGUI.IndentedRect(position);
            ComputeRect(ref position, atr);

            if (!GUI.Button(position, _buttonContent, _buttonStyle))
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
            StandaloneButtonAttribute atr = (StandaloneButtonAttribute)attribute;
            CacheGUI(property, atr);
            return GetButtonHeight() + atr.TopIndent + atr.BottomIndent;
        }

        private void CacheGUI(SerializedProperty property, StandaloneButtonAttribute atr)
        {
            _buttonContent ??= new GUIContent(atr.Title, property.tooltip);
            _buttonStyle ??= new GUIStyle(GUI.skin.button)
            {
                fontSize = atr.FontSize
            };
        }

        private void ComputeRect(ref Rect position, StandaloneButtonAttribute atr)
        {
            Vector2 size = _buttonStyle.CalcSize(_buttonContent);

            float minWidth = size.x;
            float maxWidth = position.width;
            float width = Mathf.Clamp(atr.Width, minWidth, maxWidth);

            position.x = position.x + position.width * 0.5f - width * 0.5f;
            position.y += atr.TopIndent;
            position.width = width;
            position.height -= atr.TopIndent + atr.BottomIndent;
        }
        
        private float GetButtonHeight()
        {
            Vector2 size = _buttonStyle.CalcSize(_buttonContent);
            float minHeight = EditorGUIUtility.singleLineHeight;
            float height = Mathf.Max(MathUtils.RoundToEven(size.y), minHeight);
            return height;
        }
    }
}