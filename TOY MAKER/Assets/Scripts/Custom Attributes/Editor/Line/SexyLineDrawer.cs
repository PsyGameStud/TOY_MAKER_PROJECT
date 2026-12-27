using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    [CustomPropertyDrawer(typeof(SexyLineAttribute))]
    public partial class SexyLineDrawer : DecoratorDrawer
    {
        private static Palette _palette;
        private static Texture2D _fadedBackgroundNone;
        private static Texture2D _fadedBackgroundBoth;
        private static Texture2D _fadedBackgroundLeft;
        private static Texture2D _fadedBackgroundRight;
        
        private SexyLineAttribute _atr;
#if !HORNY_ATTRIBUTES_DONT_CACHE_COLORS
        private Color _color;
#endif
        private Texture2D _texture;
        private bool _isInitialized;
        
        private void Initialize()
        {
            if (_isInitialized)
                return;
            
            _atr = (SexyLineAttribute)attribute;
            
            GUIUtils.GetEditorPalette(ref _palette, "Line Palette");
            GUIUtils.GetEditorTexture(ref _fadedBackgroundNone, "FadedBackground None");
            GUIUtils.GetEditorTexture(ref _fadedBackgroundBoth, "FadedBackground Both");
            GUIUtils.GetEditorTexture(ref _fadedBackgroundLeft, "FadedBackground Left");
            GUIUtils.GetEditorTexture(ref _fadedBackgroundRight, "FadedBackground Right");
            
#if !HORNY_ATTRIBUTES_DONT_CACHE_COLORS
            _color = _palette.GetColor(_atr.Color);
#endif
            
            _texture = _atr.FadeMode switch
            {
                FadeMode.None => _fadedBackgroundNone,
                FadeMode.Right => _fadedBackgroundRight,
                FadeMode.Left => _fadedBackgroundLeft,
                FadeMode.Both => _fadedBackgroundBoth,
                _ => _fadedBackgroundNone
            };
            
            _isInitialized = true;
        }
    }
}