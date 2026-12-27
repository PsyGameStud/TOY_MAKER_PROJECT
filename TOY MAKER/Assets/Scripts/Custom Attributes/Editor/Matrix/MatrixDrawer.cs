using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(MatrixAttribute))]
    public partial class MatrixDrawer : PropertyDrawer
    {
        private const float HORIZONTAL_PADDING = 2f;
        private const float VERTICAL_PADDING = 3f;
        
        private static readonly Color[] COLORS =
        {
            new(0.45f, 0.20f, 0.20f),
            new(0.20f, 0.40f, 0.20f),
            new(0.20f, 0.35f, 0.60f),
            new(0.40f, 0.40f, 0.40f)
        };
        
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(MatrixAttribute)} is only compatible with Matrix4x4 type";
    }
}