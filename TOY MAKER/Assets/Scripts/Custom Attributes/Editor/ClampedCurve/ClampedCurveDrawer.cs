using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    [CustomPropertyDrawer(typeof(ClampedCurveAttribute))]
    public partial class ClampedCurveDrawer : PropertyDrawer
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(ClampedCurveAttribute)} is only compatible with AnimationCurve type";
        
        private ClampedCurveAttribute _atr;
        private bool _isInitialized; 
        
#if HORNY_ATTRIBUTES_DONT_CACHE_COLORS
        private Palette _palette;
#else
        private Color _color;
#endif
        
        private void Initialize()
        {
            if (_isInitialized)
                return;
            
            _atr = (ClampedCurveAttribute)attribute;
            
            Palette palette = null;
            GUIUtils.GetEditorPalette(ref palette, "Curve Palette");
            
#if HORNY_ATTRIBUTES_DONT_CACHE_COLORS
            _palette = palette;
#else
            _color = palette.GetColor(_atr.Color);
#endif
            
            _isInitialized = true;
        }
    }
}