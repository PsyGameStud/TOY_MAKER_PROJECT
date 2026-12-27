// #define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomAttributes.Editor
{
    public partial class SexyLineDrawer
    {
        public override VisualElement CreatePropertyGUI()
        {
            SexyLineAttribute atr = (SexyLineAttribute)attribute;
            
            Image image = new();
            
            image.image = atr.FadeMode switch
            {
                FadeMode.None => GUIUtils.FadedBackgroundNone,
                FadeMode.Right => GUIUtils.FadedBackgroundRight,
                FadeMode.Left => GUIUtils.FadedBackgroundLeft,
                FadeMode.Both => GUIUtils.FadedBackgroundBoth,
                _ => image.image
            };

            IStyle imageStyle = image.style;

            image.scaleMode = ScaleMode.StretchToFill;
            #if HORNY_ATTRIBUTES_DONT_CACHE_COLORS
            image.tintColor = Palette.HeaderBackgroundPalette.GetColor(atr.Color);
            #else
            image.tintColor = atr.Color;
            #endif
            
            imageStyle.flexShrink = new StyleFloat(1f);
            imageStyle.flexGrow = new StyleFloat(1f);
            
            imageStyle.height = atr.Height;
            imageStyle.marginTop = atr.TopIndent;
            imageStyle.marginBottom = atr.BottomIndent;
            
            // float roundingRadius = _attribute.Height * 0.2f;
            //
            // imageStyle.borderBottomLeftRadius = roundingRadius;
            // imageStyle.borderBottomRightRadius = roundingRadius;
            // imageStyle.borderTopLeftRadius = roundingRadius;
            // imageStyle.borderTopRightRadius = roundingRadius;
            //
            // imageStyle.borderBottomWidth = 1f;
            // imageStyle.borderLeftWidth = 1f;
            // imageStyle.borderRightWidth = 1f;
            // imageStyle.borderTopWidth = 1f;
            //
            // imageStyle.borderBottomColor = Color.white;
            // imageStyle.borderLeftColor = Color.white;
            // imageStyle.borderRightColor = Color.white;
            // imageStyle.borderTopColor = Color.white;
            
            // imageStyle.borderBottomLeftRadius = new StyleLength(Length.Percent(20));
            // imageStyle.borderBottomRightRadius = new StyleLength(Length.Percent(20));
            // imageStyle.borderTopLeftRadius = new StyleLength(Length.Percent(20));
            // imageStyle.borderTopRightRadius = new StyleLength(Length.Percent(20));
            
            return image;
        }
    }
}

#endif