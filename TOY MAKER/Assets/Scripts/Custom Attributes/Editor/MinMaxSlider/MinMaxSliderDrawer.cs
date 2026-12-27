using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomAttributes
{    
    [CustomPropertyDrawer(typeof(MinMaxSliderAttribute))]
    public partial class MinMaxSliderDrawer : PropertyDrawer
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(MinMaxSliderAttribute)} is only compatible with Vector2 and Vector2Int types.";
    }
}