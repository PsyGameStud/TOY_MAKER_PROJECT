#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Color palette asset used for SexyHeader, SexyLine, and ClampedCurve attribute.
    /// </summary>
    public class Palette : ScriptableObject
    {
        [SerializeField] private Color _default;
        [SerializeField] private Color _alternative;
        [SerializeField] private Color _clear;
        [SerializeField] private Color _white;
        [SerializeField] private Color _black;
        [SerializeField] private Color _gray;
        [SerializeField] private Color _red;
        [SerializeField] private Color _orange;
        [SerializeField] private Color _yellow;
        [SerializeField] private Color _lime;
        [SerializeField] private Color _green;
        [SerializeField] private Color _mint;
        [SerializeField] private Color _cyan;
        [SerializeField] private Color _blue;
        [SerializeField] private Color _violet;
        [SerializeField] private Color _purple;
        [SerializeField] private Color _magenta;
        
        [SexyLine(EnumColor.Clear)]
        [SexyLine(EnumColor.White)]
        [SexyLine(EnumColor.Gray)]
        [SexyLine(EnumColor.Black)]
        [SexyLine(EnumColor.Red)]
        [SexyLine(EnumColor.Orange)]
        [SexyLine(EnumColor.Yellow)]
        [SexyLine(EnumColor.Lime)]
        [SexyLine(EnumColor.Green)]
        [SexyLine(EnumColor.Mint)]
        [SexyLine(EnumColor.Cyan)]
        [SexyLine(EnumColor.Blue)]
        [SexyLine(EnumColor.Violet)]
        [SexyLine(EnumColor.Purple)]
        [SexyLine(EnumColor.Magenta)]
        [SerializeField] private float _dummy1;
        
        [SexyHeader("Clear", "", EnumColor.Clear)]
        [SexyHeader("White", "", EnumColor.White, EnumColor.Black)]
        [SexyHeader("Gray", "", EnumColor.Gray)]
        [SexyHeader("Black", "", EnumColor.Black)]
        [SexyHeader("Red", "", EnumColor.Red)]
        [SexyHeader("Orange", "", EnumColor.Orange)]
        [SexyHeader("Yellow", "", EnumColor.Yellow)]
        [SexyHeader("Lime", "", EnumColor.Lime)]
        [SexyHeader("Green", "", EnumColor.Green)]
        [SexyHeader("Mint", "", EnumColor.Mint)]
        [SexyHeader("Cyan", "", EnumColor.Cyan)]
        [SexyHeader("Blue", "", EnumColor.Blue)]
        [SexyHeader("Violet", "", EnumColor.Violet)]
        [SexyHeader("Purple", "", EnumColor.Purple)]
        [SexyHeader("Magenta", "", EnumColor.Magenta)]
        [SerializeField] private float _dummy2;
        
        public Color Default => _default;
        public Color Alternative => _alternative;
        public Color Clear => _clear;
        public Color White => _white;
        public Color Black => _black;
        public Color Gray => _gray;
        public Color Red => _red;
        public Color Orange => _orange;
        public Color Yellow => _yellow;
        public Color Lime => _lime;
        public Color Green => _green;
        public Color Mint => _mint;
        public Color Cyan => _cyan;
        public Color Blue => _blue;
        public Color Violet => _violet;
        public Color Purple =>_purple;
        public Color Magenta => _magenta;
        
        private void Reset()
        {
            ApplyDefaults();
        }

        public void ApplyDefaults()
        {
            #if UNITY_EDITOR
            ColorUtility.TryParseHtmlString("#090909", out _default);       // light
            ColorUtility.TryParseHtmlString("#D2D2D2", out _alternative);       // dark
            #endif
            ColorUtility.TryParseHtmlString("#00000000", out _clear);
            ColorUtility.TryParseHtmlString("#D9D9D9", out _white);
            ColorUtility.TryParseHtmlString("#737373", out _gray);
            ColorUtility.TryParseHtmlString("#141414", out _black);
            ColorUtility.TryParseHtmlString("#A63232", out _red);
            ColorUtility.TryParseHtmlString("#CC6333", out _orange);
            ColorUtility.TryParseHtmlString("#CCA325", out _yellow);
            ColorUtility.TryParseHtmlString("#83B224", out _lime);
            ColorUtility.TryParseHtmlString("#3AA64B", out _green);
            ColorUtility.TryParseHtmlString("#35B289", out _mint);
            ColorUtility.TryParseHtmlString("#3C9CBA", out _cyan);
            ColorUtility.TryParseHtmlString("#4364CC", out _blue);
            ColorUtility.TryParseHtmlString("#693DC4", out _violet);
            ColorUtility.TryParseHtmlString("#A232A6", out _purple);
            ColorUtility.TryParseHtmlString("#A6326C", out _magenta);
        }
        
        public Color GetColor(EnumColor color)
        {
            return color switch
            {
                EnumColor.Default => _default,
                EnumColor.Alternative => _alternative,
                EnumColor.Clear => _clear,
                EnumColor.White => _white,
                EnumColor.Black => _black,
                EnumColor.Gray => _gray,
                EnumColor.Red => _red,
                EnumColor.Orange => _orange,
                EnumColor.Yellow => _yellow,
                EnumColor.Lime => _lime,
                EnumColor.Mint => _mint,
                EnumColor.Cyan => _cyan,
                EnumColor.Blue => _blue,
                EnumColor.Green => _green,
                EnumColor.Violet => _violet,
                EnumColor.Purple => _purple,
                EnumColor.Magenta => _magenta,
                _ => Color.black
            };
        }
    }
}