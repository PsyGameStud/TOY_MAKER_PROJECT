using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    [CustomPropertyDrawer(typeof(SexyHeaderAttribute))]
    public partial class SexyHeaderDrawer : DecoratorDrawer
    {
        private static Palette _textPalette;
        private static Palette _backgroundPalette;
        private static Texture2D _fadedBackgroundNone;
        private static Texture2D _fadedBackgroundBoth;
        private static Texture2D _fadedBackgroundLeft;
        private static Texture2D _fadedBackgroundRight;
        
        private SexyHeaderAttribute _atr;
#if !HORNY_ATTRIBUTES_DONT_CACHE_COLORS
        private Color _textColor;
        private Color _backgroundColor;
#endif
        private Texture2D _texture;
        private bool _isInitialized;
        
        private void Initialize()
        {
            if (_isInitialized)
                return;
            
            _atr = (SexyHeaderAttribute)attribute;
            
            GUIUtils.GetEditorPalette(ref _textPalette, "Header Text Palette");
            GUIUtils.GetEditorPalette(ref _backgroundPalette, "Header Background Palette");
            GUIUtils.GetEditorTexture(ref _fadedBackgroundNone, "FadedBackground None");
            GUIUtils.GetEditorTexture(ref _fadedBackgroundBoth, "FadedBackground Both");
            GUIUtils.GetEditorTexture(ref _fadedBackgroundLeft, "FadedBackground Left");
            GUIUtils.GetEditorTexture(ref _fadedBackgroundRight, "FadedBackground Right");
            
#if !HORNY_ATTRIBUTES_DONT_CACHE_COLORS
            _textColor = _textPalette.GetColor(_atr.TextColor);
            _backgroundColor = _backgroundPalette.GetColor(_atr.BackgroundColor);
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