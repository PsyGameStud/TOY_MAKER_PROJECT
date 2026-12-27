using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public partial class SexyHeaderDrawer
    {
        // referent values
        private const float UPPERCASE_LETTER_HEIGHT = 36f;  // height of a standard letter like A
        private const float UPPER_DIACRITICS_HEIGHT = 10f;  // height of the upper diacritics like Å
        private const float LOWER_DIACRITICS_HEIGHT = 10f;  // height of the lower diacritics and descenders like j
        private const float BACKGROUND_HEIGHT = 80f;
        private const float BORDER_COLOR_FACTOR = 0.35f;
        
        private const float FULL_LETTER_HEIGHT =
            UPPERCASE_LETTER_HEIGHT + UPPER_DIACRITICS_HEIGHT + LOWER_DIACRITICS_HEIGHT;
        
        private GUIContent _labelContent;
        private GUIStyle _labelStyle;
        
        public override void OnGUI(Rect position)
        {
            Initialize();
            CacheGUI();
            position = EditorGUI.IndentedRect(position);
            ComputeRects(position, out Rect backgroundRect, out Rect labelRect);
            DrawBackground(backgroundRect);
            GUI.Label(labelRect, _labelContent, _labelStyle);
        }
        
        public override float GetHeight()
        {
            Initialize();
            CacheGUI();
            
            // pixel height of the label
            // this includes possible diacritic characters
            float computedLabelHeight = _labelStyle.CalcSize(_labelContent).y;
            
            // pixel height of a standard letter like A
            float uppercaseLetterHeight =
                MathUtils.RoundToEven(computedLabelHeight * (UPPERCASE_LETTER_HEIGHT / FULL_LETTER_HEIGHT));
            
            // height of the colored background
            float backgroundHeight =
                MathUtils.RoundToEven(uppercaseLetterHeight * (BACKGROUND_HEIGHT / UPPERCASE_LETTER_HEIGHT));
            
            backgroundHeight += _atr.TopIndent + _atr.BottomIndent;
            backgroundHeight += EditorGUIUtility.standardVerticalSpacing;
            
            return backgroundHeight;
        }
        
        private void ComputeRects(Rect position, out Rect backgroundRect, out Rect labelRect)
        {
            // removing extra vertical offset
            position.height -= EditorGUIUtility.standardVerticalSpacing;
            
            // applying user intends
            position.y += _atr.TopIndent;
            position.height -= _atr.TopIndent + _atr.BottomIndent;
            
            // pixel height of the label
            // this includes possible diacritic characters
            float computedLabelHeight = _labelStyle.CalcSize(_labelContent).y;
            
            // pixel height of a standard letter like A
            float uppercaseLetterHeight =
                MathUtils.RoundToEven(computedLabelHeight * (UPPERCASE_LETTER_HEIGHT / FULL_LETTER_HEIGHT));
            
            // height of the colored background
            float backgroundHeight =
                MathUtils.RoundToEven(uppercaseLetterHeight * (BACKGROUND_HEIGHT / UPPERCASE_LETTER_HEIGHT));
            
            // height of everything that is below the baseline
            float descenderHeight =
                Mathf.RoundToInt(computedLabelHeight * (LOWER_DIACRITICS_HEIGHT / FULL_LETTER_HEIGHT));
            
            // actual height of the label
            float labelRectHeight = descenderHeight + uppercaseLetterHeight;
            
            backgroundRect = new Rect
            {
                x = position.x,
                y = position.y,
                width = position.width,
                height = backgroundHeight
            };
            
            labelRect = new Rect
            {
                x = position.x,
                y = backgroundRect.y + backgroundRect.height * 0.5f - uppercaseLetterHeight * 0.5f,
                width = backgroundRect.width,
                height = labelRectHeight
            };
            
            // indent from the left/right edge
            float horizontalIndent = (backgroundHeight - uppercaseLetterHeight) * 0.5f;
            
            switch (_atr.FadeMode)
            {
                case FadeMode.Right:
                    labelRect.x += horizontalIndent;
                    labelRect.width -= horizontalIndent;
                    break;
                case FadeMode.Left:
                    labelRect.width -= horizontalIndent;
                    break;
            }
        }
        
        private void CacheGUI()
        {
            _labelContent ??= new GUIContent(_atr.Header, _atr.Tooltip);
            _labelStyle ??= new GUIStyle();
            
            _labelStyle.fontSize = _atr.FontSize;
            _labelStyle.fontStyle = FontStyle.Bold;
            
            #if HORNY_ATTRIBUTES_DONT_CACHE_COLORS
            Color textColor = _textPalette.GetColor(_atr.TextColor);
            _labelStyle.normal.textColor = textColor;
            _labelStyle.hover.textColor = textColor;
            #else
            _labelStyle.normal.textColor = _textColor;
            _labelStyle.hover.textColor = _textColor;
            #endif
            
            _labelStyle.alignment = _atr.FadeMode switch
            {
                FadeMode.None => TextAnchor.LowerCenter,
                FadeMode.Right => TextAnchor.LowerLeft,
                FadeMode.Left => TextAnchor.LowerRight,
                FadeMode.Both => TextAnchor.LowerCenter,
                _ => TextAnchor.LowerCenter
            };
        }
        
        private void DrawBackground(in Rect rect)
        {
            float radius = rect.height * 0.2f;
            
#if HORNY_ATTRIBUTES_DONT_CACHE_COLORS
            Color color = GUI.color * _backgroundPalette.GetColor(_atr.BackgroundColor);
#else
            Color color = GUI.color * _backgroundColor;
#endif
            
            GUI.DrawTexture(rect, _texture, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero, radius);
            color.r *= BORDER_COLOR_FACTOR;
            color.g *= BORDER_COLOR_FACTOR;
            color.b *= BORDER_COLOR_FACTOR;
            GUI.DrawTexture(rect, _texture, ScaleMode.StretchToFill, true, 0f, color, Vector4.one, radius);
        }
    }
}