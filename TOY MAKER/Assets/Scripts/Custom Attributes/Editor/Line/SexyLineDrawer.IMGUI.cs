using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public partial class SexyLineDrawer
    {
        public override void OnGUI(Rect position)
        {
            Initialize();
            position = EditorGUI.IndentedRect(position);
            ComputeRect(ref position);
            DrawLine(position);
        }
        
        public override float GetHeight()
        {
            Initialize();
            
            // Looks like Unity automatically adds EditorGUIUtility.standardVerticalSpacing
            // before our control because we have two extra pixels' space at the top.
            
            // But it doesn't add EditorGUIUtility.standardVerticalSpacing at the bottom,
            // so we should handle it manually
            
            // Therefore, we subtract it from the total height here, and later, at OnGUI,
            // we add it back and move our property up.
            
            return _atr.TopIndent + _atr.BottomIndent + _atr.Height + EditorGUIUtility.standardVerticalSpacing;
        }
        
        private void ComputeRect(ref Rect position)
        {
            position.height -= EditorGUIUtility.standardVerticalSpacing;
            position.y += _atr.TopIndent;
            position.height -= _atr.TopIndent + _atr.BottomIndent;
        }
        
        private void DrawLine(in Rect rect)
        {
            float radius = rect.height * 0.2f;
            
            #if HORNY_ATTRIBUTES_DONT_CACHE_COLORS
            Color color = GUI.color * _palette.GetColor(_atr.Color);
            #else
            Color color = GUI.color * _color;
            #endif
            
            GUI.DrawTexture(rect, _texture, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero, radius);
        }
    }
}